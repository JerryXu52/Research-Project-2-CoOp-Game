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

        /// <summary>
        /// Has been enabled at least once, so its Awake has run and <see cref="Capture"/> is valid even
        /// while it's hidden. (PLAYTEST #10: autosaves also keep parts a switch has hidden.)
        /// </summary>
        public bool Seen { get; private set; }

        protected virtual void OnEnable() { All.Add(this); Seen = true; }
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

        /// <summary>How far above or below an artist an object can still be operated.</summary>
        public const float MaxVertical = 3.5f;

        [Tooltip("How far above or below an artist this part can still be operated. 0 = MaxVertical (3.5 m).")]
        public float verticalReach;
        /// <summary>This part's vertical reach: <see cref="verticalReach"/> if set, else <see cref="MaxVertical"/>.
        /// (TongLin, PLAYTEST #13: the Animation lift rises 5 m, out of Polly's reach from the floor.)</summary>
        public float VerticalReach => verticalReach > 0f ? verticalReach : MaxVertical;

        Collider[] _solids;

        /// <summary>
        /// The point of this object nearest to <paramref name="p"/>: the closest point on any of its
        /// solid colliders, or <see cref="Anchor"/> if it has none. Reach is measured to this, so
        /// standing next to any part of a long platform or bone counts, not only next to its pivot.
        /// </summary>
        public Vector3 NearestPoint(Vector3 p)
        {
            _solids ??= GetComponentsInChildren<Collider>(true);
            Vector3 best = Anchor;
            float bestD = (Anchor - p).sqrMagnitude;
            foreach (var c in _solids)
            {
                if (c == null || c.isTrigger || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                if (c is MeshCollider mc && !mc.convex) continue;
                Vector3 q = c.ClosestPoint(p);
                float d = (q - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = q; }
            }
            return best;
        }

        /// <summary>Horizontal distance from <paramref name="p"/> to this object, and the height difference.</summary>
        public float DistanceFrom(Vector3 p, out float vertical)
        {
            Vector3 d = NearestPoint(p) - p;
            vertical = Mathf.Abs(d.y);
            d.y = 0f;
            return d.magnitude;
        }

        /// <summary>Within reach of an artist standing at <paramref name="p"/>. Reach 0 = only through a control.</summary>
        public bool InReach(Vector3 p) => reach > 0f && DistanceFrom(p, out float v) <= reach && v <= VerticalReach;

        public virtual bool CanSelect(Avatar a) => !Locked && !Constrained && Operator == null && isActiveAndEnabled && !Kitten.IsNappingOn(this);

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

        /// <summary>The colour an object takes while an artist controls it: Polly orange, Rick blue.</summary>
        public static Color OperatorColor(Artist a) => a == Artist.Polly ? Palette.Polly : Palette.RickBright;

        /// <summary>Who is tinting this object right now (null when nobody controls it).</summary>
        public Artist? TintedBy { get; private set; }

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        readonly Dictionary<Renderer, Color> _baseBeforeTint = new Dictionary<Renderer, Color>();

        /// <summary>
        /// Feedback colours:
        /// - hovered: a soft glow in the colour of the artist who could use it;
        /// - controlled (a modal operation): the whole object turns that artist's colour, orange for
        ///   Polly and blue for Rick, so both players can see at a glance who is driving what. Each part's
        ///   previous colour is remembered and put back exactly when the operation ends.
        /// Ink outlines keep their colour.
        /// </summary>
        protected void Refresh()
        {
            if (highlight == null) return;
            Color glow = Color.black;
            if (Locked) glow = Color.black;
            else if (Operator != null) glow = OperatorColor(Operator.artist) * 0.35f;
            else if (_hoveredBy != null) glow = (_hoveredBy.artist == Artist.Polly ? Palette.Polly : Palette.RickBright) * 0.45f;
            bool tint = Operator != null && IsModal;
            TintedBy = tint ? Operator.artist : (Artist?)null;
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in highlight)
            {
                if (r == null || r.GetComponent<InkOutline>() != null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(Emission, glow);
                if (tint)
                {
                    if (!_baseBeforeTint.ContainsKey(r))
                    {
                        var m = r.sharedMaterial;
                        Color before = _mpb.HasColor(BaseColor) ? _mpb.GetColor(BaseColor)
                                     : m != null && m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white;
                        _baseBeforeTint[r] = before;
                    }
                    Color c = OperatorColor(Operator.artist);
                    c.a = _baseBeforeTint[r].a;
                    _mpb.SetColor(BaseColor, c);
                }
                else if (_baseBeforeTint.TryGetValue(r, out var before))
                {
                    _mpb.SetColor(BaseColor, before);
                    _baseBeforeTint.Remove(r);
                }
                r.SetPropertyBlock(_mpb);
            }
        }

        /// <summary>The base colour a renderer shows right now (property block over material), for tests.</summary>
        public static Color ShownColor(Renderer r)
        {
            var mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            if (mpb.HasColor(BaseColor)) return mpb.GetColor(BaseColor);
            return r.sharedMaterial != null && r.sharedMaterial.HasProperty(BaseColor) ? r.sharedMaterial.GetColor(BaseColor) : Color.white;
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
