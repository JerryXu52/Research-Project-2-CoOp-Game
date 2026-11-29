using UnityEngine;

namespace Coop3D
{
    /// <summary>Colour-coded barrier: solid for everything except the matching player.</summary>
    [RequireComponent(typeof(Collider))]
    public class PlayerGate : MonoBehaviour
    {
        [Tooltip("0 = player 1 may pass, 1 = player 2 may pass.")]
        public int passPlayer;

        void Start()
        {
            var gate = GetComponent<Collider>();
            foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                Physics.IgnoreCollision(gate, p.Collider, p.playerIndex == passPlayer);
        }
    }
}
