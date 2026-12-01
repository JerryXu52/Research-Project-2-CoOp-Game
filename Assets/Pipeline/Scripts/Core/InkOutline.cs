using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// A flat ink outline around a piece of the set, drawn the same way as the characters' outlines:
    /// an inside-out copy of the mesh (front faces culled), a little larger than the object, in the
    /// poster's deepest plum. Lives on a child of the object it outlines.
    /// - Keeps a constant thickness in metres even while its object is scaled or extruded.
    /// - Hides whenever its object is hidden or shown as a see-through ghost (unlit tiles, framed
    ///   tiles outside the shot), so ghosts never look solid.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshRenderer))]
    public class InkOutline : MonoBehaviour
    {
        [Tooltip("Outline thickness in metres.")]
        public float thickness = 0.05f;
        public Renderer source;

        MeshRenderer _self;
        Vector3 _lastScale = new Vector3(float.NaN, 0, 0);

        void OnEnable()
        {
            _self = GetComponent<MeshRenderer>();
            if (source == null && transform.parent != null) source = transform.parent.GetComponent<Renderer>();
            Sync();
        }

        void LateUpdate() => Sync();

        void Sync()
        {
            if (source == null || _self == null) return;
            var m = source.sharedMaterial;
            bool solid = m != null && m.renderQueue < 2900;
            bool show = source.enabled && source.gameObject.activeInHierarchy && solid;
            if (_self.enabled != show) _self.enabled = show;
            if (!show) return;

            Vector3 ps = source.transform.lossyScale;
            if (ps == _lastScale) return;
            _lastScale = ps;
            // World size of the object along each local axis (primitive meshes aren't all 1 unit).
            var mf = source.GetComponent<MeshFilter>();
            Vector3 mesh = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.one;
            transform.localScale = new Vector3(Grow(ps.x * mesh.x), Grow(ps.y * mesh.y), Grow(ps.z * mesh.z));
        }

        float Grow(float size)
        {
            size = Mathf.Abs(size);
            return size < 1e-4f ? 1f : 1f + 2f * thickness / size;
        }
    }
}
