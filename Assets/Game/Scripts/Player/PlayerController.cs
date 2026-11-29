using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Coop3D
{
    /// <summary>
    /// 3D co-op platformer controller with two complementary characters:
    ///   Stone  - heavy, small hop, sinks and walks along riverbeds, pushes blocks, uses stone glyphs.
    ///   Sprout - light, high jump, can't touch water, uses seed glyphs (grows vines).
    /// Both can climb grown vines. Movement is camera-relative.
    /// P1 (Stone): WASD move, Space jump, E act.  P2 (Sprout): Arrows move, Right Shift jump, Enter act.
    /// Gamepads: left stick, South = jump, West = act (pad order = player order).
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        public enum Character { Stone, Sprout }
        public enum KeyboardScheme { WASD, Arrows }

        [Header("Identity")]
        public Character character = Character.Stone;
        [Tooltip("0 = player 1, 1 = player 2. Also selects which gamepad this player uses.")]
        public int playerIndex;
        public KeyboardScheme keyboardScheme = KeyboardScheme.WASD;

        [Header("Run")]
        public float maxSpeed = 5f;
        public float groundAcceleration = 60f;
        public float groundDeceleration = 70f;
        public float airAcceleration = 25f;
        public float turnSpeed = 900f;

        [Header("Jump")]
        public float jumpHeight = 1.0f;
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.12f;
        public float gravityMultiplier = 2.2f;
        public float fallMultiplier = 1.5f;
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;
        public float maxFallSpeed = 25f;

        [Header("Water")]
        [Tooltip("Stone: speed multiplier on the riverbed. Sprout ignores this (water respawns it).")]
        public float underwaterSpeedMultiplier = 0.65f;

        [Header("Climbing")]
        public float climbSpeed = 2.6f;

        [Header("Leash")]
        [Tooltip("Set by CoopCamera. Steering further than leashDistance from this partner is blocked.")]
        public PlayerController leashPartner;
        public float leashDistance = 16f;

        [Header("Ground")]
        public float maxSlope = 40f;
        public float groundCheckDistance = 0.12f;
        public LayerMask groundMask = ~0;

        public bool IsGrounded { get; private set; }
        public bool IsClimbing { get; private set; }
        public bool IsSubmerged { get; private set; }
        public Vector3 GroundVelocity { get; private set; }
        public Rigidbody Body => _rb;
        public Collider Collider => _col;
        public bool CanPush => character == Character.Stone;
        public bool SinksInWater => character == Character.Stone;

        /// <summary>Drives this player without devices (automated play-tests, cutscenes). Null = read devices.</summary>
        public Vector2? ScriptedMove { get; set; }
        public bool ScriptedJump { get; set; }
        public bool ScriptedAct { get; set; }

        Rigidbody _rb;
        CapsuleCollider _col;
        Vector2 _move;
        float _lastJumpPressed = float.NegativeInfinity;
        float _lastGrounded = float.NegativeInfinity;
        bool _cutJump, _actQueued, _scriptedJumpPrev, _scriptedActPrev;
        float _drownCooldown;
        readonly RaycastHit[] _hits = new RaycastHit[8];
        readonly List<Climbable> _climbables = new List<Climbable>();

        float Gravity => -Physics.gravity.y * gravityMultiplier;
        public float HalfHeight => _col != null ? _col.height * 0.5f : 0.6f;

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
            if (ActPressed() || (ScriptedAct && !_scriptedActPrev)) _actQueued = true;
            _scriptedJumpPrev = ScriptedJump;
            _scriptedActPrev = ScriptedAct;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            CheckGround();
            CheckWater();
            if (IsGrounded) _lastGrounded = Time.time;

            if (_actQueued)
            {
                _actQueued = false;
                AbilitySpot.TryUse(this);
            }

            Vector3 wish = WishDirection();
            Vector3 v = _rb.linearVelocity;

            // Climbing: push toward a grown vine to climb it.
            var climb = ActiveClimbable();
            IsClimbing = climb != null && Vector3.Dot(wish, -climb.Outward) > 0.3f;
            if (IsClimbing)
            {
                Vector3 lateral = Vector3.ProjectOnPlane(wish, climb.Outward);
                lateral.y = 0f;
                v = Vector3.up * climbSpeed - climb.Outward * 1.5f + lateral * 1.5f;
                _rb.linearVelocity = v;
                Face(-climb.Outward, dt);
                return;
            }

            float speed = maxSpeed * (IsSubmerged ? underwaterSpeedMultiplier : 1f);

            // Horizontal: accelerate relative to whatever we stand on, so platforms carry us.
            Vector3 groundH = IsGrounded ? new Vector3(GroundVelocity.x, 0f, GroundVelocity.z) : Vector3.zero;
            Vector3 relH = new Vector3(v.x, 0f, v.z) - groundH;
            float accel = IsGrounded
                ? (wish.sqrMagnitude > 0.0001f ? groundAcceleration : groundDeceleration)
                : airAcceleration;
            relH = Vector3.MoveTowards(relH, wish * speed, accel * dt);
            Vector3 h = relH + groundH;
            v.x = h.x; v.z = h.z;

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
                Face(wish, dt);
                if (CanPush && IsGrounded) TryPush(wish);
            }
        }

        Vector3 WishDirection()
        {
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
            return wish;
        }

        void Face(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            var face = Quaternion.LookRotation(dir, Vector3.up);
            _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, face, turnSpeed * dt));
        }

        void TryPush(Vector3 wish)
        {
            // Snap to the dominant world axis: blocks move on a grid.
            Vector3 dir = Mathf.Abs(wish.x) > Mathf.Abs(wish.z)
                ? new Vector3(Mathf.Sign(wish.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(wish.z));
            Vector3 origin = transform.position + Vector3.down * (HalfHeight * 0.4f);
            if (Physics.Raycast(origin, dir, out var hit, _col.radius + 0.3f, groundMask, QueryTriggerInteraction.Ignore))
            {
                var block = hit.collider.GetComponentInParent<PushBlock>();
                if (block != null) block.Nudge(dir);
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
                if (hit.normal.y < minNormalY) continue;
                if (hit.distance >= best) continue;

                Vector3 gv = SurfaceVelocity(hit);
                if (_rb.linearVelocity.y > gv.y + 0.5f) continue; // just jumped off it

                best = hit.distance;
                IsGrounded = true;
                GroundVelocity = gv;
            }
        }

        void CheckWater()
        {
            Vector3 feet = transform.position + Vector3.down * HalfHeight;
            bool inWater = WaterVolume.TryGetSurface(feet, out float surface) && feet.y < surface - 0.1f;
            IsSubmerged = inWater && SinksInWater;

            _drownCooldown -= Time.fixedDeltaTime;
            if (inWater && !SinksInWater && _drownCooldown <= 0f)
            {
                _drownCooldown = 0.5f;
                if (LevelManager.Instance != null) LevelManager.Instance.RespawnPlayer(this);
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

        Climbable ActiveClimbable()
        {
            for (int i = _climbables.Count - 1; i >= 0; i--)
            {
                var c = _climbables[i];
                if (c == null) { _climbables.RemoveAt(i); continue; }
                if (c.IsClimbable) return c;
            }
            return null;
        }

        void OnTriggerEnter(Collider other)
        {
            var c = other.GetComponent<Climbable>();
            if (c != null && !_climbables.Contains(c)) _climbables.Add(c);
        }

        void OnTriggerExit(Collider other)
        {
            var c = other.GetComponent<Climbable>();
            if (c != null) _climbables.Remove(c);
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

        bool JumpPressed() => Button(true, k => k.wasPressedThisFrame, b => b.wasPressedThisFrame);
        bool JumpReleased() => Button(true, k => k.wasReleasedThisFrame, b => b.wasReleasedThisFrame);
        bool JumpHeld() => Button(true, k => k.isPressed, b => b.isPressed);
        bool ActPressed() => Button(false, k => k.wasPressedThisFrame, b => b.wasPressedThisFrame);

        bool Button(bool jump,
                    System.Func<UnityEngine.InputSystem.Controls.KeyControl, bool> key,
                    System.Func<UnityEngine.InputSystem.Controls.ButtonControl, bool> button)
        {
            var kb = Keyboard.current;
            bool k = false;
            if (kb != null)
            {
                if (keyboardScheme == KeyboardScheme.WASD)
                    k = jump ? key(kb.spaceKey) : key(kb.eKey);
                else
                    k = jump ? key(kb.rightShiftKey) || key(kb.numpad0Key)
                             : key(kb.enterKey) || key(kb.numpadEnterKey) || key(kb.slashKey);
            }
            var pad = Pad;
            return k || (pad != null && button(jump ? pad.buttonSouth : pad.buttonWest));
        }
    }
}
