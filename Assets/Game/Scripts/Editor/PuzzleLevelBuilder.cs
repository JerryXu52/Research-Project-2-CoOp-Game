using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Character = Coop3D.PlayerController.Character;

namespace Coop3D.EditorTools
{
    /// <summary>
    /// Generates the three greybox demo levels (Assets/Game/Scenes/Level01..03) from code, so they
    /// can be rebuilt whenever the mechanics change. Placeholder primitives only.
    ///
    /// Design pillars (studied from Pode and River Tails: Stronger Together, not copied):
    ///  - Complementary characters. Stone is heavy: it sinks, walks riverbeds, pushes blocks and raises
    ///    pillars. Sprout is light: it jumps high, fears water and grows vines that Stone can climb.
    ///  - Each room is a self-contained diorama with its own fixed high-angle framing. The camera
    ///    glides between rooms.
    ///  - Two layers: above and below water. Underwater mechanisms are Stone's job.
    ///  - No UI prompts. Glyphs on the ground light up for the character who can use them.
    /// </summary>
    public static class PuzzleLevelBuilder
    {
        const string Root = "Assets/Game";
        const string SceneDir = Root + "/Scenes";
        const string MatDir = Root + "/Materials";
        const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";
        const string RendererPath = "Assets/Settings/UniversalRenderer.asset";

        [MenuItem("Co-op 3D/Build Demo Levels")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureUniversalRenderer();
            EnsureFolder(Root); EnsureFolder(SceneDir); EnsureFolder(MatDir);

            var scenes = new List<string>
            {
                Build("Level01_TwoShapes", "Two Shapes", Level1),
                Build("Level02_Riverbed", "Riverbed", Level2),
                Build("Level03_StoneAndStem", "Stone and Stem", Level3),
            };
            EditorBuildSettings.scenes = scenes.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            EditorSceneManager.OpenScene(scenes[0]);
            Debug.Log($"[Coop3D] Built {scenes.Count} demo levels and set them as the Build Settings scene list.");
        }

        static string Build(string file, string title, System.Action<Kit> layout)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var kit = new Kit();
            layout(kit);
            kit.Finish(title);
            string path = $"{SceneDir}/{file}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // =====================================================================================
        // Levels. Rooms run along +Z, the camera looks along +Z from above.
        // Stone: hop ~0.9 high, ~2.4 far.  Sprout: jump ~2.0 high, ~4.7 far.
        // =====================================================================================

        // 1. Meet the pair: Sprout's high jump vs Stone's vines, then Stone's pillar vs Sprout's height.
        static void Level1(Kit k)
        {
            k.Players(stoneFeet: new Vector3(-1, 0, -4), sproutFeet: new Vector3(1, 0, -4));

            // Room A: a 1.6 ledge. Sprout jumps it; Sprout grows a vine so Stone can climb it.
            k.Room("A_Ledge", -7, 8, 0f, new Vector3(0, 0, -3), yaw: 0f);
            k.Floor("Meadow", 0, 0.5f, 14, 15);
            k.Floor("Terrace", 0, 20.5f, 14, 25, top: 1.6f, thickness: 3.6f);
            var vine1 = k.Vine(x: 3f, faceZ: 8f, outward: -1, bottom: 0f, top: 1.6f);
            k.Spot(Character.Sprout, new Vector3(3, 0, 6.8f), toggle: false, vine1);

            // Room B: a 4.6 shelf. Stone raises a pillar under Sprout, Sprout grows a vine for Stone.
            k.Room("B_Shelf", 8, 34, 1.6f, new Vector3(0, 1.6f, 11), yaw: 12f);
            k.Box("Shelf", new Vector3(0, 3.1f, 30), new Vector3(14, 3, 6), k.Rock);
            var pillar = k.Pillar(new Vector3(-3.5f, 1.62f, 26), 3f);
            k.Spot(Character.Stone, new Vector3(0.5f, 1.6f, 23.5f), toggle: true, pillar);
            var vine2 = k.Vine(x: 3.5f, faceZ: 27f, outward: -1, bottom: 1.6f, top: 4.6f);
            k.Spot(Character.Sprout, new Vector3(3.5f, 4.6f, 28.3f), toggle: false, vine2);
            k.Goal(new Vector3(0, 4.6f, 31f));
        }

        // 2. Two layers: Stone walks the riverbed and works the mechanisms below the surface.
        static void Level2(Kit k)
        {
            k.Players(stoneFeet: new Vector3(-1, 0, -3), sproutFeet: new Vector3(1, 0, -3));

            // Room A: a river. Stone dives and turns a valve that raises a log bridge for Sprout,
            // then climbs out by the stepping stones on the far side.
            k.Room("A_River", -7, 11.5f, 0f, new Vector3(0, 0, -3), yaw: 0f);
            k.Floor("NearBank", 0, -1.5f, 14, 11);
            k.Floor("RiverBed", 0, 7.5f, 14, 7, top: -2f);
            k.Water(new Vector3(0, 0, 7.5f), new Vector2(14, 7), bed: -2f, surface: -0.4f);
            k.Floor("FarBank", 0, 16.5f, 14, 11, thickness: 3f);
            k.Steps(x: 5.5f, width: 3f, nearZ: 7.4f, farZ: 11f, fromTop: -2f, stepHeight: 0.6f, count: 3);
            var log = k.Mover("LogBridge", new Vector3(-2, -1.8f, 7.5f), new Vector3(2, 0.4f, 7), k.Wood, new Vector3(0, 1.6f, 0), 1.4f);
            k.Spot(Character.Stone, new Vector3(-5, -2, 6.5f), toggle: true, log);

            // Room B: a basin. Stone opens the sluice, the water rises and lifts lily pads for Sprout,
            // and Sprout grows a vine down the far wall so Stone can climb out.
            k.Room("B_Basin", 11.5f, 42, 0f, new Vector3(0, 0, 15), yaw: -12f);
            k.Floor("BasinBed", 0, 28, 14, 12, top: -3f);
            var water = k.Water(new Vector3(0, 0, 28), new Vector2(14, 12), bed: -3f, surface: -2.6f, raised: -0.3f);
            k.Floater(water, new Vector3(-3, 0, 24.5f));
            k.Floater(water, new Vector3(0, 0, 28f));
            k.Floater(water, new Vector3(3, 0, 31.5f));
            k.Spot(Character.Stone, new Vector3(-4.5f, -3, 25), toggle: false, water);
            k.Floor("HighBank", 0, 38, 14, 8, top: 1.5f, thickness: 4.5f);
            var vine = k.Vine(x: 4.5f, faceZ: 34f, outward: -1, bottom: -3f, top: 1.5f);
            k.Spot(Character.Sprout, new Vector3(4.5f, 1.5f, 35.3f), toggle: false, vine);
            k.Goal(new Vector3(0, 1.5f, 39f));
        }

        // 3. Combine everything: push a block into the river, hold a heavy plate, vine over a wall,
        //    pillar to a shelf.
        static void Level3(Kit k)
        {
            k.Players(stoneFeet: new Vector3(-1, 0, -4), sproutFeet: new Vector3(2, 0, -4));

            // Room A: Stone pushes the block into the river; it becomes Sprout's stepping stone.
            k.Room("A_Ford", -7, 10.5f, 0f, new Vector3(0, 0, -3), yaw: 0f);
            k.Floor("Bank", 0, -1, 14, 12);
            k.Floor("RiverBed", 0, 7.75f, 14, 5.5f, top: -1.5f);
            k.Water(new Vector3(0, 0, 7.75f), new Vector2(14, 5.5f), bed: -1.5f, surface: -0.4f);
            k.PushBlock(new Vector3(0.75f, 0.75f, 1.5f), 1.5f);
            k.Steps(x: 5.5f, width: 3f, nearZ: 7.9f, farZ: 10.5f, fromTop: -1.5f, stepHeight: 0.5f, count: 2);
            k.Floor("FarBank", 0, 15.75f, 14, 10.5f);

            // Room B: Stone holds the heavy plate so Sprout gets through the gate; Sprout grows a vine
            // over the wall from the other side.
            k.Room("B_Gate", 10.5f, 22f, 0f, new Vector3(0, 0, 13), yaw: 10f);
            var gate = k.Mover("Gate", new Vector3(0, 1.5f, 21.5f), new Vector3(2.5f, 3, 0.8f), k.Gate, new Vector3(0, -3.05f, 0), 0.8f);
            k.Box("WallL", new Vector3(-4.125f, 1.5f, 21.5f), new Vector3(5.75f, 3, 1), k.Rock);
            k.Box("WallR", new Vector3(4.125f, 1.5f, 21.5f), new Vector3(5.75f, 3, 1), k.Rock);
            k.Plate(new Vector3(-4, 0, 16), heavy: true, gate);
            var wallVine = k.Vine(x: 4.5f, faceZ: 21f, outward: -1, bottom: 0f, top: 3f);
            k.Spot(Character.Sprout, new Vector3(4.5f, 0, 23.2f), toggle: false, wallVine);

            // Room C: pillar and vine together reach the final shelf.
            k.Room("C_Shelf", 22f, 41f, 0f, new Vector3(0, 0, 24), yaw: -10f);
            k.Floor("Court", 0, 31.5f, 14, 21);
            k.Box("Shelf", new Vector3(0, 1.75f, 37), new Vector3(14, 3.5f, 6), k.Rock);
            var pillar = k.Pillar(new Vector3(-3.5f, 0.02f, 33), 3.5f);
            k.Spot(Character.Stone, new Vector3(0.5f, 0, 30.5f), toggle: true, pillar);
            var shelfVine = k.Vine(x: 4.5f, faceZ: 34f, outward: -1, bottom: 0f, top: 3.5f);
            k.Spot(Character.Sprout, new Vector3(4.5f, 3.5f, 35.3f), toggle: false, shelfVine);
            k.Goal(new Vector3(0, 3.5f, 38f));
        }

        // =====================================================================================
        // Level kit
        // =====================================================================================

        class Kit
        {
            public readonly Material Ground = Mat("Ground", new Color(0.56f, 0.62f, 0.5f));
            public readonly Material Rock = Mat("Rock", new Color(0.52f, 0.52f, 0.56f));
            public readonly Material PillarMat = Mat("Pillar", new Color(0.72f, 0.68f, 0.6f));
            public readonly Material Wood = Mat("Wood", new Color(0.55f, 0.38f, 0.22f));
            public readonly Material Gate = Mat("Gate", new Color(0.6f, 0.36f, 0.3f));
            public readonly Material BlockMat = Mat("Block", new Color(0.62f, 0.58f, 0.52f));
            public readonly Material Leaf = Mat("LilyPad", new Color(0.32f, 0.72f, 0.38f));
            public readonly Material VineMat = Mat("Vine", new Color(0.25f, 0.68f, 0.3f));
            public readonly Material RootMat = Mat("Root", new Color(0.42f, 0.3f, 0.2f));
            public readonly Material WaterMat = Mat("Water", new Color(0.2f, 0.5f, 0.85f, 0.45f), transparent: true);
            public readonly Material StoneGlyph = Mat("GlyphStone", new Color(0.45f, 0.45f, 0.5f), emission: true);
            public readonly Material SeedGlyph = Mat("GlyphSeed", new Color(0.3f, 0.6f, 0.3f), emission: true);
            public readonly Material PlateMat = Mat("Plate", Color.white);
            public readonly Material StoneBody = Mat("StoneBody", new Color(0.6f, 0.58f, 0.55f));
            public readonly Material SproutBody = Mat("SproutBody", new Color(0.45f, 0.85f, 0.4f));
            public readonly Material Dark = Mat("Eyes", new Color(0.1f, 0.1f, 0.12f));
            public readonly Material GoalMat = Mat("Goal", new Color(1f, 0.9f, 0.5f, 0.3f), transparent: true);
            public readonly Material CableMat = CableMaterial();

            readonly Transform _level = new GameObject("Level").transform;
            readonly Transform _mech = new GameObject("Mechanisms").transform;
            readonly Transform _rooms = new GameObject("Rooms").transform;
            readonly List<PlayerController> _players = new List<PlayerController>();

            // ---------- geometry ----------

            public GameObject Box(string name, Vector3 center, Vector3 size, Material mat, Transform parent = null, bool collider = true)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent != null ? parent : _level);
                go.transform.position = center;
                go.transform.localScale = size;
                go.GetComponent<Renderer>().sharedMaterial = mat;
                if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
                return go;
            }

            public GameObject Floor(string name, float x, float z, float width, float depth, float top = 0f, float thickness = 2f) =>
                Box(name, new Vector3(x, top - thickness * 0.5f, z), new Vector3(width, thickness, depth), Ground);

            /// <summary>Stepping stones rising from <paramref name="fromTop"/> toward <paramref name="farZ"/>.</summary>
            public void Steps(float x, float width, float nearZ, float farZ, float fromTop, float stepHeight, int count)
            {
                float depth = (farZ - nearZ) / count;
                for (int i = 0; i < count; i++)
                {
                    float z0 = nearZ + depth * i;
                    float top = fromTop + stepHeight * (i + 1);
                    Box($"Step{i + 1}", new Vector3(x, (fromTop + top) * 0.5f, (z0 + farZ) * 0.5f),
                        new Vector3(width, top - fromTop, farZ - z0), Rock);
                }
            }

            // ---------- rooms ----------

            public void Room(string name, float zMin, float zMax, float floorTop, Vector3 spawn, float yaw, float pitch = 55f)
            {
                var go = new GameObject("Room_" + name);
                go.transform.SetParent(_rooms);
                go.transform.position = new Vector3(0, floorTop + 1f, (zMin + zMax) * 0.5f);
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(18f, 16f, zMax - zMin);
                var room = go.AddComponent<Room>();
                room.yaw = yaw;
                room.pitch = pitch;
                float span = Mathf.Max(zMax - zMin, 14f);
                room.distance = 8f + span * 0.75f;
                room.tracking = 0.3f;
                var sp = new GameObject("Spawn").transform;
                sp.SetParent(go.transform);
                sp.position = spawn;
                room.spawn = sp;
            }

            // ---------- mechanisms ----------

            public PoweredMover Mover(string name, Vector3 center, Vector3 size, Material mat, Vector3 openOffset, float duration)
            {
                var go = Box(name, center, size, mat, _mech);
                go.AddComponent<Rigidbody>().isKinematic = true;
                var m = go.AddComponent<PoweredMover>();
                m.openOffset = openOffset;
                m.duration = duration;
                return m;
            }

            /// <summary>2x2 stone pillar whose top starts at <paramref name="topCenter"/> and rises by <paramref name="rise"/>.</summary>
            public PoweredMover Pillar(Vector3 topCenter, float rise)
            {
                var m = Mover("Pillar", topCenter + Vector3.down * 1f, new Vector3(2, 2, 2), PillarMat, Vector3.up * rise, 1.8f);
                // Socket rim so the pillar reads as "something rises here".
                Box("PillarRim", topCenter + new Vector3(0, -0.01f, 0), new Vector3(2.3f, 0.04f, 2.3f), Rock, _level, false);
                return m;
            }

            public WaterVolume Water(Vector3 center, Vector2 footprint, float bed, float surface, float? raised = null)
            {
                var go = Box("Water", new Vector3(center.x, (bed + surface) * 0.5f, center.z),
                    new Vector3(footprint.x, surface - bed, footprint.y), WaterMat, _mech, collider: false);
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                var w = go.AddComponent<WaterVolume>();
                w.bedY = bed;
                w.surfaceY = surface;
                w.raisedSurfaceY = raised ?? surface;
                return w;
            }

            public void Floater(WaterVolume water, Vector3 xz)
            {
                float y = water.surfaceY + 0.15f - 0.15f;
                var go = Box("LilyPad", new Vector3(xz.x, y, xz.z), new Vector3(1.8f, 0.3f, 1.8f), Leaf, _mech);
                go.AddComponent<Rigidbody>().isKinematic = true;
                go.AddComponent<Floater>().water = water;
            }

            public void PushBlock(Vector3 center, float size)
            {
                var go = Box("PushBlock", center, Vector3.one * size, BlockMat, _mech);
                go.AddComponent<Rigidbody>().isKinematic = true;
                go.AddComponent<PushBlock>();
                // Grooves so it reads as movable.
                Box("Groove", center + new Vector3(0, 0, -size * 0.5f - 0.01f), new Vector3(size * 0.8f, 0.08f, 0.02f), Dark, go.transform, false);
            }

            /// <summary>A vine that grows up a wall face at z = faceZ, facing -Z when outward = -1.</summary>
            public VineGrowth Vine(float x, float faceZ, int outward, float bottom, float top, float width = 1.4f)
            {
                var root = new GameObject("Vine");
                root.transform.SetParent(_mech);
                root.transform.position = new Vector3(x, bottom, faceZ);
                float h = top - bottom;
                var visual = Box("VineVisual", new Vector3(x, bottom + h * 0.5f, faceZ + outward * 0.08f),
                    new Vector3(width, h, 0.15f), VineMat, root.transform, false);
                Box("VineRoots", new Vector3(x, bottom + 0.08f, faceZ + outward * 0.2f),
                    new Vector3(width + 0.3f, 0.16f, 0.4f), RootMat, root.transform, false);
                Box("VineCap", new Vector3(x, top + 0.04f, faceZ - outward * 0.25f),
                    new Vector3(width, 0.08f, 0.5f), RootMat, root.transform, false);

                var climbGo = new GameObject("ClimbZone");
                climbGo.transform.SetParent(root.transform);
                climbGo.transform.position = new Vector3(x, (bottom + top + 1f) * 0.5f, faceZ + outward * 0.45f);
                var trigger = climbGo.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(width, h + 1f, 0.9f);
                var climbable = climbGo.AddComponent<Climbable>();
                climbable.outward = new Vector3(0, 0, outward);

                var vine = root.AddComponent<VineGrowth>();
                visual.SetActive(false); // grows at runtime; hidden in the saved scene too
                vine.vineVisual = visual.transform;
                vine.climbable = climbable;
                return vine;
            }

            /// <summary>Ground glyph only <paramref name="user"/> can activate (Act button).</summary>
            public AbilitySpot Spot(Character user, Vector3 surface, bool toggle, params Activatable[] targets)
            {
                bool stone = user == Character.Stone;
                var go = new GameObject(stone ? "StoneGlyph" : "SeedGlyph");
                go.transform.SetParent(_mech);
                go.transform.position = surface;
                GameObject glyph;
                if (stone)
                    glyph = Box("Glyph", surface + Vector3.up * 0.03f, new Vector3(1.1f, 0.06f, 1.1f), StoneGlyph, go.transform, false);
                else
                {
                    glyph = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    glyph.name = "Glyph";
                    Object.DestroyImmediate(glyph.GetComponent<Collider>());
                    glyph.transform.SetParent(go.transform);
                    glyph.transform.position = surface + Vector3.up * 0.03f;
                    glyph.transform.localScale = new Vector3(1.1f, 0.03f, 1.1f);
                    glyph.GetComponent<Renderer>().sharedMaterial = SeedGlyph;
                }
                var spot = go.AddComponent<AbilitySpot>();
                spot.user = user;
                spot.toggle = toggle;
                spot.targets = targets;
                spot.glyph = glyph.GetComponent<Renderer>();
                spot.idleColor = stone ? new Color(0.45f, 0.45f, 0.5f) : new Color(0.3f, 0.6f, 0.3f);
                spot.readyColor = stone ? new Color(0.95f, 0.95f, 1f) : new Color(0.75f, 1f, 0.6f);
                spot.onColor = stone ? new Color(0.75f, 0.72f, 0.6f) : new Color(0.45f, 0.9f, 0.4f);
                Cables(go.transform, surface, targets);
                return spot;
            }

            public PressurePlate Plate(Vector3 surface, bool heavy, params Activatable[] targets)
            {
                var go = new GameObject(heavy ? "HeavyPlate" : "Plate");
                go.transform.SetParent(_mech);
                go.transform.position = surface;
                var trigger = go.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = new Vector3(0, 0.45f, 0);
                trigger.size = new Vector3(1.6f, 0.8f, 1.6f);
                var visual = Box("Visual", surface + new Vector3(0, 0.05f, 0), new Vector3(1.8f, heavy ? 0.14f : 0.1f, 1.8f), PlateMat, go.transform, false);
                var plate = go.AddComponent<PressurePlate>();
                plate.targets = targets;
                plate.heavy = heavy;
                plate.plateRenderer = visual.GetComponent<Renderer>();
                plate.idleColor = heavy ? new Color(0.4f, 0.4f, 0.45f) : new Color(0.95f, 0.8f, 0.25f);
                plate.pressedColor = Color.Lerp(plate.idleColor, Color.white, 0.6f);
                plate.cables = Cables(go.transform, surface, targets);
                return plate;
            }

            LineRenderer[] Cables(Transform parent, Vector3 from, Activatable[] targets)
            {
                var list = new List<LineRenderer>();
                foreach (var t in targets)
                {
                    if (t == null || t is WaterVolume) continue;
                    var c = new GameObject("Cable").AddComponent<LineRenderer>();
                    c.transform.SetParent(parent);
                    c.useWorldSpace = true;
                    c.sharedMaterial = CableMat;
                    c.widthMultiplier = 0.06f;
                    c.shadowCastingMode = ShadowCastingMode.Off;
                    var r = t.GetComponentInChildren<Renderer>();
                    Vector3 a = from + Vector3.up * 0.07f;
                    Vector3 b = r != null ? r.bounds.center : t.transform.position;
                    b.y = Mathf.Min(b.y, a.y + 0.5f);
                    c.positionCount = 3;
                    c.SetPositions(new[] { a, new Vector3(b.x, a.y, a.z), new Vector3(b.x, a.y, b.z) });
                    c.startColor = c.endColor = new Color(0.9f, 0.85f, 0.6f, 0.6f);
                    list.Add(c);
                }
                return list.ToArray();
            }

            public void Goal(Vector3 floorCenter)
            {
                var go = Box("Goal", floorCenter + Vector3.up * 1.5f, new Vector3(4, 3, 3), GoalMat, _mech);
                go.GetComponent<Collider>().isTrigger = true;
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                go.AddComponent<Goal>();
                Box("GoalPostL", floorCenter + new Vector3(-2, 1.5f, 0), new Vector3(0.3f, 3, 0.3f), Wood, _level, false);
                Box("GoalPostR", floorCenter + new Vector3(2, 1.5f, 0), new Vector3(0.3f, 3, 0.3f), Wood, _level, false);
                Box("GoalLintel", floorCenter + new Vector3(0, 3.1f, 0), new Vector3(4.5f, 0.3f, 0.3f), Wood, _level, false);
            }

            // ---------- players ----------

            public void Players(Vector3 stoneFeet, Vector3 sproutFeet)
            {
                _players.Add(MakeStone(stoneFeet));
                _players.Add(MakeSprout(sproutFeet));
            }

            PlayerController MakeStone(Vector3 feet)
            {
                var pc = BasePlayer("Stone", feet, radius: 0.5f, height: 1.3f, mass: 3f);
                var body = Box("Body", feet + Vector3.up * 0.65f, new Vector3(1f, 1.25f, 1f), StoneBody, pc.transform, false);
                Box("EyeL", feet + new Vector3(-0.22f, 0.9f, 0.51f), new Vector3(0.14f, 0.14f, 0.04f), Dark, pc.transform, false);
                Box("EyeR", feet + new Vector3(0.22f, 0.9f, 0.51f), new Vector3(0.14f, 0.14f, 0.04f), Dark, pc.transform, false);
                pc.character = Character.Stone;
                pc.playerIndex = 0;
                pc.keyboardScheme = PlayerController.KeyboardScheme.WASD;
                pc.maxSpeed = 4.5f;
                pc.jumpHeight = 0.9f;
                return pc;
            }

            PlayerController MakeSprout(Vector3 feet)
            {
                var pc = BasePlayer("Sprout", feet, radius: 0.35f, height: 1.1f, mass: 1f);
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(pc.transform, false);
                body.transform.localScale = new Vector3(0.7f, 0.55f, 0.7f);
                body.GetComponent<Renderer>().sharedMaterial = SproutBody;
                var leaf = Box("Leaf", feet + new Vector3(0.15f, 1.25f, 0), new Vector3(0.5f, 0.06f, 0.25f), VineMat, pc.transform, false);
                leaf.transform.rotation = Quaternion.Euler(0, 0, 25);
                Box("EyeL", feet + new Vector3(-0.12f, 0.75f, 0.33f), new Vector3(0.1f, 0.1f, 0.04f), Dark, pc.transform, false);
                Box("EyeR", feet + new Vector3(0.12f, 0.75f, 0.33f), new Vector3(0.1f, 0.1f, 0.04f), Dark, pc.transform, false);
                pc.character = Character.Sprout;
                pc.playerIndex = 1;
                pc.keyboardScheme = PlayerController.KeyboardScheme.Arrows;
                pc.maxSpeed = 6f;
                pc.jumpHeight = 2.0f;
                return pc;
            }

            PlayerController BasePlayer(string name, Vector3 feet, float radius, float height, float mass)
            {
                var go = new GameObject(name);
                go.transform.position = feet + Vector3.up * (height * 0.5f);
                var col = go.AddComponent<CapsuleCollider>();
                col.height = height; col.radius = radius;
                col.sharedMaterial = NoFriction();
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = mass;
                rb.useGravity = false;
                rb.constraints = RigidbodyConstraints.FreezeRotation;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                return go.AddComponent<PlayerController>();
            }

            // ---------- scene ----------

            public void Finish(string title)
            {
                var kill = new GameObject("KillZone");
                kill.transform.position = new Vector3(0, -14, 20);
                var kc = kill.AddComponent<BoxCollider>();
                kc.isTrigger = true;
                kc.size = new Vector3(400, 4, 400);
                kill.AddComponent<KillZone>();

                var lm = new GameObject("LevelManager").AddComponent<LevelManager>();
                lm.levelTitle = title;

                var cam = Camera.main;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.86f, 0.9f, 0.84f);
                cam.fieldOfView = 40f;
                cam.farClipPlane = 300f;
                cam.gameObject.AddComponent<CoopCamera>().players = _players.ToArray();
                cam.transform.SetPositionAndRotation(new Vector3(0, 16, -12), Quaternion.Euler(55, 0, 0));

                var light = Object.FindAnyObjectByType<Light>();
                if (light != null)
                {
                    light.transform.rotation = Quaternion.Euler(60f, -40f, 0f);
                    light.shadows = LightShadows.Soft;
                    light.intensity = 1.25f;
                }
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.58f, 0.62f, 0.66f);
            }

            // ---------- assets ----------

            static Material Mat(string name, Color color, bool transparent = false, bool emission = false)
            {
                string path = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(m, path);
                }
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", 0.2f);
                if (transparent)
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                    m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0f);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
                if (emission)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Color.black);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                EditorUtility.SetDirty(m);
                return m;
            }

            static Material CableMaterial()
            {
                string path = $"{MatDir}/Cable.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null) return m;
                m = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(m, path);
                return m;
            }

            static PhysicsMaterial NoFriction()
            {
                string path = $"{MatDir}/PlayerNoFriction.physicMaterial";
                var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
                if (m != null) return m;
                m = new PhysicsMaterial("PlayerNoFriction")
                {
                    dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum,
                };
                AssetDatabase.CreateAsset(m, path);
                return m;
            }
        }

        // ---------- project setup ----------

        /// <summary>The project came from the 2D template; point the URP asset at a 3D Universal Renderer.</summary>
        static void EnsureUniversalRenderer()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null) { Debug.LogError($"[Coop3D] URP asset not found at {UrpAssetPath}"); return; }
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rd == null)
            {
                rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rd, RendererPath);
            }
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_RendererDataList");
            if (list.arraySize == 0) list.arraySize = 1;
            if (list.GetArrayElementAtIndex(0).objectReferenceValue != rd)
            {
                list.GetArrayElementAtIndex(0).objectReferenceValue = rd;
                so.FindProperty("m_DefaultRendererIndex").intValue = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
