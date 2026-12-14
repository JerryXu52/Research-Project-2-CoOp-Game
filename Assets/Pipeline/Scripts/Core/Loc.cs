using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Pipeline
{
    public enum Lang { EnglishUS, EnglishUK, ChineseSimplified, ChineseTraditional, Korean, French, Arabic, Italian }

    /// <summary>
    /// The language switch (v0.33). The game is written in US English and every string stays English
    /// inside the game (tests, reports and save data don't change); text is translated only on its way
    /// to the screen, through <see cref="Label"/>, <see cref="Size"/> and <see cref="Height"/>.
    ///
    /// Tables live in Resources/Loc/&lt;code&gt;.txt, one "English &lt;tab&gt; translation" pair per
    /// line (\n and \t escaped). A key with {0}, {1}... is a pattern: it matches text built from that
    /// template, and each filled-in part is translated in turn (a room or part name inside a message).
    /// Text that matches nothing whole is tried line by line, then piece by piece between rich-text tags.
    ///
    /// Fonts: Latin languages keep the game's built-in font. Chinese (both scripts) and Korean draw with
    /// Resource Han Rounded, Arabic with Noto Sans Arabic, both bundled and cut down to the characters the
    /// game uses (Resources/Fonts, SIL OFL). Their line height was set to match the built-in font, so a
    /// panel is the same size in every language (OS fallback fonts made everything ~25% taller and mixed
    /// typefaces on one line). Arabic is also shaped and laid out right to left by <see cref="ArabicText"/>.
    /// </summary>
    public static class Loc
    {
        public static readonly Lang[] All = (Lang[])Enum.GetValues(typeof(Lang));

        public static string Code(Lang l) => l switch
        {
            Lang.EnglishUK => "en-GB", Lang.ChineseSimplified => "zh-Hans", Lang.ChineseTraditional => "zh-Hant",
            Lang.Korean => "ko", Lang.French => "fr", Lang.Arabic => "ar", Lang.Italian => "it", _ => "en-US",
        };

        /// <summary>Each language's name in itself, as the settings menu shows it.</summary>
        public static string Native(Lang l) => l switch
        {
            Lang.EnglishUK => "English (UK)", Lang.ChineseSimplified => "简体中文", Lang.ChineseTraditional => "繁體中文",
            Lang.Korean => "한국어", Lang.French => "Français", Lang.Arabic => "العربية", Lang.Italian => "Italiano", _ => "English (US)",
        };

        static Lang? _current;
        static Dictionary<string, string> _exact = new Dictionary<string, string>();
        static List<Pattern> _patterns = new List<Pattern>();
        static Dictionary<string, string> _upper = new Dictionary<string, string>();
        static readonly Dictionary<string, string> _cache = new Dictionary<string, string>();
        static readonly HashSet<string> _outputs = new HashSet<string>();
        static readonly HashSet<string> _missing = new HashSet<string>();

        /// <summary>Raised after the language changes.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _current = null; _fontFor = (Lang)(-1); _cache.Clear(); _outputs.Clear(); _missing.Clear(); Changed = null; }

        /// <summary>The language on screen. Saved; the first launch follows the system language.</summary>
        public static Lang Current
        {
            get
            {
                if (_current == null) Use(Saved());
                return _current.Value;
            }
            set
            {
                PlayerPrefs.SetInt(Progress.Prefix + "Language", (int)value);
                PlayerPrefs.Save();
                Use(value);
            }
        }

        public static bool Rtl => Current == Lang.Arabic;

        /// <summary>Text the tables don't cover yet (for the language on screen), for tests and translators.</summary>
        public static IReadOnlyCollection<string> Missing => _missing;

        static Lang Saved()
        {
#if UNITY_EDITOR
            if (Harvest) return Lang.French;
#endif
            int v = PlayerPrefs.GetInt(Progress.Prefix + "Language", -1);
            if (v >= 0 && v < All.Length) return (Lang)v;
            return FromSystem(Application.systemLanguage, System.Globalization.CultureInfo.CurrentCulture.Name);
        }

        public static Lang FromSystem(SystemLanguage sys, string culture) => sys switch
        {
            SystemLanguage.ChineseTraditional => Lang.ChineseTraditional,
            SystemLanguage.Chinese or SystemLanguage.ChineseSimplified =>
                culture != null && (culture.Contains("TW") || culture.Contains("HK") || culture.Contains("MO") || culture.Contains("Hant")) ? Lang.ChineseTraditional : Lang.ChineseSimplified,
            SystemLanguage.Korean => Lang.Korean,
            SystemLanguage.French => Lang.French,
            SystemLanguage.Arabic => Lang.Arabic,
            SystemLanguage.Italian => Lang.Italian,
            SystemLanguage.English when culture != null && (culture.EndsWith("GB") || culture.EndsWith("IE") || culture.EndsWith("AU") || culture.EndsWith("NZ")) => Lang.EnglishUK,
            _ => Lang.EnglishUS,
        };

        /// <summary>Switches the language without saving it (tests use this).</summary>
        public static void Use(Lang l)
        {
            bool changed = _current != l;
            _current = l;
            _cache.Clear();
            _outputs.Clear();
            _missing.Clear();
            Load(l, out _exact, out _patterns);
            _upper = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in _exact) _upper[kv.Key] = kv.Value;
            if (changed) Changed?.Invoke();
        }

        /// <summary>The next language in the list (the settings menu cycles through them).</summary>
        public static Lang Next(Lang l, int step = 1) => (Lang)(((int)l + step + All.Length) % All.Length);

        // ---------------- tables ----------------

        class Pattern
        {
            public string key, value, anchor;
            public Regex re;
        }

        /// <summary>Reads a language's table: exact keys, plus patterns for keys with {0}, {1}...</summary>
        static void Load(Lang l, out Dictionary<string, string> exact, out List<Pattern> patterns)
        {
            exact = new Dictionary<string, string>();
            patterns = new List<Pattern>();
            if (l == Lang.EnglishUS) return;
            foreach (var (k, v) in Table(l))
            {
                if (Regex.IsMatch(k, @"\{\d\}")) patterns.Add(Compile(k, v));
                else exact[k] = v;
            }
            // Longest literal text first, so the most specific template wins.
            patterns.Sort((a, b) => Regex.Replace(b.key, @"\{\d\}", "").Length.CompareTo(Regex.Replace(a.key, @"\{\d\}", "").Length));
        }

        /// <summary>The raw "English, translation" pairs of a language's table.</summary>
        public static IEnumerable<(string key, string value)> Table(Lang l)
        {
            var asset = Resources.Load<TextAsset>("Loc/" + Code(l));
            if (asset == null) yield break;
            foreach (var raw in asset.text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string k = Unescape(line.Substring(0, tab)), v = Unescape(line.Substring(tab + 1));
                if (v.Length > 0) yield return (k, v);
            }
        }

        static string Unescape(string s) => s.IndexOf('\\') < 0 ? s : Regex.Replace(s, @"\\(.)", m => m.Groups[1].Value switch { "n" => "\n", "t" => "\t", _ => m.Groups[1].Value });

        static Pattern Compile(string key, string value)
        {
            var sb = new StringBuilder("^");
            string anchor = "";
            int last = 0;
            foreach (Match m in Regex.Matches(key, @"\{(\d)\}"))
            {
                string lit = key.Substring(last, m.Index - last);
                if (lit.Length > anchor.Length) anchor = lit;
                sb.Append(Regex.Escape(lit)).Append("(?<p").Append(m.Groups[1].Value).Append(">.+?)");
                last = m.Index + m.Length;
            }
            string tail = key.Substring(last);
            if (tail.Length > anchor.Length) anchor = tail;
            sb.Append(Regex.Escape(tail)).Append('$');
            return new Pattern { key = key, value = value, anchor = anchor, re = new Regex(sb.ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant) };
        }

        // ---------------- translation ----------------

        /// <summary>The text in the current language (unchanged in US English or when no table covers it).</summary>
        public static string T(string s)
        {
            if (string.IsNullOrEmpty(s) || Current == Lang.EnglishUS) return s;
            if (_cache.TryGetValue(s, out var hit)) return hit;
            if (_cache.Count > 6000) { _cache.Clear(); _outputs.Clear(); }
            string r = Translate(s, 0) ?? s;
            _cache[s] = r;
            _outputs.Add(r);
            return r;
        }

        /// <summary>Marks text that is already in the current language (built from translated pieces), so
        /// drawing it doesn't try to translate it again.</summary>
        public static string Keep(string s)
        {
            if (!string.IsNullOrEmpty(s) && Current != Lang.EnglishUS && _outputs.Count < 8000) _outputs.Add(s);
            return s;
        }

        /// <summary>Formats a template after translating it: Loc.F("{0} done", label).</summary>
        public static string F(string template, params object[] args) => string.Format(T(template), args.Select(a => a is string str ? (object)T(str) : a).ToArray());

        static readonly Regex Tags = new Regex(@"(<[^<>]+>)");

        /// <summary>Null when nothing covers <paramref name="s"/>.</summary>
        static string Translate(string s, int depth)
        {
            if (depth > 6) return null;
            if (_exact.TryGetValue(s, out var v)) return v;
            if (_outputs.Contains(s) || !NeedsWords(s)) return s;
            // Other capitalisation of a known text: a banner in capitals ("MODELING CLEAR!") or a label used as
            // a verb ("pose spine"). Same words, in capitals or lower case where the language has them.
            if (_upper.TryGetValue(s, out var other))
            {
                if (s == s.ToUpperInvariant()) return other.ToUpper(Culture);
                if (char.IsLower(s[0]) && char.IsUpper(other[0])) return char.ToLower(other[0], Culture) + other.Substring(1);
                return other;
            }

            // Surrounding spaces and line breaks are layout, not words.
            string core = s.Trim(' ', '\n', '·');
            if (core.Length != s.Length && core.Length > 0)
            {
                var inner = Translate(core, depth + 1);
                if (inner != null) { int lead = s.IndexOf(core, StringComparison.Ordinal); return s.Substring(0, lead) + inner + s.Substring(lead + core.Length); }
            }

            foreach (var p in _patterns)
            {
                if (p.anchor.Length > 0 && s.IndexOf(p.anchor, StringComparison.Ordinal) < 0) continue;
                var m = p.re.Match(s);
                if (!m.Success) continue;
                string outText = p.value;
                for (int i = 0; i < 10; i++)
                {
                    var g = m.Groups["p" + i];
                    if (!g.Success) continue;
                    outText = outText.Replace("{" + i + "}", Translate(g.Value, depth + 1) ?? g.Value);
                }
                return outText;
            }

            // Several lines: each on its own.
            if (s.IndexOf('\n') >= 0)
            {
                var lines = s.Split('\n');
                bool any = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    var t = Translate(lines[i], depth + 1);
                    if (t != null) { any |= t != lines[i]; lines[i] = t; }
                    else Miss(lines[i]);
                }
                return any ? string.Join("\n", lines) : null;
            }

            // Rich text: the words between the tags, piece by piece (then split on " · " and wide gaps).
            if (s.IndexOf('<') >= 0 && Tags.IsMatch(s))
            {
                var parts = Tags.Split(s);
                bool any = false;
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i].Length == 0 || parts[i][0] == '<' && parts[i][parts[i].Length - 1] == '>') continue;
                    var t = Translate(parts[i], depth + 1) ?? Pieces(parts[i], depth);
                    if (t != null) { any |= t != parts[i]; parts[i] = t; }
                }
                return any ? string.Concat(parts) : null;
            }
            var pieces = Pieces(s, depth);
            if (pieces != null) return pieces;
            Miss(s);
            return null;
        }

        static readonly Regex Separators = new Regex(@"( · |\s{2,})");

        static string Pieces(string s, int depth)
        {
            if (!Separators.IsMatch(s)) return null;
            var parts = Separators.Split(s);
            if (parts.Length < 2) return null;
            bool any = false;
            for (int i = 0; i < parts.Length; i += 2)
            {
                if (!NeedsWords(parts[i])) continue;
                var t = Translate(parts[i], depth + 1);
                if (t != null) { any |= t != parts[i]; parts[i] = t; }
                else Miss(parts[i]);
            }
            return any ? string.Concat(parts) : null;
        }

        /// <summary>True when the text has words to translate (not just numbers, keys or symbols).</summary>
        static bool NeedsWords(string s) => Regex.IsMatch(s, "[A-Za-z]{2}") && !Never.Contains(s.Trim()) && !All.Any(l => Native(l) == s);

        /// <summary>Names and file names that stay as they are in every language.</summary>
        static readonly HashSet<string> Never = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MEOW-MUNCH_final.blend", "MEOW-MUNCH", "Polly", "Rick", "WASD", "Ctrl+Z", "R-Shift", "PawA", "PawB",
        };

        static System.Globalization.CultureInfo Culture => Current switch
        {
            Lang.French => new System.Globalization.CultureInfo("fr-FR"),
            Lang.Italian => new System.Globalization.CultureInfo("it-IT"),
            _ => System.Globalization.CultureInfo.InvariantCulture,
        };

        static void Miss(string s)
        {
            // UK English only lists what differs from US English: everything else is meant to pass through.
            if (Current == Lang.EnglishUK || !NeedsWords(s) || _missing.Count >= 2000 || !_missing.Add(s)) return;
#if UNITY_EDITOR
            if (Harvest) System.IO.File.AppendAllText(HarvestFile + ".txt", s.Replace("\\", "\\\\").Replace("\n", "\\n") + "\n");
#endif
        }

#if UNITY_EDITOR
        // Translator's aid: with UserSettings/loc_harvest present, the Editor plays in French and writes every
        // string the tables miss to UserSettings/loc_harvest.txt.
        const string HarvestFile = "UserSettings/loc_harvest";
        static bool Harvest => System.IO.File.Exists(HarvestFile);
#endif

        // ---------------- drawing ----------------

        static Font _font;
        static Lang _fontFor = (Lang)(-1);

        /// <summary>The bundled font for the current language (null: the built-in font).</summary>
        public static Font LangFont
        {
            get
            {
                var l = Current;
                if (_fontFor != l)
                {
                    _fontFor = l;
                    string file = l switch
                    {
                        Lang.ChineseSimplified => "RoundedUI-CN", Lang.ChineseTraditional => "RoundedUI-TW",
                        Lang.Korean => "RoundedUI-KR", Lang.Arabic => "RoundedUI-AR", _ => null,
                    };
                    _font = file != null ? Resources.Load<Font>("Fonts/" + file) : null;
                }
                return _font;
            }
        }

        /// <summary>Runs <paramref name="draw"/> with the language's font on <paramref name="style"/>.</summary>
        static T2 WithFont<T2>(GUIStyle style, Func<T2> draw)
        {
            var f = LangFont;
            if (f == null || style == null) return draw();
            var old = style.font;
            style.font = f;
            try { return draw(); }
            finally { style.font = old; }
        }

        /// <summary>GUI.Label, translated (and laid out right to left in Arabic).</summary>
        public static void Label(Rect r, string text, GUIStyle style) => WithFont(style, () => { DrawLabel(r, text, style); return 0; });

        static void DrawLabel(Rect r, string text, GUIStyle style)
        {
            string t = T(text);
            if (!Rtl || string.IsNullOrEmpty(t)) { GUI.Label(r, t, style); return; }
            float width = style.wordWrap ? r.width - style.padding.horizontal : -1f;
            string vis = ArabicText.Layout(t, style, width);
            var (align, wrap) = (style.alignment, style.wordWrap);
            // Paragraphs read from the right edge; one-line labels keep their place in the layout.
            if (wrap) style.alignment = Mirror(align);
            style.wordWrap = false;
            GUI.Label(r, vis, style);
            style.alignment = align;
            style.wordWrap = wrap;
        }

        /// <summary>style.CalcSize for translated text.</summary>
        public static Vector2 Size(GUIStyle style, string text) => WithFont(style, () => Measure(style, text));

        static Vector2 Measure(GUIStyle style, string text)
        {
            string t = T(text);
            if (!Rtl) return style.CalcSize(new GUIContent(t));
            bool wrap = style.wordWrap;
            style.wordWrap = false;
            var v = style.CalcSize(new GUIContent(ArabicText.Layout(t, style, -1f)));
            style.wordWrap = wrap;
            return v;
        }

        /// <summary>style.CalcHeight for translated text wrapped to <paramref name="width"/>.</summary>
        public static float Height(GUIStyle style, string text, float width) => WithFont(style, () => MeasureHeight(style, text, width));

        static float MeasureHeight(GUIStyle style, string text, float width)
        {
            string t = T(text);
            if (!Rtl) return style.CalcHeight(new GUIContent(t), width);
            bool wrap = style.wordWrap;
            string vis = ArabicText.Layout(t, style, wrap ? width - style.padding.horizontal : -1f);
            style.wordWrap = false;
            float h = style.CalcHeight(new GUIContent(vis), width);
            style.wordWrap = wrap;
            return h;
        }

        static TextAnchor Mirror(TextAnchor a) => a switch
        {
            TextAnchor.UpperLeft => TextAnchor.UpperRight, TextAnchor.UpperRight => TextAnchor.UpperLeft,
            TextAnchor.MiddleLeft => TextAnchor.MiddleRight, TextAnchor.MiddleRight => TextAnchor.MiddleLeft,
            TextAnchor.LowerLeft => TextAnchor.LowerRight, TextAnchor.LowerRight => TextAnchor.LowerLeft,
            _ => a,
        };
    }
}
