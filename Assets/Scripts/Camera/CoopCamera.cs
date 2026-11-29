using UnityEngine;

namespace OutOfFrame
{
    /// <summary>
    /// Shared camera for local co-op: follows the players' midpoint and zooms out to fit both,
    /// up to <see cref="maxSize"/>. At max zoom, players can't walk further apart (Pico Park style leash).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CoopCamera : MonoBehaviour
    {
        [Tooltip("Leave empty to find every PlayerController in the scene.")]
        public PlayerController[] players;

        public Vector2 offset = new Vector2(0f, 1.5f);
        [Tooltip("Extra world-space room kept around the players.")]
        public Vector2 padding = new Vector2(3f, 2.5f);
        public float minSize = 5f;
        public float maxSize = 8f;
        public float smoothTime = 0.2f;

        [Header("Leash")]
        public bool keepPlayersOnScreen = true;
        [Tooltip("How far inside the screen edge players are stopped.")]
        public float edgeMargin = 0.6f;

        Camera _cam;
        Vector3 _vel;
        float _sizeVel;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            if (players == null || players.Length == 0)
                players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        }

        void Start()
        {
            if (TryGetFocus(out Vector2 center, out float size))
            {
                transform.position = new Vector3(center.x, center.y, transform.position.z);
                _cam.orthographicSize = size;
            }
        }

        bool TryGetFocus(out Vector2 center, out float size)
        {
            center = default;
            size = minSize;
            if (players == null || players.Length == 0) return false;

            Bounds b = new Bounds(players[0].transform.position, Vector3.zero);
            for (int i = 1; i < players.Length; i++) b.Encapsulate(players[i].transform.position);

            center = (Vector2)b.center + offset;
            float aspect = Mathf.Max(0.01f, _cam.aspect);
            float needH = b.extents.y + padding.y;
            float needW = (b.extents.x + padding.x) / aspect;
            size = Mathf.Clamp(Mathf.Max(needH, needW), minSize, maxSize);
            return true;
        }

        void LateUpdate()
        {
            if (!TryGetFocus(out Vector2 center, out float size)) return;
            var target = new Vector3(center.x, center.y, transform.position.z);
            transform.position = Vector3.SmoothDamp(transform.position, target, ref _vel, smoothTime);
            _cam.orthographicSize = Mathf.SmoothDamp(_cam.orthographicSize, size, ref _sizeVel, smoothTime);
        }

        void FixedUpdate()
        {
            if (!keepPlayersOnScreen || players == null || players.Length < 2) return;

            float minX = float.MaxValue, maxX = float.MinValue;
            foreach (var p in players)
            {
                float x = p.transform.position.x;
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
            }

            float mid = (minX + maxX) * 0.5f;
            float halfWidth = maxSize * _cam.aspect - edgeMargin;
            float left = mid - halfWidth, right = mid + halfWidth;

            foreach (var p in players)
            {
                var rb = p.GetComponent<Rigidbody2D>();
                Vector2 pos = rb.position;
                Vector2 v = rb.linearVelocity;
                if (pos.x < left && v.x < 0f) { pos.x = left; v.x = 0f; }
                else if (pos.x > right && v.x > 0f) { pos.x = right; v.x = 0f; }
                else continue;
                rb.position = pos;
                rb.linearVelocity = v;
            }
        }
    }
}
