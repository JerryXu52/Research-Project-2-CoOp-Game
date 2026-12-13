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
    public interface IReopenable
    {
        void Reopen();
    }

    /// <summary>
    /// A ghost of what the artists must make: one or more objects in a required pose (position,
    /// size, height or angle). When every requirement matches after an operation is confirmed, the
    /// objects snap exactly into place and lock, the ghost turns green, and the slot powers its
    /// targets (e.g. it shows the next stretch of path).
    /// </summary>
    public class Slot : MonoBehaviour, IDeliverable, IReopenable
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

        void Start()
        {
            foreach (var r in requirements)
                if (r.subject != null) r.subject.Committed += _ => Check();
            Paint();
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
        static void ResetStatics() => _all.Clear();
        void OnEnable() => _all.Add(this);
        void OnDisable() => _all.Remove(this);

        public const float SnapReach = 3.2f;

        /// <summary>
        /// The assistant's snap (v0.30): while your partner drives a part and it is "almost" in its
        /// ghost, you (not them) press act within <see cref="SnapReach"/> of it to snap it home.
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
            foreach (var r in requirements)
            {
                switch (r.subject)
                {
                    case Grabbable g: g.TryMoveTo(r.position); break;
                    case Scalable s: s.TrySet(r.value); break;
                    case Extrudable e: e.TrySet(r.value); break;
                    case Rotatable t: t.Set(r.value); break;
                }
            }
            foreach (var r in requirements) if (r.subject != null && r.subject.Operator != null) r.subject.Confirm();
            Check();
            if (!Done) return;
            Session.Snaps++;
            Stage.Current?.Report($"{by.artist} snapped {label} into its ghost for {driver.artist}");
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
            if (Done || ghost == null) { if (_warm) { _warm = false; Paint(); } return; }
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

        void Complete()
        {
            Done = true;
            foreach (var r in requirements)
            {
                switch (r.subject)
                {
                    case Grabbable g: g.TryMoveTo(r.position); break;
                    case Scalable s: s.TrySet(r.value); break;
                    case Extrudable e: e.TrySet(r.value); break;
                    case Rotatable t: t.Set(r.value); break;
                }
                if (lockOnMatch) r.subject.Locked = true;
            }
            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(true);
            Paint();
            Completed?.Invoke(this);
            Stage.Current?.Report($"{label} done");
            Sfx.Play(Sfx.Cue.Snap);
            Fx.Snap(ghost != null && ghost.Length > 0 && ghost[0] != null ? ghost[0].bounds.center : transform.position);
        }

        /// <summary>Undo: back to unfinished. Unlocks its parts and withdraws the power it gave.</summary>
        public void Reopen()
        {
            if (!Done) return;
            Done = false;
            foreach (var r in requirements)
                if (lockOnMatch && r.subject != null) r.subject.Locked = false;
            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(false);
            Paint();
        }

        void Paint()
        {
            if (ghost == null) return;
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
