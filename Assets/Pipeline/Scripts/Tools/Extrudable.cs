using UnityEngine;

namespace Pipeline
{
    /// <summary>E: pull a column up (or push it down) from its fixed base.</summary>
    [RequireComponent(typeof(Motion))]
    public class Extrudable : Selectable
    {
        public float minHeight = 0.2f, maxHeight = 4f, rate = 1.6f;
        public float snap = 0.25f;

        Motion _motion;
        Collider _col;
        float _baseY, _start;
        public float Height { get; private set; }

        public override Op Operation => Op.Extrude;

        void Awake()
        {
            _motion = GetComponent<Motion>();
            _col = GetComponentInChildren<Collider>();
            Height = transform.localScale.y;
            _baseY = transform.position.y - Height * 0.5f;
        }

        public float Top => _baseY + Height;
        public override Vector3 Anchor => new Vector3(_motion.Position.x, Top, _motion.Position.z);

        protected override void OnBegin() => _start = Height;
        protected override void OnDrive(Vector2 stick, Vector3 worldDir, float dt)
        {
            if (Mathf.Abs(stick.y) < 0.1f) return;
            TrySet(Mathf.Clamp(Height + stick.y * rate * dt, minHeight, maxHeight));
        }
        protected override void OnConfirm()
        {
            if (snap > 0f) TrySet(Mathf.Clamp(Mathf.Round(Height / snap) * snap, minHeight, maxHeight));
        }
        protected override void OnCancel() => Set(_start);

        public bool TrySet(float h)
        {
            if (h > Height && _col != null)
            {
                Vector3 s = _motion.Scale;
                Vector3 c = new Vector3(_motion.Position.x, _baseY + h * 0.5f + 0.02f, _motion.Position.z);
                if (BlockedByWorld(_col, c, new Vector3(s.x, h, s.z) * 0.5f - Vector3.one * 0.05f, _motion.Rotation)) return false;
            }
            Set(h);
            return true;
        }

        void Set(float h)
        {
            Height = h;
            Vector3 s = _motion.Scale;
            _motion.SetPose(new Vector3(_motion.Position.x, _baseY + h * 0.5f, _motion.Position.z), _motion.Rotation, new Vector3(s.x, h, s.z));
        }

        public override string Readout => $"Extrude   {Height:0.00} m";
        public override object Capture() => Height;
        public override void Restore(object state)
        {
            Height = (float)state;
            Vector3 s = _motion.Scale;
            _motion.Snap(new Vector3(_motion.Position.x, _baseY + Height * 0.5f, _motion.Position.z), _motion.Rotation, new Vector3(s.x, Height, s.z));
        }
    }
}
