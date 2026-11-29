using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The film's render camera standing in the scene (not the player's view). Its frustum is drawn
    /// as lines so the artists can see what it frames.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class RenderCam : MonoBehaviour
    {
        public float aspect = 16f / 9f;
        public float drawDistance = 14f;
        public LineRenderer frustumLines;

        public Camera Cam { get; private set; }

        void Awake()
        {
            Cam = GetComponent<Camera>();
            Cam.enabled = false; // only used for maths and the gizmo, never renders to screen
            Cam.aspect = aspect;
        }

        /// <summary>Is a world point inside the frame (with a margin, 0..0.5 of the frame) and in front?</summary>
        public bool InFrame(Vector3 p, float margin = 0f)
        {
            Cam.aspect = aspect;
            Vector3 v = Cam.WorldToViewportPoint(p);
            return v.z > Cam.nearClipPlane && v.z < Cam.farClipPlane &&
                   v.x >= margin && v.x <= 1f - margin && v.y >= margin && v.y <= 1f - margin;
        }

        void LateUpdate()
        {
            if (frustumLines == null) return;
            Cam.aspect = aspect;
            var c = new Vector3[4];
            Cam.CalculateFrustumCorners(new Rect(0, 0, 1, 1), drawDistance, Camera.MonoOrStereoscopicEye.Mono, c);
            Vector3 o = transform.position;
            for (int i = 0; i < 4; i++) c[i] = transform.TransformPoint(c[i]);
            frustumLines.positionCount = 10;
            frustumLines.SetPositions(new[] { o, c[0], c[1], o, c[2], c[3], o, c[0], c[3], c[2] });
        }
    }
}
