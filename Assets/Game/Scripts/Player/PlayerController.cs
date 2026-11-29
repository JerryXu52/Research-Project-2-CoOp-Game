using UnityEngine;
using UnityEngine.InputSystem;

namespace Coop3D
{
    /// <summary>
    /// Rigidbody-based 3D platformer controller for one local co-op player.
    /// Movement is camera-relative, rides moving/tilting platforms, and slides off slopes
    /// steeper than <see cref="maxSlope"/> (which is what makes balance planks dangerous).
    /// P1: WASD + Space. P2: Arrow keys + Right Shift / Enter. Gamepads map by player index.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        public enum KeyboardScheme { WASD, Arrows }

        [Header("Player")]
        [Tooltip("0 = player 1, 1 = player 2. Also selects which connected gamepad this player uses.")]
        public int playerIndex;
        public KeyboardScheme keyboardScheme = KeyboardScheme.WASD;

        [Header("Run")]
        public float maxSpeed = 6f;
        public float groundAcceleration = 60f;
        public float groundDeceleration = 70f;
        public float airAcceleration = 25f;
        public float turnSpeed = 900f;

        [Header("Jump")]
        public float jumpHeight = 1.6f;
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.12f;
        [Tooltip("Multiplier on Physics.gravity for this player.")]
        public float gravityMultiplier = 2.2f;
        [Tooltip("Extra gravity multiplier while falling.")]
        public float fallMultiplier = 1.5f;
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;
        public float maxFallSpeed = 25f;

        [Header("Leash")]
        [Tooltip("Set by CoopCamera. Steering further than leashDistance from this partner is blocked.")]
        public PlayerController leashPartner;
        public float leashDistance = 16f;

        [Header("Ground")]
        [Tooltip("Steeper surfaces than this (degrees) can't be stood on; you slide.")]
        public float maxSlope = 30f;
        public float groundCheckDistance = 0.12f;
        public LayerMask groundMask = ~0;

        public bool IsGrounded { get; private set; }
        public Vector3 GroundVelocity { get; private set; }
        public Rigidbody Body => _rb;

        /// <summary>Drives this player without devices (automated play-tests, cutscenes). Null = read devices.</summary>
        public Vector2? ScriptedMove { get; set; }
        /// <summary>Scripted jump button, treated as held while true.</summary>
        public bool ScriptedJump { get; set; }
        bool _scriptedJumpPrev;
        public Collider Collider => _col;

        Rigidbody _rb;
        CapsuleCollider _col;
        Vector2 _move;
        float _lastJumpPressed = float.NegativeInfinity;
        float _lastGrounded = float.NegativeInfinity;
        bool _cutJump;
        readonly RaycastHit[] _hits = new RaycastHit[8];

        float Gravity => -Physics.gravity.y * gravityMultiplier;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<CapsuleCollider>();
            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (_col.sharedMaterial == null)
                _col.sharedMaterial = new PhysicsMaterial("PlayerNoFriction")
                {
                    dynamicFriction = 0f, staticFriction = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum,
                };
        }

        Gamepad Pad => playerIndex >= 0 && playerIndex < Gamepad.all.Count ? Gamepad.all[playerIndex] : null;

        void Update()
        {
            _move = ScriptedMove ?? ReadMove();
            if (JumpPressed() || (ScriptedJump && !_scriptedJumpPrev)) _lastJumpPressed = Time.time;
            if (JumpReleased() || (!ScriptedJump && _scriptedJumpPrev)) _cutJump = true;
            _scriptedJumpPrev = ScriptedJump;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            CheckGround();
            if (IsGrounded) _lastGrounded = Time.time;

            Vector3 v = _rb.linearVelocity;

            // Camera-relative desired direction on the ground plane.
            Vector3 fwd = Vector3.forward, right = Vector3.right;
            var cam = Camera.main;
            if (cam != null)
            {
                fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
            }
            Vector3 wish = Vector3.ClampMagnitude(right * _move.x + fwd * _move.y, 1f);

            // Leash: only limits steering, so platforms can still carry a player.
            if (leashPartner != null)
            {
                Vector3 d = transform.position - leashPartner.transform.position;
                d.y = 0f;
                if (d.magnitude > leashDistance)
                {
                    Vector3 away = d.normalized;
                    float outward = Vector3.Dot(wish, away);
                    if (outward > 0f) wish -= away * outward;
                }
            }

            // Horizontal: accelerate relative to whatever we stand on, so platforms carry us.
            Vector3 groundH = IsGrounded ? new Vector3(GroundVelocity.x, 0f, GroundVelocity.z) : Vector3.zero;
            Vector3 relH = new Vector3(v.x, 0f, v.z) - groundH;
            float accel = IsGrounded
                ? (wish.sqrMagnitude > 0.0001f ? groundAcceleration : groundDeceleration)
                : airAcceleration;
            relH = Vector3.MoveTowards(relH, wish * maxSpeed, accel * dt);
            Vector3 h = relH + groundH;
            v.x = h.x; v.z = h.z;

            // Jump with coyote time + input buffer.
            bool buffered = Time.time - _lastJumpPressed <= jumpBuffer;
            bool canJump = Time.time - _lastGrounded <= coyoteTime;
            if (buffered && canJump)
            {
                v.y = Mathf.Sqrt(2f * Gravity * jumpHeight) + Mathf.Max(0f, GroundVelocity.y);
                _lastJumpPressed = _lastGrounded = float.NegativeInfinity;
                IsGrounded = false;
                _cutJump = !JumpHeld() && !ScriptedJump;
            }
            else if (IsGrounded && GroundVelocity.y < 0f && v.y > GroundVelocity.y)
            {
                v.y = GroundVelocity.y; // stick to descending platforms
            }

            if (_cutJump)
            {
                if (v.y > 0f) v.y *= jumpCutMultiplier;
                _cutJump = false;
            }

            float g = Gravity * (v.y < 0f ? fallMultiplier : 1f);
            v.y = Mathf.Max(v.y - g * dt, -maxFallSpeed);
            _rb.linearVelocity = v;

            if (wish.sqrMagnitude > 0.01f)
            {
                var face = Quaternion.LookRotation(wish, Vector3.up);
                _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, face, turnSpeed * dt));
            }
        }

        void CheckGround()
        {
            IsGrounded = false;
            GroundVelocity = Vector3.zero;

            float radius = _col.radius * 0.9f;
            Vector3 center = transform.TransformPoint(_col.center);
            Vector3 bottomSphere = center + Vector3.down * (_col.height * 0.5f - _col.radius);
            Vector3 origin = bottomSphere + Vector3.up * 0.1f;
            float dist = 0.1f + (_col.radius - radius) + groundCheckDistance;

            int n = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, _hits, dist, groundMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            float minNormalY = Mathf.Cos(maxSlope * Mathf.Deg2Rad);
            for (int i = 0; i < n; i++)
            {
                var hit = _hits[i];
                if (hit.collider == _col || hit.distance <= 0f) continue;
                if (hit.normal.y < minNormalY) continue; // too steep: slide
                if (hit.distance >= best) continue;

                Vector3 gv = SurfaceVelocity(hit);
                if (_rb.linearVelocity.y > gv.y + 0.5f) continue; // just jumped off it

                best = hit.distance;
                IsGrounded = true;
                GroundVelocity = gv;
            }
        }

        static Vector3 SurfaceVelocity(RaycastHit hit)
        {
            var mover = hit.collider.GetComponentInParent<KinematicMover>();
            if (mover != null) return mover.GetPointVelocity(hit.point);
            var rb = hit.rigidbody;
            if (rb != null && !rb.isKinematic) return rb.GetPointVelocity(hit.point);
            return Vector3.zero;
        }

        public void Teleport(Vector3 position)
        {
            _rb.position = position;
            transform.position = position;
            _rb.linearVelocity = Vector3.zero;
        }

        // ---------- Input ----------

        Vector2 ReadMove()
        {
            Vector2 m = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool wasd = keyboardScheme == KeyboardScheme.WASD;
                if ((wasd ? kb.aKey : kb.leftArrowKey).isPressed) m.x -= 1f;
                if ((wasd ? kb.dKey : kb.rightArrowKey).isPressed) m.x += 1f;
                if ((wasd ? kb.sKey : kb.downArrowKey).isPressed) m.y -= 1f;
                if ((wasd ? kb.wKey : kb.upArrowKey).isPressed) m.y += 1f;
            }
            var pad = Pad;
            if (pad != null)
            {
                Vector2 s = pad.leftStick.ReadValue();
                if (s.magnitude > 0.2f) m += s;
                m += pad.dpad.ReadValue();
            }
            return Vector2.ClampMagnitude(m, 1f);
        }

        bool JumpPressed() => Jump(k => k.wasPressedThisFrame, b => b.wasPressedThisFrame);
        bool JumpReleased() => Jump(k => k.wasReleasedThisFrame, b => b.wasReleasedThisFrame);
        bool JumpHeld() => Jump(k => k.isPressed, b => b.isPressed);

        bool Jump(System.Func<UnityEngine.InputSystem.Controls.KeyControl, bool> key,
                  System.Func<UnityEngine.InputSystem.Controls.ButtonControl, bool> button)
        {
            var kb = Keyboard.current;
            bool k = false;
            if (kb != null)
            {
                k = keyboardScheme == KeyboardScheme.WASD
                    ? key(kb.spaceKey)
                    : key(kb.rightShiftKey) || key(kb.enterKey) || key(kb.numpad0Key) || key(kb.numpadEnterKey);
            }
            var pad = Pad;
            return k || (pad != null && button(pad.buttonSouth));
        }
    }
}
