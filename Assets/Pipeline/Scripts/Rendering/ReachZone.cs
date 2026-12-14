using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>A checkpoint: done once both artists have reached it (not necessarily at the same time).</summary>
    [RequireComponent(typeof(Collider))]
    public class ReachZone : MonoBehaviour, IDeliverable, IDebugSkippable
    {
        public string label = "Test render";
        readonly HashSet<Avatar> _in = new HashSet<Avatar>();

        public string Label => label;
        public bool Done { get; private set; }

        void Awake() => GetComponent<Collider>().isTrigger = true;

        /// <summary>Debug (Shift+J): counts as passed.</summary>
        public void DebugComplete()
        {
            if (Done) return;
            Done = true;
            Stage.Current?.Report($"{label} passed");
        }

        void OnTriggerEnter(Collider c)
        {
            var a = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Avatar>() : null;
            if (a == null || Done) return;
            _in.Add(a);
            if (Stage.Current != null && _in.Count >= Stage.Current.Avatars.Length)
            {
                Done = true;
                Stage.Current.Report($"{label} passed");
                Sfx.Play(Sfx.Cue.Snap);
                Fx.Snap(a.Feet + Vector3.up * 0.3f);
            }
        }

    }
}
