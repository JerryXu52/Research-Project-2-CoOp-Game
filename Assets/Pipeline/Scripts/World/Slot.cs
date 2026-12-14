using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>A piece of a department's deliverable (part of the model, a pose, a light, the shot).</summary>
    public interface IDeliverable
    {
        string Label { get; }
        bool Done { get; }
    }

    /// <summary>A finished deliverable that undo can put back to unfinished (unlocks its parts).</summary>
    /// <summary>Debug (TongLin): finishes a deliverable on the spot, for skipping rooms with Shift+J.</summary>
    public interface IDebugSkippable
    {
        void DebugComplete();
    }

    public interface IReopenable
    {
        void Reopen();
    }

    /// <summary>
    /// What the artists must make: one or more objects in a required pose (position, size, height
    /// or angle). Since v0.32 the target ("ghost") is not drawn: it only marks where the part goes.
    /// A part of a locking slot locks the moment it reaches its pose while being moved; when every
    /// requirement matches the slot is done and powers its targets (e.g. it shows the next stretch
    /// of path). Slots that don't lock (parts that keep moving) just complete on a match.
    /// </summary>
    public class Slot : MonoBehaviour, IDeliverable, IReopenable, IDebugSkippable
    {
        public enum Kind { Position, Scale, Height, Angle }

        [Serializable]
        public class Requirement
        {
            public Selectable subject;
            public Kind kind;
            public Vector3 position;
            public float value;
            public float tolerance = 0.3f;
        }

        public string label = "Part";
        public List<Requirement> requirements = new List<Requirement>();
        public Powered[] targets;
        public Renderer[] ghost;
        public bool lockOnMatch = true;

        public string Label => label;
        public bool Done { get; private set; }
        public event Action<Slot> Completed;

        /// <summary>Draw the targets as see-through guides (off since v0.32; a debugging aid).</summary>
        public static bool ShowGuides = false;

        /// <summary>
        /// The pair bought this room's targets (TongLin, <see cref="TargetHint"/>): the ghost shows until the
        /// part is done, then hides again, and comes back if undo reopens it.
        /// </summary>
        public bool Revealed { get; private set; }
        bool Guided => ShowGuides || Revealed;

        public void Reveal()
        {
            if (Done || Revealed) return;
            Revealed = true;
            ShowGhost(true);
            Paint();
        }

        void ShowGhost(bool on)
        {
            if (ghost == null || ShowGuides) return;
            foreach (var g in ghost) if (g != null) g.enabled = on;
        }

        /// <summary>Parts that locked on arrival while the rest of the slot isn't finished yet.</summary>
        readonly HashSet<Requirement> _held = new HashSet<Requirement>();

        void Start()
        {
            foreach (var r in requirements)
                if (r.subject != null) r.subject.Committed += _ => Check();
            if (!ShowGuides && ghost != null)
                foreach (var g in ghost) if (g != null) g.enabled = false;
            Paint();
        }

        /// <summary>Is this requirement's part locked in place, by the whole slot or on its own?</summary>
        public bool Holds(Selectable s)
        {
            foreach (var r in requirements) if (r.subject == s) return (Done && lockOnMatch) || _held.Contains(r);
            return false;
        }

        static void SetExact(Requirement r)
        {
            switch (r.subject)
            {
                case Grabbable g: g.TryMoveTo(r.position); break;
                case Scalable s: s.TrySet(r.value); break;
                case Extrudable e: e.TrySet(r.value); break;
                case Rotatable t: t.Set(r.value); break;
            }
        }

        // Lock on arrival (v0.32): a part being moved locks the moment it reaches its pose.
        void LockArrivals()
        {
            if (!lockOnMatch) return;
            foreach (var r in requirements)
            {
                if (Done) return;
                if (r.subject == null || r.subject.Operator == null || _held.Contains(r) || !Matches(r)) continue;
                SetExact(r);
                _held.Add(r);
                r.subject.Confirm();                // ends the operation; its commit runs Check()
                if (Done) return;
                r.subject.Locked = true;
                Stage.Current?.Report($"{label}: that part locked in place");
                Sfx.Play(Sfx.Cue.Snap);
                Fx.Snap(r.subject.Anchor);
            }
        }

        /// <summary>Undo: lets go of the parts that locked on arrival and that <paramref name="which"/> picks.</summary>
        public void ReleaseHolds(Func<Selectable, bool> which)
        {
            if (_held.Count == 0) return;
            _held.RemoveWhere(r =>
            {
                if (r.subject == null || !which(r.subject)) return false;
                r.subject.Locked = false;
                return true;
            });
        }

        // Undo can put a held part back where it was: then it isn't in place any more, so let it go.
        void ReleaseStrays()
        {
            if (_held.Count == 0) return;
            List<Requirement> gone = null;
            foreach (var r in _held)
                if (r.subject != null && !Matches(r)) (gone ??= new List<Requirement>()).Add(r);
            if (gone == null) return;
            foreach (var r in gone) { r.subject.Locked = false; _held.Remove(r); }
        }

        public void Check()
        {
            if (Done) return;
            foreach (var r in requirements)
                if (!Matches(r)) return;
            Complete();
        }

        // ---------- warmer / colder (v0.29) ----------
        // While an artist operates one of this slot's parts, the ghost warms from cream towards mint as
        // the part gets closer to its target, and pulses once it is "almost" there (within 2.5x the
        // tolerance). Players stop guessing whether they are overshooting.

        /// <summary>0 = far from the target, 1 = matching. Only meaningful while <see cref="Operated"/>.</summary>
        public float Closeness { get; private set; }

        /// <summary>Within a few tolerances of matching (the ghost pulses).</summary>
        public bool Almost { get; private set; }

        /// <summary>Is an artist operating one of this slot's parts right now?</summary>
        public bool Operated
        {
            get
            {
                foreach (var r in requirements) if (r.subject != null && r.subject.Operator != null) return true;
                return false;
            }
        }

        // how far off a requirement is, in units of "far" (1 = clearly far, 0 = exact)
        static float Error(Requirement r, out bool almost)
        {
            float err, range;
            switch (r.subject)
            {
                case Grabbable g: err = Vector3.Distance(g.Position, r.position); range = 4f; break;
                case Scalable s: err = Mathf.Abs(s.Factor - r.value); range = 1.2f; break;
                case Extrudable e: err = Mathf.Abs(e.Height - r.value); range = 2.5f; break;
                case Rotatable t: err = Mathf.Abs(Mathf.DeltaAngle(t.Angle, r.value)); range = 75f; break;
                default: almost = false; return 1f;
            }
            almost = err <= r.tolerance * 2.5f;
            return Mathf.Clamp01(err / range);
        }

        bool _warm;

        static readonly List<Slot> _all = new List<Slot>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _all.Clear(); ShowGuides = false; }
        void OnEnable() => _all.Add(this);
        void OnDisable() => _all.Remove(this);

        public const float SnapReach = 3.2f;

        /// <summary>
        /// The assistant's snap (v0.30): while your partner drives a part and it is "almost" in its
        /// target, you (not them) press act within <see cref="SnapReach"/> of it to snap it home.
        /// </summary>
        public static bool TrySnap(Avatar a)
        {
            if (a == null || a.Operating) return false;
            foreach (var slot in _all)
            {
                if (slot.Done || !slot.Almost) continue;
                foreach (var r in slot.requirements)
                {
                    var op = r.subject != null ? r.subject.Operator : null;
                    if (op == null || op == a) continue;
                    if (r.subject.DistanceFrom(a.transform.position, out float v) > SnapReach || v > Selectable.MaxVertical) continue;
                    slot.SnapBy(a, op);
                    return true;
                }
            }
            return false;
        }

        void SnapBy(Avatar by, Avatar driver)
        {
            foreach (var r in requirements) SetExact(r);
            foreach (var r in requirements) if (r.subject != null && r.subject.Operator != null) r.subject.Confirm();
            Check();
            if (!Done) return;
            Session.Snaps++;
            Stage.Current?.Report($"{by.artist} snapped {label} into place for {driver.artist}");
            if (Session.Snaps == 1)
                Banter.Say(by.artist, by.artist == Artist.Rick ? "Snap! Teamwork." : "Got it. You were close.", 2.2f);
        }

        /// <summary>The unfinished slot that wants <paramref name="s"/> (null if none).</summary>
        public static Slot For(Selectable s)
        {
            foreach (var slot in _all)
                if (!slot.Done)
                    foreach (var r in slot.requirements) if (r.subject == s) return slot;
            return null;
        }

        void Update()
        {
            if (Done) { if (_warm) { _warm = false; Closeness = 0f; Almost = false; Paint(); } return; }
            ReleaseStrays();
            LockArrivals();
            if (Done) return;
            if (!Operated) { if (_warm) { _warm = false; Closeness = 0f; Almost = false; Paint(); } return; }
            float sum = 0f; bool almost = true;
            foreach (var r in requirements) { sum += Error(r, out bool a); almost &= a; }
            Closeness = 1f - sum / Mathf.Max(1, requirements.Count);
            Almost = almost;
            _warm = true;
            float k = Closeness * Closeness;
            Color c = Color.Lerp(Palette.Ghost, Palette.GhostDone, k * 0.85f);
            c.a = Mathf.Lerp(Palette.Ghost.a, 0.6f, k);
            if (Almost) c.a += 0.15f * (0.5f + 0.5f * Mathf.Sin(Time.time * 12f));
            if (ghost == null || !Guided) return;
            var mpb = new MaterialPropertyBlock();
            foreach (var g in ghost)
            {
                if (g == null) continue;
                g.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c);
                g.SetPropertyBlock(mpb);
            }
        }

        static bool Matches(Requirement r)
        {
            switch (r.subject)
            {
                case Grabbable g when r.kind == Kind.Position:
                    return Vector3.Distance(g.Position, r.position) <= r.tolerance;
                case Scalable s when r.kind == Kind.Scale:
                    return Mathf.Abs(s.Factor - r.value) <= r.tolerance;
                case Extrudable e when r.kind == Kind.Height:
                    return Mathf.Abs(e.Height - r.value) <= r.tolerance;
                case Rotatable t when r.kind == Kind.Angle:
                    return Mathf.Abs(Mathf.DeltaAngle(t.Angle, r.value)) <= r.tolerance;
            }
            return false;
        }

        /// <summary>Debug (Shift+J): puts every part exactly in place and finishes the slot.</summary>
        public void DebugComplete()
        {
            if (Done) return;
            foreach (var r in requirements)
                if (r.subject is Grabbable g && r.kind == Kind.Position) g.ForcePosition(r.position);
            Complete();
        }

        void Complete()
        {
            Done = true;
            _held.Clear();
            foreach (var r in requirements)
            {
                SetExact(r);
                if (lockOnMatch) r.subject.Locked = true;
            }
            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(true);
            Paint();
            if (Revealed) ShowGhost(false);   // a bought target goes once the part is in place
            Completed?.Invoke(this);
            Stage.Current?.Report($"{label} done");
            Sfx.Play(Sfx.Cue.Snap);
            Fx.Snap(ghost != null && ghost.Length > 0 && ghost[0] != null ? ghost[0].transform.position : transform.position);
        }

        /// <summary>Undo: back to unfinished. Unlocks its parts and withdraws the power it gave.</summary>
        public void Reopen()
        {
            foreach (var r in _held) if (r.subject != null) r.subject.Locked = false;
            _held.Clear();
            if (!Done) return;
            Done = false;
            foreach (var r in requirements)
                if (lockOnMatch && r.subject != null) r.subject.Locked = false;
            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(false);
            if (Revealed) ShowGhost(true);
            Paint();
        }

        void Paint()
        {
            if (ghost == null || !Guided) return;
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
