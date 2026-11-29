using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Base for kinematic moving geometry (doors, lifts, bridges, platforms). Moves via MovePosition/
    /// MoveRotation so it pushes players, and reports its velocity so players standing on it ride along.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public abstract class KinematicMover : Activatable
    {
        protected Rigidbody Rb { get; private set; }
        protected Vector3 StartPosition { get; private set; }
        protected Quaternion StartRotation { get; private set; }

        public Vector3 Velocity { get; private set; }
        public Vector3 AngularVelocity { get; private set; }

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            Rb.isKinematic = true;
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            StartPosition = transform.position;
            StartRotation = transform.rotation;
        }

        /// <summary>Compute this physics step's target pose.</summary>
        protected abstract void Step(float dt, out Vector3 position, out Quaternion rotation);

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Step(dt, out var pos, out var rot);

            Velocity = (pos - Rb.position) / dt;
            Quaternion delta = rot * Quaternion.Inverse(Rb.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            AngularVelocity = Mathf.Abs(angle) > 0.0001f && !float.IsInfinity(axis.x) && !float.IsNaN(axis.x)
                ? axis * (angle * Mathf.Deg2Rad / dt)
                : Vector3.zero;

            Rb.MovePosition(pos);
            Rb.MoveRotation(rot);
        }

        public Vector3 GetPointVelocity(Vector3 worldPoint) =>
            Velocity + Vector3.Cross(AngularVelocity, worldPoint - Rb.position);
    }
}
