using UnityEngine;

namespace Coop3D
{
    /// <summary>Falling into this sends players back to the current room's spawn.</summary>
    [RequireComponent(typeof(Collider))]
    public class KillZone : MonoBehaviour
    {
        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var p = TriggerUtil.Player(other);
            if (p != null) LevelManager.Instance?.RespawnPlayer(p);
        }
    }
}
