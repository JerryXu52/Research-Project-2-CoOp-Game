using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The interface, laid out like Blender's but wearing the MEOW-MUNCH theme (the poster's plum,
    /// lavender, cream and coral): a top bar with the file name and one workspace tab per department,
    /// and a status bar that shows what each artist is doing (like Blender's header during a modal
    /// transform), the deliverable's progress as paw prints, and the deadline clock.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        static readonly string[] Workspaces = { "Getting Started", "Modeling", "Rigging", "Animation", "Lighting", "Rendering" };

        GUIStyle _text, _tab, _title, _sub, _file;

        void OnGUI()
        {
            var s = Stage.Current;
            if (s == null) return;
            GUI.depth = -10; // above the guide's floating prompts (lower depth draws on top)
            float u = Screen.height / 720f;
            _text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, richText = true, clipping = TextClipping.Clip };
            _file ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            _tab ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            _title ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _sub ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
            _text.fontSize = Mathf.RoundToInt(14 * u);
            _file.fontSize = Mathf.RoundToInt(14 * u);
            _tab.fontSize = Mathf.RoundToInt(14 * u);
            _title.fontSize = Mathf.RoundToInt(44 * u);
            _sub.fontSize = Mathf.RoundToInt(18 * u);
            float bar = Mathf.Round(32 * u);

            // ---- top bar: paw + file, then workspaces as rounded tabs ----
            UiSkin.Fill(new Rect(0, 0, Screen.width, bar), Palette.WithAlpha(Palette.Ink, 0.96f));
            UiSkin.Fill(new Rect(0, bar - 2 * u, Screen.width, 2 * u), Palette.Plum);
            UiSkin.Icon(new Rect(10 * u, 6 * u, bar - 12 * u, bar - 12 * u), UiSkin.Paw, Palette.Coral);
            _file.normal.textColor = UiSkin.Ui(Palette.Cream);
            GUI.Label(new Rect(10 * u + bar - 6 * u, 0, 260 * u, bar), "MEOW-MUNCH_final.blend", _file);
            float x = 250 * u;
            int current = s.index + 1;
            for (int i = 0; i < Workspaces.Length; i++)
            {
                _tab.fontStyle = i == current ? FontStyle.Bold : FontStyle.Normal;
                float w = _tab.CalcSize(new GUIContent(Workspaces[i])).x + 26 * u;
                var r = new Rect(x, 5 * u, w, bar - 10 * u);
                if (i == current) UiSkin.Pill(r, Palette.Coral);
                else if (i < current) UiSkin.Pill(r, Palette.WithAlpha(Palette.Plum, 0.9f));
                _tab.normal.textColor = UiSkin.Ui(i == current ? Palette.Ink : i < current ? Palette.Cream : Palette.WithAlpha(Palette.LavenderSoft, 0.5f));
                GUI.Label(r, Workspaces[i], _tab);
                x += w + 6 * u;
            }

            // ---- status bar ----
            var status = new Rect(0, Screen.height - bar, Screen.width, bar);
            UiSkin.Fill(status, Palette.WithAlpha(Palette.Ink, 0.96f));
            UiSkin.Fill(new Rect(0, status.y, Screen.width, 2 * u), Palette.Plum);
            string left = "";
            foreach (var a in s.Avatars)
            {
                var belt = a.GetComponent<ToolBelt>();
                Color c = a.artist == Artist.Polly ? Palette.PollyBright : Palette.RickBright;
                string who = Palette.Tag($"<b>{a.artist}</b>", c);
                string keys = a.slot == 0 ? "E confirm · Space cancel" : "Enter confirm · R-Shift cancel";
                if (belt != null && belt.Active != null)
                    left += $"{who}  {Palette.Tag(belt.Active.Readout, Palette.Cream)}   {Palette.Tag(keys, Palette.TextDim)}      ";
                else if (Kitten.Current != null && Kitten.Current.CanShoo(a))
                    left += $"{who}  {Palette.Tag((a.slot == 0 ? "E " : "Enter ") + "shoo the kitten", Palette.TextDim)}      ";
                else if (belt != null && belt.Target != null)
                    left += $"{who}  {Palette.Tag((a.slot == 0 ? "E " : "Enter ") + Verb(belt.Target), Palette.TextDim)}      ";
            }
            if (left.Length == 0 && Time.time - s.MessageTime < 3.5f) left = Palette.Tag(s.Message, Palette.Cream);
            else if (left.Length == 0) left = Palette.Tag("Ctrl+Z / Backspace undo to autosave · R reopen file", Palette.TextDim);
            GUI.Label(new Rect(12 * u, status.y, Screen.width * 0.55f, bar), left, _text);

            // right side, drawn right-to-left: clock pill, paw pips, deliverable name, frame
            float rx = Screen.width - 12 * u;
            string clock = !s.HasDeadline ? "no deadline (practice)"
                : s.Relaxed ? $"{s.Clock}  (relaxed: no time limit)"
                : $"{s.Clock}  ({Mathf.CeilToInt(s.Remaining) / 60}:{Mathf.CeilToInt(s.Remaining) % 60:00} left)";
            Color clockCol = !s.HasDeadline || s.Relaxed ? Palette.Plum : s.Remaining < 60f ? Palette.Error : s.Remaining < 180f ? Palette.Butter : Palette.Plum;
            _tab.fontStyle = FontStyle.Bold;
            float cw = _tab.CalcSize(new GUIContent(clock)).x + 24 * u;
            var clockRect = new Rect(rx - cw, status.y + 5 * u, cw, bar - 10 * u);
            UiSkin.Pill(clockRect, clockCol);
            _tab.normal.textColor = UiSkin.Ui(clockCol == Palette.Plum ? Palette.Cream : Palette.Ink);
            GUI.Label(clockRect, clock, _tab);
            rx = clockRect.x - 14 * u;

            int total = s.Deliverables.Count, done = s.DoneCount;
            float pip = bar - 14 * u;
            for (int i = total - 1; i >= 0; i--)
            {
                rx -= pip + 3 * u;
                UiSkin.Icon(new Rect(rx, status.y + 7 * u, pip, pip), UiSkin.Paw, i < done ? Palette.Coral : Palette.WithAlpha(Palette.LavenderSoft, 0.3f));
            }
            // Treats found in this department (a little fish counter left of the deliverable).
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            int treats = Treat.Total(scene);
            if (treats > 0 && Treat.All.Count > 0)
            {
                string tt = $"treats {Treat.Found(scene)}/{treats}";
                _tab.fontStyle = FontStyle.Normal;
                float tw = _tab.CalcSize(new GUIContent(tt)).x + 18 * u;
                rx -= tw + 10 * u;
                var tr = new Rect(rx, status.y + 6 * u, tw, bar - 12 * u);
                UiSkin.Pill(tr, Palette.WithAlpha(Palette.Coral, Treat.Found(scene) == treats ? 0.9f : 0.28f));
                _tab.normal.textColor = UiSkin.Ui(Treat.Found(scene) == treats ? Palette.Ink : Palette.Cream);
                GUI.Label(tr, tt, _tab);
                rx -= 4 * u;
            }
            string deliv = $"{s.deliverable}  {done}/{total}";
            float dw = _text.CalcSize(new GUIContent(deliv)).x;
            rx -= dw + 8 * u;
            _text.normal.textColor = UiSkin.Ui(Palette.Cream);
            GUI.Label(new Rect(rx, status.y, dw + 4, bar), deliv, _text);

            var tl = Timeline.Current;
            if (tl != null)
            {
                string frame = $"Frame {tl.FrameInt,2}  {(tl.Playing ? "playing" : "paused")}";
                _tab.fontStyle = FontStyle.Bold;
                float fw = _tab.CalcSize(new GUIContent(frame)).x + 22 * u;
                var fr = new Rect(rx - fw - 14 * u, status.y + 5 * u, fw, bar - 10 * u);
                UiSkin.Pill(fr, tl.Playing ? Palette.Butter : Palette.Plum);
                _tab.normal.textColor = UiSkin.Ui(tl.Playing ? Palette.Ink : Palette.Butter);
                GUI.Label(fr, frame, _tab);
            }

            // ---- messages that matter ----
            if (s.Failed || s.Published)
                Card(s.Failed ? "Deadline" : "Published", s.Message, s.Failed ? Palette.Error : Palette.Mint, 1f, u);
            else if (Time.time - s.Recovered < 4f)
            {
                float t = Time.time - s.Recovered;
                Card("Crash recovered", "Missed the deadline: back to the autosave, +2:00 from the client",
                     Palette.Butter, Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((4f - t) / 0.8f), u);
            }
            else
            {
                float t = Time.timeSinceLevelLoad;
                float alpha = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((4f - t) / 1f);
                if (alpha > 0f) Card(s.department, s.HasDeadline ? $"Deliver: {s.deliverable}   ·   due {s.clockTo}" : $"Deliver: {s.deliverable}   ·   take your time", Palette.Coral, alpha, u);
            }
        }

        public static string Verb(Selectable s) => s.Operation switch
        {
            Op.Grab => "move",
            Op.Scale => "resize",
            Op.Extrude => "extrude",
            Op.Rotate => s is Rotatable r ? r.label.ToLower() : "rotate",
            Op.Keyframe => "insert keyframe",
            _ => s is Switch sw ? sw.label.ToLower() : "use",
        };

        /// <summary>A sticker-style title card: a plum pill with a coloured rim, paws either side.</summary>
        void Card(string title, string sub, Color accent, float alpha, float u)
        {
            var tc = _title.CalcSize(new GUIContent(title));
            var sc = _sub.CalcSize(new GUIContent(sub));
            float w = Mathf.Max(tc.x + 140 * u, sc.x + 80 * u), h = 112 * u;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.17f, w, h);
            UiSkin.Round(new Rect(r.x - 4 * u, r.y - 4 * u, r.width + 8 * u, r.height + 8 * u), Palette.WithAlpha(accent, alpha), 26 * u);
            UiSkin.Round(r, Palette.WithAlpha(Palette.PlumDeep, 0.95f * alpha), 22 * u);
            float pw = 30 * u;
            UiSkin.Icon(new Rect(r.x + 22 * u, r.y + 20 * u, pw, pw), UiSkin.Paw, Palette.WithAlpha(accent, alpha));
            UiSkin.Icon(new Rect(r.xMax - 22 * u - pw, r.y + 20 * u, pw, pw), UiSkin.Paw, Palette.WithAlpha(accent, alpha));
            _title.normal.textColor = UiSkin.Ui(Palette.WithAlpha(Palette.Cream, alpha));
            GUI.Label(new Rect(r.x, r.y + 8 * u, r.width, 58 * u), title, _title);
            _sub.normal.textColor = UiSkin.Ui(Palette.WithAlpha(Palette.LavenderSoft, alpha));
            GUI.Label(new Rect(r.x, r.y + 66 * u, r.width, 32 * u), sub, _sub);
        }
    }
}
