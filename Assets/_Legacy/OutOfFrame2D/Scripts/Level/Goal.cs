using System.Collections.Generic;
using UnityEngine;

namespace OutOfFrame
{
    /// <summary>Level exit: completes the level once every player is inside the trigger.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Goal : MonoBehaviour
    {
        readonly HashSet<PlayerController> _inside = new HashSet<PlayerController>();
        int _playerCount;

        void Reset() => GetComponent<Collider2D>().isTrigger = true;

        void Start() => _playerCount = FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length;

        void OnTriggerEnter2D(Collider2D other)
        {
            var p = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<PlayerController>() : null;
            if (p == null || !_inside.Add(p)) return;
            if (_playerCount > 0 && _inside.Count >= _playerCount) LevelManager.Instance?.CompleteLevel();
        }

        void OnTriggerExit2D(Collider2D other)
        {
            var p = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<PlayerController>() : null;
            if (p != null) _inside.Remove(p);
        }
    }
}
