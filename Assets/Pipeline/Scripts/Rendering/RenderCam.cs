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

        /// <summary>
        /// Renders what this camera sees into a picture (the final frame for the end card). Artists
        /// that never render (Rick, an armature) and the frustum lines are hidden for the shot, as in a
        /// real render. The camera goes back to maths-only afterwards.
        /// </summary>
        public Texture2D Snapshot(int width = 960, int height = 540)
        {
            var hidden = new System.Collections.Generic.List<Renderer>();
            var stage = Stage.Current;
            if (stage != null)
                foreach (var a in stage.Avatars)
                    if (!a.Rendered)
                        foreach (var r in a.GetComponentsInChildren<Renderer>())
                            if (r.enabled) { r.enabled = false; hidden.Add(r); }
            // Frustum lines (this camera's and every other film camera's) are viewport gizmos, not set.
            foreach (var line in FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
                if (line.enabled) { line.enabled = false; hidden.Add(line); }
            // The camera sits inside its own body; the body's inverted-hull ink outline would cover the lens.
            Vector3 eye = transform.position;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || hidden.Contains(r)) continue;
                var b = r.bounds;
                b.Expand(0.4f);
                if (b.Contains(eye)) { r.enabled = false; hidden.Add(r); }
            }

            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var oldTarget = Cam.targetTexture;
            var oldActive = RenderTexture.active;
            Cam.aspect = aspect;
            Cam.targetTexture = rt;
            try
            {
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(Cam, request))
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(Cam, request);
                else Cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                return tex;
            }
            finally
            {
                Cam.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(rt);
                Cam.enabled = false;
                foreach (var r in hidden) if (r != null) r.enabled = true;
            }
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
