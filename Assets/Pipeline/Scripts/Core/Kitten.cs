using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The commercial's star, a small dark grey kitten, has wandered into the file too, and it wants
    /// attention. Every so often it pops into the room the artists are working in and makes mischief:
    /// - Nap: it curls up on top of a part the artists can operate. Nobody can select that part
    ///   while the kitten sleeps on it.
    /// - Pounce: it jumps onto an artist's head. That artist walks slowly and can't jump.
    /// Either artist can shoo it by walking up and pressing act, except the one it's riding: shooing
    /// a passenger off your own head takes your partner. The kitten also gets bored and leaves by
    /// itself, so it can cost time but never lock a puzzle.
    ///
    /// Fair-play rules: the first room of each department is kitten-free; it waits a while after the
    /// artists enter a room; it never touches finished (locked) parts, parts being operated, parts an
    /// artist is standing on, or instant buttons; it telegraphs with a puff, a meow and a "!" before
    /// it lands; and it has no collider, so it never blocks a path, a light or a sensor.
    /// </summary>
    public class Kitten : MonoBehaviour
    {
        public static Kitten Current { get; private set; }
        /// <summary>Master switch. Puzzle tests turn it off so visits can't change their timing.</summary>
        public static bool Enabled = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Enabled = true; Current = null; }

        [Header("When it visits")]
        [Tooltip("Room orders the kitten may visit (room 0 is always left in peace).")]
        public int[] rooms = { 1, 2, 3 };
        [Tooltip("Seconds the artists get in a room before the first visit.")]
        public float roomGrace = 18f;
        public float cooldownMin = 40f, cooldownMax = 55f;

        [Header("What it does")]
        public float napTime = 20f;
        public bool pounces;
        public float rideTime = 8f;
        [Tooltip("How close an artist must be to shoo it (or within reach of the part it sleeps on).")]
        public float shooRange = 2.6f;
        public float height = 1.15f;

        public enum State { Away, Arriving, Napping, Riding, Leaving }
        public State Mode { get; private set; } = State.Away;
        public Selectable NapOn { get; private set; }
        public Avatar Riding { get; private set; }
        public bool Visible => Mode != State.Away;
        public Vector3 Position => transform.position;
        public float StateTime => Time.time - _stateAt;
        public int Visits { get; private set; }
        public int Shoos { get; private set; }
        /// <summary>Seconds until the next visit may start (counts only in a room it may visit).</summary>
        public float NextVisitIn => _timer;

        const float HopLength = 2.2f, HopTime = 0.34f, HopPause = 0.22f, NoticeTime = 0.8f, ArriveTimeout = 10f;

        Avatar _goalAvatar;
        Vector3 _seatLocal;
        Room _room, _visitRoom;
        float _timer, _stateAt, _boredAt;
        bool _introduced;

        // hop
        Vector3 _hopFrom, _hopTo;
        float _hopStart = -1f, _restUntil;
        bool _finalHop;
        int _leaveHops;
        Vector3 _leaveDir;

        // look
        Transform _model;
        readonly List<(Transform bone, Quaternion rest)> _bones = new List<(Transform, Quaternion)>();
        Transform[] _tail = new Transform[0];
        Transform _head, _shoulderL, _shoulderR, _thighL, _thighR;

        void Awake()
        {
            Current = this;
            _timer = roomGrace;
            BuildModel();
            Show(false);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (Riding != null && Riding.Rider == this) Riding.Rider = null;
        }

        // ================================================================ visits

        void Update()
        {
            var stage = Stage.Current;
            if (stage == null) return;
            if (!Enabled || stage.Published || stage.Failed) { if (Visible) Scram(); return; }

            var room = Room.At(stage.Midpoint()) ?? stage.CurrentRoom;
            if (room != _room)
            {
                _room = room;
                if (Mode == State.Away) _timer = Mathf.Max(_timer, roomGrace);
            }

            // The artists moved on: the kitten loses interest in the room behind them.
            if (Visible && Mode != State.Leaving && Mode != State.Riding && room != _visitRoom) { Leave(false); return; }

            switch (Mode)
            {
                case State.Away:
                    if (room == null || System.Array.IndexOf(rooms, room.order) < 0) return;
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f && !TryVisit(room)) _timer = 3f;
                    break;
                case State.Arriving: UpdateArrive(); break;
                case State.Napping:
                    if (NapOn == null || !NapOn.isActiveAndEnabled || NapOn.Locked) { Leave(false); break; }
                    transform.position = Seat();
                    if (Time.time >= _boredAt) Leave(false);
                    break;
                case State.Riding:
                    if (Riding == null) { Leave(false); break; }
                    transform.position = Seat();
                    transform.rotation = Quaternion.Euler(0f, Riding.transform.eulerAngles.y, 0f);
                    if (Time.time >= _boredAt) Leave(false);
                    break;
                case State.Leaving: UpdateLeave(); break;
            }
        }

        bool TryVisit(Room room)
        {
            var stage = Stage.Current;
            _visitRoom = room;
            bool tryAvatar = pounces && Visits % 2 == 1;
            for (int pass = 0; pass < 2; pass++, tryAvatar = !tryAvatar)
            {
                if (tryAvatar)
                {
                    if (!pounces) continue;
                    var a = PickAvatar(stage, room);
                    if (a != null) { StartPounce(a); return true; }
                }
                else
                {
                    var s = PickNap(stage, room);
                    if (s != null) { StartNap(s); return true; }
                }
            }
            return false;
        }

        static Room CurrentRoom()
        {
            var stage = Stage.Current;
            return stage != null ? Room.At(stage.Midpoint()) ?? stage.CurrentRoom : null;
        }

        /// <summary>Could the kitten sleep on this part right now?</summary>
        public static bool CanNapOn(Selectable s, Stage stage)
        {
            if (s == null || !s.isActiveAndEnabled || !s.IsModal || s.reach <= 0f) return false;
            if (s.Locked || s.Constrained || s.Operator != null) return false;
            if (s.GetComponentInChildren<Collider>() == null) return false;
            if (stage != null)
                foreach (var a in stage.Avatars)
                    if (a.StandingOn != null && a.StandingOn.transform.IsChildOf(s.transform)) return false;
            return true;
        }

        static Selectable PickNap(Stage stage, Room room)
        {
            Vector3 mid = stage.Midpoint();
            Selectable best = null;
            float bestD = 14f;
            foreach (var s in Selectable.All)
            {
                if (!CanNapOn(s, stage) || Room.At(s.Anchor) != room) continue;
                float d = Vector3.Distance(s.NearestPoint(mid), mid);
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        /// <summary>Comfortably inside the shared view (clear of the HUD bars).</summary>
        static bool OnScreen(Vector3 p)
        {
            var cam = Camera.main;
            if (cam == null) return true;
            Vector3 v = cam.WorldToViewportPoint(p);
            return v.z > 0f && v.x > 0.08f && v.x < 0.92f && v.y > 0.12f && v.y < 0.85f;
        }

        static Vector3 TopOf(Selectable s)
        {
            var b = SolidBounds(s);
            return s.NearestPoint(new Vector3(b.center.x, b.max.y + 5f, b.center.z));
        }

        /// <summary>For tests: when the next visit may start (seconds spent in a room it may visit).</summary>
        public void SetNextVisit(float seconds) => _timer = seconds;

        /// <summary>
        /// A MEOW-MUNCH treat was found: a visiting kitten runs off to eat it, and the next visit waits
        /// at least <paramref name="seconds"/> (or that much longer if it was already away).
        /// </summary>
        public void Treat(float seconds)
        {
            if (Mode != State.Away) { Scram(); _timer = Mathf.Max(_timer, seconds); }
            else _timer = Mathf.Max(0f, _timer) + seconds;
        }

        /// <summary>For tests and debugging: visit the artists' room now (false if nothing to do there).</summary>
        public bool VisitNow()
        {
            var stage = Stage.Current;
            var room = stage != null ? Room.At(stage.Midpoint()) ?? stage.CurrentRoom : null;
            return room != null && Mode == State.Away && TryVisit(room);
        }

        static Avatar PickAvatar(Stage stage, Room room)
        {
            Avatar best = null;
            foreach (var a in stage.Avatars)
            {
                if (!a.Grounded || a.Operating || a.Rider != null || Room.At(a.transform.position) != room) continue;
                if (best == null || Random.value < 0.5f) best = a;
            }
            return best;
        }

        /// <summary>For tests and the level kit: start a nap on <paramref name="s"/> now.</summary>
        public void StartNap(Selectable s)
        {
            if (_visitRoom == null || Mode == State.Away) _visitRoom = CurrentRoom();
            NapOn = s;
            _goalAvatar = null;
            _seatLocal = s.transform.InverseTransformPoint(TopOf(s));
            Arrive();
        }

        /// <summary>For tests: pounce on <paramref name="a"/> now.</summary>
        public void StartPounce(Avatar a)
        {
            _visitRoom = CurrentRoom();
            NapOn = null;
            _goalAvatar = a;
            Arrive();
        }

        Vector3 Seat()
        {
            if (Mode == State.Riding || (_goalAvatar != null && Mode == State.Arriving))
            {
                var a = Mode == State.Riding ? Riding : _goalAvatar;
                return a.transform.position + Vector3.up * (a.HalfHeight - 0.05f);
            }
            return NapOn != null ? NapOn.transform.TransformPoint(_seatLocal) : transform.position;
        }

        static Bounds SolidBounds(Selectable s)
        {
            Bounds b = new Bounds(s.Anchor, Vector3.zero);
            bool any = false;
            foreach (var c in s.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
            }
            return b;
        }

        // ================================================================ arriving

        void Arrive()
        {
            Visits++;
            SetMode(State.Arriving);
            Vector3 seat = Seat();
            // Pop in a few metres to the side (as the camera sees it), away from the artists.
            var cam = Camera.main;
            Vector3 side = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized : Vector3.right;
            Vector3 mid = Stage.Current != null ? Stage.Current.Midpoint() : seat;
            if (Vector3.Dot(seat - mid, side) < 0f) side = -side;
            // Pop in where the players can see it: the far side, else the near side, else closer in.
            Vector3 start = seat + side * 4.4f;
            if (!OnScreen(start)) start = seat - side * 4.4f;
            if (!OnScreen(start)) start = seat + side * 2.2f;
            transform.position = start;
            Face(seat - transform.position);
            Show(true);
            _hopStart = -1f;
            _restUntil = Time.time + NoticeTime;
            _finalHop = false;
            Fx.Poof(transform.position + Vector3.up * 0.3f);
            Sfx.Play(Sfx.Cue.Meow);
            if (!_introduced && Stage.Current != null)
            {
                _introduced = true;
                Stage.Current.Report("The kitten wandered into the file! Walk up to it and press act to shoo it.");
            }
        }

        void UpdateArrive()
        {
            if (_goalAvatar == null && (NapOn == null || !CanNapOn(NapOn, Stage.Current))) { Leave(false); return; }
            if (_goalAvatar != null && (_goalAvatar.Operating || _goalAvatar.Rider != null)) { Leave(false); return; }
            if (StateTime > ArriveTimeout) { Leave(false); return; }
            if (Vector3.Distance(transform.position, Seat()) > 9f) { Leave(false); return; } // ran off: give up

            if (_hopStart < 0f)
            {
                if (Time.time < _restUntil) return;
                Vector3 seat = Seat();
                Vector3 to = seat - transform.position;
                _finalHop = to.magnitude <= HopLength;
                _hopFrom = transform.position;
                _hopTo = _finalHop ? seat : transform.position + to.normalized * HopLength;
                _hopStart = Time.time;
                Face(to);
                return;
            }
            float k = Mathf.Clamp01((Time.time - _hopStart) / HopTime);
            Vector3 end = _finalHop ? Seat() : _hopTo; // the last hop homes in on a moving artist
            transform.position = Arc(_hopFrom, end, k);
            if (k < 1f) return;
            _hopStart = -1f;
            _restUntil = Time.time + HopPause;
            if (_finalHop) Land();
        }

        void Land()
        {
            Fx.Dust(transform.position);
            if (_goalAvatar != null)
            {
                Riding = _goalAvatar;
                Riding.Rider = this;
                _goalAvatar = null;
                SetMode(State.Riding);
                _boredAt = Time.time + rideTime;
                Sfx.Play(Sfx.Cue.Meow, 0.9f, 0.1f);
                Stage.Current?.Report($"The kitten is riding on {Riding.artist}'s head: {Riding.partner?.artist}, shoo it off!");
            }
            else
            {
                SetMode(State.Napping);
                _boredAt = Time.time + napTime;
                Stage.Current?.Report("The kitten is napping on a part: shoo it before you can use it.");
            }
        }

        static Vector3 Arc(Vector3 a, Vector3 b, float k)
        {
            float lift = 0.55f + Mathf.Max(0f, b.y - a.y) * 0.6f;
            return Vector3.Lerp(a, b, k) + Vector3.up * (4f * lift * k * (1f - k));
        }

        // ================================================================ leaving

        /// <summary>Can <paramref name="a"/> shoo the kitten from where they stand?</summary>
        public bool CanShoo(Avatar a)
        {
            if (a == null || Mode == State.Away || Mode == State.Leaving || a == Riding || a.Operating) return false;
            Vector3 d = transform.position - a.transform.position;
            float vertical = Mathf.Abs(d.y);
            d.y = 0f;
            if (d.magnitude <= shooRange && vertical <= Selectable.MaxVertical) return true;
            return Mode == State.Napping && NapOn != null && NapOn.InReach(a.transform.position);
        }

        /// <summary>Act near the kitten: it scampers off. Returns false if it was out of reach.</summary>
        public bool Shoo(Avatar a)
        {
            if (!CanShoo(a)) return false;
            Shoos++;
            Sfx.Play(Sfx.Cue.Shoo);
            Session.Shoos++;
            Stage.Current?.Report($"{a.artist} shooed the kitten away.");
            Leave(true, a.transform.position);
            return true;
        }

        void Leave(bool shooed, Vector3? from = null)
        {
            if (Mode == State.Away || Mode == State.Leaving) return;
            ReleaseRider();
            NapOn = null;
            _goalAvatar = null;
            Vector3 away = transform.position - (from ?? (Stage.Current != null ? Stage.Current.Midpoint() : transform.position - transform.forward));
            away.y = 0f;
            _leaveDir = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;
            _leaveHops = 2;
            _hopStart = -1f;
            _restUntil = Time.time + (shooed ? 0.05f : 0.4f);
            SetMode(State.Leaving);
            if (!shooed) Sfx.Play(Sfx.Cue.Meow, 0.6f, 0.15f);
        }

        void UpdateLeave()
        {
            if (_hopStart < 0f)
            {
                if (Time.time < _restUntil) return;
                if (_leaveHops-- <= 0) { Vanish(); return; }
                _hopFrom = transform.position;
                _hopTo = transform.position + _leaveDir * HopLength * 1.2f;
                _hopStart = Time.time;
                Face(_leaveDir);
                return;
            }
            float k = Mathf.Clamp01((Time.time - _hopStart) / (HopTime * 0.8f));
            transform.position = Arc(_hopFrom, _hopTo, k);
            if (k >= 1f) { _hopStart = -1f; _restUntil = Time.time + 0.08f; }
        }

        void Vanish()
        {
            Fx.Poof(transform.position + Vector3.up * 0.3f);
            Show(false);
            SetMode(State.Away);
            _timer = Random.Range(cooldownMin, cooldownMax);
        }

        /// <summary>Gone at once (undo, a fall, the deadline, publishing).</summary>
        public void Scram()
        {
            if (Mode == State.Away) return;
            ReleaseRider();
            NapOn = null;
            _goalAvatar = null;
            Vanish();
        }

        void ReleaseRider()
        {
            if (Riding != null && Riding.Rider == this) Riding.Rider = null;
            Riding = null;
        }

        void SetMode(State m) { Mode = m; _stateAt = Time.time; }

        public static bool IsNappingOn(Selectable s) =>
            Current != null && Current.Mode == State.Napping && Current.NapOn == s;

        // ================================================================ look

        void Face(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir);
        }

        void Show(bool on)
        {
            if (_model != null) _model.gameObject.SetActive(on);
        }

        void BuildModel()
        {
            var prefab = Resources.Load<GameObject>("CatModel");
            GameObject m;
            if (prefab != null) m = Instantiate(prefab, transform);
            else
            {
                // No art package: a grey placeholder so the mechanic still works.
                m = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(m.GetComponent<Collider>());
                m.transform.SetParent(transform, false);
                m.transform.localRotation = Quaternion.Euler(90, 0, 0);
                m.transform.localPosition = Vector3.up * 0.35f;
                m.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            }
            m.name = "KittenModel";
            _model = m.transform;
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (prefab == null) return;

            // The model's feet are at its origin; it's fitted to the wanted height on its first
            // visible frame (skinned bounds aren't real before the mesh has been skinned once).
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.identity;
            m.transform.localScale = Vector3.one;
            foreach (var sk in m.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sk.updateWhenOffscreen = true;

            Brighten(m);
            Transform Bone(string n) => FindDeep(m.transform, n);
            var tail = new List<Transform>();
            for (int i = 1; i <= 6; i++) if (Bone("Tail" + i) is Transform t) tail.Add(t);
            _tail = tail.ToArray();
            _head = Bone("Head");
            _shoulderL = Bone("ShoulderL"); _shoulderR = Bone("ShoulderR");
            _thighL = Bone("ThighL"); _thighR = Bone("ThighR");
            foreach (var b in new List<Transform>(_tail) { _head, _shoulderL, _shoulderR, _thighL, _thighR })
                if (b != null) _bones.Add((b, b.localRotation));
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) if (FindDeep(c, name) is Transform f) return f;
            return null;
        }

        /// <summary>Lifts the model out of the dark plum set (a little more than the artists: it's small).</summary>
        static void Brighten(GameObject m)
        {
            const float k = 0.45f; // even on the dark Lighting stage the kitten must read at a glance
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    var src = ms[i];
                    if (src == null || src.shader == null || src.shader.name != "Universal Render Pipeline/Lit") continue;
                    var b = new Material(src) { name = src.name + " (Kitten)" };
                    Color e = src.IsKeywordEnabled("_EMISSION") ? src.GetColor("_EmissionColor") : Color.black;
                    b.EnableKeyword("_EMISSION");
                    b.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    b.SetColor("_EmissionColor", e + src.GetColor("_BaseColor") * k);
                    ms[i] = b;
                }
                r.sharedMaterials = ms;
            }
        }

        bool _fitted;
        int _fitFrames;

        void FitHeight()
        {
            if (_fitted || ++_fitFrames < 2) return;
            float s = _model.localScale.x;
            _model.localScale = Vector3.one * s;
            var bounds = new Bounds(_model.position, Vector3.zero);
            foreach (var r in _model.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            float h = bounds.max.y - _model.position.y;
            if (h > 0.01f) _model.localScale = Vector3.one * (s * height / h);
            _fitted = true;
        }

        /// <summary>The model's height above its feet right now (for tests).</summary>
        public float ModelHeight()
        {
            var bounds = new Bounds(_model.position, Vector3.zero);
            foreach (var r in _model.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            return bounds.max.y - _model.position.y;
        }

        void LateUpdate()
        {
            if (!Visible || _model == null) return;
            if (!_fitted) { FitHeight(); if (!_fitted) return; }
            foreach (var (bone, rest) in _bones) bone.localRotation = rest;
            float t = Time.time;
            Vector3 up = transform.up, right = transform.right;
            bool airborne = _hopStart >= 0f;
            bool napping = Mode == State.Napping;

            // Tail: a lazy curl while napping, a quick swish otherwise.
            for (int i = 0; i < _tail.Length; i++)
            {
                float a = napping ? 14f + Mathf.Sin(t * 1.1f - i * 0.5f) * 3f
                                  : Mathf.Sin(t * (Mode == State.Riding ? 9f : 5f) - i * 0.7f) * (8f + i * 2f);
                _tail[i].rotation = Quaternion.AngleAxis(a, up) * _tail[i].rotation;
            }
            // Legs reach out in the air and fold under while napping.
            float reachOut = airborne ? 32f : napping ? 0f : 0f;
            Bend(_shoulderL, right, -reachOut); Bend(_shoulderR, right, -reachOut);
            Bend(_thighL, right, reachOut); Bend(_thighR, right, reachOut);
            // Head: tucked down asleep, looking about otherwise.
            if (_head != null)
            {
                if (napping) _head.rotation = Quaternion.AngleAxis(22f, right) * _head.rotation;
                else _head.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.7f) * 14f, up) * _head.rotation;
            }
            // A sleeping kitten loafs: legs tucked out of sight into the surface, a bit squashed,
            // breathing. A riding kitten crouches into the artist's hair.
            float breathe = napping ? 0.8f + Mathf.Sin(t * 2.2f) * 0.025f : Mode == State.Riding ? 0.9f : 1f;
            float s = _model.localScale.x;
            _model.localScale = new Vector3(s, s * breathe, s);
            _model.localPosition = Vector3.up * (napping ? -0.3f * height : Mode == State.Riding ? -0.08f * height : 0f);
        }

        static void Bend(Transform b, Vector3 axis, float deg)
        {
            if (b != null && deg != 0f) b.rotation = Quaternion.AngleAxis(deg, axis) * b.rotation;
        }
    }
}
