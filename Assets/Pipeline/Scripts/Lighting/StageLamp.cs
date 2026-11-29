using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// A spot lamp in the scene. It lights a point when the point is inside its cone and range and
    /// nothing blocks the ray. Geometry and Polly (a mesh) cast shadows; Rick (an armature) and the
    /// light-dependent tiles themselves do not. Switches can turn it off (power = off).
    /// </summary>
    public class StageLamp : Powered
    {
        public static readonly List<StageLamp> All = new List<StageLamp>();

        public float range = 18f;
        [Tooltip("Full cone angle in degrees.")]
        public float coneAngle = 50f;
        public Light spot;
        public Renderer bulb;

        public bool Emitting { get; private set; } = true;

        void Reset() => invert = true;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        protected override void Apply(bool on, bool instant)
        {
            Emitting = on;
            if (spot != null) spot.enabled = on;
            if (bulb != null)
            {
                var mpb = new MaterialPropertyBlock();
                bulb.GetPropertyBlock(mpb);
                mpb.SetColor("_EmissionColor", on ? Palette.Light * 1.5f : Color.black);
                mpb.SetColor("_BaseColor", on ? Palette.Light : Palette.ClayDark);
                bulb.SetPropertyBlock(mpb);
            }
        }

        public Vector3 Origin => transform.position;
        public Vector3 Forward => transform.forward;

        public bool Illuminates(Vector3 point, Collider ignore = null, bool avatarsBlock = true)
        {
            if (!Emitting || !isActiveAndEnabled) return false;
            Vector3 d = point - Origin;
            float dist = d.magnitude;
            if (dist > range || dist < 0.01f) return false;
            if (Vector3.Angle(Forward, d) > coneAngle * 0.5f) return false;
            foreach (var h in Physics.RaycastAll(Origin, d / dist, dist - 0.05f, ~0, QueryTriggerInteraction.Ignore))
            {
                var c = h.collider;
                if (c == ignore || (ignore != null && c.transform.IsChildOf(ignore.transform))) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<LitSurface>() != null) continue;
                var a = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Avatar>() : null;
                if (a != null && (!avatarsBlock || !a.CastsShadow)) continue;
                return false;
            }
            return true;
        }

        public static bool AnyIlluminates(Vector3 point, Collider ignore = null, bool avatarsBlock = true)
        {
            foreach (var l in All) if (l.Illuminates(point, ignore, avatarsBlock)) return true;
            return false;
        }

        /// <summary>The yaw (about world up, relative to the lamp's rest aim) that points it at a target.</summary>
        public static float YawTo(Vector3 restForward, Vector3 from, Vector3 target)
        {
            Vector3 a = Vector3.ProjectOnPlane(restForward, Vector3.up);
            Vector3 b = Vector3.ProjectOnPlane(target - from, Vector3.up);
            return Vector3.SignedAngle(a, b, Vector3.up);
        }
    }
}
