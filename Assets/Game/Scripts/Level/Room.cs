using System.Collections.Generic;
using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// One self-contained diorama room. Its BoxCollider (trigger) marks the room volume. The camera
    /// frames the room from (pitch, yaw, distance), and entering a room makes it the respawn point.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Room : MonoBehaviour
    {
        public float pitch = 55f;
        public float yaw = 0f;
        public float distance = 18f;
        [Tooltip("0 = camera locked on the room centre, 1 = fully follows the players.")]
        [Range(0f, 1f)] public float tracking = 0.35f;
        public Vector3 focusOffset = Vector3.zero;
        [Tooltip("Where players respawn while in this room.")]
        public Transform spawn;

        static readonly List<Room> All = new List<Room>();
        BoxCollider _box;

        public Vector3 FocusPoint => _box.bounds.center + focusOffset;
        public Bounds Bounds => _box.bounds;

        void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static Room At(Vector3 point)
        {
            foreach (var r in All)
                if (r._box != null && r._box.bounds.Contains(point)) return r;
            return null;
        }
    }
}
