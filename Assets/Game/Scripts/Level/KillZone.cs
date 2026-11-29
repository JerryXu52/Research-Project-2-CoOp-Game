using UnityEngine;

namespace Coop3D
{
    /// <summary>Falling into this sends players to the last checkpoint and crates back to their start.</summary>
    [RequireComponent(typeof(Collider))]
    public class KillZone : MonoBehaviour
    {
        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var p = TriggerUtil.Player(other);
            if (p != null) { LevelManager.Instance?.RespawnPlayer(p); return; }
            var crate = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<Crate>() : null;
            if (crate != null) crate.ResetToStart();
        }
    }
}
