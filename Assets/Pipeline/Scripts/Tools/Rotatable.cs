using UnityEngine;

namespace Pipeline
{
    /// <summary>R: rotate around this object's origin on one axis, between limits (bones, lights, camera).</summary>
    [RequireComponent(typeof(Motion))]
    public class Rotatable : Selectable
    {
        public Vector3 axis = Vector3.right;
        public float minAngle = -90f, maxAngle = 90f, speed = 70f;
        public float snap = 15f;
        [Tooltip("Stick axis that drives the rotation: 0 = horizontal, 1 = vertical.")]
        public int stickAxis = 1;
        public string label = "Rotate";
        [Tooltip("Pose at level start.")]
        public float startAngle;
        [Tooltip("Copy Rotation: these follow this object's angle (a control widget driving bones).")]
        public Rotatable[] drives;

        Motion _motion;
        Quaternion _restValue;
        bool _hasRest;

        /// <summary>Rest orientation (world, or parent-local for chained bones), captured on first use.</summary>
        Quaternion _rest
        {
            get
            {
                if (!_hasRest)
                {
                    if (_motion == null) _motion = GetComponent<Motion>();
                    _restValue = _motion.follow != null ? _motion.LocalRotation : transform.rotation;
                    _hasRest = true;
                }
                return _restValue;
            }
        }
        float _start;
        public float Angle { get; private set; }

        public override Op Operation => Op.Rotate;

        void Awake()
        {
            _motion = GetComponent<Motion>();
        }

        void Start()
        {
            // Bones in a chain rotate in their parent's space.
            if (Mathf.Abs(startAngle) > 0.001f && Mathf.Abs(Angle - startAngle) > 0.001f) Restore(startAngle);
        }

        protected override void OnBegin() => _start = Angle;
        protected override void OnDrive(Vector2 stick, Vector3 worldDir, float dt)
        {
            float input = stickAxis == 0 ? stick.x : stick.y;
            if (Mathf.Abs(input) < 0.1f) return;
            Set(Mathf.Clamp(Angle + input * speed * dt, minAngle, maxAngle));
        }
        protected override void OnConfirm()
        {
            if (snap > 0f) Set(Mathf.Clamp(Mathf.Round(Angle / snap) * snap, minAngle, maxAngle));
        }
        protected override void OnCancel() => Set(_start);

        public void Set(float a)
        {
            Angle = a;
            if (drives != null) foreach (var d in drives) if (d != null && d != this) d.Set(a);
            if (_motion.follow != null) _motion.SetLocalRotation(Quaternion.AngleAxis(a, axis) * _rest);
            else _motion.SetPose(_motion.Position, Quaternion.AngleAxis(a, axis) * _rest, _motion.Scale);
        }

        public override Vector3 Anchor => transform.position;
        public override string Readout => $"{label}   {Angle:0}°";
        public override object Capture() => Angle;
        public override void Restore(object state)
        {
            Angle = (float)state;
            if (drives != null) foreach (var d in drives) if (d != null && d != this) d.Restore(state);
            if (_motion.follow != null) { _motion.SetLocalRotation(Quaternion.AngleAxis(Angle, axis) * _rest); _motion.SnapToFollow(); }
            else _motion.Snap(_motion.Position, Quaternion.AngleAxis(Angle, axis) * _rest, _motion.Scale);
        }
    }
}
