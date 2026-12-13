using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pipeline
{
    /// <summary>
    /// Pings (v0.29): either artist can point something out to the other without words, like Portal 2's
    /// co-op ping. In every department one artist holds no tools for much of the time; the ping gives
    /// that artist a job (spotter), and gives players who don't share a language a way to plan.
    ///
    /// Polly: Q. Rick: / or Right Ctrl. Gamepad: RB.
    /// The ping lands on the operable part, button, publish pad or treat the artist is facing (within
    /// 12 m and about 55° either side), or on the floor 2.5 m ahead. A diamond in the artist's colour
    /// bobs over it for 4 s with a ring underneath and a "Polly: this!" tag; off screen, the tag sits on
    /// the screen edge with an arrow. Each artist has one ping; pinging again moves it.
    /// </summary>
    public class Ping : MonoBehaviour
    {
        public const float Range = 12f, HalfAngle = 55f, Life = 4f;

        public class Mark
        {
            public Avatar by;
            public Transform target;     // followed while it moves (a platform being driven...)
            public Vector3 offset, point;
            public float at;
            public string what;
            public GameObject gem, ring;
            public Vector3 Point => target != null ? target.position + offset : point;
        }

        static readonly Dictionary<int, Mark> _marks = new Dictionary<int, Mark>();
        public static int Count { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _marks.Clear(); Count = 0; }

        /// <summary>The live ping of the artist in <paramref name="slot"/> (null if none).</summary>
        public static Mark Of(int slot) => _marks.TryGetValue(slot, out var m) && m != null && Time.time - m.at < Life ? m : null;

        static Material _mat;
        GUIStyle _style;

        void OnDestroy()
        {
            foreach (var m in _marks.Values) Clear(m);
            _marks.Clear();
        }

        void Update()
        {
            var st = Stage.Current;
            if (st == null || Time.timeScale == 0f) return;
            var kb = Keyboard.current;
            foreach (var a in st.Avatars)
            {
                if (a == null) continue;
                bool p = kb != null && (a.slot == 0 ? kb.qKey.wasPressedThisFrame
                                                    : kb.slashKey.wasPressedThisFrame || kb.rightCtrlKey.wasPressedThisFrame);
                var pad = a.slot < Gamepad.all.Count ? Gamepad.all[a.slot] : null;
                p |= pad != null && pad.rightShoulder.wasPressedThisFrame;
                if (p) Drop(a);
            }
            foreach (var m in _marks.Values) Animate(m);
        }

        /// <summary>Drop (or move) <paramref name="a"/>'s ping at whatever they face.</summary>
        public static Mark Drop(Avatar a)
        {
            Vector3 eye = a.transform.position;
            Vector3 fwd = Vector3.ProjectOnPlane(a.transform.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;

            Transform best = null; string what = null; float bestScore = float.MaxValue; Vector3 bestTop = Vector3.zero;
            void Consider(Component c, string label)
            {
                if (c == null || !c.gameObject.activeInHierarchy) return;
                Bounds b = BoundsOf(c);
                Vector3 to = b.center - eye;
                float d = to.magnitude;
                if (d > Range || d < 0.3f) return;
                Vector3 flat = Vector3.ProjectOnPlane(to, Vector3.up);
                float ang = flat.sqrMagnitude < 0.04f ? 0f : Vector3.Angle(fwd, flat);
                if (ang > HalfAngle) return;
                float score = d + ang * 0.09f;
                if (score < bestScore) { bestScore = score; best = c.transform; what = label; bestTop = new Vector3(b.center.x, b.max.y, b.center.z); }
            }
            foreach (var s in Selectable.All)
            {
                if (s == null || s.Locked) continue;
                Consider(s, s is Switch sw ? sw.label.ToLower() : s.Operation == Op.Keyframe ? "key this" : Hud.Verb(s) + " this");
            }
            foreach (var pp in Object.FindObjectsByType<PublishPad>(FindObjectsSortMode.None)) Consider(pp, "publish here");
            foreach (var t in Treat.All) if (!t.Collected) Consider(t, "treat!");

            if (!_marks.TryGetValue(a.slot, out var m) || m == null) { m = new Mark(); _marks[a.slot] = m; }
            m.by = a; m.at = Time.time;
            if (best != null)
            {
                m.target = best; m.offset = bestTop - best.position + Vector3.up * 0.9f; m.what = what;
            }
            else
            {
                m.target = null; m.what = null;
                Vector3 p = eye + fwd * 2.5f;
                if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore)) p = hit.point;
                m.point = p + Vector3.up * 0.9f;
            }
            Build(m);
            Count++;
            Sfx.Play(Sfx.Cue.Hint, 0.7f);
            return m;
        }

        static Bounds BoundsOf(Component c)
        {
            var rs = c.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(c.transform.position, Vector3.one * 0.5f);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) if (!(rs[i] is LineRenderer)) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static void Build(Mark m)
        {
            Clear(m);
            if (_mat == null) _mat = new Material(Shader.Find("Sprites/Default")) { name = "Ping" };
            Color c = Selectable.OperatorColor(m.by.artist);
            m.gem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            m.gem.name = "Ping_" + m.by.artist;
            Object.Destroy(m.gem.GetComponent<Collider>());
            m.gem.transform.localScale = Vector3.one * 0.3f;
            var gr = m.gem.GetComponent<Renderer>();
            gr.sharedMaterial = _mat;
            gr.material.color = c;
            gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            m.ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            m.ring.name = "PingRing";
            Object.Destroy(m.ring.GetComponent<Collider>());
            var rr = m.ring.GetComponent<Renderer>();
            rr.sharedMaterial = _mat;
            rr.material.color = new Color(c.r, c.g, c.b, 0.45f);
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Animate(m);
        }

        static void Clear(Mark m)
        {
            if (m == null) return;
            if (m.gem != null) Object.Destroy(m.gem);
            if (m.ring != null) Object.Destroy(m.ring);
            m.gem = m.ring = null;
        }

        static void Animate(Mark m)
        {
            if (m == null || m.gem == null) return;
            float t = Time.time - m.at;
            if (t >= Life) { Clear(m); return; }
            Vector3 p = m.Point;
            float pop = Mathf.Min(1f, t / 0.15f) * Mathf.Clamp01((Life - t) / 0.4f);
            m.gem.transform.position = p + Vector3.up * (0.12f * Mathf.Sin(t * 6f));
            m.gem.transform.rotation = Quaternion.Euler(45f, t * 140f, 45f);
            m.gem.transform.localScale = Vector3.one * 0.3f * pop;
            float ring = (t * 1.6f) % 1f;
            m.ring.transform.position = p - Vector3.up * 0.85f;
            m.ring.transform.localScale = new Vector3(0.3f + ring * 1.6f, 0.005f, 0.3f + ring * 1.6f);
            var c = m.ring.GetComponent<Renderer>().material.color;
            c.a = 0.5f * (1f - ring) * pop;
            m.ring.GetComponent<Renderer>().material.color = c;
        }

        void OnGUI()
        {
            var cam = Camera.main;
            if (cam == null || EndCard.Showing) return;
            float u = Screen.height / 1080f;
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = false };
            _style.fontSize = Mathf.RoundToInt(22 * u);
            foreach (var m in _marks.Values)
            {
                if (m == null || m.gem == null) continue;
                float t = Time.time - m.at;
                float alpha = Mathf.Clamp01((Life - t) / 0.5f);
                string text = m.by.artist + (m.what != null ? ": " + m.what : ": here!");
                Vector3 sp = cam.WorldToScreenPoint(m.Point + Vector3.up * 0.45f);
                bool behind = sp.z < 0f;
                if (behind) sp = -sp;
                float x = sp.x, y = Screen.height - sp.y;
                float margin = 70 * u;
                bool off = behind || x < margin || x > Screen.width - margin || y < margin || y > Screen.height - margin;
                if (off)
                {
                    x = Mathf.Clamp(x, margin, Screen.width - margin);
                    y = Mathf.Clamp(y, margin, Screen.height - margin);
                    text = (x <= margin ? "◀ " : x >= Screen.width - margin ? "" : "") + text + (x >= Screen.width - margin ? " ▶" : "");
                }
                var size = _style.CalcSize(new GUIContent(text));
                var r = new Rect(x - size.x * 0.5f - 12 * u, y - size.y * 0.5f - 4 * u, size.x + 24 * u, size.y + 8 * u);
                Color c = Selectable.OperatorColor(m.by.artist);
                UiSkin.Pill(r, Palette.WithAlpha(c, alpha));
                _style.normal.textColor = UiSkin.Ui(Palette.WithAlpha(Palette.Ink, alpha));
                GUI.Label(r, text, _style);
            }
        }
    }
}
