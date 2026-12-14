using UnityEngine;

namespace Pipeline
{
    /// <summary>A timeline control standing in the scene: jump to start, jump to end, or play/pause.</summary>
    public class TimelineButton : Selectable
    {
        public enum Action { ToStart, ToEnd, PlayPause }
        public Action action;
        public Renderer icon;

        public override Op Operation => Op.Use;
        public override bool IsModal => false;
        public override Vector3 Anchor => transform.position;
        public override bool CanSelect(Avatar a) => base.CanSelect(a) && Timeline.Current != null;

        // TongLin (PLAYTEST #12): "go to start" and "go to end" had the same diamond icon, so players pressed
        // the wrong one. They now take the onion-skin colours (first frame coral, last frame periwinkle),
        // and each button has a label over it with its frame (or play / pause).
        void Start()
        {
            if (icon == null || action == Action.PlayPause) return;
            var mpb = new MaterialPropertyBlock();
            icon.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", action == Action.ToStart ? Palette.OnionFirst : Palette.OnionLast);
            icon.SetPropertyBlock(mpb);
        }

        GUIStyle _label;

        void OnGUI()
        {
            var tl = Timeline.Current;
            var cam = Camera.main;
            if (tl == null || cam == null || icon == null || !icon.isVisible || PauseMenu.ShowControls || Hovered) return;
            Vector3 sp = cam.WorldToScreenPoint(icon.transform.position + Vector3.up * 0.55f);
            if (sp.z <= 0f) return;
            float u = Screen.height / 720f;
            _label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _label.fontSize = Mathf.RoundToInt(11 * u);
            _label.normal.textColor = UiSkin.Ui(Palette.Ink);
            string text = action switch
            {
                Action.ToStart => Loc.F("Frame {0}", tl.startFrame),
                Action.ToEnd => Loc.F("Frame {0}", tl.endFrame),
                _ => "Play / pause",
            };
            Color fill = action switch
            {
                Action.ToStart => Palette.OnionFirst,
                Action.ToEnd => Palette.OnionLast,
                _ => tl.Playing ? Palette.AxisY : Palette.LavenderSoft,
            };
            Vector2 size = Loc.Size(_label, text) + new Vector2(14f, 4f) * u;
            var r = new Rect(sp.x - size.x * 0.5f, Screen.height - sp.y - size.y, size.x, size.y);
            UiSkin.Pill(r, fill);
            Loc.Label(r, text, _label);
        }

        protected override void UseInstant(Avatar a)
        {
            var tl = Timeline.Current;
            switch (action)
            {
                case Action.ToStart: tl.SetFrame(tl.startFrame); break;
                case Action.ToEnd: tl.SetFrame(tl.endFrame); break;
                case Action.PlayPause: tl.TogglePlay(); break;
            }
        }

        void Update()
        {
            if (icon == null || action != Action.PlayPause || Timeline.Current == null) return;
            var mpb = new MaterialPropertyBlock();
            icon.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", Timeline.Current.Playing ? Palette.AxisY : Palette.ClayDark);
            icon.SetPropertyBlock(mpb);
        }

        public override string Readout => action switch
        {
            Action.ToStart => "Jump to start",
            Action.ToEnd => "Jump to end",
            _ => "Play / pause",
        };
        public override object Capture() => null;
        public override void Restore(object state) { }
    }
}
