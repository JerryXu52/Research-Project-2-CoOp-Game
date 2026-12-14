using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// One shot of a level: a volume with its own camera angle and the spots where each artist is
    /// put back after a revert. Entering a later room autosaves.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Room : MonoBehaviour
    {
        public int order;
        public float yaw;
        public float pitch = 50f;
        public float minDistance = 11f;
        public float maxDistance = 22f;
        public Transform pollySpawn, rickSpawn;
        [Tooltip("How far apart the artists may be while both are in this room (horizontal metres). 0 = Avatar.maxSeparation (17 m).")]
        public float leash;

        public static readonly List<Room> All = new List<Room>();
        BoxCollider _box;

        public Bounds Bounds => _box.bounds;

        void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public Vector3 SpawnFor(Avatar a) =>
            (a.artist == Artist.Polly ? pollySpawn : rickSpawn) is Transform t && t != null ? t.position : Bounds.center;

        public static Room At(Vector3 p)
        {
            Room best = null;
            foreach (var r in All)
                if (r._box != null && r._box.bounds.Contains(p) && (best == null || r.order > best.order)) best = r;
            return best;
        }
    }
}
