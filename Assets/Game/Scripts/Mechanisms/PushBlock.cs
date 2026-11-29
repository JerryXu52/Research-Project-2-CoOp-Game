using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Heavy block only Stone can push. Moves one block-width per push along a world axis, if the
    /// space is free, then drops if nothing is underneath (e.g. into a river, becoming a stepping stone).
    /// </summary>
    public class PushBlock : KinematicMover
    {
        [Tooltip("Seconds of continuous pushing before the block moves.")]
        public float pushDelay = 0.2f;
        public float moveTime = 0.35f;
        public float fallGravity = 25f;

        float _size;
        Vector3 _pushDir;
        float _pushTime, _lastNudge;
        bool _moving, _falling;
        Vector3 _from, _to;
        float _moveT, _fallSpeed, _fallTargetY;
        Collider _col;

        public bool IsBusy => _moving || _falling;

        protected override void Awake()
        {
            base.Awake();
            _size = transform.lossyScale.x;
            _col = GetComponent<Collider>();
            requiredPower = 0;
        }

        protected override void Apply(bool active, bool instant) { }

        /// <summary>Called every physics step while Stone walks into this block.</summary>
        public void Nudge(Vector3 dir)
        {
            if (IsBusy) return;
            if (dir != _pushDir || Time.time - _lastNudge > 0.1f) { _pushDir = dir; _pushTime = 0f; }
            _lastNudge = Time.time;
            _pushTime += Time.fixedDeltaTime;
            if (_pushTime < pushDelay) return;
            _pushTime = 0f;

            Vector3 to = Rb.position + dir * _size;
            if (!CellFree(to)) return;
            _from = Rb.position; _to = to; _moveT = 0f; _moving = true;
        }

        bool CellFree(Vector3 center)
        {
            var hits = Physics.OverlapBox(center, Vector3.one * (_size * 0.45f), transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h == _col) continue;
                if (h.attachedRigidbody != null && h.attachedRigidbody.GetComponent<PlayerController>() != null) continue;
                return false;
            }
            return true;
        }

        bool FindFloor(Vector3 center, out float floorY)
        {
            floorY = float.NegativeInfinity;
            float best = float.MaxValue;
            foreach (var h in Physics.RaycastAll(center, Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider == _col) continue;
                if (h.rigidbody != null && h.rigidbody.GetComponent<PlayerController>() != null) continue;
                if (h.distance < best) { best = h.distance; floorY = h.point.y; }
            }
            return best < float.MaxValue;
        }

        protected override void Step(float dt, out Vector3 position, out Quaternion rotation)
        {
            position = Rb.position;
            rotation = StartRotation;

            if (_moving)
            {
                _moveT = Mathf.MoveTowards(_moveT, 1f, dt / moveTime);
                position = Vector3.Lerp(_from, _to, Mathf.SmoothStep(0f, 1f, _moveT));
                if (_moveT >= 1f)
                {
                    _moving = false;
                    float bottom = position.y - _size * 0.5f;
                    if (FindFloor(position, out float floor) && bottom - floor > 0.05f)
                    {
                        _falling = true; _fallSpeed = 0f; _fallTargetY = floor + _size * 0.5f;
                    }
                }
            }
            else if (_falling)
            {
                _fallSpeed += fallGravity * dt;
                position.y = Mathf.Max(_fallTargetY, position.y - _fallSpeed * dt);
                if (position.y <= _fallTargetY + 0.0001f) _falling = false;
            }
        }
    }
}
