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
