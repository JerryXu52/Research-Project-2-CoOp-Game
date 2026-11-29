using UnityEngine;

namespace OutOfFrame
{
    /// <summary>Solid door that slides by <see cref="openOffset"/> when powered.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Door : Activatable
    {
        public Vector2 openOffset = new Vector2(0f, 6f);
        public float speed = 8f;

        Rigidbody2D _rb;
        Vector2 _closedPos;
        Vector2 _target;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _closedPos = _rb.position;
            _target = _closedPos;
        }

        protected override void OnActiveChanged(bool active)
        {
            _target = active ? _closedPos + openOffset : _closedPos;
        }

        void FixedUpdate()
        {
            if (_rb.position == _target) return;
            _rb.MovePosition(Vector2.MoveTowards(_rb.position, _target, speed * Time.fixedDeltaTime));
        }
    }
}
