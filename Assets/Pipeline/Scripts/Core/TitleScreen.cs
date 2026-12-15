using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The title screen: the MEOW-MUNCH poster drifting behind the file's name, and a menu to continue,
    /// start over, pick a chapter (department) or change settings. Chapters unlock as departments are
    /// published; finished ones show a coral paw and the best delivery time.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        public static readonly string[] Chapters = { "Getting Started", "Modeling", "Rigging", "Animation", "Lighting", "Rendering" };

        readonly MenuUi _menu = new MenuUi();
        Texture2D _poster;
        GUIStyle _big, _small;
        float _t;

        void Start()
        {
            Time.timeScale = 1f;
            Music.Volume = Progress.MusicVolume;
            Sfx.Volume = Progress.SfxVolume;
            _poster = Resources.Load<Texture2D>("LevelBackdrop");
            // The game was just delivered: the end card (the commercial, the night in numbers, credits) first.
            if (Session.EndingPending && GetComponent<EndCard>() == null) gameObject.AddComponent<EndCard>();
            Root();
        }

        void Root()
        {
            _menu.Clear();
            _menu.title = "";
            _menu.subtitle = "";
            if (Progress.AnyProgress())
            {
                int c = Progress.ContinueChapter();
                _menu.Add("Continue", () => Transition.Load(c), Chapters[c - 1]);
            }
            _menu.Add("New game", () => { Session.ResetRun(); Transition.Load(Progress.FirstChapter); }, "Getting Started");
            _menu.Add("Chapters", ChapterList);
            _menu.Add("Settings", () => { _menu.Clear(); _menu.title = "Settings"; _menu.subtitle = "Left/right to change."; PauseMenu.SettingsItems(_menu, Root); _menu.back = Root; });
            _menu.Add("Quit", Quit);
            _menu.back = null;
        }

        void ChapterList()
        {
            _menu.Clear();
            _menu.title = "Chapters";
            _menu.subtitle = "Each department of the pipeline is one chapter. Publish one to open the next.";
            for (int c = Progress.FirstChapter; c <= Progress.LastChapter; c++)
            {
                int chapter = c;
                bool open = Progress.IsUnlocked(c);
                string note = !open ? "locked" : Progress.IsComplete(c) ? (Progress.BestClock(c) != "" ? $"delivered {Progress.BestClock(c)}" : "done") : "";
                string scene = System.IO.Path.GetFileNameWithoutExtension(UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(c));
                int treats = Treat.Total(scene);
                if (open && treats > 0) note = (note.Length > 0 ? note + " · " : "") + $"treats {Treat.Found(scene)}/{treats}";
                if (Progress.Rating(c) > 0 && c > Progress.FirstChapter) note = $"rating {Progress.Rating(c)}/3 · " + note;
                _menu.Add(Loc.Keep($"{c - 1}. {Loc.T(Chapters[c - 1])}"), () => Transition.Load(chapter), note, open);
            }
            _menu.Add("Back", Root);
            _menu.back = Root;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (EndCard.Showing) return; // the end card takes the keys until it's closed
            if (!Transition.Busy) _menu.Update();
            var kb = UnityEngine.InputSystem.Keyboard.current;
            // Developer shortcut: Shift+U unlocks every chapter (for playtesting).
            if (kb != null && kb.uKey.wasPressedThisFrame && kb.leftShiftKey.isPressed) { Progress.UnlockAll(); Sfx.Play(Sfx.Cue.Unlock); Root(); }
        }

        void OnGUI()
        {
            float u = Screen.height / 720f;
            // drifting poster
            UiSkin.Fill(new Rect(0, 0, Screen.width, Screen.height), Palette.PlumDeep);
            if (_poster != null && Event.current.type == EventType.Repaint)
            {
                float tile = 360f * u;
                var old = GUI.color;
                GUI.color = UiSkin.Ui(new Color(0.62f, 0.6f, 0.66f, 1f)); // IMGUI lightens textures in linear space
                GUI.DrawTextureWithTexCoords(new Rect(0, 0, Screen.width, Screen.height), _poster,
                    new Rect(_t * 0.02f, -_t * 0.012f, Screen.width / tile, Screen.height / tile));
                GUI.color = old;
            }
            // file name as the wordmark, with paws
            _big ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _small ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            _big.fontSize = Mathf.RoundToInt(56 * u);
            _small.fontSize = Mathf.RoundToInt(17 * u);
            float bob = Mathf.Sin(_t * 1.6f) * 4f * u;
            var head = new Rect(0, Screen.height * 0.12f + bob, Screen.width, 70 * u);
            var size = _big.CalcSize(new GUIContent("MEOW-MUNCH_final.blend"));
            var plate = new Rect((Screen.width - size.x) * 0.5f - 70 * u, head.y - 12 * u, size.x + 140 * u, head.height + 24 * u);
            UiSkin.Round(new Rect(plate.x - 5 * u, plate.y - 5 * u, plate.width + 10 * u, plate.height + 10 * u), Palette.Coral, 34 * u);
            UiSkin.Round(plate, Palette.WithAlpha(Palette.PlumDeep, 0.96f), 30 * u);
            float pw = 40 * u;
            UiSkin.Icon(new Rect(plate.x + 18 * u, plate.center.y - pw * 0.5f, pw, pw), UiSkin.Paw, Palette.Coral);
            UiSkin.Icon(new Rect(plate.xMax - 18 * u - pw, plate.center.y - pw * 0.5f, pw, pw), UiSkin.Paw, Palette.Coral);
            _big.normal.textColor = UiSkin.Ui(Palette.Cream);
            GUI.Label(head, "MEOW-MUNCH_final.blend", _big);
            _small.normal.textColor = UiSkin.Ui(Palette.Cream);
            Loc.Label(new Rect(0, plate.yMax + 14 * u, Screen.width, 26 * u),
                "Polly and Rick are stuck inside the file. Finish the commercial before the 08:59 deadline.", _small);

            _menu.Draw(0.62f, 400f);

            _small.normal.textColor = UiSkin.Ui(Palette.WithAlpha(Palette.LavenderSoft, 0.9f));
            Loc.Label(new Rect(0, Screen.height - 34 * u, Screen.width, 24 * u),
                "Jianrui Xu & TongLin · a two-player co-op puzzle game · Polly: WASD, Space, E · Rick: arrows, Right Shift, Enter", _small);
        }
    }
}
