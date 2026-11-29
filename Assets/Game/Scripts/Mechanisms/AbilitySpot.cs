using System.Collections.Generic;
using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// A glyph on the ground that only one character can use (Act button): a stone glyph raises
    /// pillars, turns underwater valves, etc.; a seed glyph grows vines. It brightens when the right
    /// character stands close, which is the only prompt the game gives.
    /// </summary>
    public class AbilitySpot : MonoBehaviour
    {
        public PlayerController.Character user = PlayerController.Character.Stone;
        public Activatable[] targets;
        public float radius = 1.6f;
        [Tooltip("Toggle on/off with each use. Off = one-shot (stays on).")]
        public bool toggle = true;

        [Header("Feedback")]
        public Renderer glyph;
        public Color idleColor = new Color(0.5f, 0.5f, 0.55f);
        public Color readyColor = Color.white;
        public Color onColor = new Color(0.6f, 1f, 0.6f);

        public bool IsOn { get; private set; }

        static readonly List<AbilitySpot> All = new List<AbilitySpot>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock _mpb;
        bool _ready;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void Start() => UpdateGlyph(true);

        public static bool TryUse(PlayerController player)
        {
            AbilitySpot best = null;
            float bestDist = float.MaxValue;
            foreach (var s in All)
            {
                if (s.user != player.character) continue;
                float d = s.DistanceTo(player);
                if (d <= s.radius && d < bestDist) { best = s; bestDist = d; }
            }
            if (best == null) return false;
            best.Use();
            return true;
        }

        float DistanceTo(PlayerController p)
        {
            Vector3 d = p.transform.position - transform.position;
            float vertical = Mathf.Abs(d.y) - p.HalfHeight;
            d.y = 0f;
            return vertical > 1.2f ? float.MaxValue : d.magnitude;
        }

        public void Use()
        {
            if (!toggle && IsOn) return;
            IsOn = !IsOn;
            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(IsOn);
            UpdateGlyph(true);
        }

        void Update()
        {
            bool ready = false;
            var lm = LevelManager.Instance;
            if (lm != null && lm.Players != null)
                foreach (var p in lm.Players)
                    if (p.character == user && DistanceTo(p) <= radius) ready = true;
            if (ready != _ready) { _ready = ready; UpdateGlyph(false); }
        }

        void UpdateGlyph(bool force)
        {
            if (glyph == null) return;
            Color c = IsOn ? onColor : idleColor;
            if (_ready) c = Color.Lerp(c, readyColor, 0.55f);
            _mpb ??= new MaterialPropertyBlock();
            glyph.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColor, c);
            _mpb.SetColor(EmissionColor, _ready ? c * 0.6f : Color.black);
            glyph.SetPropertyBlock(_mpb);
        }
    }
}
