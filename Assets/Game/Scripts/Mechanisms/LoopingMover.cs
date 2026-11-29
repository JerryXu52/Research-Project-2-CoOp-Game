using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Ping-pongs between its placed position and <see cref="offset"/>, pausing at each end.
    /// With requiredPower 0 it always runs; otherwise it only runs while powered (and stops where it is).
    /// </summary>
    public class LoopingMover : KinematicMover
    {
        public Vector3 offset = new Vector3(0f, 0f, 6f);
        public float travelTime = 2.5f;
        public float pauseTime = 0.8f;

        float _clock;

        protected override void Apply(bool active, bool instant) { }

        protected override void Step(float dt, out Vector3 position, out Quaternion rotation)
        {
            if (IsActive) _clock += dt;
            float cycle = 2f * (travelTime + pauseTime);
            float c = Mathf.Repeat(_clock, cycle);
            float s;
            if (c < pauseTime) s = 0f;
            else if (c < pauseTime + travelTime) s = (c - pauseTime) / travelTime;
            else if (c < 2f * pauseTime + travelTime) s = 1f;
            else s = 1f - (c - 2f * pauseTime - travelTime) / travelTime;

            position = StartPosition + offset * Mathf.SmoothStep(0f, 1f, s);
            rotation = StartRotation;
        }
    }
}
