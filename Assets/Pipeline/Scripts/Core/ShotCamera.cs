using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The co-op viewport camera.
    /// - Frames everything that matters: both artists and any object being operated.
    /// - Zooms to fit them (between the room's min and max distance) instead of a fixed distance.
    /// - Looks slightly ahead of where the artists are moving.
    /// - Keeps its focus inside the current room, so the shot never drifts into empty space.
    /// - Each room has its own angle; angle, focus and zoom are all critically damped, so room changes
    ///   are a single smooth move with no snapping or overshoot.
    /// - Never loses an artist: when they split across rooms the focus may sit between those rooms, and
    ///   the zoom goes past the room's preferred maximum whenever that's what it takes to fit both.
    /// - Anything between the camera and an artist is drawn shadows-only (it stays solid), so walls and
    ///   raised bones can't hide the players.
    /// - Room intro (v0.28): the first time the artists walk into a room, the shot widens for a few
    ///   seconds to take in the room's goals (its ghosts, probes, checkpoints and the publish pad), so
    ///   players see what they're working towards before they start.
    /// - Survey (v0.28): holding C (or a gamepad's Y) frames the whole room.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ShotCamera : MonoBehaviour
    {
        public float focusTime = 0.35f;
        public float zoomTime = 0.6f;
        public float angleTime = 0.7f;
        public float lookAhead = 0.35f;
        public float margin = 2.2f;
        [Tooltip("Hard ceiling on zoom-out when fitting both artists overrides the room's maximum.")]
        public float fitCeiling = 48f;

        /// <summary>Room intros on/off (tests turn them off so framing is deterministic).</summary>
        public static bool RoomIntros = true;
        /// <summary>Forces the survey view (for tests).</summary>
        public static bool SurveyOverride;
        public const float IntroSeconds = 3.2f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { RoomIntros = true; SurveyOverride = false; }

        /// <summary>True while the survey key is held (or forced).</summary>
        public static bool Surveying
        {
            get
            {
                if (SurveyOverride) return true;
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.cKey.isPressed) return true;
                foreach (var pad in UnityEngine.InputSystem.Gamepad.all) if (pad.buttonNorth.isPressed) return true;
                return false;
            }
        }

        /// <summary>True while a room intro is widening the shot.</summary>
        public bool InIntro => Time.time < _introUntil;

        readonly HashSet<Room> _introduced = new HashSet<Room>();
        Room _introRoom;
        float _introUntil = -1f;

        Camera _cam;
        Vector3 _focus, _focusVel;
        float _dist, _distVel, _yaw, _yawVel, _pitch, _pitchVel;
        readonly List<Vector3> _points = new List<Vector3>();
        readonly Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> _faded = new Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode>();
        readonly HashSet<Renderer> _occluding = new HashSet<Renderer>();
        readonly RaycastHit[] _hits = new RaycastHit[32];

        void Awake()
        {
            _cam = GetComponent<Camera>();
            // Zoom-to-fit only works in perspective. (The 2D project template's camera is orthographic,
            // which froze the view at a fixed size: PLAYTEST #1.)
            _cam.orthographic = false;
        }

        void Start()
        {
            Compute(out _focus, out _dist, out _yaw, out _pitch);
            Place();
        }

        void LateUpdate()
        {
            if (Stage.Current == null) return;
            if (RoomIntros)
            {
                var entered = Room.At(Stage.Current.Midpoint()) ?? Stage.Current.CurrentRoom;
                // The department's first room holds a little longer: its title card is on screen at first.
                if (entered != null && _introduced.Add(entered))
                { _introRoom = entered; _introUntil = Time.time + IntroSeconds + (_introduced.Count == 1 ? 2f : 0f); }
            }
            Compute(out var focus, out var dist, out var yaw, out var pitch);
            float dt = Time.deltaTime;
            _focus = Vector3.SmoothDamp(_focus, focus, ref _focusVel, focusTime, Mathf.Infinity, dt);
            _dist = Mathf.SmoothDamp(_dist, dist, ref _distVel, zoomTime, Mathf.Infinity, dt);
            _yaw = Mathf.SmoothDampAngle(_yaw, yaw, ref _yawVel, angleTime, Mathf.Infinity, dt);
            _pitch = Mathf.SmoothDampAngle(_pitch, pitch, ref _pitchVel, angleTime, Mathf.Infinity, dt);
            Place();
            FadeOccluders();
        }

        /// <summary>Jumps straight to the settled framing (no smoothing), including occluder fading.</summary>
        public void SnapNow()
        {
            if (_cam == null) Awake();
            Compute(out _focus, out _dist, out _yaw, out _pitch);
            _focusVel = Vector3.zero; _distVel = _yawVel = _pitchVel = 0f;
            Place();
            FadeOccluders();
        }

        void OnDisable()
        {
            foreach (var kv in _faded) if (kv.Key != null) kv.Key.shadowCastingMode = kv.Value;
            _faded.Clear();
        }

        /// <summary>Renderers between the camera and either artist go shadows-only until they're clear.</summary>
        void FadeOccluders()
        {
            _occluding.Clear();
            var stage = Stage.Current;
            if (stage != null)
                foreach (var a in stage.Avatars)
                {
                    Vector3 from = transform.position, to = a.transform.position;
                    Vector3 d = to - from;
                    float len = d.magnitude - 0.8f;
                    if (len <= 0f) continue;
                    int n = Physics.SphereCastNonAlloc(from, 0.35f, d / d.magnitude, _hits, len, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        var c = _hits[i].collider;
                        if (c.attachedRigidbody != null && c.attachedRigidbody.GetComponent<Avatar>() != null) continue;
                        if (a.StandingOn != null && c == a.StandingOn) continue;
                        foreach (var r in c.GetComponentsInChildren<Renderer>()) _occluding.Add(r);
                    }
                    // Decor has no colliders: test its bounds against the same segment.
                    var ray = new Ray(from, d / d.magnitude);
                    foreach (var r in Decor.Renderers)
                    {
                        if (r == null || !r.enabled) continue;
                        var b = r.bounds;
                        b.Expand(0.7f);
                        if (b.IntersectRay(ray, out float hitDist) && hitDist < len) _occluding.Add(r);
                    }
                }
            foreach (var r in _occluding)
                if (r != null && !_faded.ContainsKey(r))
                {
                    _faded[r] = r.shadowCastingMode;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
            _restore.Clear();
            foreach (var kv in _faded) if (kv.Key == null || !_occluding.Contains(kv.Key)) _restore.Add(kv.Key);
            foreach (var r in _restore)
            {
                if (r != null) r.shadowCastingMode = _faded[r];
                _faded.Remove(r);
            }
        }
        readonly List<Renderer> _restore = new List<Renderer>();

        /// <summary>True if a renderer is currently faded because it hides an artist (for tests).</summary>
        public bool IsFaded(Renderer r) => _faded.ContainsKey(r);

        void Place()
        {
            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.SetPositionAndRotation(_focus - rot * Vector3.forward * _dist, rot);
        }

        void Compute(out Vector3 focus, out float dist, out float yaw, out float pitch)
        {
            var stage = Stage.Current;
            _points.Clear();
            Vector3 vel = Vector3.zero;
            if (stage != null)
                foreach (var a in stage.Avatars)
                {
                    _points.Add(a.transform.position);
                    vel += a.Body != null ? a.Body.linearVelocity : Vector3.zero;
                    var belt = a.GetComponent<ToolBelt>();
                    if (belt != null && belt.Active != null) _points.Add(belt.Active.Anchor);
                }
            if (_points.Count == 0) _points.Add(transform.position + transform.forward * 10f);

            // Room intro / survey: also take in the room's goals (intro) or the whole room (survey).
            var here = stage != null ? Room.At(stage.Midpoint()) ?? stage.CurrentRoom : null;
            bool survey = stage != null && here != null && Surveying;
            bool intro = stage != null && _introRoom != null && _introRoom == here && Time.time < _introUntil;
            if (intro || survey)
            {
                float y = 0f;
                foreach (var a in stage.Avatars) y += a.Feet.y;
                y /= Mathf.Max(1, stage.Avatars.Length);
                foreach (var p in GoalsOf(here)) _points.Add(p);
                if (survey)
                {
                    var rb = here.Bounds;
                    float inset = 1.5f;
                    _points.Add(new Vector3(rb.min.x + inset, y, rb.min.z + inset));
                    _points.Add(new Vector3(rb.max.x - inset, y, rb.min.z + inset));
                    _points.Add(new Vector3(rb.min.x + inset, y, rb.max.z - inset));
                    _points.Add(new Vector3(rb.max.x - inset, y, rb.max.z - inset));
                }
            }

            Vector3 mid = Vector3.zero;
            foreach (var p in _points) mid += p;
            mid /= _points.Count;
            if (stage != null && stage.Avatars.Length > 0) vel /= stage.Avatars.Length;
            vel.y = 0f;

            var room = stage != null ? Room.At(stage.Midpoint()) ?? stage.CurrentRoom : null;
            yaw = room != null ? room.yaw : 0f;
            pitch = room != null ? room.pitch : 50f;
            float minD = room != null ? room.minDistance : 12f;
            float maxD = room != null ? room.maxDistance : 22f;

            focus = mid + vel * lookAhead;
            if (room != null)
            {
                // Split across rooms: allow the focus anywhere over the rooms the artists are in.
                Bounds b = room.Bounds;
                if (stage != null)
                    foreach (var a in stage.Avatars)
                        if (Room.At(a.transform.position) is Room r && r != room) b.Encapsulate(r.Bounds);
                b.Expand(-2f);
                focus.x = Mathf.Clamp(focus.x, b.min.x, Mathf.Max(b.min.x, b.max.x));
                focus.z = Mathf.Clamp(focus.z, b.min.z, Mathf.Max(b.min.z, b.max.z));
            }

            // Distance that fits every point inside the view, with a margin.
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up, fwd = rot * Vector3.forward;
            // Read the real frustum from the projection (correct for physical cameras and gate fit too).
            var proj = _cam.projectionMatrix;
            float halfV = 1f / Mathf.Max(0.01f, proj.m11);
            float halfH = 1f / Mathf.Max(0.01f, proj.m00);
            float need = 0f;
            foreach (var p in _points)
            {
                // Perspective: a point nearer the camera (negative depth) needs more distance to fit.
                Vector3 d = p - focus;
                float depth = Vector3.Dot(d, fwd);
                need = Mathf.Max(need, (Mathf.Abs(Vector3.Dot(d, right)) + margin) / halfH - depth);
                need = Mathf.Max(need, (Mathf.Abs(Vector3.Dot(d, up)) + margin) / halfV - depth);
            }
            // A visiting kitten is kept in frame too (it doesn't move the focus, only widens the fit).
            var kitten = Kitten.Current;
            if (kitten != null && kitten.Visible)
                foreach (var p in new[] { kitten.Position, kitten.Position + Vector3.up * kitten.height })
                {
                    Vector3 d = p - focus;
                    float depth = Vector3.Dot(d, fwd);
                    need = Mathf.Max(need, (Mathf.Abs(Vector3.Dot(d, right)) + margin) / halfH - depth);
                    need = Mathf.Max(need, (Mathf.Abs(Vector3.Dot(d, up)) + margin) / halfV - depth);
                }
            // The room's maximum is a preference; keeping both artists in frame wins.
            float ceiling = survey ? fitCeiling * 1.5f : fitCeiling;
            dist = Mathf.Clamp(need, minD, Mathf.Max(maxD, Mathf.Min(need, ceiling)));
        }

        readonly Dictionary<Room, List<Vector3>> _goals = new Dictionary<Room, List<Vector3>>();

        /// <summary>What a room asks for: its deliverables (ghosts, probes, checkpoints) and publish pad.</summary>
        List<Vector3> GoalsOf(Room room)
        {
            if (_goals.TryGetValue(room, out var list)) return list;
            list = new List<Vector3>();
            var b = room.Bounds;
            foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if ((m is IDeliverable || m is PublishPad) && b.Contains(m.transform.position)) list.Add(m.transform.position);
            _goals[room] = list;
            return list;
        }
    }
}
