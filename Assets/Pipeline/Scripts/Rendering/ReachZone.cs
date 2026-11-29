using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>A test-render checkpoint: done once both artists have reached it.</summary>
    [RequireComponent(typeof(Collider))]
    public class ReachZone : MonoBehaviour, IDeliverable
    {
        public string label = "Test render";
        readonly HashSet<Avatar> _in = new HashSet<Avatar>();

        public string Label => label;
        public bool Done { get; private set; }

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider c)
        {
            var a = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Avatar>() : null;
            if (a == null || Done) return;
            _in.Add(a);
            if (Stage.Current != null && _in.Count >= Stage.Current.Avatars.Length)
            {
                Done = true;
                Stage.Current.Report($"{label} passed");
            }
        }

        void OnTriggerExit(Collider c)
        {
            var a = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Avatar>() : null;
            if (a != null && !Done) _in.Remove(a);
        }
    }
}
