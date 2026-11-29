using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Geometry that only exists in the shot while a lamp lights it. Lit: solid and shaded.
    /// Unlit: a wireframe ghost that artists fall through.
    /// </summary>
    public class LitSurface : MonoBehaviour
    {
        public Collider solidCollider;
        public Renderer surface;
        public Material litMaterial, darkMaterial;

        public bool Lit { get; private set; }

        void Start() => Set(Probe(), true);

        void FixedUpdate()
        {
            bool lit = Probe();
            if (lit != Lit) Set(lit, false);
        }

        bool Probe()
        {
            var b = solidCollider.bounds;
            // Artists never shadow the tiles they stand on; only sensors and the subject care about shadows.
            return StageLamp.AnyIlluminates(new Vector3(b.center.x, b.max.y + 0.1f, b.center.z), solidCollider, avatarsBlock: false);
        }

        void Set(bool lit, bool force)
        {
            Lit = lit;
            solidCollider.enabled = lit;
            if (surface != null) surface.sharedMaterial = lit ? litMaterial : darkMaterial;
        }
    }
}
