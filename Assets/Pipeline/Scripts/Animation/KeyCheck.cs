using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Animation deliverable: an object keyed at the first and last frame in two target poses
    /// (since v0.32 the targets aren't drawn; the room's hints say where they are). When both keys match it locks (no more posing or keying).
    /// </summary>
    public class KeyCheck : MonoBehaviour, IDeliverable, IReopenable, IDebugSkippable
    {
        public string label = "Motion";
        public Animated subject;
        public Vector3 firstPose, lastPose;
        public float tolerance = 0.35f;
        public Renderer[] ghost;

        public string Label => label;
        public bool Done { get; private set; }

        /// <summary>The pair bought this room's targets (TongLin, <see cref="TargetHint"/>): the key poses show until it's done.</summary>
        public bool Revealed { get; private set; }

        public void Reveal()
        {
            if (Done || Revealed) return;
            Revealed = true;
            ShowGhost(true);
            Paint();
        }

        void ShowGhost(bool on)
        {
            if (ghost == null || Slot.ShowGuides) return;
            foreach (var g in ghost) if (g != null) g.enabled = on;
        }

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
            if (Revealed) ShowGhost(false);
            Stage.Current?.Report($"{label} animated");
            Sfx.Play(Sfx.Cue.Snap);
            Fx.Snap(subject.Anchor);
        }

        /// <summary>Debug (Shift+J): keys both poses and finishes.</summary>
        public void DebugComplete()
        {
            var tl = Timeline.Current;
            if (Done || tl == null) return;
            subject.InsertKeyAt(tl.startFrame, firstPose);
            subject.InsertKeyAt(tl.endFrame, lastPose);
            Check();
        }

        /// <summary>Undo: back to unfinished, so the object can be posed and keyed again.</summary>
        public void Reopen()
        {
            if (!Done) return;
            Done = false;
            subject.Locked = false;
            subject.GetComponent<Grabbable>().Locked = false;
            if (Revealed) ShowGhost(true);
            Paint();
        }

        void Paint()
        {
            if (ghost == null || !(Slot.ShowGuides || Revealed)) return;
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
