using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Trigger volume in front of a climbable surface (a grown vine). Players pushing toward the
    /// wall inside the volume climb up. Its top should sit about a metre above the ledge so
    /// climbers come out standing on it.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Climbable : MonoBehaviour
    {
        [Tooltip("World-space direction pointing out of the wall, toward the climber.")]
        public Vector3 outward = Vector3.back;

        Collider _col;
        public Vector3 Outward => outward.normalized;
        public bool IsClimbable => isActiveAndEnabled && _col != null && _col.enabled;

        void Awake()
        {
            _col = GetComponent<Collider>();
            _col.isTrigger = true;
        }
    }
}
