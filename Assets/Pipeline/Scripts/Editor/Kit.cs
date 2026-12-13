using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pipeline.Building
{
    /// <summary>
    /// Building blocks for the department scenes. Placeholder geometry in the MEOW-MUNCH poster style
    /// (flat colours from <see cref="Palette"/>, plum ink outlines), so layouts stay readable and easy
    /// to change and still sit in the same illustration as the backdrop and the characters.
    /// Rooms run along +Z; the floor's top is y = 0 unless noted.
    /// </summary>
    public class Kit
    {
        public const string Root = "Assets/Pipeline";
        public const string MatDir = Root + "/Materials";

        // Flat poster colours. A little self-light ("glow") keeps them reading as print rather than as
        // lit plastic, matching the backdrop; the set's own Clay family is dressed at runtime.
        public readonly Material Clay = Mat("Clay", Palette.Clay);
        public readonly Material ClayDark = Mat("ClayDark", Palette.ClayDark, emissive: true, glow: 0.2f);
        public readonly Material ClayLight = Mat("ClayLight", Palette.ClayLight, emissive: true, glow: 0.18f);
        public readonly Material Ghost = Mat("Ghost", Palette.Ghost, transparent: true);
        public readonly Material PollyMat = Mat("Polly", Palette.Polly, emissive: true, glow: 0.3f);
        public readonly Material RickMat = Mat("Rick", Palette.RickBright, emissive: true, glow: 0.25f);
        public readonly Material RickGlow = Mat("RickGlow", Palette.RickBright, emissive: true, glow: 0.5f);
        public readonly Material Dark = Mat("Wire", Palette.Wire, emissive: true, glow: 0.25f);
        public readonly Material Icon = Mat("Icon", Palette.Cream, emissive: true, glow: 0.25f);
        public readonly Material Pin = Mat("Pin", Palette.Polly, emissive: true, glow: 0.3f);
        public readonly Material Pad = Mat("Pad", Palette.Plum, emissive: true, glow: 0.25f);
        public readonly Material BoneMat = Mat("Bone", Palette.Bone, emissive: true, glow: 0.3f);
        public readonly Material KeyMat = Mat("Keyframe", Palette.Keyframe, emissive: true, glow: 0.45f);
        public readonly Material LampMat = Mat("Lamp", Palette.Light, emissive: true, glow: 1f);
        public readonly Material FrameTileMat = Mat("RenderTile", Palette.Cream, emissive: true, glow: 0.15f);
        public readonly Material LineMat = UnlitMat("FrustumLine", Palette.Frame);
        public readonly Material KeyMatLight = Mat("Animatable", Palette.Hex("FFE6A6"), emissive: true, glow: 0.18f);
        public readonly Material CatFur = Mat("CatFur", Palette.CatFur);
        public readonly Material CatEye = Mat("CatEye", Palette.CatEye, emissive: true, glow: 0.9f);
        public readonly Material Coral = Mat("Coral", Palette.Coral, emissive: true, glow: 0.2f);
        public readonly Material Plum = Mat("Plum", Palette.Plum, emissive: true, glow: 0.2f);
        public readonly Material Cream = Mat("Cream", Palette.Cream, emissive: true, glow: 0.2f);
        public readonly Material AxisX = Mat("AxisX", Palette.AxisX, emissive: true, glow: 0.6f);
        public readonly Material AxisY = Mat("AxisY", Palette.AxisY, emissive: true, glow: 0.6f);
        public readonly Material Ink = InkMat();

        readonly Transform _set = new GameObject("Set").transform;
        readonly Transform _props = new GameObject("Props").transform;
        readonly Transform _rooms = new GameObject("Rooms").transform;
        readonly List<Avatar> _avatars = new List<Avatar>();
        readonly List<GameObject> _slabs = new List<GameObject>();   // walkable slabs, for undersides
        readonly Dictionary<string, Room> _roomsByName = new Dictionary<string, Room>();

        public Transform Set => _set;

        // =========================== geometry ===========================

        public GameObject Block(string name, Vector3 center, Vector3 size, Material mat, Transform parent = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : _set, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            Outline(go);
            if (collider && parent == null && mat == Clay && size.x >= 3f && size.z >= 2f) _slabs.Add(go);
            return go;
        }

        /// <summary>
        /// v0.30 room shapes: a 3 m-wide side extension of a deck, outside x = ±7 (side = -1 left,
        /// +1 right), so a room's floor plan becomes an L, a raised balcony/terrace or a sunken bay.
        /// The runtime air walls treat it like any other floor.
        /// </summary>
        public GameObject Wing(string name, int side, float z0, float z1, float top, float thickness = 2f) =>
            Floor(name, z0, z1, top, 1.5f, side * 8.5f, thickness);

        /// <summary>Floor slab spanning x = ±halfWidth, z = [z0, z1], top at y = top.</summary>
        public GameObject Floor(string name, float z0, float z1, float top = 0f, float halfWidth = 7f, float x = 0f, float thickness = 2f) =>
            Block(name, new Vector3(x, top - thickness * 0.5f, (z0 + z1) * 0.5f), new Vector3(halfWidth * 2f, thickness, z1 - z0), Clay);

        public GameObject Prop(PrimitiveType type, string name, Vector3 center, Vector3 size, Material mat, Transform parent = null, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent != null ? parent : _props, false);
            go.transform.position = center;
            go.transform.rotation = rot ?? Quaternion.identity;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Outline(go);
            return go;
        }

        static readonly string[] NoOutline = { "Ghost", "Marker", "AxisX", "AxisY", "DressCap" };

        /// <summary>
        /// Gives a solid piece of the set a plum ink outline like the characters'. Skips ghosts, flat
        /// markers, very thin parts and the placeholder artists (they get their own models).
        /// </summary>
        public void Outline(GameObject go, float thickness = 0.05f)
        {
            var r = go.GetComponent<MeshRenderer>();
            var mf = go.GetComponent<MeshFilter>();
            if (r == null || mf == null || r.sharedMaterial == null || r.sharedMaterial.renderQueue >= 2900) return;
            if (System.Array.IndexOf(NoOutline, go.name) >= 0 || go.GetComponentInParent<Avatar>() != null) return;
            Vector3 world = Vector3.Scale(mf.sharedMesh.bounds.size, go.transform.lossyScale);
            // Skip slivers (strips, rods); flat discs and plates still get a rim.
            float a = Mathf.Abs(world.x), b = Mathf.Abs(world.y), c = Mathf.Abs(world.z);
            float min = Mathf.Min(a, b, c), mid = a + b + c - min - Mathf.Max(a, b, c);
            if (min < 0.035f || mid < 0.12f) return;

            var hull = new GameObject("Outline");
            hull.transform.SetParent(go.transform, false);
            hull.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var hr = hull.AddComponent<MeshRenderer>();
            hr.sharedMaterial = Ink;
            hr.shadowCastingMode = ShadowCastingMode.Off;
            hr.receiveShadows = false;
            var ink = hull.AddComponent<InkOutline>();
            ink.thickness = thickness;
            ink.source = r;
        }

        // =========================== rooms ===========================

        public Room Room(string name, int order, float z0, float z1, Vector3 pollySpawn, Vector3 rickSpawn,
                         float yaw = 0f, float pitch = 48f, float minDistance = 12f, float maxDistance = 24f, float floorY = 0f)
        {
            var go = new GameObject("Room_" + name);
            go.transform.SetParent(_rooms, false);
            go.transform.position = new Vector3(0, floorY + 4f, (z0 + z1) * 0.5f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(20f, 22f, z1 - z0);
            var r = go.AddComponent<Room>();
            r.order = order; r.yaw = yaw; r.pitch = pitch; r.minDistance = minDistance; r.maxDistance = maxDistance;
            r.pollySpawn = Marker("PollySpawn", pollySpawn, go.transform);
            r.rickSpawn = Marker("RickSpawn", rickSpawn, go.transform);
            _roomsByName[name] = r;
            return r;
        }

        /// <summary>Text guidance for a room: goal, first tip, and two escalating hints.</summary>
        public RoomGuide Guide(string room, string title, string goal, string tip1, string tip2 = "", string tip3 = "")
        {
            var g = _roomsByName[room].gameObject.AddComponent<RoomGuide>();
            g.title = title; g.goal = goal; g.tip1 = tip1; g.tip2 = tip2; g.tip3 = tip3;
            return g;
        }

        static Transform Marker(string name, Vector3 p, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = p;
            return t;
        }

        // =========================== selectables ===========================

        T Selectable<T>(GameObject go, bool moving = true) where T : Selectable
        {
            go.transform.SetParent(_props, true);
            if (moving)
            {
                if (!go.TryGetComponent<Rigidbody>(out var rb)) rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                if (!go.TryGetComponent<Motion>(out _)) go.AddComponent<Motion>();
            }
            var s = go.AddComponent<T>();
            s.highlight = go.GetComponentsInChildren<Renderer>();
            return s;
        }

        public Grabbable Grab(string name, Vector3 center, Vector3 size, Vector3 min, Vector3 max, bool x = true, bool y = false, bool z = true, Material mat = null)
        {
            var go = Block(name, center, size, mat ?? ClayLight);
            var g = Selectable<Grabbable>(go);
            g.axisX = x; g.axisY = y; g.axisZ = z;
            g.boundsMin = min; g.boundsMax = max;
            return g;
        }

        public Scalable ScaleBox(string name, Vector3 baseCenter, float unit, float factor, float min, float max)
        {
            var go = Block(name, baseCenter + Vector3.up * unit * factor * 0.5f, Vector3.one * unit * factor, ClayLight);
            var s = Selectable<Scalable>(go);
            s.unitSize = Vector3.one * unit; s.minScale = min; s.maxScale = max;
            return s;
        }

        public Extrudable Column(string name, Vector3 baseCenter, Vector2 footprint, float height, float min, float max, float reach = 3.2f)
        {
            var go = Block(name, baseCenter + Vector3.up * height * 0.5f, new Vector3(footprint.x, height, footprint.y), ClayLight);
            var e = Selectable<Extrudable>(go);
            e.minHeight = min; e.maxHeight = max; e.reach = reach;
            return e;
        }

        /// <summary>A bone: a pivot with a platform slab extending along +localZ, rotating about <paramref name="axis"/>.</summary>
        public Rotatable Bone(string name, Vector3 pivot, Quaternion rest, float length, float width, Vector3 axis,
                              float minAngle, float maxAngle, Motion follow = null, string label = "Rotate bone")
        {
            var go = new GameObject(name);
            go.transform.position = pivot;
            go.transform.rotation = rest;
            Block("Slab", pivot + rest * new Vector3(0, -0.25f, length * 0.5f), new Vector3(width, 0.5f, length), BoneMat, go.transform)
                .transform.rotation = rest;
            Prop(PrimitiveType.Sphere, "Joint", pivot, Vector3.one * 0.9f, BoneMat, go.transform);
            go.AddComponent<Rigidbody>().isKinematic = true;
            var m = go.AddComponent<Motion>();
            m.follow = follow;
            var r = Selectable<Rotatable>(go);
            r.axis = axis; r.minAngle = minAngle; r.maxAngle = maxAngle; r.label = label;
            r.stickAxis = 1;
            r.reach = 4f;
            return r;
        }

        /// <summary>A platform Polly can pose (Grab) and Rick can key (Insert Keyframe).</summary>
        public Animated Keyed(string name, Vector3 center, Vector3 size, Vector3 min, Vector3 max, bool x, bool y, bool z, float reach = 3.2f)
        {
            var g = Grab(name, center, size, min, max, x, y, z, KeyMatLight);
            g.reach = reach;
            var a = g.gameObject.AddComponent<Animated>();
            a.onionMaterial = Ghost;
            a.highlight = g.highlight;
            a.reach = reach;
            // Keyframe diamond on top so it reads as animatable.
            Prop(PrimitiveType.Cube, "Diamond", center + Vector3.up * (size.y * 0.5f + 0.25f), Vector3.one * 0.3f, KeyMat, g.transform, Quaternion.Euler(45, 0, 45));
            return a;
        }

        /// <summary>Jump-to-start, jump-to-end and play/pause buttons in a row.</summary>
        public void TimelineButtons(Vector3 floor, Vector3 step)
        {
            var actions = new[] { TimelineButton.Action.ToStart, TimelineButton.Action.PlayPause, TimelineButton.Action.ToEnd };
            for (int i = 0; i < actions.Length; i++)
            {
                Vector3 p = floor + step * i;
                var go = new GameObject("Timeline_" + actions[i]);
                go.transform.SetParent(_props, false);
                go.transform.position = p;
                Prop(PrimitiveType.Cylinder, "Post", p + Vector3.up * 0.45f, new Vector3(0.18f, 0.45f, 0.18f), ClayDark, go.transform);
                var icon = Prop(actions[i] == TimelineButton.Action.PlayPause ? PrimitiveType.Sphere : PrimitiveType.Cube, "Icon",
                                p + Vector3.up * 1.05f, new Vector3(0.5f, 0.4f, 0.12f), Icon, go.transform,
                                actions[i] == TimelineButton.Action.PlayPause ? (Quaternion?)null : Quaternion.Euler(0, 0, 45));
                var b = go.AddComponent<TimelineButton>();
                b.action = actions[i];
                b.icon = icon.GetComponent<Renderer>();
                b.highlight = new[] { b.icon };
                b.reach = 1.3f;
            }
        }

        public Renderer[] OnionGhosts(Vector3 first, Vector3 last, Vector3 size) => new[]
        {
            GhostShape(PrimitiveType.Cube, first, size * 1.01f),
            GhostShape(PrimitiveType.Cube, last, size * 1.01f),
        };

        public KeyCheck Check(string label, Animated subject, Vector3 first, Vector3 last, Vector3 size)
        {
            var go = new GameObject("KeyCheck_" + label);
            go.transform.SetParent(_set, false);
            go.transform.position = first;
            var c = go.AddComponent<KeyCheck>();
            c.label = label; c.subject = subject; c.firstPose = first; c.lastPose = last;
            c.ghost = OnionGhosts(first, last, size);
            return c;
        }

        /// <summary>
        /// A spot lamp aimed (at rest) at <paramref name="aimAt"/>. Optionally on a rail along X
        /// (Polly slides it) and/or yaw-rotatable (Rick aims it), starting <paramref name="startYaw"/> off its rest aim.
        /// </summary>
        public StageLamp Lamp(string name, Vector3 pos, Vector3 aimAt, float range, float cone, bool rail = false,
                              float railMin = 0f, float railMax = 0f, bool aim = false, float startYaw = 0f, bool railAlongZ = false)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(aimAt - pos);
            var head = Block("Head", pos - go.transform.forward * 0.2f, new Vector3(0.7f, 0.7f, 0.9f), ClayDark, go.transform);
            head.transform.rotation = go.transform.rotation;
            var bulb = Prop(PrimitiveType.Sphere, "Bulb", pos + go.transform.forward * 0.25f, Vector3.one * 0.5f, LampMat, go.transform);
            var lightGo = new GameObject("Spot");
            lightGo.transform.SetParent(go.transform, false);
            var spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = cone; spot.innerSpotAngle = cone * 0.7f;
            spot.range = range * 1.3f; spot.intensity = 22f;
            spot.color = Palette.Light; spot.shadows = LightShadows.Soft;
            var lamp = go.AddComponent<StageLamp>();
            lamp.range = range; lamp.coneAngle = cone; lamp.spot = spot; lamp.bulb = bulb.GetComponent<Renderer>();
            lamp.invert = true; // on unless a switch powers it off
            if (rail)
            {
                var g = Selectable<Grabbable>(go);
                g.axisX = !railAlongZ; g.axisZ = railAlongZ; g.axisY = false;
                g.boundsMin = railAlongZ ? new Vector3(pos.x, pos.y, railMin) : new Vector3(railMin, pos.y, pos.z);
                g.boundsMax = railAlongZ ? new Vector3(pos.x, pos.y, railMax) : new Vector3(railMax, pos.y, pos.z);
                g.snap = 0.5f;
                if (railAlongZ)
                    Block("Rail", new Vector3(pos.x, pos.y - 0.6f, (railMin + railMax) * 0.5f), new Vector3(0.12f, 0.12f, railMax - railMin + 1f), ClayDark, _set, false);
                else
                    Block("Rail", new Vector3((railMin + railMax) * 0.5f, pos.y - 0.6f, pos.z), new Vector3(railMax - railMin + 1f, 0.12f, 0.12f), ClayDark, _set, false);
            }
            if (aim)
            {
                var r = Selectable<Rotatable>(go);
                r.axis = Vector3.up; r.minAngle = -180f; r.maxAngle = 180f; r.startAngle = startYaw;
                r.stickAxis = 0; r.label = "Aim lamp"; r.snap = 7.5f; r.speed = 60f;
            }
            if (!rail && !aim) go.transform.SetParent(_props, true);
            return lamp;
        }

        public LitSurface LitTile(string name, Vector3 center, Vector3 size)
        {
            var go = Block(name, center, size, ClayLight);
            var lit = go.AddComponent<LitSurface>();
            lit.solidCollider = go.GetComponent<Collider>();
            lit.surface = go.GetComponent<Renderer>();
            lit.litMaterial = ClayLight; lit.darkMaterial = Ghost;
            return lit;
        }

        public ShadowSensor Sensor(Vector3 pos, params Powered[] targets)
        {
            var eye = Prop(PrimitiveType.Sphere, "ExposureSensor", pos, Vector3.one * 0.5f, LampMat);
            var s = eye.AddComponent<ShadowSensor>();
            s.eye = eye.GetComponent<Renderer>();
            s.targets = targets;
            return s;
        }

        public LightTarget LightProbe(string label, Vector3 pos, Renderer[] glow, params StageLamp[] lamps)
        {
            var go = new GameObject("LightTarget_" + label);
            go.transform.SetParent(_set, false);
            go.transform.position = pos;
            var t = go.AddComponent<LightTarget>();
            t.label = label; t.lamps = lamps; t.glow = glow;
            return t;
        }

        /// <summary>The film's render camera on a tripod: optional dolly rail along X (Grab) and pan (Rotate).</summary>
        public RenderCam RenderCamera(string name, Vector3 pos, Vector3 aimAt, float fov, bool dolly = false, float railMin = 0f,
                                      float railMax = 0f, bool pan = false, float startPan = 0f, float far = 40f, bool railAlongZ = false)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(aimAt - pos));
            var body = Block("Body", pos - go.transform.forward * 0.35f, new Vector3(0.8f, 0.6f, 1.0f), Dark, go.transform);
            body.transform.rotation = go.transform.rotation;
            var lens = Prop(PrimitiveType.Cylinder, "Lens", pos + go.transform.forward * 0.25f, new Vector3(0.4f, 0.2f, 0.4f), Coral, go.transform,
                            go.transform.rotation * Quaternion.Euler(90, 0, 0));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.3f; cam.farClipPlane = far; cam.enabled = false;
            var lines = go.AddComponent<LineRenderer>();
            lines.sharedMaterial = LineMat; lines.widthMultiplier = 0.04f; lines.useWorldSpace = true;
            lines.startColor = lines.endColor = Palette.Frame;
            lines.shadowCastingMode = ShadowCastingMode.Off;
            var rc = go.AddComponent<RenderCam>();
            rc.frustumLines = lines;
            rc.drawDistance = 12f;
            if (dolly)
            {
                var g = Selectable<Grabbable>(go);
                g.axisX = !railAlongZ; g.axisY = false; g.axisZ = railAlongZ;
                g.boundsMin = railAlongZ ? new Vector3(pos.x, pos.y, railMin) : new Vector3(railMin, pos.y, pos.z);
                g.boundsMax = railAlongZ ? new Vector3(pos.x, pos.y, railMax) : new Vector3(railMax, pos.y, pos.z);
                if (railAlongZ)
                    Block("DollyTrack", new Vector3(pos.x, pos.y - 0.4f, (railMin + railMax) * 0.5f), new Vector3(0.6f, 0.1f, railMax - railMin + 1.5f), ClayDark, _set, false);
                else
                    Block("DollyTrack", new Vector3((railMin + railMax) * 0.5f, 0.05f, pos.z), new Vector3(railMax - railMin + 1.5f, 0.1f, 0.6f), ClayDark, _set, false);
            }
            if (pan)
            {
                var r = Selectable<Rotatable>(go);
                r.axis = Vector3.up; r.minAngle = -120f; r.maxAngle = 120f; r.startAngle = startPan;
                r.stickAxis = 0; r.label = "Pan camera"; r.snap = 5f; r.speed = 45f;
            }
            if (!dolly && !pan) go.transform.SetParent(_props, true);
            Prop(PrimitiveType.Cylinder, "Tripod", new Vector3(pos.x, pos.y * 0.5f, pos.z), new Vector3(0.15f, pos.y * 0.5f, 0.15f), ClayDark, dolly ? go.transform : null);
            return rc;
        }

        public FramedSurface FramedTile(string name, Vector3 center, Vector3 size, ClipWindow clip = null, RenderCam frame = null)
        {
            var go = Block(name, center, size, FrameTileMat);
            var f = go.AddComponent<FramedSurface>();
            f.clip = clip; f.frame = frame;
            f.solidCollider = go.GetComponent<Collider>();
            f.surface = go.GetComponent<Renderer>();
            f.inMaterial = FrameTileMat; f.outMaterial = Ghost;
            return f;
        }

        public ReachZone Checkpoint(string label, Vector3 floorCenter, Vector3 size)
        {
            var go = new GameObject("Checkpoint_" + label);
            go.transform.SetParent(_set, false);
            go.transform.position = floorCenter + Vector3.up * size.y * 0.5f;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            var z = go.AddComponent<ReachZone>();
            z.label = label;
            Block("Marker", floorCenter + Vector3.up * 0.02f, new Vector3(size.x, 0.04f, 0.15f), AxisY, go.transform, false);
            return z;
        }

        /// <summary>A rig control widget (a ring on a post) that drives other bones by copying its angle.</summary>
        public Rotatable Control(string name, Vector3 floor, float minAngle, float maxAngle, float startAngle, string label, params Rotatable[] drives)
        {
            var go = new GameObject(name);
            go.transform.position = floor + Vector3.up * 1.1f;
            Prop(PrimitiveType.Cylinder, "Post", floor + Vector3.up * 0.5f, new Vector3(0.2f, 0.5f, 0.2f), ClayDark).transform.SetParent(_set, true);
            Prop(PrimitiveType.Cylinder, "Ring", go.transform.position, new Vector3(1.3f, 0.03f, 1.3f), RickGlow, go.transform);
            Prop(PrimitiveType.Cube, "Pointer", go.transform.position + new Vector3(0, 0.05f, 0.45f), new Vector3(0.12f, 0.08f, 0.6f), RickGlow, go.transform);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<Motion>();
            var r = Selectable<Rotatable>(go);
            r.axis = Vector3.up; r.minAngle = minAngle; r.maxAngle = maxAngle; r.startAngle = startAngle;
            r.label = label; r.stickAxis = 0; r.reach = 2.2f; r.drives = drives;
            return r;
        }

        /// <summary>Locks a selectable until something powers it; shows a small red/orange lamp.</summary>
        public Constraint Lock(Selectable target, Vector3 lampPos)
        {
            var lamp = Prop(PrimitiveType.Sphere, "WeightLamp", lampPos, Vector3.one * 0.35f, Icon);
            var c = lamp.AddComponent<Constraint>();
            c.target = target;
            c.indicator = lamp.GetComponent<Renderer>();
            return c;
        }

        public Switch Button(string name, Vector3 floor, string label, bool toggle, params Powered[] targets)
        {
            var go = new GameObject(name);
            go.transform.position = floor;
            Prop(PrimitiveType.Cylinder, "Post", floor + Vector3.up * 0.45f, new Vector3(0.18f, 0.45f, 0.18f), ClayDark, go.transform);
            var icon = Prop(PrimitiveType.Cube, "Icon", floor + Vector3.up * 1.05f, new Vector3(0.7f, 0.45f, 0.12f), Icon, go.transform);
            var sw = Selectable<Switch>(go, moving: false);
            sw.icon = icon.GetComponent<Renderer>();
            sw.highlight = new[] { sw.icon };
            sw.label = label; sw.toggle = toggle; sw.targets = targets;
            sw.reach = 1.8f;
            return sw;
        }

        // =========================== world ===========================

        /// <summary>Geometry that only exists while its Visibility is on (the Outliner eye).</summary>
        public Visibility Hidden(string name, Vector3 center, Vector3 size, bool startVisible = false)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_set, false);
            var solid = Block("Solid", center, size, Clay, root);
            var ghost = Block("Ghost", center, size, Ghost, root, false);
            ghost.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var v = root.gameObject.AddComponent<Visibility>();
            v.solid = solid; v.ghost = ghost.GetComponent<Renderer>();
            v.invert = startVisible;
            return v;
        }

        /// <summary>
        /// A translucent barrier that stays solid until something powers it (e.g. a slot finishing), then
        /// disappears completely. Closes routes that would skip a room's deliverable.
        /// </summary>
        public Visibility Barrier(string name, Vector3 center, Vector3 size)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_set, false);
            var solid = Block("Solid", center, size, Ghost, root);
            solid.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var v = root.gameObject.AddComponent<Visibility>();
            v.solid = solid;
            v.invert = true; // on (solid) until powered (and again if undo reopens the slot)
            return v;
        }

        /// <summary>
        /// Hides an existing object (e.g. a tool Polly will operate) until a switch shows it, leaving a
        /// ghost outline of it so players can see what the switch brings back.
        /// </summary>
        public Visibility HideUntilShown(string name, GameObject target)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_set, false);
            var b = target.GetComponent<Renderer>().bounds;
            var ghost = Block("Ghost", b.center, b.size, Ghost, root, false);
            ghost.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var v = root.gameObject.AddComponent<Visibility>();
            v.solid = target; v.ghost = ghost.GetComponent<Renderer>();
            return v;
        }

        public Renderer GhostShape(PrimitiveType type, Vector3 center, Vector3 size, Quaternion? rot = null)
        {
            var g = Prop(type, "Ghost", center, size, Ghost, null, rot);
            var r = g.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        public Slot Slot(string label, Renderer[] ghosts, bool lockOnMatch, params Slot.Requirement[] reqs)
        {
            var go = new GameObject("Slot_" + label);
            go.transform.SetParent(_set, false);
            if (ghosts.Length > 0 && ghosts[0] != null) go.transform.position = ghosts[0].transform.position;
            var s = go.AddComponent<Slot>();
            s.label = label;
            s.ghost = ghosts;
            s.lockOnMatch = lockOnMatch;
            s.requirements.AddRange(reqs);
            return s;
        }

        public static Slot.Requirement At(Selectable s, Vector3 p, float tol = 0.3f) =>
            new Slot.Requirement { subject = s, kind = Pipeline.Slot.Kind.Position, position = p, tolerance = tol };
        public static Slot.Requirement Value(Selectable s, Slot.Kind kind, float v, float tol) =>
            new Slot.Requirement { subject = s, kind = kind, value = v, tolerance = tol };

        public WeightPlate Plate(Vector3 floor, params Powered[] targets)
        {
            var go = new GameObject("PinPlate");
            go.transform.SetParent(_set, false);
            go.transform.position = floor;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true; box.center = new Vector3(0, 0.5f, 0); box.size = new Vector3(1.6f, 1f, 1.6f);
            var visual = Block("Plate", floor + Vector3.up * 0.04f, new Vector3(1.7f, 0.08f, 1.7f), Pin, go.transform, false);
            var p = go.AddComponent<WeightPlate>();
            p.plate = visual.GetComponent<Renderer>();
            p.targets = targets;
            return p;
        }

        public PublishPad Publish(Vector3 floor)
        {
            var go = new GameObject("Publish");
            go.transform.SetParent(_set, false);
            go.transform.position = floor;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true; box.center = new Vector3(0, 1f, 0); box.size = new Vector3(4f, 2f, 3f);
            var visual = Block("Pad", floor + Vector3.up * 0.05f, new Vector3(4.2f, 0.1f, 3.2f), Pad, go.transform, false);
            Block("FrameL", floor + new Vector3(-2.1f, 1.4f, 0), new Vector3(0.15f, 2.8f, 0.15f), ClayDark, go.transform, false);
            Block("FrameR", floor + new Vector3(2.1f, 1.4f, 0), new Vector3(0.15f, 2.8f, 0.15f), ClayDark, go.transform, false);
            Block("FrameTop", floor + new Vector3(0, 2.8f, 0), new Vector3(4.35f, 0.15f, 0.15f), ClayDark, go.transform, false);
            var p = go.AddComponent<PublishPad>();
            p.pad = visual.GetComponent<Renderer>();
            return p;
        }

        // =========================== the artists ===========================

        public void Artists(Vector3 pollyFeet, Vector3 rickFeet)
        {
            _avatars.Add(MakePolly(pollyFeet));
            _avatars.Add(MakeRick(rickFeet));
        }

        Avatar Base(string name, Vector3 feet, float radius, float height, float mass)
        {
            var go = new GameObject(name);
            go.transform.position = feet + Vector3.up * height * 0.5f;
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = radius; col.height = height;
            col.sharedMaterial = Slippery();
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            var a = go.AddComponent<Avatar>();
            go.AddComponent<ToolBelt>();
            return a;
        }

        Avatar MakePolly(Vector3 feet)
        {
            var a = Base("Polly", feet, 0.5f, 1.4f, 3f);
            a.artist = Artist.Polly; a.slot = 0;
            a.runSpeed = 4.6f; a.jumpHeight = 1.25f;
            // A chunky low-poly figure: block body, block head, headphone cylinders.
            Prop(PrimitiveType.Cube, "Body", feet + new Vector3(0, 0.55f, 0), new Vector3(0.95f, 0.9f, 0.75f), PollyMat, a.transform);
            Prop(PrimitiveType.Cube, "Head", feet + new Vector3(0, 1.2f, 0), new Vector3(0.62f, 0.45f, 0.58f), PollyMat, a.transform);
            Prop(PrimitiveType.Cylinder, "PhoneL", feet + new Vector3(-0.36f, 1.22f, 0), new Vector3(0.18f, 0.06f, 0.18f), Dark, a.transform, Quaternion.Euler(0, 0, 90));
            Prop(PrimitiveType.Cylinder, "PhoneR", feet + new Vector3(0.36f, 1.22f, 0), new Vector3(0.18f, 0.06f, 0.18f), Dark, a.transform, Quaternion.Euler(0, 0, 90));
            Prop(PrimitiveType.Cube, "Visor", feet + new Vector3(0, 1.24f, 0.3f), new Vector3(0.45f, 0.1f, 0.04f), Dark, a.transform);
            return a;
        }

        Avatar MakeRick(Vector3 feet)
        {
            var a = Base("Rick", feet, 0.32f, 1.2f, 1f);
            a.artist = Artist.Rick; a.slot = 1;
            a.runSpeed = 6f; a.jumpHeight = 2.4f;
            // An armature: thin bones with a glowing control circle; no shadows (it never renders).
            var parts = new List<GameObject>
            {
                Prop(PrimitiveType.Cube, "Spine", feet + new Vector3(0, 0.75f, 0), new Vector3(0.16f, 0.7f, 0.16f), RickMat, a.transform),
                Prop(PrimitiveType.Cube, "Skull", feet + new Vector3(0, 1.18f, 0), new Vector3(0.3f, 0.3f, 0.3f), RickMat, a.transform, Quaternion.Euler(45, 0, 45)),
                Prop(PrimitiveType.Cube, "LegL", feet + new Vector3(-0.12f, 0.2f, 0), new Vector3(0.1f, 0.42f, 0.1f), RickMat, a.transform),
                Prop(PrimitiveType.Cube, "LegR", feet + new Vector3(0.12f, 0.2f, 0), new Vector3(0.1f, 0.42f, 0.1f), RickMat, a.transform),
                Prop(PrimitiveType.Cube, "Arms", feet + new Vector3(0, 0.95f, 0), new Vector3(0.85f, 0.08f, 0.08f), RickMat, a.transform),
                Prop(PrimitiveType.Cylinder, "Control", feet + new Vector3(0, 0.5f, 0), new Vector3(1.0f, 0.01f, 1.0f), RickGlow, a.transform),
            };
            foreach (var p in parts) p.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return a;
        }

        // =========================== the commercial ===========================

        public Transform Cat(Vector3 feet, float scale = 1f, float yaw = 180f)
        {
            var root = new GameObject("Cat").transform;
            root.SetParent(_props, false);
            root.position = feet;
            Vector3 P(float x, float y, float z) => feet + new Vector3(x, y, z) * scale;
            Vector3 S(float x, float y, float z) => new Vector3(x, y, z) * scale;
            Prop(PrimitiveType.Capsule, "Body", P(0, 0.55f, 0), S(0.42f, 0.55f, 0.42f), CatFur, root, Quaternion.Euler(90, 0, 0));
            foreach (var (n, x, z) in new[] { ("LegFL", -0.13f, 0.35f), ("LegFR", 0.13f, 0.35f), ("LegBL", -0.13f, -0.35f), ("LegBR", 0.13f, -0.35f) })
                Prop(PrimitiveType.Cube, n, P(x, 0.2f, z), S(0.09f, 0.4f, 0.09f), CatFur, root);
            Prop(PrimitiveType.Sphere, "Head", P(0, 0.95f, 0.55f), S(0.42f, 0.38f, 0.38f), CatFur, root);
            Prop(PrimitiveType.Cube, "EarL", P(-0.12f, 1.17f, 0.55f), S(0.1f, 0.16f, 0.05f), CatFur, root, Quaternion.Euler(0, 0, 18));
            Prop(PrimitiveType.Cube, "EarR", P(0.12f, 1.17f, 0.55f), S(0.1f, 0.16f, 0.05f), CatFur, root, Quaternion.Euler(0, 0, -18));
            Prop(PrimitiveType.Sphere, "EyeL", P(-0.09f, 0.98f, 0.73f), S(0.11f, 0.11f, 0.05f), CatEye, root);
            Prop(PrimitiveType.Sphere, "EyeR", P(0.09f, 0.98f, 0.73f), S(0.11f, 0.11f, 0.05f), CatEye, root);
            Prop(PrimitiveType.Cube, "Tail", P(0, 0.85f, -0.62f), S(0.06f, 0.6f, 0.06f), CatFur, root, Quaternion.Euler(-30, 0, 0));
            root.rotation = Quaternion.Euler(0, yaw, 0);
            return root;
        }

        /// <summary>
        /// The commercial's star kitten, who drops in to nap on parts and ride on heads (see
        /// <see cref="Pipeline.Kitten"/>). Later departments: shorter breaks between visits, longer naps.
        /// </summary>
        public Kitten Kitten(float graceSeconds, float cooldownMin, float cooldownMax, float napTime, bool pounces, params int[] rooms)
        {
            var go = new GameObject("Kitten");
            go.transform.SetParent(_props, false);
            var k = go.AddComponent<Kitten>();
            k.rooms = rooms.Length > 0 ? rooms : new[] { 1, 2, 3 };
            k.roomGrace = graceSeconds;
            k.cooldownMin = cooldownMin; k.cooldownMax = cooldownMax;
            k.napTime = napTime;
            k.pounces = pounces;
            return k;
        }

        public Transform Can(Vector3 feet, float scale = 1f)
        {
            var can = Prop(PrimitiveType.Cylinder, "MEOW-MUNCH can", feet + Vector3.up * 0.35f * scale, new Vector3(0.6f, 0.35f, 0.6f) * scale, Coral);
            Prop(PrimitiveType.Cylinder, "Label", feet + Vector3.up * 0.35f * scale, new Vector3(0.62f, 0.16f, 0.62f) * scale, Plum, can.transform);
            return can.transform;
        }

        // =========================== set dressing ===========================

        Transform _decor;
        Transform DecorRoot => _decor != null ? _decor : (_decor = new GameObject("Decor").transform);

        GameObject DecorProp(string name, Vector3 pos, Quaternion rot, float bob, float spin, float phase)
        {
            var go = new GameObject("Decor_" + name); // never shadow a gameplay object's name
            go.transform.SetParent(DecorRoot, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var d = go.AddComponent<Decor>();
            d.bob = bob; d.spin = spin; d.phase = phase; d.bobSpeed = 0.5f + (phase % 1f) * 0.3f;
            return go;
        }

        GameObject Part(PrimitiveType t, GameObject root, Vector3 local, Vector3 size, Material m, Quaternion? rot = null)
        {
            var p = Prop(t, t.ToString(), root.transform.TransformPoint(local), size, m, root.transform, root.transform.rotation * (rot ?? Quaternion.identity));
            return p;
        }

        /// <summary>Stepped undersides below walkable slabs, so platforms read as solid pieces of the set.</summary>
        void Undersides()
        {
            foreach (var slab in _slabs)
            {
                if (slab == null) continue;
                var b = slab.GetComponent<Renderer>().bounds;
                // skip if another slab sits right below this one (it would poke through)
                bool covered = false;
                foreach (var other in _slabs)
                {
                    if (other == null || other == slab) continue;
                    var o = other.GetComponent<Renderer>().bounds;
                    if (o.max.y <= b.min.y + 0.1f && o.max.y > b.min.y - 4f &&
                        o.min.x < b.max.x && o.max.x > b.min.x && o.min.z < b.max.z && o.max.z > b.min.z) { covered = true; break; }
                }
                if (covered) continue;
                float y = b.min.y;
                var tiers = new[] { (0.82f, 1.1f, Clay), (0.58f, 1.1f, ClayDark), (0.32f, 0.9f, ClayDark) };
                foreach (var (k, h, m) in tiers)
                {
                    var size = new Vector3(Mathf.Max(0.6f, b.size.x * k), h, Mathf.Max(0.6f, b.size.z * k));
                    Block("Underside", new Vector3(b.center.x, y - h * 0.5f, b.center.z), size, m, DecorRoot, false);
                    y -= h;
                }
            }
        }

        /// <summary>
        /// A faint halftone-dot print on walkable floors (like the poster's dots), as a decal just above
        /// the top face: no collider, so it never changes a puzzle.
        /// </summary>
        void FloorPrints()
        {
            var mat = DotsMaterial();
            foreach (var slab in _slabs)
            {
                if (slab == null) continue;
                var b = slab.GetComponent<Renderer>().bounds;
                if (b.size.x < 3f || b.size.z < 3f) continue;
                // A quad whose UVs repeat every 2.4 m, so the dots keep their size on any floor.
                float w = b.size.x - 0.4f, d = b.size.z - 0.4f;
                var mesh = new Mesh { name = "FloorPrintMesh" };
                mesh.vertices = new[] { new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, 0, -d / 2), new Vector3(-w / 2, 0, d / 2), new Vector3(w / 2, 0, d / 2) };
                mesh.uv = new[] { Vector2.zero, new Vector2(w / 2.4f, 0), new Vector2(0, d / 2.4f), new Vector2(w / 2.4f, d / 2.4f) };
                mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var q = new GameObject("FloorPrint");
                q.transform.SetParent(DecorRoot, false);
                q.transform.position = new Vector3(b.center.x, b.max.y + 0.012f, b.center.z);
                q.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = q.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        Material DotsMaterial()
        {
            const string texPath = MatDir + "/FloorDots.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                const int n = 128;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // a staggered halftone: two dots per cell, soft edges
                    float d1 = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.25f, n * 0.25f));
                    float d2 = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.75f, n * 0.75f));
                    float a = Mathf.Clamp01(7.5f - Mathf.Min(d1, d2)) * 0.55f;
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
                t.Apply();
                File.WriteAllBytes(texPath, t.EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
                var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
                imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true;
                imp.SaveAndReimport();
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }
            var m = UnlitMat("FloorDots", Palette.WithAlpha(Palette.Lavender, 0.55f));
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.One); // URP 17 premultiplies (Alpha mode keeps specular): it rewrites SrcAlpha to One on load
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent - 10;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Department-themed props floating beyond both sides of every room.</summary>
        void Dress(string department)
        {
            var rng = new System.Random(department.GetHashCode() & 0x7fffffff);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            foreach (var room in _roomsByName.Values)
            {
                var box = room.GetComponent<BoxCollider>();
                float z0 = room.transform.position.z + box.center.z - box.size.z * 0.5f;
                float z1 = z0 + box.size.z;
                int i = 0;
                for (float z = z0 + 3f; z < z1 - 1f; z += R(7f, 10f), i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    var pos = new Vector3(side * R(8.6f, 11f), R(-1f, 3.5f), z);
                    float phase = R(0f, 6.28f);
                    switch (department)
                    {
                        case "Modeling":  (i % 3 == 0 ? (System.Action<Vector3, float, float>)Pencil : i % 3 == 1 ? ClayBlob : Gizmo)(pos, side, phase); break;
                        case "Rigging":   (i % 2 == 0 ? (System.Action<Vector3, float, float>)BoneProp : RingProp)(pos, side, phase); break;
                        case "Animation": (i % 2 == 0 ? (System.Action<Vector3, float, float>)FilmStrip : KeyDiamond)(pos, side, phase); break;
                        case "Lighting":  LampStandProp(pos, side, phase); break;
                        case "Rendering": (i % 3 == 0 ? (System.Action<Vector3, float, float>)Reel : i % 3 == 1 ? CanProp : Clapper)(pos, side, phase); break;
                        default:          (i % 2 == 0 ? (System.Action<Vector3, float, float>)Pencil : KeyDiamond)(pos, side, phase); break;
                    }
                }
            }
        }

        void Pencil(Vector3 p, float side, float ph)
        {
            var root = DecorProp("Pencil", p, Quaternion.Euler(0, side * 20f, side * 35f), 0.35f, 0f, ph);
            Part(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(0.6f, 2.2f, 0.6f), KeyMat);
            Part(PrimitiveType.Cylinder, root, new Vector3(0, 2.35f, 0), new Vector3(0.62f, 0.18f, 0.62f), Plum);
            Part(PrimitiveType.Cylinder, root, new Vector3(0, 2.75f, 0), new Vector3(0.6f, 0.25f, 0.6f), Coral);
            Part(PrimitiveType.Capsule, root, new Vector3(0, -2.45f, 0), new Vector3(0.45f, 0.5f, 0.45f), Cream);
            Part(PrimitiveType.Sphere, root, new Vector3(0, -2.85f, 0), Vector3.one * 0.18f, Plum);
        }

        void ClayBlob(Vector3 p, float side, float ph)
        {
            var root = DecorProp("ClayBlob", p, Quaternion.Euler(0, ph * 40f, 0), 0.25f, 6f, ph);
            Part(PrimitiveType.Sphere, root, Vector3.zero, new Vector3(2.2f, 1.6f, 1.9f), Clay);
            Part(PrimitiveType.Sphere, root, new Vector3(0.7f, 0.6f, 0.2f), new Vector3(1.1f, 0.9f, 1f), Clay);
        }

        void Gizmo(Vector3 p, float side, float ph)
        {
            var root = DecorProp("Gizmo", p, Quaternion.Euler(0, ph * 30f, 0), 0.3f, 10f, ph);
            Part(PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * 0.5f, Cream);
            Part(PrimitiveType.Cube, root, new Vector3(0.9f, 0, 0), new Vector3(1.6f, 0.16f, 0.16f), AxisX);
            Part(PrimitiveType.Cube, root, new Vector3(1.8f, 0, 0), Vector3.one * 0.38f, AxisX, Quaternion.Euler(45, 0, 45));
            Part(PrimitiveType.Cube, root, new Vector3(0, 0, 0.9f), new Vector3(0.16f, 0.16f, 1.6f), AxisY);
            Part(PrimitiveType.Cube, root, new Vector3(0, 0, 1.8f), Vector3.one * 0.38f, AxisY, Quaternion.Euler(45, 0, 45));
            Part(PrimitiveType.Cube, root, new Vector3(0, 0.9f, 0), new Vector3(0.16f, 1.6f, 0.16f), RickGlow);
            Part(PrimitiveType.Cube, root, new Vector3(0, 1.8f, 0), Vector3.one * 0.38f, RickGlow, Quaternion.Euler(45, 0, 45));
        }

        void BoneProp(Vector3 p, float side, float ph)
        {
            var root = DecorProp("Bone", p, Quaternion.Euler(0, side * 25f, 70f), 0.3f, 0f, ph);
            Part(PrimitiveType.Capsule, root, Vector3.zero, new Vector3(0.55f, 1.6f, 0.55f), BoneMat);
            Part(PrimitiveType.Sphere, root, new Vector3(0, 1.7f, 0), Vector3.one * 0.85f, BoneMat);
            Part(PrimitiveType.Sphere, root, new Vector3(0, -1.7f, 0), Vector3.one * 0.85f, BoneMat);
        }

        void RingProp(Vector3 p, float side, float ph)
        {
            var root = DecorProp("ControlRing", p, Quaternion.Euler(20f, 0, side * 15f), 0.35f, 18f, ph);
            Part(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(2.4f, 0.05f, 2.4f), RickGlow);
            Part(PrimitiveType.Cube, root, new Vector3(0, 0.08f, 0.8f), new Vector3(0.22f, 0.12f, 1.1f), RickGlow);
        }

        void FilmStrip(Vector3 p, float side, float ph)
        {
            var root = DecorProp("FilmStrip", p, Quaternion.Euler(0, side * 15f, side * 12f), 0.3f, 0f, ph);
            Part(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.2f, 1.6f, 6f), Plum);
            for (int k = 0; k < 4; k++)
                Part(PrimitiveType.Cube, root, new Vector3(-side * 0.08f, 0, -2.1f + k * 1.4f), new Vector3(0.12f, 1.05f, 1.1f), k == 1 ? KeyMat : Cream);
        }

        void KeyDiamond(Vector3 p, float side, float ph)
        {
            var root = DecorProp("Keyframe", p, Quaternion.identity, 0.4f, 25f, ph);
            Part(PrimitiveType.Cube, root, Vector3.zero, Vector3.one * 1.1f, KeyMat, Quaternion.Euler(45, 0, 45));
        }

        void LampStandProp(Vector3 p, float side, float ph)
        {
            var root = DecorProp("LampStand", new Vector3(p.x, -4f, p.z), Quaternion.Euler(0, side > 0 ? -90 : 90, 0), 0f, 0f, ph);
            Part(PrimitiveType.Cylinder, root, new Vector3(0, 2.5f, 0), new Vector3(0.18f, 2.5f, 0.18f), Plum);
            Part(PrimitiveType.Cube, root, new Vector3(0, 5.2f, 0.2f), new Vector3(0.9f, 0.8f, 1.1f), Plum);
            Part(PrimitiveType.Sphere, root, new Vector3(0, 5.2f, 0.75f), Vector3.one * 0.5f, LampMat);
        }

        void Reel(Vector3 p, float side, float ph)
        {
            var root = DecorProp("FilmReel", p, Quaternion.Euler(0, 0, 90f), 0.3f, 12f, ph);
            Part(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(2.6f, 0.12f, 2.6f), Plum);
            for (int k = 0; k < 5; k++)
            {
                float a = k * Mathf.PI * 2f / 5f;
                Part(PrimitiveType.Cylinder, root, new Vector3(Mathf.Cos(a) * 0.75f, 0.03f, Mathf.Sin(a) * 0.75f), new Vector3(0.55f, 0.1f, 0.55f), Cream);
            }
        }

        void CanProp(Vector3 p, float side, float ph)
        {
            var root = DecorProp("Can", p, Quaternion.Euler(side * 12f, 0, side * 18f), 0.3f, 8f, ph);
            Part(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(1.6f, 1f, 1.6f), Coral);
            Part(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(1.64f, 0.45f, 1.64f), Plum);
            Part(PrimitiveType.Cylinder, root, new Vector3(0, 1.02f, 0), new Vector3(1.5f, 0.04f, 1.5f), Cream);
        }

        void Clapper(Vector3 p, float side, float ph)
        {
            var root = DecorProp("Clapperboard", p, Quaternion.Euler(0, side * 25f, side * 8f), 0.3f, 0f, ph);
            Part(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.2f, 1.6f, 2.2f), Plum);
            for (int k = 0; k < 4; k++)
                Part(PrimitiveType.Cube, root, new Vector3(0, 1f, -0.83f + k * 0.55f), new Vector3(0.22f, 0.3f, 0.5f), k % 2 == 0 ? Cream : Plum);
        }

        // =========================== finish ===========================

        public Stage Finish(int index, string department, string deliverable, string from, string to, float deadline, Op polly, Op rick,
                            bool dark = false, bool tutorial = false)
        {
            Undersides();
            FloorPrints();
            Dress(department);
            var voidGo = new GameObject("Void");
            voidGo.transform.position = new Vector3(0, -24, 40);
            var vc = voidGo.AddComponent<BoxCollider>();
            vc.isTrigger = true; vc.size = new Vector3(600, 4, 600);
            voidGo.AddComponent<Void>();

            var stageGo = new GameObject("Stage");
            var st = stageGo.AddComponent<Stage>();
            st.index = index; st.department = department; st.deliverable = deliverable;
            st.clockFrom = from; st.clockTo = to; st.deadline = deadline;
            st.pollyTools = polly; st.rickTools = rick;
            stageGo.AddComponent<Hud>();
            stageGo.AddComponent<Guide>().tutorial = tutorial;

            var cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Viewport;
            cam.orthographic = false; // the project began from the 2D template, whose camera is orthographic
            cam.fieldOfView = 38f;
            cam.farClipPlane = 400f;
            cam.gameObject.AddComponent<ShotCamera>();
            cam.transform.SetPositionAndRotation(new Vector3(0, 14, -14), Quaternion.Euler(48, 0, 0));

            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(58f, -35f, 0f);
                sun.shadows = LightShadows.Soft;
                sun.intensity = dark ? 0.25f : 1.6f;
                sun.color = dark ? Palette.Hex("C9C0E0") : Palette.Hex("FFF6EC"); // warm print light
                sun.shadowStrength = 0.55f;                                         // soft, poster-like shadows
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = dark ? Palette.Hex("3E3450") : Palette.Hex("BDB4AE"); // warm neutral: cream stays cream
            ViewportGrid();
            return st;
        }

        void ViewportGrid()
        {
            var grid = GameObject.CreatePrimitive(PrimitiveType.Plane);
            grid.name = "ViewportGrid";
            Object.DestroyImmediate(grid.GetComponent<Collider>());
            grid.transform.position = new Vector3(0, -10f, 40);
            grid.transform.localScale = new Vector3(50, 1, 50);
            var r = grid.GetComponent<Renderer>();
            r.sharedMaterial = GridMaterial();
            r.shadowCastingMode = ShadowCastingMode.Off;
            Prop(PrimitiveType.Cube, "AxisX", new Vector3(0, -9.98f, 0), new Vector3(500, 0.03f, 0.1f), AxisX);
            Prop(PrimitiveType.Cube, "AxisY", new Vector3(0, -9.98f, 40), new Vector3(0.1f, 0.03f, 500), AxisY);
        }

        // =========================== assets ===========================

        static PhysicsMaterial Slippery()
        {
            string path = MatDir + "/Slippery.physicMaterial";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (m != null) return m;
            m = new PhysicsMaterial("Slippery") { dynamicFriction = 0, staticFriction = 0, frictionCombine = PhysicsMaterialCombine.Minimum };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static Material Mat(string name, Color c, bool transparent = false, bool emissive = false, float glow = 0f)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.15f);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.One); // URP 17 premultiplies (Alpha mode keeps specular): it rewrites SrcAlpha to One on load
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            // Every material can glow so selection highlights (emission) work on it.
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", emissive ? c * glow : Color.black);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Unlit plum, front faces culled: the inside-out hull that reads as an ink line.</summary>
        static Material InkMat()
        {
            var m = UnlitMat("Ink", Palette.Ink);
            m.SetFloat("_Cull", (float)CullMode.Front);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material UnlitMat(string name, Color c)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material GridMaterial()
        {
            string texPath = MatDir + "/Grid.png";
            if (!File.Exists(texPath))
            {
                const int n = 400;
                var tex = new Texture2D(n, n, TextureFormat.RGB24, true);
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = x < 3 || y < 3 ? Palette.GridMajor : x % 40 < 2 || y % 40 < 2 ? Palette.GridMinor : Palette.Viewport;
                tex.SetPixels(px);
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.anisoLevel = 8;
                imp.SaveAndReimport();
            }
            var m = Mat("Grid", Color.white);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            m.SetTextureScale("_BaseMap", new Vector2(50, 50));
            m.SetFloat("_Smoothness", 0f);
            return m;
        }
    }
}
