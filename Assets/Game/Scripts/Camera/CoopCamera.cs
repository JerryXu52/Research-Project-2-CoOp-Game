using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Shared 3/4-view camera for two local players: frames their midpoint from a fixed angle and
    /// pulls back as they spread apart. Players can't steer further apart than <see cref="maxSeparation"/>.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CoopCamera : MonoBehaviour
    {
        [Tooltip("Leave empty to find every PlayerController in the scene.")]
        public PlayerController[] players;

        [Header("Framing")]
        public float pitch = 50f;
        public float yaw = 0f;
        public float baseDistance = 13f;
        [Tooltip("Extra distance per unit of player separation.")]
        public float spreadFactor = 0.8f;
        public float minDistance = 11f;
        public float maxDistance = 24f;
        public Vector3 focusOffset = new Vector3(0f, 0.5f, 1.5f);
        public float smoothTime = 0.25f;

        [Header("Leash")]
        [Tooltip("Players can't steer further apart than this (keeps both on screen).")]
        public float maxSeparation = 16f;

        Vector3 _vel;

        void Awake()
        {
            if (players == null || players.Length == 0)
                players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            if (players.Length == 2)
            {
                players[0].leashPartner = players[1];
                players[1].leashPartner = players[0];
                players[0].leashDistance = players[1].leashDistance = maxSeparation;
            }
        }

        void Start()
        {
            if (TryGetTarget(out var pos, out var rot)) transform.SetPositionAndRotation(pos, rot);
        }

        bool TryGetTarget(out Vector3 pos, out Quaternion rot)
        {
            pos = default; rot = Quaternion.Euler(pitch, yaw, 0f);
            if (players == null || players.Length == 0) return false;

            Vector3 mid = Vector3.zero;
            foreach (var p in players) mid += p.transform.position;
            mid /= players.Length;

            float spread = players.Length > 1 ? Vector3.Distance(players[0].transform.position, players[1].transform.position) : 0f;
            float dist = Mathf.Clamp(baseDistance + spread * spreadFactor, minDistance, maxDistance);
            Vector3 focus = mid + Quaternion.Euler(0f, yaw, 0f) * focusOffset;
            pos = focus - rot * Vector3.forward * dist;
            return true;
        }

        void LateUpdate()
        {
            if (!TryGetTarget(out var pos, out var rot)) return;
            transform.position = Vector3.SmoothDamp(transform.position, pos, ref _vel, smoothTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }
    }
}
