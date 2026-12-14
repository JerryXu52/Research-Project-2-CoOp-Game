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

        [Header("Air walls")]
        [Tooltip("Invisible walls at every edge over the void: you can't walk off a platform, and you can't jump out into empty space. Jumps toward something you could land on still work.")]
        public bool airWalls = true;
        [Tooltip("How far ahead a jump may aim for something to land on (Rick's longest jump is ~5 m).")]
        public float airWallReach = 6.5f;

        [Tooltip("Set by Stage: the other artist. Steering further than maxSeparation from them is blocked.")]
        public Avatar partner;
        public float maxSeparation = 17f;

        // A room can allow more (Rigging ▸ Tail: Polly's weight pin is 17-28 m from where Rick swings the
        // tail, PLAYTEST #11), but only while both artists are in it.
        float Leash()
        {
            var mine = Room.At(transform.position);
            if (mine != null && mine.leash > maxSeparation && Room.At(partner.transform.position) == mine) return mine.leash;
            return maxSeparation;
        }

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
                if (apart.magnitude > Leash())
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

            if (airWalls) v = AirWalls(v, carry, dt);

            bool holding = ScriptMove.HasValue ? ScriptJump : HeldJump();
            float g = Gravity * (v.y < 0f ? fallScale : (holding ? 1f : 1.8f));
            v.y = Mathf.Max(v.y - g * dt, -30f);
            Body.linearVelocity = v;

            if (wish.sqrMagnitude > 0.01f)
                Body.MoveRotation(Quaternion.RotateTowards(Body.rotation, Quaternion.LookRotation(wish), 900f * dt));
        }

        // ---------- air walls ----------

        /// <summary>Number of steps the air walls held the artist back (for tests).</summary>
        public int AirWallHits { get; private set; }
        const float FloorSearch = 60f;

        /// <summary>
        /// Invisible walls along every edge that drops into the void (not along drops onto lower
        /// floors). On the ground, a step is refused if there'd be nothing under the artist; the other
        /// axis still slides, so you glide along the edge. In the air, moving out over empty space is
        /// allowed only toward something to land on within reach, so jumps across gaps still work
        /// but a jump off the side of the level is stopped at the edge. The artist's own carry (a
        /// platform they ride) is never cancelled.
        /// </summary>
        Vector3 AirWalls(Vector3 v, Vector3 carry, float dt)
        {
            Vector3 rel = new Vector3(v.x - carry.x, 0f, v.z - carry.z);
            if (rel.sqrMagnitude < 1e-4f) return v;
            bool onGround = Grounded && v.y <= Mathf.Max(0.01f, _groundVelocity.y + 0.01f);
            Vector3 p = transform.position + carry * dt;
            // The way the artist is actually going first (a diagonal hop onto something diagonal).
            if (MayMove(p, rel, onGround)) return v;
            // Blocked: keep whichever axis is still safe, so the artist slides along the edge.
            bool x = rel.x != 0f && MayMove(p, new Vector3(rel.x, 0f, 0f), onGround);
            bool z = rel.z != 0f && MayMove(p, new Vector3(0f, 0f, rel.z), onGround);
            if (!x) v.x = carry.x;
            if (!z) v.z = carry.z;
            AirWallHits++;
            return v;
        }

        bool MayMove(Vector3 p, Vector3 vel, bool onGround)
        {
            Vector3 dir = vel.normalized;
            // Look a little ahead of the capsule's centre: as far as this step goes, plus a margin,
            // so the centre never passes the edge. (If it did, the capsule's round bottom would roll
            // off it.) A thin probe, so only the floor right under the centre counts.
            float ahead = Mathf.Max(0.12f, vel.magnitude * Time.fixedDeltaTime * 2f);
            Vector3 next = p + dir * ahead;
            if (HasFloor(next, 0.2f, 0.08f, out _)) return true;
            // A narrow seam at the same height (a door slot, a platform that's slightly off) is
            // stepped across, as the capsule spans it.
            for (float s = 0.15f; s <= SeamWidth; s += 0.15f)
                if (HasFloor(next + dir * s, 0.2f, 0.08f, out float y) && Mathf.Abs(y - Feet.y) < 0.45f) return true;
            if (onGround) return false;           // walking: never step off into the void
            // Airborne over (or about to be over) empty space: only toward something to land on,
            // including a ledge up to a jump's height above (Rick jumps ~2.4 m).
            for (float d = 0.5f; d <= airWallReach; d += 0.5f)
                if (HasFloor(p + dir * d, LandingHeadroom, Capsule.radius * 0.6f, out _)) return true;
            return false;
        }

        const float LandingHeadroom = 3f, SeamWidth = 0.6f;

        readonly RaycastHit[] _floorHits = new RaycastHit[8];

        /// <summary>Is there anything solid to stand on straight below <paramref name="p"/> (any depth), searching from <paramref name="above"/> over it?</summary>
        bool HasFloor(Vector3 p, float above, float r, out float y)
        {
            y = 0f;
            Vector3 from = p + Vector3.up * above;
            int n = Physics.SphereCastNonAlloc(from, r, Vector3.down, _floorHits, FloorSearch + above, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = _floorHits[i];
                if (h.collider == Capsule || h.distance <= 0f) continue;
                if (h.normal.y < 0.3f) continue; // a wall's side isn't a floor
                y = h.point.y;
                return true;
            }
            return false;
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
