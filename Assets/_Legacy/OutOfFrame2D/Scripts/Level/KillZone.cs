using UnityEngine;

namespace OutOfFrame
{
    /// <summary>Trigger (e.g. below the level) that sends a player back to their spawn point.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class KillZone : MonoBehaviour
    {
        void Reset() => GetComponent<Collider2D>().isTrigger = true;

        void OnTriggerEnter2D(Collider2D other)
        {
            var p = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<PlayerController>() : null;
            if (p != null) p.Respawn();
        }
    }
}
