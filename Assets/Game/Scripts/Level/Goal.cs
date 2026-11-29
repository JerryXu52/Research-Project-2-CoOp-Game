using System.Collections.Generic;
using UnityEngine;

namespace Coop3D
{
    /// <summary>Level exit: completes once every player is standing inside.</summary>
    [RequireComponent(typeof(Collider))]
    public class Goal : MonoBehaviour
    {
        readonly HashSet<PlayerController> _inside = new HashSet<PlayerController>();

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var p = TriggerUtil.Player(other);
            if (p == null || !_inside.Add(p)) return;
            var lm = LevelManager.Instance;
            if (lm != null && _inside.Count >= lm.PlayerCount) lm.CompleteLevel();
        }

        void OnTriggerExit(Collider other)
        {
            var p = TriggerUtil.Player(other);
            if (p != null) _inside.Remove(p);
        }
    }
}
