using UnityEngine;
using UnityEngine.InputSystem;

namespace Pipeline
{
    /// <summary>
    /// On-screen guidance, drawn over the game:
    /// - a room panel (goal + tips that escalate while the room stays unsolved). By default (v0.28)
    ///   later hints wait to be asked for: a "hint ready" badge appears and H reveals the next one
    ///   (with no hint waiting, H hides or shows the panel). Settings can make hints automatic again;
    /// - floating prompts above whatever each artist can use ("E · Move") and over the object being
    ///   operated (which keys drive, confirm and cancel);
    /// - name tags with each artist's keys over their heads: in the tutorial only (v0.33; they used to show
    ///   for the first 20 s of every level);
    /// - a feedback bubble when an action fails, saying why;
    /// - a full controls card while Tab or F1 is held (and at the start of the tutorial).
    /// </summary>
    public class Guide : MonoBehaviour
    {
        public bool tutorial;

        /// <summary>The key guides over the artists' heads show in the tutorial and nowhere else.</summary>
        public bool ShowsNameTags => tutorial;

        public bool PanelVisible { get; private set; } = true;
        /// <summary>Where the room panel was drawn last (empty when hidden), so speech can keep clear of it.</summary>
        public static Rect PanelRect { get; private set; }
        public RoomGuide CurrentGuide { get; private set; }
        public float SecondsInRoom => Time.time - _enteredAt;

        Room _room;
        int _tier = 1, _revealed = 1;
        float _enteredAt;

        /// <summary>The highest hint tier the time spent in the room allows.</summary>
        public int AvailableTier => CurrentGuide != null ? CurrentGuide.TierAfter(SecondsInRoom) : 1;
        /// <summary>The hint tier on screen (on request: only what was asked for).</summary>
        public int ShownTier => Session.Hints == HintMode.Automatic ? AvailableTier : Mathf.Min(_revealed, AvailableTier);
        /// <summary>A hint is waiting to be read.</summary>
        public bool HintReady => CurrentGuide != null && !CurrentGuide.Solved && ShownTier < AvailableTier;

        /// <summary>Reveals the next hint if one is ready (H, or the gamepad's left shoulder).</summary>
        public bool RequestHint()
        {
            if (!HintReady) return false;
            _revealed = ShownTier + 1;
            PanelVisible = true;
            Sfx.Play(Sfx.Cue.Hint, 0.8f, 0f);
            return true;
        }

        /// <summary>For tests: pretend the artists have been in the room longer.</summary>
        public void SkipTime(float seconds) => _enteredAt -= seconds;
        GUIStyle _panelTitle, _panelText, _bubble, _card, _badge, _hint;

        public static (string move, string jump, string act) Keys(Avatar a)
        {
            bool pad = a.slot < Gamepad.all.Count;
            if (pad) return ("Left stick", "A", "X");
            return a.slot == 0 ? ("WASD", "Space", "E") : ("Arrows", "Right Shift", "Enter");
        }

        void Update()
        {
            var kb = Keyboard.current;
            bool h = kb != null && kb.hKey.wasPressedThisFrame;
            foreach (var pad in Gamepad.all) h |= pad.leftShoulder.wasPressedThisFrame;
            if (h && Time.timeScale > 0f && !RequestHint()) PanelVisible = !PanelVisible;

            var s = Stage.Current;
            if (s == null) return;
            var room = Room.At(s.Midpoint()) ?? s.CurrentRoom;
            if (room != _room)
            {
                _room = room;
                _enteredAt = Time.time;
                CurrentGuide = room != null ? room.GetComponent<RoomGuide>() : null;
                _tier = 1;
                _revealed = 1;
            }
            if (CurrentGuide != null && !CurrentGuide.Solved)
            {
                int tier = CurrentGuide.TierAfter(SecondsInRoom);
                // A soft chime when a new hint becomes available (shown, or waiting behind H).
                if (tier > _tier) { _tier = tier; Sfx.Play(Sfx.Cue.Hint, 0.5f, 0f); }
            }
        }

        void OnGUI()
        {
            var s = Stage.Current;
            if (s == null) return;
            float u = Screen.height / 720f;
            Styles(u);
            if (PauseMenu.ShowControls)
            {
                GUI.depth = -60; // above the pause menu's dimmer
                DrawControlsCard(s, u);
                return;
            }
            GUI.depth = 0;

            foreach (var a in s.Avatars) DrawAvatarHelp(a, u);
            DrawKitten(s, u);
            if (PanelVisible && CurrentGuide != null) DrawPanel(CurrentGuide, u);
            else PanelRect = Rect.zero;

            var kb = Keyboard.current;
            bool held = kb != null && (kb.tabKey.isPressed || kb.f1Key.isPressed);
            if (held || (tutorial && Time.timeSinceLevelLoad < 8f)) DrawControlsCard(s, u);
        }

        // ---------------- room panel ----------------

        void DrawPanel(RoomGuide g, float u)
        {
            int tier = ShownTier;
            bool ready = HintReady;
            string body = (string.IsNullOrEmpty(g.goal) ? "" : $"<b>{g.goal}</b>\n") + g.TipsUpTo(tier);
            float w = 390 * u, pad = 14 * u;
            float h = Loc.Height(_panelText, body, w - 2 * pad) + 52 * u;
            var r = new Rect(12 * u, 42 * u, w, h);
            PanelRect = new Rect(r.x, r.y, r.width, r.height + 24 * u);
            UiSkin.Round(r, Palette.WithAlpha(Palette.PlumDeep, 0.93f), 16 * u);

            // header: paw + room title, and a badge for the hint tier or "done"
            Color accent = g.Solved ? Palette.Mint : tier >= 3 ? Palette.Coral : tier == 2 ? Palette.Butter : Palette.Lavender;
            UiSkin.Icon(new Rect(r.x + pad, r.y + 11 * u, 18 * u, 18 * u), UiSkin.Paw, accent);
            Loc.Label(new Rect(r.x + pad + 24 * u, r.y + 8 * u, w - 140 * u, 24 * u), g.title, _panelTitle);
            string badge = g.Solved ? "done" : ready ? "hint ready · H" : tier > 1 ? $"hint {tier}" : "";
            if (ready) accent = Color.Lerp(Palette.Butter, Palette.Coral, 0.5f + 0.5f * Mathf.Sin(Time.time * 5f));
            if (badge.Length > 0)
            {
                _badge.fontSize = Mathf.RoundToInt(12 * u);
                float bw = Loc.Size(_badge, badge).x + 20 * u;
                var br = new Rect(r.xMax - pad - bw, r.y + 10 * u, bw, 20 * u);
                UiSkin.Pill(br, accent);
                Loc.Label(br, badge, _badge);
            }
            UiSkin.Fill(new Rect(r.x + pad, r.y + 38 * u, w - 2 * pad, 1.5f * u), Palette.WithAlpha(Palette.Lavender, 0.35f));
            Loc.Label(new Rect(r.x + pad, r.y + 44 * u, w - 2 * pad, h - 48 * u), body, _panelText);

            _hint.fontSize = Mathf.RoundToInt(12 * u);
            Loc.Label(new Rect(r.x + 6 * u, r.yMax + 4 * u, w, 18 * u),
                ready ? "H show the next hint · hold C to look around · hold Tab for controls"
                      : "H hide tips · hold C to look around · hold Tab for controls", _hint);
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
            else if (belt != null && belt.Target != null && !(Kitten.Current != null && Kitten.Current.CanShoo(a)))
            {
                // (When the kitten is in reach, act shoos it, so only the shoo prompt is shown.)
                Bubble(belt.Target.Anchor + Vector3.up * 1.1f, $"{keys.act} · {Hud.Verb(belt.Target)}", c, u);
            }

            if (belt != null && Time.time - belt.FeedbackTime < 3f && !string.IsNullOrEmpty(belt.Feedback))
                Bubble(a.transform.position + Vector3.up * 2.1f, belt.Feedback, Palette.Warn, u, warn: true);
            else if (ShowsNameTags)
                Bubble(a.transform.position + Vector3.up * (a.slot == 0 ? 1.6f : 2.5f),
                       $"<b>{a.artist}</b>  {keys.move} · {keys.jump} jump · {keys.act} act", a.artist == Artist.Polly ? Palette.Polly : Palette.Rick, u, small: true, tag: true);
        }

        /// <summary>
        /// Over the kitten: "!" as it pops in, the act key of whoever can shoo it, "zzz" while it naps,
        /// or a call for help over a ridden artist.
        /// </summary>
        void DrawKitten(Stage s, float u)
        {
            var k = Kitten.Current;
            if (k == null || !k.Visible || k.Mode == Kitten.State.Leaving) return;
            Vector3 over = k.Position + Vector3.up * (k.height + 0.35f);
            foreach (var a in s.Avatars)
            {
                if (!k.CanShoo(a)) continue;
                Bubble(over, $"{Keys(a).act} · shoo", a.artist == Artist.Polly ? Palette.PollyBright : Palette.RickBright, u);
                return;
            }
            if (k.Mode == Kitten.State.Arriving && k.StateTime < 1.2f) Bubble(over, "<b>!</b>", Palette.Coral, u);
            else if (k.Mode == Kitten.State.Napping) Bubble(over, "<i>zzz</i>", Palette.Lavender, u, small: true);
            else if (k.Mode == Kitten.State.Riding && k.Riding.partner != null)
                Bubble(over, $"{k.Riding.partner.artist}: shoo the kitten! ({Keys(k.Riding.partner).act})", Palette.Coral, u, small: true);
        }

        /// <summary>
        /// A sticker over a point in the world: a cream pill with a rim in the artist's colour and a
        /// small dot pointing down at what it's about. Feedback bubbles are butter-yellow.
        /// </summary>
        void Bubble(Vector3 world, string text, Color accent, float u, bool small = false, bool warn = false, bool tag = false)
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) return;
            _bubble.fontSize = Mathf.RoundToInt((small ? 12 : 14) * u);
            _bubble.normal.textColor = UiSkin.Ui(tag ? Palette.Cream : Palette.Ink);
            Vector2 size = Loc.Size(_bubble, text) + new Vector2(22, 10) * u;
            var r = new Rect(sp.x - size.x * 0.5f, Screen.height - sp.y - size.y - 6 * u, size.x, size.y);
            r.x = Mathf.Clamp(r.x, 6, Screen.width - r.width - 6);
            r.y = Mathf.Clamp(r.y, 40 * u, Screen.height - r.height - 40 * u);
            float rim = 2.5f * u;
            if (tag) UiSkin.Sticker(r, accent, Palette.Ink, rim);
            else UiSkin.Sticker(r, warn ? Palette.Butter : Palette.WithAlpha(Palette.Cream, 0.97f), warn ? Palette.Coral : accent, rim);
            float d = 7 * u;
            UiSkin.Pill(new Rect(r.center.x - d * 0.5f, r.yMax + rim + 1 * u, d, d), tag ? Palette.Ink : warn ? Palette.Coral : accent);
            Loc.Label(r, text, _bubble);
        }

        // ---------------- controls card ----------------

        void DrawControlsCard(Stage s, float u)
        {
            string text = $"<size={Mathf.RoundToInt(20 * u)}><b>Controls</b></size>\n\n";
            foreach (var a in s.Avatars)
            {
                var k = Keys(a);
                string tools = a.GetComponent<ToolBelt>() is ToolBelt b ? Tools(b.tools) : "";
                text += $"{Palette.Tag($"<b>{a.artist}</b>", a.artist == Artist.Polly ? Palette.PollyBright : Palette.RickBright)}   " +
                        $"move {k.move} · jump {k.jump} · act {k.act}\n" +
                        $"   tools here: {tools}\n";
            }
            if (Kitten.Current != null)
                text += "\n<b>The kitten</b>: it naps on parts (they can't be used) and rides on heads (slow, no jumping).\n" +
                        "Walk up to it and press act to shoo it. Only your partner can shoo it off your head.\n";
            text += "\n<b>Using a tool</b>: stand next to it, press act to select. Your move keys now drive it.\n" +
                    "Press act again to confirm, jump to cancel. You can't operate what you stand on.\n" +
                    "<b>Treats</b>: one hidden in every room. Touch it to pick it up; a treat keeps the kitten busy.\n" +
                    "<b>High five</b>: stand side by side and both press act.\n" +
                    "<b>Ping</b>: Polly Q · Rick / or Right Ctrl · pad RB. Points out whatever you face to your partner.\n" +
                    "<b>Parts lock</b> into place the moment they reach the right spot; \"almost!\" means you're close.\n" +
                    "<b>Assistant</b>: whoever has no tools here (or isn't busy) snaps an 'almost' part home with act,\n" +
                    "   and fixes the flickering file glitches in each room (+0:10 each).\n\n" +
                    "C (pad Y) hold: see the whole room · H (pad LB): next hint / tips on-off\n" +
                    "Ctrl+Z / Backspace: undo to the room's autosave · R: reopen the file";
            float w = 640 * u, pad = 22 * u;
            float h = Loc.Height(_card, text, w - 2 * pad) + 2 * pad;
            var r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            UiSkin.Round(new Rect(r.x - 4 * u, r.y - 4 * u, r.width + 8 * u, r.height + 8 * u), Palette.Coral, 24 * u);
            UiSkin.Round(r, Palette.WithAlpha(Palette.PlumDeep, 0.97f), 20 * u);
            UiSkin.Icon(new Rect(r.xMax - pad - 26 * u, r.y + pad - 2 * u, 26 * u, 26 * u), UiSkin.Paw, Palette.Coral);
            Loc.Label(new Rect(r.x + pad, r.y + pad, w - 2 * pad, h - 2 * pad), text, _card);
        }

        static string Tools(Op tools)
        {
            if (tools == Op.None) return "switches only (you're the one moving through the scene)";
            var parts = new System.Collections.Generic.List<string>();
            if ((tools & Op.Grab) != 0) parts.Add(Loc.T("Move"));
            if ((tools & Op.Scale) != 0) parts.Add(Loc.T("Resize"));
            if ((tools & Op.Extrude) != 0) parts.Add(Loc.T("Extrude"));
            if ((tools & Op.Rotate) != 0) parts.Add(Loc.T("Rotate/aim"));
            if ((tools & Op.Keyframe) != 0) parts.Add(Loc.T("Insert keyframe"));
            return Loc.Keep(Loc.F("{0} + switches", string.Join(Loc.T(", "), parts)));
        }

        // ---------------- helpers ----------------

        void Styles(float u)
        {
            _panelTitle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, richText = true, alignment = TextAnchor.MiddleLeft };
            _panelText ??= new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            _bubble ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
            _card ??= new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            _badge ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _hint ??= new GUIStyle(GUI.skin.label) { richText = true };
            _panelTitle.fontSize = Mathf.RoundToInt(17 * u);
            _panelText.fontSize = Mathf.RoundToInt(14 * u);
            _card.fontSize = Mathf.RoundToInt(15 * u);
            _panelTitle.normal.textColor = _panelText.normal.textColor = _card.normal.textColor = UiSkin.Ui(Palette.Cream);
            _badge.normal.textColor = UiSkin.Ui(Palette.Ink);
            _hint.normal.textColor = UiSkin.Ui(Palette.TextDim);
        }
    }
}
