using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Moves an object that players can stand on. Tools and animation set a target pose (position,
    /// rotation, scale); Motion applies it in the physics step and remembers the previous pose, so
    /// any point on the object knows how fast it is moving. Avatars use that to ride along when the
    /// object is grabbed, scaled, extruded, rotated or played back.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(Rigidbody))]
    public class Motion : MonoBehaviour
    {
        [Tooltip("Optional parent (e.g. the previous bone in a chain). This object then keeps its pose relative to it.")]
        public Motion follow;

        public Rigidbody Body { get; private set; }
        public Vector3 LocalPosition { get; private set; }
        public Quaternion LocalRotation { get; private set; }

        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }
        public Vector3 Scale { get; private set; }

        Matrix4x4 _prev, _now;
        float _dt = 0.02f;

        static readonly Dictionary<Collider, Motion> Cache = new Dictionary<Collider, Motion>();

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.isKinematic = true;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Position = transform.position;
            Rotation = transform.rotation;
            Scale = transform.localScale;
            _prev = _now = Matrix4x4.TRS(Position, Rotation, Scale);
            if (follow != null)
            {
                LocalPosition = Quaternion.Inverse(follow.transform.rotation) * (Position - follow.transform.position);
                LocalRotation = Quaternion.Inverse(follow.transform.rotation) * Rotation;
            }
        }

        /// <summary>Pose relative to <see cref="follow"/> (bones in a chain).</summary>
        public void SetLocalRotation(Quaternion local) => LocalRotation = local;

        public void SetPose(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            Position = position;
            Rotation = rotation;
            Scale = scale;
        }

        public void SetPosition(Vector3 p) => Position = p;

        /// <summary>Jumps straight to a pose with no velocity (undo, reverts).</summary>
        public void Snap(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            SetPose(position, rotation, scale);
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = scale;
            Body.position = position;
            Body.rotation = rotation;
            _prev = _now = Matrix4x4.TRS(position, rotation, scale);
        }

        /// <summary>Re-applies a following object's pose right away (after its parent was snapped).</summary>
        public void SnapToFollow()
        {
            if (follow == null) return;
            Snap(follow.Position + follow.Rotation * LocalPosition, follow.Rotation * LocalRotation, Scale);
        }

        void FixedUpdate()
        {
            _dt = Time.fixedDeltaTime;
            if (follow != null)
            {
                Position = follow.Position + follow.Rotation * LocalPosition;
                Rotation = follow.Rotation * LocalRotation;
            }
            _prev = _now;
            _now = Matrix4x4.TRS(Position, Rotation, Scale);
            if (transform.localScale != Scale) transform.localScale = Scale;
            Body.MovePosition(Position);
            Body.MoveRotation(Rotation);
        }

        /// <summary>Velocity of a world point that is attached to this object.</summary>
        public Vector3 VelocityAt(Vector3 worldPoint)
        {
            Vector3 local = _prev.inverse.MultiplyPoint3x4(worldPoint);
            Vector3 next = _now.MultiplyPoint3x4(local);
            return (next - worldPoint) / Mathf.Max(0.0001f, _dt);
        }

        public static Vector3 PointVelocity(Collider c, Vector3 point)
        {
            if (c == null) return Vector3.zero;
            if (!Cache.TryGetValue(c, out var m))
            {
                m = c.GetComponentInParent<Motion>();
                Cache[c] = m;
            }
            return m != null && m.isActiveAndEnabled ? m.VelocityAt(point) : Vector3.zero;
        }

        void OnDestroy() => Cache.Clear();
    }
}
