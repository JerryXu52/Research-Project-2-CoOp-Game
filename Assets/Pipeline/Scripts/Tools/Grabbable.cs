using UnityEngine;

namespace Pipeline
{
    /// <summary>G: move along the allowed world axes inside a box, snapping to a grid on confirm.</summary>
    [RequireComponent(typeof(Motion))]
    public class Grabbable : Selectable
    {
        public bool axisX = true, axisY, axisZ = true;
        public Vector3 boundsMin = new Vector3(-50, -50, -50);
        public Vector3 boundsMax = new Vector3(50, 50, 50);
        public float speed = 3.5f;
        public float snap = 0.5f;

        protected Motion Motion;
        Collider _col;
        Vector3 _start;

        public override Op Operation => Op.Grab;
        public Vector3 Position => Motion.Position;

        protected virtual void Awake()
        {
            Motion = GetComponent<Motion>();
            _col = GetComponentInChildren<Collider>();
        }

        protected override void OnBegin() => _start = Motion.Position;

        protected override void OnDrive(Vector2 stick, Vector3 worldDir, float dt)
        {
            Vector3 d;
            if (axisY && !axisX && !axisZ) d = new Vector3(0, stick.y, 0);
            else if (axisY) d = new Vector3(axisX ? stick.x : 0, stick.y, axisZ ? stick.x : 0);
            else d = new Vector3(axisX ? worldDir.x : 0, 0, axisZ ? worldDir.z : 0);
            if (d.sqrMagnitude < 0.0001f) return;
            TryMoveTo(Clamp(Motion.Position + d * speed * dt));
        }

        protected override void OnConfirm()
        {
            if (snap <= 0f) return;
            Vector3 p = Motion.Position;
            Vector3 s = new Vector3(
                axisX ? Mathf.Round(p.x / snap) * snap : p.x,
                axisY ? Mathf.Round(p.y / snap) * snap : p.y,
                axisZ ? Mathf.Round(p.z / snap) * snap : p.z);
            TryMoveTo(Clamp(s));
        }

        protected override void OnCancel() => Motion.SetPosition(_start);

        public bool TryMoveTo(Vector3 p)
        {
            Vector3 delta = p - Motion.Position;
            if (delta.sqrMagnitude < 1e-8f) return true;
            if (_col != null)
            {
                Bounds b = _col.bounds;
                Vector3 half = b.extents - Vector3.one * 0.03f;
                if (BlockedByWorld(_col, b.center + delta, half, Quaternion.identity)) return false;
            }
            Motion.SetPosition(p);
            return true;
        }

        public void ForcePosition(Vector3 p) => Motion.SetPosition(p);

        Vector3 Clamp(Vector3 p) => Vector3.Max(boundsMin, Vector3.Min(boundsMax, p));

        public override string Readout
        {
            get
            {
                Vector3 d = Motion.Position - _start;
                string s = "Move";
                if (axisX) s += $"   X {d.x:+0.00;-0.00}";
                if (axisY) s += $"   Z {d.y:+0.00;-0.00}"; // Blender is Z-up
                if (axisZ) s += $"   Y {d.z:+0.00;-0.00}";
                return s;
            }
        }

        public override object Capture() => Motion.Position;
        public override void Restore(object state)
        {
            var p = (Vector3)state;
            Motion.Snap(p, Motion.Rotation, Motion.Scale);
        }
    }
}
