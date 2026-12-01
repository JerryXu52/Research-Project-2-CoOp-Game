using UnityEngine;
using UnityEngine.InputSystem;

namespace Pipeline
{
    public enum Artist { Polly, Rick }

    /// <summary>
    /// One of the two animators inside Blender.
    /// Polly is a mesh: heavy, short jump, casts a shadow, shows up in renders.
    /// Rick is an armature: light, high jump, no shadow, invisible to the render camera.
    /// While the avatar operates a tool (see <see cref="ToolBelt"/>) it stands still and its stick
    /// drives the selected object instead, like a modal transform in Blender.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class Avatar : MonoBehaviour
    {
        public Artist artist;
        [Tooltip("0 = P1 (WASD, Space, E), 1 = P2 (Arrows, Right Shift, Enter). Also the gamepad index.")]
        public int slot;

        [Header("Movement")]
        public float runSpeed = 5f;
        public float jumpHeight = 1f;
        public float acceleration = 55f;
        public float airControl = 22f;
        public float gravityScale = 2.2f;
        public float fallScale = 1.5f;
        public float coyote = 0.1f;
        public float buffer = 0.12f;

        [Tooltip("Set by Stage: the other artist. Steering further than maxSeparation from them is blocked.")]
        public Avatar partner;
        public float maxSeparation = 17f;

        public bool Heavy => artist == Artist.Polly;
        public bool CastsShadow => artist == Artist.Polly;
        public bool Rendered => artist == Artist.Polly;
        public bool Grounded { get; private set; }
        public bool Operating { get; set; }
        public Rigidbody Body { get; private set; }
        public CapsuleCollider Capsule { get; private set; }
        public float HalfHeight => Capsule.height * 0.5f;
        public Vector3 Feet => transform.position + Vector3.down * HalfHeight;
        public Collider StandingOn { get; private set; }
        /// <summary>The kitten riding on this artist's head: slower, and no jumping until it's shooed.</summary>
        public Kitten Rider { get; set; }
        public const float RiddenSpeed = 0.55f;

        // Scripted input, used by play-mode tests. Null / false = read devices.
        public Vector2? ScriptMove { get; set; }
        public bool ScriptJump { get; set; }
        public bool ScriptAct { get; set; }

        public Vector2 MoveInput { get; private set; }
        public bool ActDown { get; private set; }
        public bool JumpDown { get; private set; }

        float _jumpPressedAt = -9f, _groundedAt = -9f;
        bool _prevScriptJump, _prevScriptAct, _actLatch, _jumpLatch;
        Vector3 _groundVelocity;
        readonly RaycastHit[] _hits = new RaycastHit[8];

        float Gravity => -Physics.gravity.y * gravityScale;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Capsule = GetComponent<CapsuleCollider>();
            Body.useGravity = false;
            Body.constraints = RigidbodyConstraints.FreezeRotation;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        void Update()
        {
            MoveInput = ScriptMove ?? ReadStick();
            bool jump = ReadJump() || (ScriptJump && !_prevScriptJump);
            bool act = ReadAct() || (ScriptAct && !_prevScriptAct);
            _prevScriptJump = ScriptJump;
            _prevScriptAct = ScriptAct;
            if (jump) { _jumpPressedAt = Time.time; _jumpLatch = true; }
            if (act) _actLatch = true;
        }

        /// <summary>Consumes this frame's button presses; called once per physics step by ToolBelt.</summary>
        public void ConsumeButtons(out bool act, out bool jump)
        {
            act = _actLatch; jump = _jumpLatch;
            _actLatch = false; _jumpLatch = false;
            ActDown = act; JumpDown = jump;
        }

        /// <summary>Converts the stick into a camera-relative direction on the ground plane.</summary>
        public Vector3 StickToWorld(Vector2 stick)
        {
            var cam = Camera.main;
            Vector3 f = Vector3.forward, r = Vector3.right;
            if (cam != null)
            {
                f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                r = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
            }
            return Vector3.ClampMagnitude(r * stick.x + f * stick.y, 1f);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float fallSpeed = -Body.linearVelocity.y;
            ProbeGround();
            if (Grounded) _groundedAt = Time.time;
            if (Grounded && !_wasGrounded && fallSpeed > 3f)
            {
                Sfx.Play(Sfx.Cue.Land, Mathf.Clamp01(fallSpeed / 12f) * (Heavy ? 1f : 0.7f));
                Fx.Dust(Feet);
            }
            _wasGrounded = Grounded;
            RememberSafeSpot();

            Vector3 v = Body.linearVelocity;
            Vector3 wish = Operating ? Vector3.zero : StickToWorld(MoveInput);
            if (partner != null)
            {
                Vector3 apart = transform.position - partner.transform.position;
                apart.y = 0f;
                if (apart.magnitude > maxSeparation)
                {
                    float outward = Vector3.Dot(wish, apart.normalized);
                    if (outward > 0f) wish -= apart.normalized * outward;
                }
            }

            Vector3 carry = Grounded ? new Vector3(_groundVelocity.x, 0f, _groundVelocity.z) : Vector3.zero;
            Vector3 rel = new Vector3(v.x, 0f, v.z) - carry;
            rel = Vector3.MoveTowards(rel, wish * runSpeed * (Rider != null ? RiddenSpeed : 1f), (Grounded ? acceleration : airControl) * dt);
            v.x = rel.x + carry.x;
            v.z = rel.z + carry.z;

            bool wantsJump = !Operating && Rider == null && Time.time - _jumpPressedAt <= buffer;
            if (wantsJump && Time.time - _groundedAt <= coyote)
            {
                v.y = Mathf.Sqrt(2f * Gravity * jumpHeight) + Mathf.Max(0f, _groundVelocity.y);
                _jumpPressedAt = _groundedAt = -9f;
                Grounded = false;
                Sfx.Play(Sfx.Cue.Jump, artist == Artist.Polly ? 0.8f : 0.7f);
            }
            else if (Grounded)
            {
                // Follow the surface vertically (lifts, scaling and extruding objects, rotating bones).
                v.y = Mathf.Max(v.y, _groundVelocity.y);
                if (_groundVelocity.y < 0f && v.y > _groundVelocity.y && v.y <= 0.01f) v.y = _groundVelocity.y;
            }

            bool holding = ScriptMove.HasValue ? ScriptJump : HeldJump();
            float g = Gravity * (v.y < 0f ? fallScale : (holding ? 1f : 1.8f));
            v.y = Mathf.Max(v.y - g * dt, -30f);
            Body.linearVelocity = v;

            if (wish.sqrMagnitude > 0.01f)
                Body.MoveRotation(Quaternion.RotateTowards(Body.rotation, Quaternion.LookRotation(wish), 900f * dt));
        }

        Vector3? _safeSpot;
        bool _wasGrounded;

        /// <summary>Remember solid, non-moving ground with the artist's centre over it.</summary>
        void RememberSafeSpot()
        {
            if (!Grounded || StandingOn == null || !IsStill(StandingOn)) return;
            if (Physics.Raycast(transform.position, Vector3.down, out var h, HalfHeight + 0.4f, ~0, QueryTriggerInteraction.Ignore)
                && h.collider == StandingOn && h.normal.y > 0.65f)
                _safeSpot = h.point;
        }

        /// <summary>Ground that won't move by itself: static, or a part that's finished and locked.</summary>
        static bool IsStill(Collider c)
        {
            if (c.GetComponentInParent<Animated>() != null) return false; // keyed things play back
            var m = c.GetComponentInParent<Motion>();
            if (m == null) return c.attachedRigidbody == null || c.attachedRigidbody.isKinematic;
            var s = c.GetComponentInParent<Selectable>();
            return s != null && s.Locked;
        }

        /// <summary>The last safe footing, if there is still solid ground there.</summary>
        public bool TrySafeSpot(out Vector3 spot)
        {
            spot = default;
            if (!_safeSpot.HasValue) return false;
            var from = _safeSpot.Value + Vector3.up * 1f;
            if (!Physics.Raycast(from, Vector3.down, out var h, 1.6f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (h.normal.y < 0.65f || (h.rigidbody != null && h.rigidbody.GetComponent<Avatar>() != null)) return false;
            if (!IsStill(h.collider)) return false;
            spot = h.point;
            return true;
        }

        public void ForgetSafeSpot() => _safeSpot = null;

        void ProbeGround()
        {
            Grounded = false;
            StandingOn = null;
            _groundVelocity = Vector3.zero;
            float r = Capsule.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.down * (HalfHeight - Capsule.radius - 0.1f);
            int n = Physics.SphereCastNonAlloc(origin, r, Vector3.down, _hits, 0.25f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider == Capsule || h.distance <= 0f || h.normal.y < 0.65f || h.distance >= best) continue;
                Vector3 gv = Motion.PointVelocity(h.collider, h.point);
                if (Body.linearVelocity.y > gv.y + 0.5f) continue; // rising off it
                best = h.distance;
                Grounded = true;
                StandingOn = h.collider;
                _groundVelocity = gv;
            }
        }

        /// <summary>Forgets a pending jump press (it was used to cancel a tool instead).</summary>
        public void ClearJumpBuffer() => _jumpPressedAt = -9f;

        public void Revert(Vector3 position)
        {
            Body.position = position;
            transform.position = position;
            Body.linearVelocity = Vector3.zero;
            _safeSpot = null; // a teleport forgets the old footing; the next solid ground sets it again
        }

        // ---------- devices ----------

        Gamepad Pad => slot < Gamepad.all.Count ? Gamepad.all[slot] : null;

        Vector2 ReadStick()
        {
            Vector2 m = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool p1 = slot == 0;
                if ((p1 ? kb.aKey : kb.leftArrowKey).isPressed) m.x -= 1;
                if ((p1 ? kb.dKey : kb.rightArrowKey).isPressed) m.x += 1;
                if ((p1 ? kb.sKey : kb.downArrowKey).isPressed) m.y -= 1;
                if ((p1 ? kb.wKey : kb.upArrowKey).isPressed) m.y += 1;
            }
            var pad = Pad;
            if (pad != null)
            {
                var s = pad.leftStick.ReadValue();
                if (s.magnitude > 0.2f) m += s;
                m += pad.dpad.ReadValue();
            }
            return Vector2.ClampMagnitude(m, 1f);
        }

        bool ReadJump()
        {
            var kb = Keyboard.current;
            bool k = kb != null && (slot == 0 ? kb.spaceKey.wasPressedThisFrame
                                              : kb.rightShiftKey.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame);
            return k || (Pad != null && Pad.buttonSouth.wasPressedThisFrame);
        }

        bool HeldJump()
        {
            var kb = Keyboard.current;
            bool k = kb != null && (slot == 0 ? kb.spaceKey.isPressed : kb.rightShiftKey.isPressed || kb.numpad0Key.isPressed);
            return k || (Pad != null && Pad.buttonSouth.isPressed);
        }

        bool ReadAct()
        {
            var kb = Keyboard.current;
            bool k = kb != null && (slot == 0 ? kb.eKey.wasPressedThisFrame
                                              : kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            return k || (Pad != null && Pad.buttonWest.wasPressedThisFrame);
        }
    }
}
