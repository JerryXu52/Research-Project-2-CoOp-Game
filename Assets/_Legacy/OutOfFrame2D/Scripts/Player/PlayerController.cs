using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OutOfFrame
{
    /// <summary>
    /// Side-scrolling platformer controller for one local co-op player.
    /// Reads its own keyboard half (WASD or arrows) plus the gamepad matching its player index.
    /// Can stand on (and ride) the other player, which is what makes stacking puzzles work.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class PlayerController : MonoBehaviour
    {
        public enum KeyboardScheme { WASD, Arrows }

        [Header("Player")]
        [Tooltip("0 = player 1, 1 = player 2. Also picks which connected gamepad this player uses.")]
        public int playerIndex;
        public KeyboardScheme keyboardScheme = KeyboardScheme.WASD;

        [Header("Run")]
        public float maxSpeed = 7f;
        public float groundAcceleration = 70f;
        public float groundDeceleration = 90f;
        public float airAcceleration = 45f;

        [Header("Jump")]
        [Tooltip("Apex height of a full jump, in world units.")]
        public float jumpHeight = 2.6f;
        [Tooltip("Seconds after walking off a ledge during which a jump still works.")]
        public float coyoteTime = 0.1f;
        [Tooltip("Seconds a jump press is remembered before landing.")]
        public float jumpBuffer = 0.12f;
        [Tooltip("Gravity multiplier while falling, for a snappier arc.")]
        public float fallGravityMultiplier = 1.7f;
        [Tooltip("Upward speed is multiplied by this when jump is released early (short hop).")]
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;
        public float maxFallSpeed = 20f;

        [Header("Ground check")]
        public float groundCheckDistance = 0.06f;
        public LayerMask groundMask = ~0;

        public bool IsGrounded { get; private set; }
        /// <summary>The rigidbody we're standing on (another player, a moving platform), if any.</summary>
        public Rigidbody2D GroundBody { get; private set; }
        public Vector2 SpawnPoint { get; set; }

        Rigidbody2D _rb;
        Collider2D _col;
        SpriteRenderer _sprite;
        float _baseGravity;
        float _moveX;
        float _lastJumpPressed = float.NegativeInfinity;
        float _lastGrounded = float.NegativeInfinity;
        bool _cutJump;
        readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>(8);
        ContactFilter2D _groundFilter;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<Collider2D>();
            _sprite = GetComponent<SpriteRenderer>();

            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (_col.sharedMaterial == null)
                _col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

            _baseGravity = _rb.gravityScale;
            SpawnPoint = transform.position;

            _groundFilter = new ContactFilter2D { useTriggers = false };
            _groundFilter.SetLayerMask(groundMask);
            // Only count surfaces whose normal points roughly up (floors, heads), not walls.
            _groundFilter.SetNormalAngle(45f, 135f);
        }

        Gamepad Pad => playerIndex >= 0 && playerIndex < Gamepad.all.Count ? Gamepad.all[playerIndex] : null;

        void Update()
        {
            _moveX = ReadMoveX();
            if (JumpPressedThisFrame()) _lastJumpPressed = Time.time;
            if (JumpReleasedThisFrame()) _cutJump = true;

            if (_sprite != null && Mathf.Abs(_moveX) > 0.01f) _sprite.flipX = _moveX < 0f;
        }

        void FixedUpdate()
        {
            CheckGround();
            if (IsGrounded) _lastGrounded = Time.time;

            Vector2 v = _rb.linearVelocity;

            // Ride whatever we stand on (e.g. the partner we're stacked on).
            float carryX = IsGrounded && GroundBody != null ? GroundBody.linearVelocity.x : 0f;
            float target = _moveX * maxSpeed + carryX;
            float accel = IsGrounded
                ? (Mathf.Abs(_moveX) > 0.01f ? groundAcceleration : groundDeceleration)
                : airAcceleration;
            v.x = Mathf.MoveTowards(v.x, target, accel * Time.fixedDeltaTime);

            bool buffered = Time.time - _lastJumpPressed <= jumpBuffer;
            bool canJump = Time.time - _lastGrounded <= coyoteTime;
            if (buffered && canJump)
            {
                float g = -Physics2D.gravity.y * _baseGravity;
                v.y = Mathf.Sqrt(2f * g * jumpHeight);
                _lastJumpPressed = float.NegativeInfinity;
                _lastGrounded = float.NegativeInfinity;
                IsGrounded = false;
                _cutJump = !JumpHeld(); // tapped and released within one physics step
            }

            if (_cutJump)
            {
                if (v.y > 0f) v.y *= jumpCutMultiplier;
                _cutJump = false;
            }

            _rb.gravityScale = v.y < 0f ? _baseGravity * fallGravityMultiplier : _baseGravity;
            if (v.y < -maxFallSpeed) v.y = -maxFallSpeed;

            _rb.linearVelocity = v;
        }

        void CheckGround()
        {
            IsGrounded = false;
            GroundBody = null;

            int count = _col.Cast(Vector2.down, _groundFilter, _hits, groundCheckDistance);
            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i];
                float groundVy = hit.rigidbody != null ? hit.rigidbody.linearVelocity.y : 0f;
                // Moving up faster than the ground means we just jumped off it.
                if (_rb.linearVelocity.y > groundVy + 0.1f) continue;
                IsGrounded = true;
                if (hit.rigidbody != null && hit.rigidbody.bodyType != RigidbodyType2D.Static)
                    GroundBody = hit.rigidbody;
                break;
            }
        }

        public void Respawn() => Respawn(SpawnPoint);

        public void Respawn(Vector2 position)
        {
            _rb.position = position;
            transform.position = position;
            _rb.linearVelocity = Vector2.zero;
        }

        // ---------- Input ----------

        float ReadMoveX()
        {
            float x = 0f;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (keyboardScheme == KeyboardScheme.WASD)
                {
                    if (kb.aKey.isPressed) x -= 1f;
                    if (kb.dKey.isPressed) x += 1f;
                }
                else
                {
                    if (kb.leftArrowKey.isPressed) x -= 1f;
                    if (kb.rightArrowKey.isPressed) x += 1f;
                }
            }

            var pad = Pad;
            if (pad != null)
            {
                float stick = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(stick) > 0.25f) x += stick;
                x += pad.dpad.x.ReadValue();
            }
            return Mathf.Clamp(x, -1f, 1f);
        }

        bool JumpPressedThisFrame()
        {
            var kb = Keyboard.current;
            bool key = kb != null && (keyboardScheme == KeyboardScheme.WASD
                ? kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame
                : kb.upArrowKey.wasPressedThisFrame);
            var pad = Pad;
            return key || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        }

        bool JumpReleasedThisFrame()
        {
            var kb = Keyboard.current;
            bool key = kb != null && (keyboardScheme == KeyboardScheme.WASD
                ? kb.wKey.wasReleasedThisFrame || kb.spaceKey.wasReleasedThisFrame
                : kb.upArrowKey.wasReleasedThisFrame);
            var pad = Pad;
            return key || (pad != null && pad.buttonSouth.wasReleasedThisFrame);
        }

        bool JumpHeld()
        {
            var kb = Keyboard.current;
            bool key = kb != null && (keyboardScheme == KeyboardScheme.WASD
                ? kb.wKey.isPressed || kb.spaceKey.isPressed
                : kb.upArrowKey.isPressed);
            var pad = Pad;
            return key || (pad != null && pad.buttonSouth.isPressed);
        }
    }
}
