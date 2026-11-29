using UnityEngine;

namespace Coop3D
{
    /// <summary>Platform (lily pad, log) that rides the surface of a <see cref="WaterVolume"/>.</summary>
    public class Floater : KinematicMover
    {
        public WaterVolume water;
        [Tooltip("Height of the platform's top above the water surface.")]
        public float freeboard = 0.15f;
        public float followSpeed = 3f;
        public float bobAmplitude = 0.03f;

        float _halfHeight;

        protected override void Awake()
        {
            base.Awake();
            _halfHeight = transform.lossyScale.y * 0.5f;
            requiredPower = 0;
        }

        protected override void Apply(bool active, bool instant) { }

        protected override void Step(float dt, out Vector3 position, out Quaternion rotation)
        {
            position = Rb.position;
            rotation = StartRotation;
            if (water == null) return;
            float bob = Mathf.Sin(Time.time * 1.7f + StartPosition.x + StartPosition.z) * bobAmplitude;
            float target = water.SurfaceY + freeboard - _halfHeight + bob;
            position.y = Mathf.MoveTowards(position.y, target, followSpeed * dt);
        }
    }
}
