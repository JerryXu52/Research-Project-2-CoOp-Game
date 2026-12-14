using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The final frame. Rick presses Render (F12); for the whole render time every subject must be
    /// inside the frame's safe area and Polly (a mesh, she'd show up in the commercial) must be
    /// out of frame. Rick is an armature and never renders, so he can stand anywhere.
    /// </summary>
    public class RenderShot : Selectable, IDeliverable, IDebugSkippable
    {
        public RenderCam cam;
        public Transform[] subjects;
        public float safeMargin = 0.08f;
        public float renderSeconds = 4f;
        public Renderer icon;

        public string Label => "Final frame";
        public bool Done { get; private set; }
        public bool Rendering => _progress >= 0f;
        public float Progress => Mathf.Clamp01(_progress / renderSeconds);
        public string LastProblem { get; private set; }

        float _progress = -1f;

        public override Op Operation => Op.Use;
        public override bool IsModal => false;
        public override Vector3 Anchor => transform.position;
        public override bool CanSelect(Avatar a) => base.CanSelect(a) && !Done && !Rendering;

        protected override void UseInstant(Avatar a)
        {
            LastProblem = Problem();
            if (LastProblem != null) { Stage.Current?.Report($"Can't render: {LastProblem}"); return; }
            _progress = 0f;
            Stage.Current?.Report("Rendering final frame...");
        }

        public string Problem()
        {
            foreach (var s in subjects)
                if (s != null && !cam.InFrame(s.position, safeMargin)) return $"{s.name} is out of frame";
            var stage = Stage.Current;
            if (stage != null)
                foreach (var av in stage.Avatars)
                    if (av.Rendered && cam.InFrame(av.transform.position)) return $"{av.artist} is in the shot";
            return null;
        }

        bool _forced;

        /// <summary>Debug (Shift+J): renders the frame as it is now, whatever is in it.</summary>
        public void DebugComplete() { if (!Done) { _forced = true; _progress = renderSeconds; } }

        void FixedUpdate()
        {
            if (!(Rendering || _forced) || Done) return;
            var p = _forced ? null : Problem();
            if (p != null)
            {
                _progress = -1f;
                LastProblem = p;
                Stage.Current?.Report($"Render failed: {p}");
                return;
            }
            _progress += Time.fixedDeltaTime;
            Stage.Current?.Report($"Rendering final frame... {Progress:P0}");
            if (_progress >= renderSeconds)
            {
                Done = true;
                _progress = -1f;
                Stage.Current?.Report("Final frame rendered");
                Sfx.Play(Sfx.Cue.Snap);
                // Keep the frame the players composed: it plays on the end card.
                try { Session.Commercial = cam.Snapshot(); }
                catch (System.Exception e) { Debug.LogWarning($"Couldn't capture the final frame: {e.Message}"); }
                if (icon != null)
                {
                    var mpb = new MaterialPropertyBlock();
                    icon.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", Palette.AxisY);
                    icon.SetPropertyBlock(mpb);
                }
            }
        }

        public override string Readout => Rendering ? $"Rendering {Progress:P0}" : "Render (F12)";
        public override object Capture() => null;
        public override void Restore(object state) { _progress = -1f; }
    }
}
