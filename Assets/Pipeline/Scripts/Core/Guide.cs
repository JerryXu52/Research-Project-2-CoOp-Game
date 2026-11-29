using UnityEngine;
using UnityEngine.InputSystem;

namespace Pipeline
{
    /// <summary>
    /// On-screen guidance, drawn over the game:
    /// - a room panel (goal + tips that escalate while the room stays unsolved), toggled with H;
    /// - floating prompts above whatever each artist can use ("E · Move") and over the object being
    ///   operated (which keys drive, confirm and cancel);
    /// - name tags with each artist's keys (first seconds of a level, always in the tutorial);
    /// - a feedback bubble when an action fails, saying why;
    /// - a full controls card while Tab or F1 is held (and at the start of the tutorial).
    /// </summary>
    public class Guide : MonoBehaviour
    {
        public bool tutorial;
        public float nameTagSeconds = 20f;

        public bool PanelVisible { get; private set; } = true;
        public RoomGuide CurrentGuide { get; private set; }
        public float SecondsInRoom => Time.time - _enteredAt;

        Room _room;
        float _enteredAt;
        GUIStyle _panelTitle, _panelText, _bubble, _card;
        Texture2D _white;

        public static (string move, string jump, string act) Keys(Avatar a)
        {
            bool pad = a.slot < Gamepad.all.Count;
            if (pad) return ("Left stick", "A", "X");
            return a.slot == 0 ? ("WASD", "Space", "E") : ("Arrows", "Right Shift", "Enter");
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame) PanelVisible = !PanelVisible;

            var s = Stage.Current;
            if (s == null) return;
            var room = Room.At(s.Midpoint()) ?? s.CurrentRoom;
            if (room != _room)
            {
                _room = room;
                _enteredAt = Time.time;
                CurrentGuide = room != null ? room.GetComponent<RoomGuide>() : null;
            }
        }

        void OnGUI()
        {
            var s = Stage.Current;
            if (s == null) return;
            float u = Screen.height / 720f;
            Styles(u);

            foreach (var a in s.Avatars) DrawAvatarHelp(a, u);
            if (PanelVisible && CurrentGuide != null) DrawPanel(CurrentGuide, u);

            var kb = Keyboard.current;
            bool held = kb != null && (kb.tabKey.isPressed || kb.f1Key.isPressed);
            if (held || (tutorial && Time.timeSinceLevelLoad < 8f)) DrawControlsCard(s, u);
        }

        // ---------------- room panel ----------------

        void DrawPanel(RoomGuide g, float u)
        {
            float t = SecondsInRoom;
            int tier = g.TierAfter(t);
            string body = (string.IsNullOrEmpty(g.goal) ? "" : g.goal + "\n") + g.TipsAfter(t);
            float w = 360 * u;
            float h = _panelText.CalcHeight(new GUIContent(body), w - 20 * u) + 44 * u;
            var r = new Rect(12 * u, 36 * u, w, h);
            Fill(r, new Color(0.12f, 0.12f, 0.12f, 0.82f));
            Fill(new Rect(r.x, r.y, 4 * u, r.height), g.Solved ? Palette.AxisY : tier >= 3 ? Palette.Warn : Palette.RickBright);
            string head = g.title + (g.Solved ? "  (done)" : tier > 1 ? $"   (hint {tier})" : "");
            GUI.Label(new Rect(r.x + 12 * u, r.y + 6 * u, w - 20 * u, 22 * u), head, _panelTitle);
            GUI.Label(new Rect(r.x + 12 * u, r.y + 30 * u, w - 20 * u, h - 34 * u), body, _panelText);
            _panelText.normal.textColor = Palette.TextDim;
            GUI.Label(new Rect(r.x, r.yMax + 2 * u, w, 18 * u), "  H hide tips · hold Tab for controls", _panelText);
            _panelText.normal.textColor = Palette.Text;
        }

        // ---------------- floating prompts ----------------

        void DrawAvatarHelp(Avatar a, float u)
        {
            var belt = a.GetComponent<ToolBelt>();
            var keys = Keys(a);
            Color c = a.artist == Artist.Polly ? Palette.PollyBright : Palette.RickBright;

            if (belt != null && belt.Active != null)
            {
                string txt = $"<b>{belt.Active.Readout}</b>\n{keys.move}: drive · {keys.act}: confirm · {keys.jump}: cancel";
                Bubble(belt.Active.Anchor + Vector3.up * 1.2f, txt, c, u);
            }
            else if (belt != null && belt.Target != null)
            {
                Bubble(belt.Target.Anchor + Vector3.up * 1.1f, $"{keys.act} · {Hud.Verb(belt.Target)}", c, u);
            }

            if (belt != null && Time.time - belt.FeedbackTime < 3f && !string.IsNullOrEmpty(belt.Feedback))
                Bubble(a.transform.position + Vector3.up * 2.1f, belt.Feedback, Palette.Warn, u);
            else if (tutorial || Time.timeSinceLevelLoad < nameTagSeconds)
                Bubble(a.transform.position + Vector3.up * (a.slot == 0 ? 1.6f : 2.5f),
                       $"<b>{a.artist}</b>  {keys.move} · {keys.jump} jump · {keys.act} act", c, u, small: true);
        }

        void Bubble(Vector3 world, string text, Color accent, float u, bool small = false)
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) return;
            _bubble.fontSize = Mathf.RoundToInt((small ? 11 : 13) * u);
            var content = new GUIContent(text);
            Vector2 size = _bubble.CalcSize(content) + new Vector2(14, 8) * u;
            var r = new Rect(sp.x - size.x * 0.5f, Screen.height - sp.y - size.y, size.x, size.y);
            r.x = Mathf.Clamp(r.x, 4, Screen.width - r.width - 4);
            r.y = Mathf.Clamp(r.y, 30 * u, Screen.height - r.height - 30 * u);
            Fill(r, new Color(0.1f, 0.1f, 0.1f, 0.85f));
            Fill(new Rect(r.x, r.yMax - 2 * u, r.width, 2 * u), accent);
            GUI.Label(r, text, _bubble);
        }

        // ---------------- controls card ----------------

        void DrawControlsCard(Stage s, float u)
        {
            string text = "<b>Controls</b>\n\n";
            foreach (var a in s.Avatars)
            {
                var k = Keys(a);
                string tools = a.GetComponent<ToolBelt>() is ToolBelt b ? Tools(b.tools) : "";
                text += $"{Palette.Tag($"<b>{a.artist}</b>", a.artist == Artist.Polly ? Palette.PollyBright : Palette.RickBright)}   " +
                        $"move {k.move} · jump {k.jump} · act {k.act}\n" +
                        $"   tools here: {tools}\n";
            }
            text += "\n<b>Using a tool</b>: stand next to it, press act to select. Your move keys now drive it.\n" +
                    "Press act again to confirm, jump to cancel. You can't operate what you stand on.\n\n" +
                    "Ctrl+Z / Backspace: undo to the room's autosave · R: reopen the file · H: tips on/off";
            float w = 620 * u;
            float h = _card.CalcHeight(new GUIContent(text), w - 30 * u) + 30 * u;
            var r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            Fill(r, new Color(0.1f, 0.1f, 0.1f, 0.93f));
            GUI.Label(new Rect(r.x + 15 * u, r.y + 15 * u, w - 30 * u, h - 30 * u), text, _card);
        }

        static string Tools(Op tools)
        {
            if (tools == Op.None) return "switches only (you're the one moving through the scene)";
            var parts = new System.Collections.Generic.List<string>();
            if ((tools & Op.Grab) != 0) parts.Add("Move");
            if ((tools & Op.Scale) != 0) parts.Add("Resize");
            if ((tools & Op.Extrude) != 0) parts.Add("Extrude");
            if ((tools & Op.Rotate) != 0) parts.Add("Rotate/aim");
            if ((tools & Op.Keyframe) != 0) parts.Add("Insert keyframe");
            return string.Join(", ", parts) + " + switches";
        }

        // ---------------- helpers ----------------

        void Styles(float u)
        {
            _white ??= Texture2D.whiteTexture;
            _panelTitle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, richText = true };
            _panelText ??= new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            _bubble ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
            _card ??= new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            _panelTitle.fontSize = Mathf.RoundToInt(15 * u);
            _panelText.fontSize = Mathf.RoundToInt(13 * u);
            _card.fontSize = Mathf.RoundToInt(14 * u);
            _panelTitle.normal.textColor = _panelText.normal.textColor = _bubble.normal.textColor = _card.normal.textColor = Palette.Text;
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
