using UnityEngine;
using UnityEngine.InputSystem;

namespace Pipeline
{
    /// <summary>
    /// The ending. After the last department is published the game comes back to the title screen and
    /// shows this card first:
    /// - the commercial itself: the final frame exactly as the players composed it (captured by the
    ///   film camera when the render finished), in a TV with the MEOW-MUNCH tagline;
    /// - the night in numbers: delivery time per department, treats found, falls, undos, kitten
    ///   shoos, high fives;
    /// - the credits.
    /// Any key (after a moment) goes to the title menu.
    /// </summary>
    public class EndCard : MonoBehaviour
    {
        public static bool Showing { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Showing = false;

        float _t;
        GUIStyle _h1, _h2, _body, _small;

        void OnEnable() { Showing = true; _t = 0f; }
        void OnDisable() => Showing = false;

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_t < 2.5f) return;
            bool any = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
            foreach (var pad in Gamepad.all)
                any |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
            any |= Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (any)
            {
                Sfx.Play(Sfx.Cue.Confirm);
                Session.EndingPending = false;
                // The press that closes the card must not also choose a menu item.
                Showing = false;
                enabled = false;
                Destroy(this, 0.1f);
            }
        }

        void OnGUI()
        {
            GUI.depth = -90; // over the title (and its 3D island overlay); under the scene fade
            float u = Screen.height / 720f;
            Styles(u);
            float fade = Mathf.Clamp01(_t / 0.6f);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, fade);

            UiSkin.Fill(new Rect(0, 0, Screen.width, Screen.height), Palette.PlumDeep);
            // A slow confetti of paws behind everything.
            for (int i = 0; i < 26; i++)
            {
                float x = Mathf.Repeat(i * 0.137f + Mathf.Sin(i) * 0.05f, 1f) * Screen.width;
                float y = Mathf.Repeat(i * 0.071f + _t * (0.03f + (i % 5) * 0.006f), 1f) * Screen.height;
                float s = (16 + (i % 4) * 7) * u;
                UiSkin.Icon(new Rect(x, y, s, s), UiSkin.Paw, Palette.WithAlpha(i % 3 == 0 ? Palette.Coral : Palette.Lavender, 0.18f));
            }

            Loc.Label(new Rect(0, 26 * u, Screen.width, 56 * u), "Delivered.", _h1);
            Loc.Label(new Rect(0, 80 * u, Screen.width, 26 * u),
                "MEOW-MUNCH_final.blend reached the client at 08:59. Polly and Rick are out of the file.", _body);

            // ---- the commercial, in a TV ----
            float tvW = Screen.width * 0.44f, tvH = tvW * 9f / 16f;
            var tv = new Rect(Screen.width * 0.06f, 130 * u, tvW, tvH);
            UiSkin.Round(new Rect(tv.x - 14 * u, tv.y - 14 * u, tv.width + 28 * u, tv.height + 28 * u), Palette.Coral, 22 * u);
            UiSkin.Round(new Rect(tv.x - 8 * u, tv.y - 8 * u, tv.width + 16 * u, tv.height + 16 * u), Palette.Ink, 16 * u);
            if (Session.Commercial != null)
            {
                var c = GUI.color;
                GUI.color = new Color(1, 1, 1, fade);
                GUI.DrawTexture(tv, Session.Commercial, ScaleMode.ScaleAndCrop);
                GUI.color = c;
            }
            else
            {
                UiSkin.Fill(tv, Palette.Plum);
                Loc.Label(tv, "(your final frame plays here)", _body);
            }
            // lower third
            var bar = new Rect(tv.x, tv.yMax - 46 * u, tv.width, 46 * u);
            UiSkin.Fill(bar, Palette.WithAlpha(Palette.Ink, 0.75f));
            UiSkin.Icon(new Rect(bar.x + 12 * u, bar.y + 9 * u, 28 * u, 28 * u), UiSkin.Paw, Palette.Coral);
            Loc.Label(new Rect(bar.x + 48 * u, bar.y, bar.width, bar.height), "<b>MEOW-MUNCH</b>   Every bite a pounce.", _h2);
            Loc.Label(new Rect(tv.x, tv.yMax + 22 * u, tv.width, 22 * u), "Your commercial: the final frame, as you composed it.", _small);

            // ---- the night in numbers ----
            var panel = new Rect(Screen.width * 0.56f, 130 * u, Screen.width * 0.38f, tvH + 4 * u);
            UiSkin.Round(panel, Palette.WithAlpha(Palette.Ink, 0.8f), 18 * u);
            string stats = "<b>The night in numbers</b>\n";
            for (int c = Progress.FirstChapter + 1; c <= Progress.LastChapter; c++)
            {
                string best = Progress.BestClock(c);
                int paws = Progress.Rating(c);
                stats += $"{TitleScreen.Chapters[c - 1],-10}  {(best != "" ? "published " + best : "-")}{(paws > 0 ? $"  ·  {paws}/3 paws" : "")}\n";
            }
            int mins = Mathf.FloorToInt(Session.PlaySeconds / 60f);
            stats += $"\nClient rating  {Progress.RatingTotal()}/15 paws    Treats found  {Treat.FoundAll()}/{Treat.TotalAll()}\n" +
                     $"Kitten shoos  {Session.Shoos}    High fives  {Session.HighFives}\n" +
                     $"Glitches fixed  {Session.Glitches}    Parts snapped  {Session.Snaps}\n" +
                     $"Falls  {Session.Falls}    Undos  {Session.Undos}" +
                     (Session.Recoveries > 0 ? $"    Crash recoveries  {Session.Recoveries}" : "") +
                     (mins > 0 ? $"\nPlay time this session  {mins} min" : "");
            Loc.Label(new Rect(panel.x + 20 * u, panel.y + 14 * u, panel.width - 40 * u, panel.height - 28 * u), stats, _body2);

            // ---- credits ----
            float cy = tv.yMax + 62 * u;
            Loc.Label(new Rect(0, cy - 4 * u, Screen.width, 32 * u), "<b>A game by Jianrui Xu & TongLin</b>", _h2c);
            Loc.Label(new Rect(0, cy + 26 * u, Screen.width, 22 * u),
                "Jianrui Xu: player controllers, co-op mechanics, level building, game flow · TongLin: character and environment art, animation, UI", _small);
            Loc.Label(new Rect(0, cy + 48 * u, Screen.width, 22 * u),
                "Made in Unity, set in a fictional Blender file. MEOW-MUNCH is a made-up brand. SVA, Research Project 2, 2026.", _small);
            if (_t > 2.5f)
                Loc.Label(new Rect(0, Screen.height - 40 * u, Screen.width, 24 * u),
                    $"<b>Press any key</b> for the title screen", _small);
            GUI.color = old;
        }

        GUIStyle _body2, _h2c;

        void Styles(float u)
        {
            _h1 ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _h2 ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, richText = true };
            _h2c ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
            _body ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = true };
            _body2 ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, richText = true, wordWrap = true };
            _small ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
            _h1.fontSize = Mathf.RoundToInt(44 * u);
            _h2.fontSize = _h2c.fontSize = Mathf.RoundToInt(18 * u);
            _body.fontSize = Mathf.RoundToInt(16 * u);
            _body2.fontSize = Mathf.RoundToInt(16 * u);
            _small.fontSize = Mathf.RoundToInt(13 * u);
            _h1.normal.textColor = UiSkin.Ui(Palette.Cream);
            _h2.normal.textColor = _h2c.normal.textColor = UiSkin.Ui(Palette.Cream);
            _body.normal.textColor = _body2.normal.textColor = UiSkin.Ui(Palette.Cream);
            _small.normal.textColor = UiSkin.Ui(Palette.LavenderSoft);
        }
    }
}
