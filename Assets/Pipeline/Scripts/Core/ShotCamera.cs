using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The co-op viewport camera.
    /// - Frames everything that matters: both artists and any object being operated.
    /// - Zooms to fit them (between the room's min and max distance) instead of a fixed distance.
    /// - Looks slightly ahead of where the artists are moving.
    /// - Keeps its focus inside the current room, so the shot never drifts into empty space.
    /// - Each room has its own angle; angle, focus and zoom are all critically damped, so room changes
    ///   are a single smooth move with no snapping or overshoot.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ShotCamera : MonoBehaviour
    {
        public float focusTime = 0.35f;
        public float zoomTime = 0.6f;
        public float angleTime = 0.7f;
        public float lookAhead = 0.35f;
        public float margin = 2.2f;

        Camera _cam;
        Vector3 _focus, _focusVel;
        float _dist, _distVel, _yaw, _yawVel, _pitch, _pitchVel;
        readonly List<Vector3> _points = new List<Vector3>();

        void Awake() => _cam = GetComponent<Camera>();

        void Start()
        {
            Compute(out _focus, out _dist, out _yaw, out _pitch);
            Place();
        }

        void LateUpdate()
        {
            if (Stage.Current == null) return;
            Compute(out var focus, out var dist, out var yaw, out var pitch);
            float dt = Time.deltaTime;
            _focus = Vector3.SmoothDamp(_focus, focus, ref _focusVel, focusTime, Mathf.Infinity, dt);
            _dist = Mathf.SmoothDamp(_dist, dist, ref _distVel, zoomTime, Mathf.Infinity, dt);
            _yaw = Mathf.SmoothDampAngle(_yaw, yaw, ref _yawVel, angleTime, Mathf.Infinity, dt);
            _pitch = Mathf.SmoothDampAngle(_pitch, pitch, ref _pitchVel, angleTime, Mathf.Infinity, dt);
            Place();
        }

        void Place()
        {
            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.SetPositionAndRotation(_focus - rot * Vector3.forward * _dist, rot);
        }

        void Compute(out Vector3 focus, out float dist, out float yaw, out float pitch)
        {
            var stage = Stage.Current;
            _points.Clear();
            Vector3 vel = Vector3.zero;
            if (stage != null)
                foreach (var a in stage.Avatars)
                {
                    _points.Add(a.transform.position);
                    vel += a.Body != null ? a.Body.linearVelocity : Vector3.zero;
                    var belt = a.GetComponent<ToolBelt>();
                    if (belt != null && belt.Active != null) _points.Add(belt.Active.Anchor);
                }
            if (_points.Count == 0) _points.Add(transform.position + transform.forward * 10f);

            Vector3 mid = Vector3.zero;
            foreach (var p in _points) mid += p;
            mid /= _points.Count;
            if (stage != null && stage.Avatars.Length > 0) vel /= stage.Avatars.Length;
            vel.y = 0f;

            var room = stage != null ? Room.At(stage.Midpoint()) ?? stage.CurrentRoom : null;
            yaw = room != null ? room.yaw : 0f;
            pitch = room != null ? room.pitch : 50f;
            float minD = room != null ? room.minDistance : 12f;
            float maxD = room != null ? room.maxDistance : 22f;

            focus = mid + vel * lookAhead;
            if (room != null)
            {
                Bounds b = room.Bounds;
                b.Expand(-2f);
                focus.x = Mathf.Clamp(focus.x, b.min.x, Mathf.Max(b.min.x, b.max.x));
                focus.z = Mathf.Clamp(focus.z, b.min.z, Mathf.Max(b.min.z, b.max.z));
            }

            // Distance that fits every point inside the view, with a margin.
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up;
            float halfV = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfH = halfV * _cam.aspect;
            float need = 0f;
            foreach (var p in _points)
            {
                Vector3 d = p - focus;
                need = Mathf.Max(need, (Mathf.Abs(Vector3.Dot(d, right)) + margin) / halfH);
                need = Mathf.Max(need, (Mathf.Abs(Vector3.Dot(d, up)) + margin) / halfV);
            }
            dist = Mathf.Clamp(need, minD, maxD);
        }
    }
}
