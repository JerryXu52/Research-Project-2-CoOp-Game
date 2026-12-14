using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pipeline
{
    /// <summary>
    /// File glitches (v0.30): the assistant's job. In every department one artist drives most of the
    /// tools, and the other used to wait. Now every room has a small, flickering, department-themed
    /// glitch in the file, usually out in the room's side area (a balcony, terrace, bay or wing),
    /// that the assistant fixes on the way through: walk up, press act. Each fix wins
    /// <see cref="Bonus"/> seconds back on the deadline.
    ///
    /// Who can fix: in a department where one artist holds no tools (Modeling: Rick, Rigging: Polly),
    /// only that artist; elsewhere, whoever isn't operating something.
    ///
    /// Themes: stray vertices (Modeling), flipped joint (Rigging), jittery key (Animation),
    /// light leak (Lighting), firefly (Rendering).
    /// </summary>
    public class Glitch : MonoBehaviour
    {
        public const float Reach = 1.7f, Bonus = 10f;

        public static bool Enabled = true;
        static readonly List<Glitch> _all = new List<Glitch>();
        public static IReadOnlyList<Glitch> All => _all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _all.Clear(); Enabled = true; }

        /// <summary>One glitch per room, in the side areas added in v0.30 (Factory: k.Wing / floor holes).</summary>
        public static readonly Dictionary<string, Vector3[]> Spots = new Dictionary<string, Vector3[]>
        {
            { "1_Modeling",  new[] { new Vector3(-8.5f, 3.0f, -3.75f), new Vector3(8.5f, -0.2f, 15f), new Vector3(-8.5f, 0.8f, 29.5f), new Vector3(8.5f, 7.8f, 75f) } },
            { "2_Rigging",   new[] { new Vector3(8.5f, 2.0f, -5f), new Vector3(-6.25f, 0.8f, 18f), new Vector3(8.5f, 2.8f, 65.5f), new Vector3(8.5f, 5.8f, 95f) } },
            { "3_Animation", new[] { new Vector3(-8.5f, 1.8f, -3.25f), new Vector3(-8.5f, -0.2f, 18f), new Vector3(8.5f, 5.8f, 68f), new Vector3(-8.5f, 11.8f, 97f) } },
            { "4_Lighting",  new[] { new Vector3(-8.5f, 0.8f, -2.5f), new Vector3(8.5f, -0.2f, 21.5f), new Vector3(6.25f, 0.8f, 38.5f), new Vector3(-8.5f, -0.2f, 89.5f), new Vector3(8.5f, 0.8f, 108f) } },
            { "5_Rendering", new[] { new Vector3(-8.5f, 1.8f, -3.25f), new Vector3(8.5f, -0.2f, 21f), new Vector3(8.5f, 0.8f, 52f), new Vector3(8.5f, 0.8f, 100f) } },
        };

        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "1_Modeling", "stray vertices" }, { "2_Rigging", "flipped joint" }, { "3_Animation", "jittery key" },
            { "4_Lighting", "light leak" }, { "5_Rendering", "firefly" },
        };

        public string scene;
        public int index;
        public bool Fixed { get; private set; }
        public string Label => Names.TryGetValue(scene ?? "", out var n) ? n : "glitch";

        public static int FixedCount { get; private set; }

        public static void SpawnFor(string scene)
        {
            FixedCount = 0;
            if (!Spots.TryGetValue(scene, out var spots)) return;
            var root = new GameObject("Glitches").transform;
            for (int i = 0; i < spots.Length; i++)
            {
                var go = new GameObject($"Glitch_{i}");
                go.transform.SetParent(root, false);
                go.transform.position = spots[i];
                var g = go.AddComponent<Glitch>();
                g.scene = scene; g.index = i;
            }
        }

        /// <summary>Can this artist fix glitches in this department? (see the class summary)</summary>
        public static bool IsAssistant(Avatar a)
        {
            if (a == null) return false;
            var mine = a.GetComponent<ToolBelt>();
            var theirs = a.partner != null ? a.partner.GetComponent<ToolBelt>() : null;
            bool iHaveNone = mine == null || mine.tools == Op.None;
            bool theyHaveNone = theirs == null || theirs.tools == Op.None;
            if (iHaveNone) return true;
            return !theyHaveNone;   // both hold tools: either can
        }

        /// <summary>The nearest unfixed glitch this artist is close enough to fix (null if none).</summary>
        public static Glitch Near(Avatar a, float extra = 0f)
        {
            Glitch best = null; float bd = float.MaxValue;
            foreach (var g in _all)
            {
                if (g.Fixed) continue;
                Vector3 d = g.transform.position - a.transform.position;
                float flat = new Vector2(d.x, d.z).magnitude;
                if (flat > Reach + extra || Mathf.Abs(d.y) > 2.2f) continue;
                if (flat < bd) { bd = flat; best = g; }
            }
            return best;
        }

        /// <summary>Act: fix the glitch next to this artist, if they're the assistant. True if act was used.</summary>
        public static bool TryFix(Avatar a)
        {
            if (!Enabled || a.Operating) return false;
            var g = Near(a);
            if (g == null) return false;
            var belt = a.GetComponent<ToolBelt>();
            if (!IsAssistant(a))
            {
                belt?.Tell($"Fixing glitches is {a.partner?.artist}'s job here: you hold the tools.");
                return true;
            }
            g.Fix(a);
            return true;
        }

        public void Fix(Avatar by)
        {
            if (Fixed) return;
            Fixed = true;
            FixedCount++;
            Session.Glitches++;
            Fx.Poof(transform.position);
            Sfx.Play(Sfx.Cue.Snap, 0.8f);
            var st = Stage.Current;
            st?.AddBonus(Bonus);
            st?.Report($"{by.artist} fixed the {Label} · +0:{Bonus:00} on the clock");
            if (Session.Glitches == 1)
                Banter.Say(by.artist, by.artist == Artist.Rick ? "Cleaned that up. I'm basically tech support now." : "Fixed. Somebody has to keep this file tidy.", 2.6f);
            Destroy(gameObject, 0.05f);
        }

        // ---------------------------------------------------------------- the look

        readonly List<Transform> _bits = new List<Transform>();
        Vector3 _home;
        static Material _hot, _cold;
        GUIStyle _style;

        void OnEnable() => _all.Add(this);
        void OnDisable() => _all.Remove(this);

        void Start()
        {
            _home = transform.position;
            if (_hot == null)
            {
                _hot = Make(Palette.Butter, 1.6f);
                _cold = Make(Palette.Mint, 1.2f);
            }
            switch (scene)
            {
                case "1_Modeling":   // three loose vertices
                    for (int i = 0; i < 3; i++) Bit(PrimitiveType.Cube, Vector3.one * 0.16f, i == 1 ? _cold : _hot);
                    break;
                case "2_Rigging":    // a little bone flipped the wrong way
                    Bit(PrimitiveType.Cube, new Vector3(0.18f, 0.55f, 0.18f), _hot);
                    Bit(PrimitiveType.Sphere, Vector3.one * 0.22f, _cold);
                    break;
                case "3_Animation":  // a keyframe diamond that won't sit still
                    Bit(PrimitiveType.Cube, Vector3.one * 0.3f, _hot);
                    break;
                case "4_Lighting":   // a leaking light
                    Bit(PrimitiveType.Sphere, Vector3.one * 0.35f, _hot);
                    Bit(PrimitiveType.Sphere, Vector3.one * 0.6f, _cold);
                    break;
                default:             // a render firefly
                    Bit(PrimitiveType.Sphere, Vector3.one * 0.14f, _hot);
                    Bit(PrimitiveType.Sphere, Vector3.one * 0.32f, _cold);
                    break;
            }
        }

        void Bit(PrimitiveType t, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(t);
            Destroy(go.GetComponent<Collider>());
            go.name = "GlitchBit";
            go.transform.SetParent(transform, false);
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _bits.Add(go.transform);
        }

        static Material Make(Color c, float glow)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * glow);
            return m;
        }

        void Update()
        {
            // Glitchy: jumps between a few poses at an uneven rhythm instead of moving smoothly.
            float t = Time.time * 7f + index * 3.1f;
            int step = Mathf.FloorToInt(t);
            var rnd = new System.Random(step * 7919 + index);
            for (int i = 0; i < _bits.Count; i++)
            {
                var b = _bits[i];
                Vector3 j = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f);
                b.localPosition = (scene == "1_Modeling" ? new Vector3((i - 1) * 0.35f, 0, 0) : Vector3.zero) + j * 0.18f;
                b.localRotation = Quaternion.Euler(j * 180f + (scene == "3_Animation" ? new Vector3(45, 0, 45) : Vector3.zero));
                if (scene == "2_Rigging" && i == 0) b.localRotation = Quaternion.Euler(180f + j.x * 40f, j.y * 90f, 0);
            }
            transform.position = _home + Vector3.up * (rnd.NextDouble() < 0.15 ? 0.12f : 0f);
            bool show = rnd.NextDouble() > 0.08;   // the odd dropped frame
            foreach (var b in _bits) b.gameObject.SetActive(show);
        }

        void OnGUI()
        {
            if (Fixed || EndCard.Showing || Stage.Current == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            Avatar who = null;
            foreach (var a in Stage.Current.Avatars)
                if (a != null && Near(a, 1.2f) == this && (who == null || IsAssistant(a))) who = a;
            if (who == null) return;
            // At floor level under the glitch: the artist's name tag sits above their head, right where
            // a prompt over the glitch would go.
            Vector3 sp = cam.WorldToScreenPoint(_home - Vector3.up * 0.8f);
            if (sp.z <= 0f) return;
            float u = Screen.height / 1080f;
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _style.fontSize = Mathf.RoundToInt(20 * u);
            bool can = IsAssistant(who);
            string key = who.slot == 0 ? "E" : "Enter";
            string text = can ? $"{key} · fix the {Label} (+0:{Bonus:00})" : $"{who.partner?.artist}'s job: fix the {Label}";
            var size = _style.CalcSize(new GUIContent(text));
            var r = new Rect(sp.x - size.x * 0.5f - 12 * u, Screen.height - sp.y + 6 * u, size.x + 24 * u, size.y + 8 * u);
            UiSkin.Pill(r, can ? Palette.Butter : Palette.WithAlpha(Palette.PlumDeep, 0.9f));
            _style.normal.textColor = UiSkin.Ui(can ? Palette.Ink : Palette.LavenderSoft);
            GUI.Label(r, text, _style);
        }
    }
}
