using System.Collections.Generic;
using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// A body of water: a box from <see cref="bedY"/> up to the current surface. Stone sinks and walks
    /// along the bed; Sprout respawns on contact. When activated the surface rises to
    /// <see cref="raisedSurfaceY"/> (an underwater valve), lifting any <see cref="Floater"/>s.
    /// The object's X/Z scale is the water's footprint.
    /// </summary>
    public class WaterVolume : Activatable
    {
        public float bedY = -2f;
        public float surfaceY = -0.4f;
        public float raisedSurfaceY = -0.4f;
        public float riseSpeed = 0.8f;

        public float SurfaceY { get; private set; }

        static readonly List<WaterVolume> All = new List<WaterVolume>();
        float _targetY;

        void Awake()
        {
            SurfaceY = _targetY = surfaceY;
            Refresh();
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        protected override void Apply(bool active, bool instant)
        {
            _targetY = active ? raisedSurfaceY : surfaceY;
            if (instant) { SurfaceY = _targetY; Refresh(); }
        }

        void FixedUpdate()
        {
            if (Mathf.Approximately(SurfaceY, _targetY)) return;
            SurfaceY = Mathf.MoveTowards(SurfaceY, _targetY, riseSpeed * Time.fixedDeltaTime);
            Refresh();
        }

        void Refresh()
        {
            var t = transform;
            var s = t.localScale; s.y = Mathf.Max(0.01f, SurfaceY - bedY); t.localScale = s;
            var p = t.position; p.y = (SurfaceY + bedY) * 0.5f; t.position = p;
        }

        bool ContainsXZ(Vector3 point)
        {
            Vector3 c = transform.position, half = transform.lossyScale * 0.5f;
            return Mathf.Abs(point.x - c.x) <= half.x && Mathf.Abs(point.z - c.z) <= half.z;
        }

        /// <summary>Surface height of the water containing <paramref name="point"/> (if any).</summary>
        public static bool TryGetSurface(Vector3 point, out float surface)
        {
            foreach (var w in All)
            {
                if (!w.ContainsXZ(point) || point.y < w.bedY - 0.5f || point.y > w.SurfaceY + 0.5f) continue;
                surface = w.SurfaceY;
                return true;
            }
            surface = 0f;
            return false;
        }
    }
}
