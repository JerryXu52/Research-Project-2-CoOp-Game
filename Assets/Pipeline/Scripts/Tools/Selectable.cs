using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>The operations an artist can hold in a department, named after Blender's tools.</summary>
    [Flags]
    public enum Op
    {
        None = 0,
        Grab = 1 << 0,      // G: move along allowed axes
        Scale = 1 << 1,     // S: uniform size, grows from the base
        Extrude = 1 << 2,   // E: pull a column up from its base
        Rotate = 1 << 3,    // R: rotate around a pivot (bones, lights, camera)
        Keyframe = 1 << 4,  // I: insert a key at the current frame (instant)
        Use = 1 << 5,       // click a switch (both artists, always)
    }

    /// <summary>
    /// Something an artist can select and operate on. Modal operations (grab, scale, extrude, rotate)
    /// take over the operator's stick until they confirm (Act) or cancel (Jump), exactly like a modal
    /// transform in Blender's viewport. Instant operations (keyframe, switches) happen on Act.
    /// </summary>
    public abstract class Selectable : MonoBehaviour
    {
        public static readonly List<Selectable> All = new List<Selectable>();

        [Tooltip("How close (horizontally) the artist must stand to select it.")]
        public float reach = 3.2f;
        [Tooltip("Renderers tinted when hovered/selected.")]
        public Renderer[] highlight;

        public abstract Op Operation { get; }
        public virtual bool IsModal => true;
        public bool Locked { get; set; }
        [Tooltip("Blocked by a constraint until something powers it (e.g. a bone without weights).")]
        public bool Constrained { get; set; }
        public Avatar Operator { get; private set; }
        public bool Hovered => _hoveredBy != null;

        /// <summary>Raised after a modal operation is confirmed or an instant one is used.</summary>
        public event Action<Selectable> Committed;

        Avatar _hoveredBy;
        MaterialPropertyBlock _mpb;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable()
        {
            All.Remove(this);
            if (Operator != null) Cancel();
        }

        /// <summary>World point used for reach tests and camera framing.</summary>
        public virtual Vector3 Anchor
        {
            get
            {
                var col = GetComponentInChildren<Collider>();
                return col != null ? col.bounds.center : transform.position;
            }
        }

        public virtual bool CanSelect(Avatar a) => !Locked && !Constrained && Operator == null && isActiveAndEnabled;

        public bool Begin(Avatar a)
        {
            if (!CanSelect(a)) return false;
            if (!IsModal)
            {
                UseInstant(a);
                Committed?.Invoke(this);
                return false;
            }
            Operator = a;
            OnBegin();
            Refresh();
            return true;
        }

        public void Drive(Vector2 stick, Vector3 worldDir, float dt)
        {
            if (Operator != null) OnDrive(stick, worldDir, dt);
        }

        public void Confirm()
        {
            if (Operator == null) return;
            OnConfirm();
            Operator = null;
            Refresh();
            Committed?.Invoke(this);
        }

        public void Cancel()
        {
            if (Operator == null) return;
            OnCancel();
            Operator = null;
            Refresh();
        }

        protected virtual void UseInstant(Avatar a) { }
        protected virtual void OnBegin() { }
        protected virtual void OnDrive(Vector2 stick, Vector3 worldDir, float dt) { }
        protected virtual void OnConfirm() { }
        protected virtual void OnCancel() { }

        /// <summary>Status-bar text while operating, Blender-style ("Move  X 1.50  Z -2.00").</summary>
        public virtual string Readout => Operation.ToString();

        // ---------- undo ----------
        public abstract object Capture();
        public abstract void Restore(object state);

        // ---------- feedback ----------
        public void SetHover(Avatar a)
        {
            if (_hoveredBy == a) return;
            _hoveredBy = a;
            Refresh();
        }

        protected void Refresh()
        {
            if (highlight == null) return;
            Color c = Color.black;
            if (Locked) c = Color.black;
            else if (Operator != null) c = (Operator.artist == Artist.Polly ? Palette.PollyBright : Palette.RickBright) * 0.9f;
            else if (_hoveredBy != null) c = (_hoveredBy.artist == Artist.Polly ? Palette.Polly : Palette.RickBright) * 0.45f;
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in highlight)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(Emission, c);
                r.SetPropertyBlock(_mpb);
            }
        }

        protected static bool BlockedByWorld(Collider self, Vector3 center, Vector3 halfExtents, Quaternion rot)
        {
            foreach (var h in Physics.OverlapBox(center, halfExtents, rot, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h == self || h.transform.IsChildOf(self.transform)) continue;
                if (h.attachedRigidbody != null && h.attachedRigidbody.GetComponent<Avatar>() != null) continue;
                return true;
            }
            return false;
        }
    }
}
