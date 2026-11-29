using UnityEngine;

namespace Pipeline
{
    /// <summary>S: uniform scale between limits; the base stays on the ground so it grows upward.</summary>
    [RequireComponent(typeof(Motion))]
    public class Scalable : Selectable
    {
        public float minScale = 0.5f, maxScale = 3f, rate = 0.9f;
        public float snap = 0.25f;
        [Tooltip("Size of the mesh at scale 1.")]
        public Vector3 unitSize = Vector3.one;

        Motion _motion;
        Collider _col;
        float _baseY, _start;
        public float Factor { get; private set; } = 1f;

        public override Op Operation => Op.Scale;

        void Awake()
        {
            _motion = GetComponent<Motion>();
            _col = GetComponentInChildren<Collider>();
            Factor = transform.localScale.x / unitSize.x;
            _baseY = transform.position.y - unitSize.y * Factor * 0.5f;
        }

        protected override void OnBegin() => _start = Factor;
        protected override void OnDrive(Vector2 stick, Vector3 worldDir, float dt)
        {
            float input = Mathf.Abs(stick.y) > Mathf.Abs(stick.x) ? stick.y : stick.x;
            if (Mathf.Abs(input) < 0.1f) return;
            TrySet(Mathf.Clamp(Factor + input * rate * dt, minScale, maxScale));
        }
        protected override void OnConfirm()
        {
            if (snap > 0f) TrySet(Mathf.Clamp(Mathf.Round(Factor / snap) * snap, minScale, maxScale));
        }
        protected override void OnCancel() => Set(_start);

        public bool TrySet(float f)
        {
            if (f > Factor && _col != null)
            {
                Vector3 size = unitSize * f;
                Vector3 c = new Vector3(_motion.Position.x, _baseY + size.y * 0.5f, _motion.Position.z);
                if (BlockedByWorld(_col, c + Vector3.up * 0.02f, size * 0.5f - Vector3.one * 0.05f, _motion.Rotation)) return false;
            }
            Set(f);
            return true;
        }

        void Set(float f)
        {
            Factor = f;
            Vector3 size = unitSize * f;
            _motion.SetPose(new Vector3(_motion.Position.x, _baseY + size.y * 0.5f, _motion.Position.z), _motion.Rotation, size);
        }

        public override string Readout => $"Resize   {Factor:0.00}";
        public override object Capture() => Factor;
        public override void Restore(object state)
        {
            Factor = (float)state;
            Vector3 size = unitSize * Factor;
            _motion.Snap(new Vector3(_motion.Position.x, _baseY + size.y * 0.5f, _motion.Position.z), _motion.Rotation, size);
        }
    }
}
