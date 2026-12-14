using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Pipeline
{
    /// <summary>
    /// Esc (or a gamepad's Start/Menu button) pauses the department: the clock and the world freeze,
    /// and a menu offers resume, undo, restart, controls, settings and the title screen.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public bool Paused { get; private set; }
        public static bool ShowControls { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ShowControls = false; Time.timeScale = 1f; }

        readonly MenuUi _menu = new MenuUi();
        enum View { Root, Settings, Controls }
        View _view;
        int _openedFrame = -1;

        public void Open()
        {
            if (Paused || Transition.Busy) return;
            var s = Stage.Current;
            if (s != null && (s.Published || s.Failed)) return;
            Paused = true;
            _openedFrame = Time.frameCount;
            Time.timeScale = 0f;
            AudioListener.pause = false;
            Sfx.Play(Sfx.Cue.Select, 0.8f);
            Root();
        }

        public void Resume()
        {
            if (!Paused) return;
            Paused = false;
            ShowControls = false;
            Time.timeScale = 1f;
            // Keys pressed in the menu (E, Space, Enter) must not act or jump on resume.
            var s = Stage.Current;
            if (s != null) foreach (var a in s.Avatars) { a.ConsumeButtons(out _, out _); a.ClearJumpBuffer(); }
        }

        void Root()
        {
            _view = View.Root;
            ShowControls = false;
            var s = Stage.Current;
            _menu.Clear();
            _menu.title = "Paused";
            _menu.subtitle = s != null ? $"{s.department} · {s.deliverable} · {(s.HasDeadline ? s.Clock + " (" + Mathf.CeilToInt(s.Remaining) / 60 + ":" + (Mathf.CeilToInt(s.Remaining) % 60).ToString("00") + " left)" : "no deadline")}" : "";
            _menu.Add("Resume", Resume);
            _menu.Add("Undo to the room's start", () => { Resume(); Stage.Current?.Undo(); }, "Ctrl+Z");
            _menu.Add("Restart department", () => { Resume(); Transition.Load(SceneManager.GetActiveScene().buildIndex); }, "R");
            _menu.Add("Controls", () => { _view = View.Controls; ShowControls = true; ControlsView(); });
            _menu.Add("Settings", Settings);
            _menu.Add("Title screen", () => { Resume(); Transition.Load(0); });
            _menu.back = Resume;
        }

        void ControlsView()
        {
            _menu.Clear();
            _menu.title = "";
            _menu.subtitle = "";
            _menu.Add("Back", Root);
            _menu.back = Root;
        }

        void Settings()
        {
            _view = View.Settings;
            _menu.Clear();
            _menu.title = "Settings";
            _menu.subtitle = "Left/right to change.";
            SettingsItems(_menu, Root);
            _menu.back = Root;
        }

        /// <summary>Volume sliders and mute, shared with the title screen.</summary>
        public static void SettingsItems(MenuUi menu, System.Action back)
        {
            // Language first (v0.33), so it's easy to find in a language you can't read.
            MenuUi.Item language = null;
            language = menu.Add("Language", () => { Loc.Current = Loc.Next(Loc.Current); language.note = Loc.Native(Loc.Current); }, Loc.Native(Loc.Current));
            language.adjust = d => { Loc.Current = Loc.Next(Loc.Current, d); language.note = Loc.Native(Loc.Current); };
            var music = menu.Add("Music", null);
            music.value = () => Music.Volume / 0.7f;
            music.adjust = d => { Music.Volume = Mathf.Clamp(Music.Volume + d * 0.07f, 0f, 0.7f); Progress.MusicVolume = Music.Volume; };
            var sfx = menu.Add("Sound effects", null);
            sfx.value = () => Sfx.Volume;
            sfx.adjust = d => { Sfx.Volume = Mathf.Clamp01(Sfx.Volume + d * 0.1f); Progress.SfxVolume = Sfx.Volume; Sfx.Play(Sfx.Cue.Snap, 0.8f); };
            // Rules (v0.28): how the deadline works, how hints appear, and the artists' chatter.
            MenuUi.Item deadline = null;
            deadline = menu.Add(Session.Describe(Session.Deadline), () =>
            {
                Session.Deadline = (DeadlineMode)(((int)Session.Deadline + 1) % 3);
                deadline.label = Session.Describe(Session.Deadline);
                deadline.note = Session.Explain(Session.Deadline);
            }, Session.Explain(Session.Deadline));
            MenuUi.Item hints = null;
            hints = menu.Add(HintLabel(), () =>
            {
                Session.Hints = Session.Hints == HintMode.OnRequest ? HintMode.Automatic : HintMode.OnRequest;
                hints.label = HintLabel();
                hints.note = HintNote();
            }, HintNote());
            MenuUi.Item banter = null;
            banter = menu.Add(Session.Banter ? "Chatter: on" : "Chatter: off", () =>
            {
                Session.Banter = !Session.Banter;
                banter.label = Session.Banter ? "Chatter: on" : "Chatter: off";
            }, "Polly and Rick talk");
            MenuUi.Item mute = null;
            mute = menu.Add(Sfx.Muted ? "Sound: off" : "Sound: on", () => { Music.SetMuted(!Sfx.Muted); mute.label = Sfx.Muted ? "Sound: off" : "Sound: on"; }, "M");
            menu.Add("Back", back);
        }

        static string HintLabel() => Session.Hints == HintMode.OnRequest ? "Hints: on request" : "Hints: automatic";
        static string HintNote() => Session.Hints == HintMode.OnRequest ? "press H when you want one" : "they appear by themselves";

        void Update()
        {
            var kb = Keyboard.current;
            bool toggle = kb != null && kb.escapeKey.wasPressedThisFrame;
            foreach (var pad in Gamepad.all) toggle |= pad.startButton.wasPressedThisFrame;
            if (!Paused)
            {
                if (toggle) Open();
                return;
            }
            if (Time.frameCount == _openedFrame) return; // the same press that opened it
            if (toggle && _view == View.Root) { Resume(); return; }
            _menu.Update();
        }

        void OnGUI()
        {
            if (!Paused) return;
            GUI.depth = -50; // above the HUD and guide
            UiSkin.Fill(new Rect(0, 0, Screen.width, Screen.height), Palette.WithAlpha(Palette.Ink, 0.55f));
            _menu.Draw(ShowControls ? 0.86f : 0.5f, ShowControls ? 260f : 440f);
        }

        void OnDestroy()
        {
            if (Paused) Time.timeScale = 1f;
            ShowControls = false;
        }
    }
}
