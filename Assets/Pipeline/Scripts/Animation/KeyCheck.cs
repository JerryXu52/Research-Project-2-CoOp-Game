using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Animation deliverable: an object keyed at the first and last frame in two target poses
    /// (since v0.32 the targets aren't drawn; the room's hints say where they are). When both keys match it locks (no more posing or keying).
    /// </summary>
    public class KeyCheck : MonoBehaviour, IDeliverable, IReopenable
    {
        public string label = "Motion";
        public Animated subject;
        public Vector3 firstPose, lastPose;
        public float tolerance = 0.35f;
        public Renderer[] ghost;

        public string Label => label;
        public bool Done { get; private set; }

        void Start()
        {
            subject.Committed += _ => Check();
            subject.GetComponent<Grabbable>().Committed += _ => Check();
            if (!Slot.ShowGuides && ghost != null)
                foreach (var g in ghost) if (g != null) g.enabled = false;   // no see-through guides (v0.32)
            Paint();
        }

        public void Check()
        {
            if (Done || Timeline.Current == null) return;
            var tl = Timeline.Current;
            if (!subject.TryGetKey(tl.startFrame, out var a) || !subject.TryGetKey(tl.endFrame, out var b)) return;
            if (Vector3.Distance(a, firstPose) > tolerance || Vector3.Distance(b, lastPose) > tolerance) return;
            Done = true;
            subject.InsertKeyAt(tl.startFrame, firstPose);
            subject.InsertKeyAt(tl.endFrame, lastPose);
            subject.Locked = true;
            subject.GetComponent<Grabbable>().Locked = true;
            Paint();
            Stage.Current?.Report($"{label} animated");
            Sfx.Play(Sfx.Cue.Snap);
            Fx.Snap(subject.Anchor);
        }

        /// <summary>Undo: back to unfinished, so the object can be posed and keyed again.</summary>
        public void Reopen()
        {
            if (!Done) return;
            Done = false;
            subject.Locked = false;
            subject.GetComponent<Grabbable>().Locked = false;
            Paint();
        }

        void Paint()
        {
            if (ghost == null || !Slot.ShowGuides) return;
            var mpb = new MaterialPropertyBlock();
            foreach (var g in ghost)
            {
                if (g == null) continue;
                g.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", Done ? Palette.GhostDone : Palette.Ghost);
                g.SetPropertyBlock(mpb);
            }
        }
    }
}
