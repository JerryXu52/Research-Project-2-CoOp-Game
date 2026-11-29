using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The interface, drawn like Blender's: a top bar with the file name and one workspace tab per
    /// department, and a status bar that shows what each artist is doing (like Blender's header during
    /// a modal transform), the deliverable's progress and the deadline clock.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        static readonly string[] Workspaces = { "Getting Started", "Modeling", "Rigging", "Animation", "Lighting", "Rendering" };

        GUIStyle _text, _tab, _title, _sub;
        Texture2D _white;

        void OnGUI()
        {
            var s = Stage.Current;
            if (s == null) return;
            float u = Screen.height / 720f;
            _white ??= Texture2D.whiteTexture;
            _text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, richText = true, clipping = TextClipping.Clip };
            _tab ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            _title ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _sub ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            _text.fontSize = _tab.fontSize = Mathf.RoundToInt(13 * u);
            _title.fontSize = Mathf.RoundToInt(46 * u);
            _sub.fontSize = Mathf.RoundToInt(18 * u);
            float bar = Mathf.Round(26 * u);

            // ---- top bar: file + workspaces ----
            Fill(new Rect(0, 0, Screen.width, bar), Palette.PanelDark);
            _text.normal.textColor = Palette.TextDim;
            GUI.Label(new Rect(10 * u, 0, 260 * u, bar), "MEOW-MUNCH_final.blend", _text);
            float x = 230 * u;
            for (int i = 0; i < Workspaces.Length; i++)
            {
                float w = (Workspaces[i].Length * 8f + 24f) * u;
                var r = new Rect(x, 3 * u, w, bar - 3 * u);
                int current = s.index + 1;
                if (i == current) Fill(r, Palette.Tab);
                _tab.normal.textColor = i == current ? Palette.Text : i < current ? Palette.TextDim : Palette.TextDim * 0.6f;
                GUI.Label(r, Workspaces[i], _tab);
                x += w + 2 * u;
            }

            // ---- status bar ----
            var status = new Rect(0, Screen.height - bar, Screen.width, bar);
            Fill(status, Palette.Panel);
            string left = "";
            foreach (var a in s.Avatars)
            {
                var belt = a.GetComponent<ToolBelt>();
                Color c = a.artist == Artist.Polly ? Palette.PollyBright : Palette.RickBright;
                string who = Palette.Tag($"<b>{a.artist}</b>", c);
                string keys = a.slot == 0 ? "E confirm · Space cancel" : "Enter confirm · R-Shift cancel";
                if (belt != null && belt.Active != null)
                    left += $"{who}  {belt.Active.Readout}   {Palette.Tag(keys, Palette.TextDim)}      ";
                else if (belt != null && belt.Target != null)
                    left += $"{who}  {Palette.Tag((a.slot == 0 ? "E " : "Enter ") + Verb(belt.Target), Palette.TextDim)}      ";
            }
            if (left.Length == 0 && Time.time - s.MessageTime < 3.5f) left = s.Message;
            else if (left.Length == 0) left = Palette.Tag("Ctrl+Z / Backspace undo to autosave · R reopen file", Palette.TextDim);
            GUI.Label(new Rect(10 * u, status.y, Screen.width * 0.62f, bar), left, _text);

            var tl = Timeline.Current;
            string frame = tl != null ? Palette.Tag($"Frame {tl.FrameInt,2} {(tl.Playing ? "playing" : "paused")}      ", Palette.Keyframe) : "";
            string clock = !s.HasDeadline ? Palette.Tag("no deadline (practice)", Palette.TextDim)
                : Palette.Tag($"{s.Clock}", s.Remaining < 60f ? Palette.Error : s.Remaining < 180f ? Palette.Warn : Palette.Text) +
                  Palette.Tag($"  ({Mathf.CeilToInt(s.Remaining) / 60}:{Mathf.CeilToInt(s.Remaining) % 60:00} left)", Palette.TextDim);
            string right = frame + $"{s.deliverable}  {s.DoneCount}/{s.Deliverables.Count}      " + clock;
            _text.normal.textColor = Palette.Text;
            var size = _text.CalcSize(new GUIContent(right));
            GUI.Label(new Rect(Screen.width - size.x - 12 * u, status.y, size.x + 4, bar), right, _text);

            // ---- messages that matter ----
            if (s.Failed || s.Published)
                Card(s.Failed ? "Deadline" : "Published", s.Message, s.Failed ? Palette.Error : Palette.AxisY);
            else
            {
                float t = Time.timeSinceLevelLoad;
                float alpha = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((4f - t) / 1f);
                if (alpha > 0f) Card(s.department, s.HasDeadline ? $"Deliver: {s.deliverable}   ·   due {s.clockTo}" : $"Deliver: {s.deliverable}   ·   take your time", Palette.Text, alpha);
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

        void Card(string title, string sub, Color c, float alpha = 1f)
        {
            var r = new Rect(0, Screen.height * 0.18f, Screen.width, 60 * Screen.height / 720f);
            _title.normal.textColor = new Color(c.r, c.g, c.b, alpha);
            GUI.Label(r, title, _title);
            _sub.normal.textColor = new Color(1, 1, 1, 0.85f * alpha);
            GUI.Label(new Rect(0, r.yMax, Screen.width, 30 * Screen.height / 720f), sub, _sub);
        }

        void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }
    }
}
