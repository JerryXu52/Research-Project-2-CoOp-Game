using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Fixed high-angle camera that frames one diorama room at a time. Each <see cref="Room"/> defines
    /// its own angle and distance. The camera partly tracks the players inside the room and glides
    /// smoothly to the next room's framing when the players' midpoint crosses into it.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CoopCamera : MonoBehaviour
    {
        [Tooltip("Leave empty to find every PlayerController in the scene.")]
        public PlayerController[] players;
        public float smoothTime = 0.45f;
        [Tooltip("Players can't steer further apart than this.")]
        public float maxSeparation = 14f;

        [Header("Fallback framing (no room)")]
        public float pitch = 55f;
        public float yaw = 0f;
        public float distance = 16f;

        public Room CurrentRoom { get; private set; }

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
            Target(out var pos, out var rot);
            transform.SetPositionAndRotation(pos, rot);
        }

        Vector3 Midpoint()
        {
            Vector3 mid = Vector3.zero;
            if (players == null || players.Length == 0) return transform.position;
            foreach (var p in players) mid += p.transform.position;
            return mid / players.Length;
        }

        void Target(out Vector3 pos, out Quaternion rot)
        {
            Vector3 mid = Midpoint();
            var room = Room.At(mid) ?? CurrentRoom;
            if (room != CurrentRoom)
            {
                CurrentRoom = room;
                if (room != null && LevelManager.Instance != null) LevelManager.Instance.EnterRoom(room);
            }

            if (room != null)
            {
                Vector3 focus = Vector3.Lerp(room.FocusPoint, mid, room.tracking);
                rot = Quaternion.Euler(room.pitch, room.yaw, 0f);
                pos = focus - rot * Vector3.forward * room.distance;
            }
            else
            {
                rot = Quaternion.Euler(pitch, yaw, 0f);
                pos = mid - rot * Vector3.forward * distance;
            }
        }

        void LateUpdate()
        {
            Target(out var pos, out var rot);
            transform.position = Vector3.SmoothDamp(transform.position, pos, ref _vel, smoothTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-4f * Time.deltaTime));
        }
    }
}
