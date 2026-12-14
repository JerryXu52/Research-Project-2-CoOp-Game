using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Lighting deliverable: a point on the subject that every listed lamp must reach at the same
    /// time (e.g. key, fill and rim on the cat). Polly's shadow counts, so she must stay out of the
    /// beams. Once lit it stays approved.
    /// </summary>
    public class LightTarget : MonoBehaviour, IDeliverable, IDebugSkippable
    {
        public string label = "Lighting";
        public StageLamp[] lamps;
        public Renderer[] glow;

        public string Label => label;
        public bool Done { get; private set; }
        public int LitBy { get; private set; }

        bool _forced;

        /// <summary>Debug (Shift+J): counts as lit by every lamp.</summary>
        public void DebugComplete() { if (!Done) _forced = true; }

        void FixedUpdate()
        {
            if (Done) return;
            int n = 0;
            foreach (var l in lamps) if (l != null && l.Illuminates(transform.position)) n++;
            LitBy = n;
            if (n == lamps.Length || _forced)
            {
                Done = true;
                Stage.Current?.Report($"{label} approved");
                Sfx.Play(Sfx.Cue.Snap);
                Fx.Snap(transform.position);
                if (glow != null)
                    foreach (var g in glow)
                    {
                        if (g == null) continue;
                        var mpb = new MaterialPropertyBlock();
                        g.GetPropertyBlock(mpb);
                        mpb.SetColor("_EmissionColor", Palette.CatEye * 1.5f);
                        g.SetPropertyBlock(mpb);
                    }
            }
        }
    }
}
