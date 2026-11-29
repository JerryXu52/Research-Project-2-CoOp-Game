using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Moves between its placed pose and an "open" pose (offset + rotation) while active.
    /// Use for gates, rising bridges, lifts and rotating bridges.
    /// </summary>
    public class PoweredMover : KinematicMover
    {
        [Tooltip("World-space offset of the open pose.")]
        public Vector3 openOffset = new Vector3(0f, 3f, 0f);
        [Tooltip("World-space rotation (degrees) applied in the open pose.")]
        public Vector3 openEuler = Vector3.zero;
        [Tooltip("Seconds to go fully open or closed.")]
        public float duration = 1f;

        float _t, _target;

        protected override void Apply(bool active, bool instant)
        {
            _target = active ? 1f : 0f;
            if (instant) _t = _target;
        }

        protected override void Step(float dt, out Vector3 position, out Quaternion rotation)
        {
            _t = Mathf.MoveTowards(_t, _target, dt / Mathf.Max(0.01f, duration));
            float s = Mathf.SmoothStep(0f, 1f, _t);
            position = StartPosition + openOffset * s;
            rotation = Quaternion.Euler(openEuler * s) * StartRotation;
        }
    }
}
