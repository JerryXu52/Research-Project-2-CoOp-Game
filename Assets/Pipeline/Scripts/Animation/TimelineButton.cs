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
