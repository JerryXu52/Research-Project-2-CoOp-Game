using UnityEngine;

namespace Pipeline
{
    /// <summary>Below the scene: whoever falls in is reverted to the room's autosave position.</summary>
    [RequireComponent(typeof(Collider))]
    public class Void : MonoBehaviour
    {
        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider c)
        {
            var a = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Avatar>() : null;
            if (a != null && Stage.Current != null) Stage.Current.RevertAvatar(a);
        }
    }
}
