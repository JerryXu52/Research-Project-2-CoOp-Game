using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Geometry that is solid only while active. When inactive its colliders turn off and it shows
    /// a see-through "ghost" material, so players can tell where it will appear.
    /// </summary>
    public class PoweredToggle : Activatable
    {
        public Material solidMaterial;
        public Material ghostMaterial;

        Collider[] _colliders;
        Renderer[] _renderers;

        void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
        }

        protected override void Apply(bool active, bool instant)
        {
            foreach (var c in _colliders) c.enabled = active;
            foreach (var r in _renderers)
            {
                var m = active ? solidMaterial : ghostMaterial;
                if (m != null) r.sharedMaterial = m;
            }
        }
    }
}
