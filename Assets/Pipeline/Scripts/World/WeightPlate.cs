using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// A vertex-pin plate: only a real mesh has the weight to press it, so it reacts to Polly and to
    /// heavy objects, never to Rick (an armature weighs nothing).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WeightPlate : MonoBehaviour
    {
        public Powered[] targets;
        public Renderer plate;

        readonly HashSet<Collider> _on = new HashSet<Collider>();
        public bool Pressed { get; private set; }

        void Awake() => GetComponent<Collider>().isTrigger = true;
        void Start() => Paint();

        bool Heavy(Collider c)
        {
            var rb = c.attachedRigidbody;
            if (rb == null) return false;
            var a = rb.GetComponent<Avatar>();
            if (a != null) return a.Heavy;
            return rb.GetComponent<Grabbable>() != null;
        }

        void OnTriggerEnter(Collider c) { if (Heavy(c)) { _on.Add(c); Refresh(); } }
        void OnTriggerExit(Collider c) { if (_on.Remove(c)) Refresh(); }

        void Refresh()
        {
            _on.RemoveWhere(c => c == null || !c.gameObject.activeInHierarchy);
            bool p = _on.Count > 0;
            if (p == Pressed) return;
            Pressed = p;
            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(p);
            Paint();
        }

        void Paint()
        {
            if (plate == null) return;
            var mpb = new MaterialPropertyBlock();
            plate.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", Pressed ? Palette.PollyBright : Palette.Polly * 0.6f);
            plate.SetPropertyBlock(mpb);
        }
    }
}
