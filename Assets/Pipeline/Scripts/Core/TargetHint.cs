using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pipeline
{
    /// <summary>
    /// TongLin, PLAYTEST #4: buy the room's targets with time.
    ///
    /// Targets stay hidden (v0.32), and the hints say where parts go in words. A pair that is still
    /// stuck can press T (pad: left trigger) to show the ghost of every unfinished part in the room
    /// they're in. It costs <see cref="Cost"/> seconds of the deadline (free where there's no deadline,
    /// such as the tutorial). The ghosts stay until each part is done, also through undo.
    /// </summary>
    public class TargetHint : MonoBehaviour
    {
        public const float Cost = 30f;
        public static bool Enabled = true;

        public static TargetHint Current { get; private set; }

        Guide _guide;
        GUIStyle _style;

        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; }

        Guide Guide => _guide != null ? _guide : (_guide = FindFirstObjectByType<Guide>());

        /// <summary>The current room's unfinished parts whose targets are still hidden.</summary>
        public List<MonoBehaviour> Pending()
        {
            var list = new List<MonoBehaviour>();
            var g = Guide != null ? Guide.CurrentGuide : null;
            if (!Enabled || Slot.ShowGuides || g == null || g.goals == null || g.Solved) return list;
            foreach (var m in g.goals)
            {
                if (m is Slot s && !s.Done && !s.Revealed && HasGhost(s.ghost)) list.Add(s);
                else if (m is KeyCheck k && !k.Done && !k.Revealed && HasGhost(k.ghost)) list.Add(k);
            }
            return list;
        }

        static bool HasGhost(Renderer[] ghost) => ghost != null && ghost.Any(r => r != null);

        public bool Available => Pending().Count > 0;

        /// <summary>Does showing the targets cost time here?</summary>
        public static bool Costs(Stage s) => s != null && s.HasDeadline;

        /// <summary>Shows the current room's targets and takes the time. False if there was nothing to show.</summary>
        public bool Buy()
        {
            var s = Stage.Current;
            if (s == null || s.Published || s.Failed) return false;
            var list = Pending();
            if (list.Count == 0) return false;
            if (Costs(s) && !s.Relaxed && s.Remaining <= Cost + 5f)
            {
                s.Report("Not enough time left for a target hint");
                Sfx.Play(Sfx.Cue.Denied);
                return false;
            }
            foreach (var m in list)
            {
                if (m is Slot slot) slot.Reveal();
                else if (m is KeyCheck key) key.Reveal();
            }
            if (Costs(s)) s.AddBonus(-Cost);
            s.Report(Costs(s) ? "Target shown · −0:30" : "Target shown");
            Sfx.Play(Sfx.Cue.Hint, 0.8f, 0f);
            return true;
        }

        void Update()
        {
            var kb = Keyboard.current;
            bool t = kb != null && kb.tKey.wasPressedThisFrame;
            foreach (var pad in Gamepad.all) t |= pad.leftTrigger.wasPressedThisFrame;
            if (t && Time.timeScale > 0f) Buy();
        }

        // The offer sits on its own line under the room panel's footer.
        void OnGUI()
        {
            if (PauseMenu.ShowControls || Guide == null || !Guide.PanelVisible || Pipeline.Guide.PanelRect.height <= 0f) return;
            if (!Available) return;
            float u = Screen.height / 720f;
            _style ??= new GUIStyle(GUI.skin.label) { richText = true };
            _style.fontSize = Mathf.RoundToInt(12 * u);
            _style.normal.textColor = UiSkin.Ui(Palette.Butter);
            var r = Pipeline.Guide.PanelRect;
            string text = Costs(Stage.Current) ? "T show the target · −0:30" : "T show the target";
            Loc.Label(new Rect(r.x + 6 * u, r.yMax + 2 * u, r.width, 18 * u), text, _style);
        }
    }
}
