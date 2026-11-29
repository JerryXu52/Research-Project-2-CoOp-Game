using UnityEngine;

namespace Coop3D
{
    static class TriggerUtil
    {
        public static PlayerController Player(Collider c) =>
            c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<PlayerController>() : null;
    }
}
