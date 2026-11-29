using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// A vine that grows up a wall when activated (normally from a seed glyph used by Sprout).
    /// Once fully grown its <see cref="Climbable"/> volume switches on.
    /// </summary>
    public class VineGrowth : Activatable
    {
        public Transform vineVisual;
        public Climbable climbable;
        public float growTime = 1.2f;

        float _t, _target;
        float _bottomY, _height;
        Collider _climbCol;

        void Awake()
        {
            if (vineVisual != null)
            {
                _height = vineVisual.localScale.y;
                _bottomY = vineVisual.position.y - _height * 0.5f;
            }
            if (climbable != null) _climbCol = climbable.GetComponent<Collider>();
        }

        protected override void Apply(bool active, bool instant)
        {
            _target = active ? 1f : 0f;
            if (instant) { _t = _target; Refresh(); }
        }

        void Update()
        {
            if (Mathf.Approximately(_t, _target)) return;
            _t = Mathf.MoveTowards(_t, _target, Time.deltaTime / Mathf.Max(0.01f, growTime));
            Refresh();
        }

        void Refresh()
        {
            if (vineVisual != null)
            {
                float h = Mathf.Max(0.001f, _height * _t);
                var s = vineVisual.localScale; s.y = h; vineVisual.localScale = s;
                var p = vineVisual.position; p.y = _bottomY + h * 0.5f; vineVisual.position = p;
                vineVisual.gameObject.SetActive(_t > 0.001f);
            }
            if (_climbCol != null) _climbCol.enabled = _t >= 0.999f;
        }
    }
}
