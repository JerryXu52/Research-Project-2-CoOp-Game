using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Arabic for IMGUI, which draws characters one by one, left to right (v0.33):
    /// - <b>shaping</b>: each letter takes its isolated, initial, medial or final form (Unicode
    ///   presentation forms), and lam + alef join into one ligature;
    /// - <b>right to left</b>: each line is reordered for display. Arabic runs read right to left;
    ///   Latin words and numbers ("Polly", "E", "08:59", "+0:10") keep their own order inside them;
    ///   brackets mirror;
    /// - <b>wrapping</b>: lines are broken by hand (IMGUI would wrap the reversed text from the wrong
    ///   end), and rich-text tags are closed and reopened across the breaks and kept balanced.
    /// </summary>
    public static class ArabicText
    {
        // isolated, final, initial, medial (0 = the letter has no such form)
        static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            ['ء'] = F(0xFE80, 0, 0, 0),
            ['آ'] = F(0xFE81, 0xFE82, 0, 0), ['أ'] = F(0xFE83, 0xFE84, 0, 0), ['ؤ'] = F(0xFE85, 0xFE86, 0, 0),
            ['إ'] = F(0xFE87, 0xFE88, 0, 0), ['ئ'] = F(0xFE89, 0xFE8A, 0xFE8B, 0xFE8C), ['ا'] = F(0xFE8D, 0xFE8E, 0, 0),
            ['ب'] = F(0xFE8F, 0xFE90, 0xFE91, 0xFE92), ['ة'] = F(0xFE93, 0xFE94, 0, 0), ['ت'] = F(0xFE95, 0xFE96, 0xFE97, 0xFE98),
            ['ث'] = F(0xFE99, 0xFE9A, 0xFE9B, 0xFE9C), ['ج'] = F(0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0), ['ح'] = F(0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4),
            ['خ'] = F(0xFEA5, 0xFEA6, 0xFEA7, 0xFEA8), ['د'] = F(0xFEA9, 0xFEAA, 0, 0), ['ذ'] = F(0xFEAB, 0xFEAC, 0, 0),
            ['ر'] = F(0xFEAD, 0xFEAE, 0, 0), ['ز'] = F(0xFEAF, 0xFEB0, 0, 0), ['س'] = F(0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4),
            ['ش'] = F(0xFEB5, 0xFEB6, 0xFEB7, 0xFEB8), ['ص'] = F(0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC), ['ض'] = F(0xFEBD, 0xFEBE, 0xFEBF, 0xFEC0),
            ['ط'] = F(0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4), ['ظ'] = F(0xFEC5, 0xFEC6, 0xFEC7, 0xFEC8), ['ع'] = F(0xFEC9, 0xFECA, 0xFECB, 0xFECC),
            ['غ'] = F(0xFECD, 0xFECE, 0xFECF, 0xFED0), ['ف'] = F(0xFED1, 0xFED2, 0xFED3, 0xFED4), ['ق'] = F(0xFED5, 0xFED6, 0xFED7, 0xFED8),
            ['ك'] = F(0xFED9, 0xFEDA, 0xFEDB, 0xFEDC), ['ل'] = F(0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0), ['م'] = F(0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4),
            ['ن'] = F(0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8), ['ه'] = F(0xFEE9, 0xFEEA, 0xFEEB, 0xFEEC), ['و'] = F(0xFEED, 0xFEEE, 0, 0),
            ['ى'] = F(0xFEEF, 0xFEF0, 0, 0), ['ي'] = F(0xFEF1, 0xFEF2, 0xFEF3, 0xFEF4),
            ['ـ'] = F(0x0640, 0x0640, 0x0640, 0x0640),   // tatweel joins both ways
        };

        // lam + (alef madda, hamza above, hamza below, alef): isolated, final
        static readonly Dictionary<char, (char iso, char fin)> LamAlef = new Dictionary<char, (char, char)>
        {
            ['آ'] = ('ﻵ', 'ﻶ'), ['أ'] = ('ﻷ', 'ﻸ'), ['إ'] = ('ﻹ', 'ﻺ'), ['ا'] = ('ﻻ', 'ﻼ'),
        };

        static char[] F(int iso, int fin, int ini, int med) => new[] { (char)iso, (char)fin, (char)ini, (char)med };

        static bool Transparent(char c) => c >= 'ً' && c <= 'ٟ' || c == 'ٰ';
        static bool JoinsForward(char c) => Forms.TryGetValue(c, out var f) && f[2] != 0;   // can connect to the next letter
        static bool Joins(char c) => Forms.TryGetValue(c, out var f) && f[1] != 0;          // can connect to the previous letter

        public static bool IsArabic(char c) => c >= '؀' && c <= 'ۿ' || c >= 'ﭐ' && c <= '﷿' || c >= 'ﹰ' && c <= '﻿';

        // ---------------- items: characters and tags ----------------

        struct Item
        {
            public string text;   // one character, or a whole tag
            public bool tag, open;
            public int pair;      // tags: index of the matching tag, -1 when unmatched
            public int level;     // 1 = right to left, 2 = left to right
        }

        static List<Item> Items(string line)
        {
            var items = new List<Item>();
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == '<')
                {
                    int end = line.IndexOf('>', i);
                    if (end > i && IsTag(line.Substring(i, end - i + 1)))
                    {
                        string t = line.Substring(i, end - i + 1);
                        items.Add(new Item { text = t, tag = true, open = t[1] != '/', pair = -1 });
                        i = end;
                        continue;
                    }
                }
                items.Add(new Item { text = line[i].ToString(), pair = -1 });
            }
            PairTags(items);
            return items;
        }

        /// <summary>Pairs each closing tag with its opening tag (logical order); unmatched tags get -1.</summary>
        static void PairTags(List<Item> items)
        {
            for (int i = 0; i < items.Count; i++) { var it = items[i]; it.pair = -1; items[i] = it; }
            var stack = new Stack<int>();
            for (int i = 0; i < items.Count; i++)
            {
                if (!items[i].tag) continue;
                if (items[i].open) { stack.Push(i); continue; }
                if (stack.Count == 0) continue;
                int o = stack.Pop();
                var a = items[o]; a.pair = i; items[o] = a;
                var b = items[i]; b.pair = o; items[i] = b;
            }
        }

        static bool IsTag(string t) =>
            t.StartsWith("<b>") || t == "</b>" || t == "<i>" || t == "</i>" || t.StartsWith("<color") || t == "</color>" || t.StartsWith("<size") || t == "</size>";

        // ---------------- shaping ----------------

        /// <summary>Gives each Arabic letter its joined form (logical order is kept).</summary>
        public static string Shape(string s)
        {
            var items = Items(s);
            Shape(items);
            var sb = new StringBuilder();
            foreach (var it in items) sb.Append(it.text);
            return sb.ToString();
        }

        static void Shape(List<Item> items)
        {
            // the letters only (tags and harakat are skipped when looking for neighbours)
            var idx = new List<int>();
            for (int i = 0; i < items.Count; i++) if (!items[i].tag && !Transparent(items[i].text[0])) idx.Add(i);
            for (int k = 0; k < idx.Count; k++)
            {
                char c = items[idx[k]].text[0];
                if (!Forms.TryGetValue(c, out var f)) continue;
                char prev = k > 0 ? items[idx[k - 1]].text[0] : '\0';
                char next = k + 1 < idx.Count ? items[idx[k + 1]].text[0] : '\0';
                bool fromPrev = prev != '\0' && JoinsForward(Base(prev)) && Joins(c);

                if (c == 'ل' && next != '\0' && LamAlef.TryGetValue(next, out var lig))
                {
                    Set(items, idx[k], (fromPrev ? lig.fin : lig.iso).ToString());
                    Set(items, idx[k + 1], "");
                    idx[k + 1] = idx[k];   // the ligature ends with an alef: it doesn't join forward
                    k++;
                    continue;
                }
                bool toNext = next != '\0' && JoinsForward(c) && Joins(next);
                char form = fromPrev && toNext ? f[3] : fromPrev ? f[1] : toNext ? f[2] : f[0];
                Set(items, idx[k], (form != 0 ? form : f[0]).ToString());
            }
        }

        // Shaping reads neighbours that were already replaced by presentation forms.
        static readonly Dictionary<char, char> Bases = BuildBases();
        static Dictionary<char, char> BuildBases()
        {
            var d = new Dictionary<char, char>();
            foreach (var kv in Forms) foreach (var f in kv.Value) if (f != 0 && !d.ContainsKey(f)) d[f] = kv.Key;
            foreach (var kv in LamAlef) { d[kv.Value.iso] = kv.Key; d[kv.Value.fin] = kv.Key; }
            return d;
        }
        static char Base(char c) => Bases.TryGetValue(c, out var b) ? b : c;

        static void Set(List<Item> items, int i, string text) { var it = items[i]; it.text = text; items[i] = it; }

        // ---------------- reordering ----------------

        /// <summary>Shapes one line and puts it in display order (left to right on screen).</summary>
        public static string Visual(string line)
        {
            var items = Items(line);
            Shape(items);
            items.RemoveAll(it => !it.tag && it.text.Length == 0);   // the alef merged into a lam-alef
            PairTags(items);

            // strong types: 1 Arabic, 2 Latin letters and digits (a sign in front of a digit counts as one), 0 neutral
            int n = items.Count;
            var type = new int[n];
            for (int i = 0; i < n; i++)
            {
                if (items[i].tag) continue;
                char c = items[i].text[0];
                if (IsArabic(c)) type[i] = 1;
                else if (char.IsLetterOrDigit(c)) type[i] = 2;
                else if ((c == '+' || c == '-') && i + 1 < n && !items[i + 1].tag && char.IsDigit(items[i + 1].text[0])) type[i] = 2;
            }
            // neutrals between two Latin runs stay Latin; everything else follows the right-to-left line
            for (int i = 0; i < n; i++)
            {
                if (type[i] != 0) { var it = items[i]; it.level = type[i]; items[i] = it; continue; }
                int before = 1, after = 1;
                for (int j = i - 1; j >= 0; j--) if (type[j] != 0) { before = type[j]; break; }
                for (int j = i + 1; j < n; j++) if (type[j] != 0) { after = type[j]; break; }
                var x = items[i]; x.level = before == 2 && after == 2 ? 2 : 1; items[i] = x;
            }
            // a tag sits with what it wraps: an opening tag with the next character, a closing one with the previous
            for (int i = 0; i < n; i++)
            {
                if (!items[i].tag) continue;
                int lv = 1;
                if (items[i].open) { for (int j = i + 1; j < n; j++) if (!items[j].tag) { lv = items[j].level; break; } }
                else { for (int j = i - 1; j >= 0; j--) if (!items[j].tag) { lv = items[j].level; break; } }
                var t = items[i]; t.level = lv; items[i] = t;
            }

            // reverse the Latin runs, then the whole line: Arabic reads right to left, Latin stays readable
            var order = new List<int>(n);
            for (int i = 0; i < n; i++) order.Add(i);
            for (int i = 0; i < n;)
            {
                if (items[order[i]].level != 2) { i++; continue; }
                int j = i;
                while (j < n && items[order[j]].level == 2) j++;
                order.Reverse(i, j - i);
                i = j;
            }
            order.Reverse();

            // brackets in Arabic runs face the other way
            var vis = new List<Item>(n);
            foreach (int i in order)
            {
                var it = items[i];
                if (!it.tag && it.level == 1 && it.text.Length == 1) it.text = MirrorChar(it.text[0]).ToString();
                vis.Add(it);
            }
            return Rebalance(vis, order);
        }

        static char MirrorChar(char c) => c switch { '(' => ')', ')' => '(', '[' => ']', ']' => '[', '{' => '}', '}' => '{', '«' => '»', '»' => '«', _ => c };

        /// <summary>After reordering, the first tag of each pair on screen opens and the second closes; pairs that
        /// would cross other pairs are dropped (their text stays).</summary>
        static string Rebalance(List<Item> vis, List<int> order)
        {
            var pos = new Dictionary<int, int>();
            for (int v = 0; v < order.Count; v++) pos[order[v]] = v;
            var drop = new HashSet<int>();
            var text = new string[vis.Count];
            for (int v = 0; v < vis.Count; v++)
            {
                var it = vis[v];
                text[v] = it.text;
                if (!it.tag) continue;
                if (it.pair < 0) { drop.Add(v); continue; }
                int other = pos[it.pair];
                string openText = it.open ? it.text : vis[other].text;
                string closeText = it.open ? vis[other].text : it.text;
                text[v] = v < other ? openText : closeText;
            }
            // drop crossing pairs until the tags nest
            for (int guard = 0; guard < 20; guard++)
            {
                var stack = new Stack<int>();
                int bad = -1;
                for (int v = 0; v < vis.Count && bad < 0; v++)
                {
                    if (!vis[v].tag || drop.Contains(v)) continue;
                    if (text[v][1] != '/') { stack.Push(v); continue; }
                    int partner = pos[vis[v].pair];
                    if (stack.Count == 0 || stack.Peek() != partner) bad = v;
                    else stack.Pop();
                }
                if (bad < 0) break;
                drop.Add(bad);
                drop.Add(pos[vis[bad].pair]);
            }
            var sb = new StringBuilder();
            for (int v = 0; v < vis.Count; v++) if (!drop.Contains(v)) sb.Append(text[v]);
            return sb.ToString();
        }

        // ---------------- layout ----------------

        static readonly Dictionary<(string, int, int, FontStyle), string> Cache = new Dictionary<(string, int, int, FontStyle), string>();

        /// <summary>The text ready to draw with IMGUI: wrapped to <paramref name="width"/> (no wrapping when
        /// negative), each line shaped and reordered.</summary>
        public static string Layout(string text, GUIStyle style, float width)
        {
            var key = (text, Mathf.RoundToInt(width), style.fontSize, style.fontStyle);
            if (Cache.TryGetValue(key, out var hit)) return hit;
            if (Cache.Count > 3000) Cache.Clear();
            var lines = new List<string>();
            foreach (var para in text.Split('\n'))
            {
                if (width <= 0f) lines.Add(para);
                else lines.AddRange(Wrap(para, style, width));
            }
            var outLines = new List<string>();
            foreach (var l in CarryTags(lines)) outLines.Add(Visual(l));
            string r = string.Join("\n", outLines);
            Cache[key] = r;
            return r;
        }

        static IEnumerable<string> Wrap(string para, GUIStyle style, float width)
        {
            var words = para.Split(' ');
            var line = new StringBuilder();
            bool wrap = style.wordWrap;
            style.wordWrap = false;
            try
            {
                foreach (var w in words)
                {
                    string candidate = line.Length == 0 ? w : line + " " + w;
                    if (line.Length > 0 && style.CalcSize(new GUIContent(Visual(candidate))).x > width)
                    {
                        yield return line.ToString();
                        line.Clear().Append(w);
                    }
                    else { line.Clear().Append(candidate); }
                }
                yield return line.ToString();
            }
            finally { style.wordWrap = wrap; }
        }

        /// <summary>Closes the tags still open at the end of a line and reopens them on the next.</summary>
        static IEnumerable<string> CarryTags(List<string> lines)
        {
            var open = new List<string>();
            foreach (var l in lines)
            {
                string prefix = string.Concat(open);
                foreach (var it in Items(l))
                {
                    if (!it.tag) continue;
                    if (it.open) open.Add(it.text);
                    else if (open.Count > 0) open.RemoveAt(open.Count - 1);
                }
                var suffix = new StringBuilder();
                for (int i = open.Count - 1; i >= 0; i--) suffix.Append(Close(open[i]));
                yield return prefix + l + suffix;
            }
        }

        static string Close(string openTag)
        {
            int end = openTag.IndexOfAny(new[] { '=', '>' });
            return "</" + openTag.Substring(1, end - 1) + ">";
        }
    }
}
