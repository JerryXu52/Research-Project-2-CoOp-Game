using System.Collections.Generic;
using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Trigger plate that powers its targets while enough bodies stand on it. A heavy plate only
    /// reacts to Stone (or a push block). Cables (LineRenderers) to its targets light up while
    /// pressed, so players can read what a plate does without any UI.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PressurePlate : MonoBehaviour
    {
        public Activatable[] targets;
        [Tooltip("Heavy plates only react to Stone and push blocks.")]
        public bool heavy;
        public bool acceptBlocks = true;
        public int requiredBodies = 1;

        [Header("Feedback")]
        public Renderer plateRenderer;
        public LineRenderer[] cables;
        public Color idleColor = new Color(0.95f, 0.8f, 0.25f);
        public Color pressedColor = new Color(0.5f, 1f, 0.45f);
        public float pressDepth = 0.06f;

        public bool IsPressed { get; private set; }

        readonly Dictionary<Rigidbody, int> _bodies = new Dictionary<Rigidbody, int>();
        MaterialPropertyBlock _mpb;
        Vector3 _plateRest;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (plateRenderer != null) _plateRest = plateRenderer.transform.localPosition;
        }

        void Start() => UpdateFeedback();

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (!Accepts(rb)) return;
            _bodies.TryGetValue(rb, out int n);
            _bodies[rb] = n + 1;
            Refresh();
        }

        void OnTriggerExit(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null || !_bodies.TryGetValue(rb, out int n)) return;
            if (n <= 1) _bodies.Remove(rb); else _bodies[rb] = n - 1;
            Refresh();
        }

        bool Accepts(Rigidbody rb)
        {
            if (rb == null) return false;
            var player = rb.GetComponent<PlayerController>();
            if (player != null) return !heavy || player.character == PlayerController.Character.Stone;
            return acceptBlocks && rb.GetComponent<PushBlock>() != null;
        }

        void Refresh()
        {
            bool pressed = _bodies.Count >= requiredBodies;
            if (pressed == IsPressed) return;
            IsPressed = pressed;
            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(pressed);
            UpdateFeedback();
        }

        void UpdateFeedback()
        {
            Color c = IsPressed ? pressedColor : idleColor;
            if (plateRenderer != null)
            {
                _mpb ??= new MaterialPropertyBlock();
                plateRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColor, c);
                plateRenderer.SetPropertyBlock(_mpb);
                plateRenderer.transform.localPosition = _plateRest + (IsPressed ? Vector3.down * pressDepth : Vector3.zero);
            }
            if (cables != null)
            {
                Color cable = IsPressed ? c : c * 0.45f;
                cable.a = 1f;
                foreach (var l in cables)
                    if (l != null) { l.startColor = cable; l.endColor = cable; }
            }
        }
    }
}
