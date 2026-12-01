using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Set dressing: props with no colliders (they never change a puzzle), with optional slow bob and
    /// spin so the set feels alive. Every decor renderer is registered so the camera can see through it
    /// when it would hide an artist (decor has no colliders for the camera's sphere-cast to find).
    /// </summary>
    public class Decor : MonoBehaviour
    {
        public static readonly List<Renderer> Renderers = new List<Renderer>();

        public float bob;        // metres
        public float bobSpeed = 0.6f;
        public float spin;       // degrees per second around Y
        public float phase;

        Vector3 _base;
        Quaternion _rot;
        Renderer[] _mine;

        void OnEnable()
        {
            _base = transform.localPosition;
            _rot = transform.localRotation;
            _mine = GetComponentsInChildren<Renderer>();
            Renderers.AddRange(_mine);
        }

        void OnDisable()
        {
            if (_mine != null) foreach (var r in _mine) Renderers.Remove(r);
        }

        void Update()
        {
            if (bob == 0f && spin == 0f) return;
            float t = Time.time * bobSpeed + phase;
            transform.localPosition = _base + Vector3.up * Mathf.Sin(t) * bob;
            if (spin != 0f) transform.localRotation = _rot * Quaternion.Euler(0f, Time.time * spin + phase * 30f, 0f);
        }
    }
}
