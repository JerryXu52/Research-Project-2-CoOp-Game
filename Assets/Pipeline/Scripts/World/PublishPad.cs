using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The hand-off to the next department. It lights up once the deliverable is finished; the
    /// level is published when both artists stand on it.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PublishPad : MonoBehaviour
    {
        public Renderer pad;
        readonly HashSet<Avatar> _on = new HashSet<Avatar>();
        bool _ready;

        void Awake() => GetComponent<Collider>().isTrigger = true;
        void Start() => Paint();

        void OnTriggerEnter(Collider c) { var a = Of(c); if (a != null) { _on.Add(a); Try(); } }
        void OnTriggerExit(Collider c) { var a = Of(c); if (a != null) _on.Remove(a); }

        static Avatar Of(Collider c) => c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Avatar>() : null;

        void Update()
        {
            var s = Stage.Current;
            bool ready = s != null && s.DeliverableDone;
            if (ready != _ready) { _ready = ready; Paint(); }
            if (ready) Try();
        }

        void Try()
        {
            var s = Stage.Current;
            if (s != null && s.DeliverableDone && _on.Count >= s.Avatars.Length) s.Publish();
        }

        void Paint()
        {
            if (pad == null) return;
            var mpb = new MaterialPropertyBlock();
            pad.GetPropertyBlock(mpb);
            Color c = _ready ? Palette.AxisY : Palette.ClayDark;
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_EmissionColor", _ready ? c * 0.8f : Color.black);
            pad.SetPropertyBlock(mpb);
        }
    }
}
