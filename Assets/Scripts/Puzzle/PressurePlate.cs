using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace OutOfFrame
{
    /// <summary>
    /// Trigger plate that powers its targets while enough bodies stand on it.
    /// Needs a trigger Collider2D sitting just above the plate's surface.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PressurePlate : MonoBehaviour
    {
        public Activatable[] targets;
        [Tooltip("How many separate bodies (players, crates) must be on the plate.")]
        public int requiredBodies = 1;
        public bool playersOnly = true;

        [Header("Visual")]
        public SpriteRenderer plateSprite;
        public Color idleColor = new Color(0.95f, 0.8f, 0.25f);
        public Color pressedColor = new Color(0.45f, 0.95f, 0.4f);

        public UnityEvent onPressed;
        public UnityEvent onReleased;

        public bool IsPressed { get; private set; }

        readonly Dictionary<Rigidbody2D, int> _bodies = new Dictionary<Rigidbody2D, int>();

        void Reset() => GetComponent<Collider2D>().isTrigger = true;

        void Start() => UpdateVisual();

        void OnTriggerEnter2D(Collider2D other)
        {
            var rb = other.attachedRigidbody;
            if (!Counts(rb)) return;
            _bodies.TryGetValue(rb, out int n);
            _bodies[rb] = n + 1;
            Refresh();
        }

        void OnTriggerExit2D(Collider2D other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null || !_bodies.TryGetValue(rb, out int n)) return;
            if (n <= 1) _bodies.Remove(rb); else _bodies[rb] = n - 1;
            Refresh();
        }

        bool Counts(Rigidbody2D rb)
        {
            if (rb == null || rb.bodyType == RigidbodyType2D.Static) return false;
            return !playersOnly || rb.GetComponent<PlayerController>() != null;
        }

        void Refresh()
        {
            bool pressed = _bodies.Count >= requiredBodies;
            if (pressed == IsPressed) return;
            IsPressed = pressed;

            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(pressed);

            (pressed ? onPressed : onReleased)?.Invoke();
            UpdateVisual();
        }

        void UpdateVisual()
        {
            if (plateSprite != null) plateSprite.color = IsPressed ? pressedColor : idleColor;
        }
    }
}
