using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// A bone with no skin weights can't deform. While unpowered, the target can't be selected;
    /// powering it (e.g. Polly standing on its weight pin) frees it. Its pose is kept either way.
    /// </summary>
    public class Constraint : Powered
    {
        public Selectable target;
        public Renderer indicator;

        protected override void Apply(bool on, bool instant)
        {
            if (target != null) target.Constrained = !on;
            if (on && !instant) Sfx.Play(Sfx.Cue.Unlock);
            if (indicator != null)
            {
                var mpb = new MaterialPropertyBlock();
                indicator.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", on ? Palette.PollyBright : Palette.Error);
                indicator.SetPropertyBlock(mpb);
            }
        }
    }
}
