using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Geometry that only exists while the render would include it: inside the clip range, or
    /// inside the render camera's frame. Outside, it's culled: a ghost artists fall through.
    /// </summary>
    public class FramedSurface : MonoBehaviour
    {
        public ClipWindow clip;
        public RenderCam frame;
        public Collider solidCollider;
        public Renderer surface;
        public Material inMaterial, outMaterial;

        public bool Rendered { get; private set; }

        void Start() => Set(Probe());

        void FixedUpdate()
        {
            bool r = Probe();
            if (r != Rendered) Set(r);
        }

        bool Probe()
        {
            Vector3 c = solidCollider.bounds.center;
            if (clip != null && !clip.Contains(c.z)) return false;
            if (frame != null && !frame.InFrame(new Vector3(c.x, solidCollider.bounds.max.y, c.z))) return false;
            return true;
        }

        void Set(bool r)
        {
            Rendered = r;
            solidCollider.enabled = r;
            if (surface != null) surface.sharedMaterial = r ? inMaterial : outMaterial;
        }
    }
}
