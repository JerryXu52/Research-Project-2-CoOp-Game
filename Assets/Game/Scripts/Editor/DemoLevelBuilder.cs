using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Coop3D.EditorTools
{
    /// <summary>
    /// Generates the five greybox demo levels (Assets/Game/Scenes/Level01..05) from code, so the
    /// levels can be rebuilt any time the mechanics change. Placeholder primitives only.
    ///
    /// Design approach (inspired by co-op puzzle platformers such as Biped, not copied from them):
    /// each level teaches one co-op idea in a safe space, then raises the stakes, and the last level
    /// combines them. Plates show what they power with cables, and checkpoints are frequent.
    /// </summary>
    public static class DemoLevelBuilder
    {
        const string Root = "Assets/Game";
        const string SceneDir = Root + "/Scenes";
        const string MatDir = Root + "/Materials";
        const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";
        const string RendererPath = "Assets/Settings/UniversalRenderer.asset";

        static readonly Color P1 = new Color(1f, 0.55f, 0.15f);
        static readonly Color P2 = new Color(0.2f, 0.65f, 1f);

        [MenuItem("Co-op 3D/Build Demo Levels")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureUniversalRenderer();
            EnsureFolder(Root); EnsureFolder(SceneDir); EnsureFolder(MatDir);

            var scenes = new List<string>
            {
                Build("Level01_FirstSteps", "First Steps",
                    "Jump the gap, then stand on BOTH plates at once to open the gate.", Level1),
                Build("Level02_HoldTheLine", "Hold the Line",
                    "A plate only works while someone stands on it. Take turns holding the way open.", Level2),
                Build("Level03_Balance", "Balance",
                    "The planks tip. Stay on opposite sides to keep them level.", Level3),
                Build("Level04_YourColorMyColor", "Your Color, My Color",
                    "Coloured gates and plates only react to the matching player.", Level4),
                Build("Level05_TheMachine", "The Machine",
                    "Everything at once. Crates are heavy enough to hold a plate down.", Level5),
            };

            EditorBuildSettings.scenes = scenes.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            EditorSceneManager.OpenScene(scenes[0]);
            Debug.Log($"[Coop3D] Built {scenes.Count} demo levels and set them as the Build Settings scene list.");
        }

        static string Build(string file, string title, string hint, System.Action<Kit> layout)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var kit = new Kit();
            layout(kit);
            kit.Finish(title, hint);
            string path = $"{SceneDir}/{file}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // =====================================================================================
        // Levels. Ground top is y = 0 unless stated; players run along +Z, the camera looks up +Z.
        // Jump: ~1.6 high and ~4 far, so gaps of 2.5 are easy and 4.5+ are impossible.
        // =====================================================================================

        // 1: movement basics + the core co-op rule (two plates at once).
        static void Level1(Kit k)
        {
            k.Players(new Vector3(0, 0, -3));
            k.Floor("Start", 0, 0, 8, 10);
            k.Hint("Jump!", new Vector3(0, 2.2f, 5.5f));
            k.Coin(0, 1, 1); k.Coin(0, 1.9f, 6.25f);

            k.Floor("Island", 0, 11.5f, 7, 8);
            k.Checkpoint(0, 0, 9, 7);
            k.Coin(-2, 1, 12); k.Coin(2, 1, 12);

            k.Floor("Upper", 0, 21, 9, 11, 1.2f, 3.2f);
            k.Checkpoint(0, 1.2f, 17, 9);
            var gate = k.Mover("Gate", new Vector3(0, 3.2f, 24), new Vector3(13, 4, 0.6f), k.Mechanism,
                new Vector3(0, -4.1f, 0), Vector3.zero, 1.2f, required: 2);
            k.Plate(new Vector3(-2.5f, 1.2f, 20), -1, gate);
            k.Plate(new Vector3(2.5f, 1.2f, 20), -1, gate);
            k.Hint("Both plates at once", new Vector3(0, 3.6f, 20.5f));

            k.Floor("End", 0, 31, 8, 6, 1.2f, 3.2f);
            k.Coin(0, 2.4f, 27.25f);
            k.Goal(new Vector3(0, 1.2f, 31.5f));
        }

        // 2: one holds, one crosses, swap. Then a moving platform and a two-way lift.
        static void Level2(Kit k)
        {
            k.Players(new Vector3(0, 0, -4));
            k.Floor("Start", 0, 0, 10, 12);
            var bridge = k.Mover("RisingBridge", new Vector3(0, -3.2f, 10), new Vector3(3, 0.4f, 8), k.Bridge,
                new Vector3(0, 3, 0), Vector3.zero, 0.8f);
            k.Plate(new Vector3(-3.5f, 0, 3), -1, bridge);
            k.Hint("Hold the plate for your partner", new Vector3(0, 2.4f, 6));
            k.Coin(0, 1, 10);

            k.Floor("Middle", 0, 19, 10, 10);
            k.Checkpoint(0, 0, 15.5f, 10);
            k.Plate(new Vector3(3.5f, 0, 17), -1, bridge);
            k.Hint("...now return the favour", new Vector3(3.5f, 2.2f, 17));

            k.Looper("Ferry", new Vector3(0, -0.2f, 25.5f), new Vector3(3, 0.4f, 3), new Vector3(0, 0, 7), 2.8f, 1f, 0);
            k.Coin(0, 1.2f, 29);

            k.Floor("Lower", 0, 36.5f, 10, 5);
            k.Checkpoint(0, 0, 35, 10);
            var lift = k.Mover("Lift", new Vector3(-3.5f, -0.2f, 40.5f), new Vector3(3, 0.4f, 3), k.Bridge,
                new Vector3(0, 3, 0), Vector3.zero, 1.6f);
            k.Plate(new Vector3(3, 0, 36.5f), -1, lift);
            k.Hint("Lift your partner up", new Vector3(0, 2.4f, 38));

            k.Floor("Ledge", 0, 45, 10, 6, 3f, 5f);
            k.Plate(new Vector3(-1, 3, 44), -1, lift);
            k.Coin(-4, 3.8f, 46.5f);
            k.Goal(new Vector3(2.5f, 3, 46));
        }

        // 3: tilting planks over a void. Alone, a plank tips you off; together you balance it.
        static void Level3(Kit k)
        {
            k.Players(new Vector3(0, 0, -3));
            k.Floor("Start", 0, 0, 10, 10);
            k.Hint("Planks tip! One on each side", new Vector3(0, 2.4f, 4));

            k.Plank("Plank1", new Vector3(0, -0.15f, 9), new Vector3(7, 0.3f, 6));
            k.Plank("Plank2", new Vector3(0, -0.15f, 16.5f), new Vector3(7, 0.3f, 6));
            k.Coin(-2.5f, 0.9f, 9); k.Coin(2.5f, 0.9f, 16.5f);

            k.Floor("Rest", 0, 24, 10, 6);
            k.Checkpoint(0, 0, 22.5f, 10);

            k.Plank("WidePlank", new Vector3(0, -0.15f, 32.5f), new Vector3(9, 0.3f, 8));
            k.Coin(-3.5f, 0.9f, 30); k.Coin(3.5f, 0.9f, 35);

            k.Floor("End", 0, 41, 10, 6);
            k.Goal(new Vector3(0, 0, 41.5f));
        }

        // 4: colour-coded gates and plates. Split lanes where each player opens the other's way.
        static void Level4(Kit k)
        {
            k.Players(new Vector3(0, 0, -3));
            k.Floor("Start", 0, 0, 16, 10);
            k.Hint("Orange lane for P1, blue lane for P2", new Vector3(0, 3.6f, 3));
            k.Box("Divider", new Vector3(0, 0.5f, 15.5f), new Vector3(2, 5, 21), k.Wall);
            k.Gate(new Vector3(-5, 1.5f, 5.4f), new Vector3(8, 3, 0.3f), 0);
            k.Gate(new Vector3(5, 1.5f, 5.4f), new Vector3(8, 3, 0.3f), 1);

            k.Floor("LaneL1", -5, 9, 4, 8); k.Floor("LaneL2", -5, 22, 4, 8);
            k.Floor("LaneR1", 5, 9, 4, 8); k.Floor("LaneR2", 5, 22, 4, 8);
            var leftBridge = k.Toggle("BridgeForP1", new Vector3(-5, -0.2f, 15.5f), new Vector3(3, 0.4f, 5), 0);
            var rightBridge = k.Toggle("BridgeForP2", new Vector3(5, -0.2f, 15.5f), new Vector3(3, 0.4f, 5), 1);
            k.Plate(new Vector3(5, 0, 11), 1, leftBridge);   // P2 holds -> P1's bridge
            k.Plate(new Vector3(-5, 0, 20), 0, rightBridge); // P1 holds -> P2's bridge
            k.Coin(-5, 1, 8); k.Coin(5, 1, 8); k.Coin(-5, 1, 24); k.Coin(5, 1, 24);

            k.Floor("Merge", 0, 33, 16, 14);
            k.Checkpoint(0, 0, 28, 16);
            var gate = k.Mover("FinalGate", new Vector3(0, 2, 38.5f), new Vector3(20, 4, 0.6f), k.Mechanism,
                new Vector3(0, -4.1f, 0), Vector3.zero, 1.2f, required: 2, latch: true);
            k.Plate(new Vector3(-4, 0, 34), 1, gate); // swapped sides: players have to cross over
            k.Plate(new Vector3(4, 0, 34), 0, gate);
            k.Hint("Swap sides", new Vector3(0, 2.4f, 31));

            k.Floor("GoalPad", 0, 43, 10, 6);
            k.Goal(new Vector3(0, 0, 43.5f));
        }

        // 5: finale combining crate-on-plate, rotating bridge, balance plank, powered ferry, coloured plates.
        static void Level5(Kit k)
        {
            k.Players(new Vector3(0, 0, -3));
            k.Floor("Start", 0, 0, 14, 10);
            k.Crate(new Vector3(3.5f, 0, -1));
            var turn = k.Mover("TurningBridge", new Vector3(0, -0.2f, 11), new Vector3(2.5f, 0.4f, 12), k.Bridge,
                Vector3.zero, new Vector3(0, -90, 0), 1.5f, startEuler: new Vector3(0, 90, 0));
            k.Plate(new Vector3(-4, 0, 2.5f), -1, turn);
            k.Hint("Something heavy could hold this down", new Vector3(-2, 2.4f, 2.5f));

            k.Floor("A", 0, 21, 12, 8);
            k.Checkpoint(0, 0, 18.5f, 12);
            k.Plank("Plank", new Vector3(0, -0.15f, 29.5f), new Vector3(8, 0.3f, 7));
            k.Coin(-3, 0.9f, 29.5f); k.Coin(3, 0.9f, 29.5f);

            k.Floor("B", 0, 37.5f, 12, 7);
            k.Checkpoint(0, 0, 35, 12);
            var ferry = k.Looper("PoweredFerry", new Vector3(0, -0.2f, 42.5f), new Vector3(3, 0.4f, 3),
                new Vector3(0, 0, 7), 2.5f, 0.6f, 1);
            k.Plate(new Vector3(-4, 0, 38.5f), 0, ferry);
            k.Hint("The ferry only runs while powered", new Vector3(0, 2.4f, 39));

            k.Floor("C", 0, 55, 12, 8);
            k.Checkpoint(0, 0, 52, 12);
            k.Plate(new Vector3(4, 0, 53), 1, ferry);
            var gate = k.Mover("FinalGate", new Vector3(0, 2, 58.5f), new Vector3(16, 4, 0.6f), k.Mechanism,
                new Vector3(0, -4.1f, 0), Vector3.zero, 1.2f, required: 2, latch: true);
            k.Plate(new Vector3(4, 0, 56.5f), 0, gate);
            k.Plate(new Vector3(-4, 0, 56.5f), 1, gate);

            k.Floor("GoalPad", 0, 62, 12, 6);
            k.Goal(new Vector3(0, 0, 62.5f));
            k.Coin(0, 1, 62.5f);
        }

        // =====================================================================================
        // Level kit: placeholder geometry + mechanism wiring.
        // =====================================================================================

        class Kit
        {
            public readonly Material Ground = Mat("Ground", new Color(0.55f, 0.58f, 0.66f));
            public readonly Material Wall = Mat("Wall", new Color(0.36f, 0.38f, 0.46f));
            public readonly Material Mechanism = Mat("Mechanism", new Color(0.85f, 0.32f, 0.3f));
            public readonly Material Bridge = Mat("Bridge", new Color(0.92f, 0.9f, 0.82f));
            public readonly Material Platform = Mat("Platform", new Color(0.3f, 0.8f, 0.75f));
            public readonly Material PlankMat = Mat("Plank", new Color(0.75f, 0.55f, 0.35f));
            public readonly Material CrateMat = Mat("Crate", new Color(0.6f, 0.42f, 0.25f));
            public readonly Material PlateMat = Mat("Plate", Color.white);
            public readonly Material CoinMat = Mat("Coin", new Color(1f, 0.85f, 0.2f));
            public readonly Material FlagMat = Mat("Flag", Color.white);
            public readonly Material Dark = Mat("Visor", new Color(0.1f, 0.1f, 0.14f));
            public readonly Material P1Mat = Mat("Player1", P1);
            public readonly Material P2Mat = Mat("Player2", P2);
            public readonly Material P1Solid = Mat("P1Solid", Color.Lerp(P1, Color.white, 0.2f));
            public readonly Material P2Solid = Mat("P2Solid", Color.Lerp(P2, Color.white, 0.2f));
            public readonly Material P1Ghost = Mat("P1Ghost", new Color(P1.r, P1.g, P1.b, 0.22f), true);
            public readonly Material P2Ghost = Mat("P2Ghost", new Color(P2.r, P2.g, P2.b, 0.22f), true);
            public readonly Material P1Gate = Mat("P1Gate", new Color(P1.r, P1.g, P1.b, 0.4f), true);
            public readonly Material P2Gate = Mat("P2Gate", new Color(P2.r, P2.g, P2.b, 0.4f), true);
            public readonly Material GoalMat = Mat("Goal", new Color(0.3f, 1f, 0.5f, 0.3f), true);
            public readonly Material CableMat = CableMaterial();

            readonly Transform _level = new GameObject("Level").transform;
            readonly Transform _mech = new GameObject("Mechanisms").transform;
            readonly Transform _pickups = new GameObject("Pickups").transform;
            readonly Transform _hints = new GameObject("Hints").transform;
            readonly List<PlayerController> _players = new List<PlayerController>();

            static readonly Color AnyPlate = new Color(0.95f, 0.8f, 0.25f);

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

            // ---------- mechanisms ----------

            public PoweredMover Mover(string name, Vector3 center, Vector3 size, Material mat, Vector3 openOffset,
                Vector3 openEuler, float duration, int required = 1, bool latch = false, Vector3 startEuler = default)
            {
                var go = Box(name, center, size, mat, _mech);
                go.transform.rotation = Quaternion.Euler(startEuler);
                go.AddComponent<Rigidbody>().isKinematic = true;
                var m = go.AddComponent<PoweredMover>();
                m.openOffset = openOffset; m.openEuler = openEuler; m.duration = duration;
                m.requiredPower = required; m.latch = latch;
                return m;
            }

            public LoopingMover Looper(string name, Vector3 center, Vector3 size, Vector3 offset, float travel, float pause, int required)
            {
                var go = Box(name, center, size, Platform, _mech);
                go.AddComponent<Rigidbody>().isKinematic = true;
                var m = go.AddComponent<LoopingMover>();
                m.offset = offset; m.travelTime = travel; m.pauseTime = pause; m.requiredPower = required;
                return m;
            }

            public PoweredToggle Toggle(string name, Vector3 center, Vector3 size, int forPlayer)
            {
                var go = Box(name, center, size, forPlayer == 0 ? P1Ghost : P2Ghost, _mech);
                var t = go.AddComponent<PoweredToggle>();
                t.solidMaterial = forPlayer == 0 ? P1Solid : P2Solid;
                t.ghostMaterial = forPlayer == 0 ? P1Ghost : P2Ghost;
                return t;
            }

            public void Gate(Vector3 center, Vector3 size, int passPlayer)
            {
                var go = Box(passPlayer == 0 ? "GateP1Only" : "GateP2Only", center, size, passPlayer == 0 ? P1Gate : P2Gate, _mech);
                go.AddComponent<PlayerGate>().passPlayer = passPlayer;
            }

            public void Plank(string name, Vector3 center, Vector3 size)
            {
                var go = Box(name, center, size, PlankMat, _mech);
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 3f;
                rb.angularDamping = 1.5f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.constraints = RigidbodyConstraints.FreezePosition | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
                var hinge = go.AddComponent<HingeJoint>();
                hinge.axis = Vector3.forward;
                hinge.anchor = Vector3.zero;
                hinge.useSpring = true;
                hinge.spring = new JointSpring { spring = 100f, damper = 15f, targetPosition = 0f };
                hinge.useLimits = true;
                hinge.limits = new JointLimits { min = -35f, max = 35f };
                // Pivot posts at both ends of the axle (visual only).
                float half = size.z * 0.5f;
                Box(name + "_PostFront", center + new Vector3(0, -1.4f, -half + 0.3f), new Vector3(0.4f, 2.2f, 0.4f), Wall, _level, false);
                Box(name + "_PostBack", center + new Vector3(0, -1.4f, half - 0.3f), new Vector3(0.4f, 2.2f, 0.4f), Wall, _level, false);
            }

            public void Crate(Vector3 bottom)
            {
                var go = Box("Crate", bottom + Vector3.up * 0.61f, Vector3.one * 1.2f, CrateMat, _mech);
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 1.5f;
                rb.linearDamping = 0.5f;
                rb.angularDamping = 2f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                go.AddComponent<Crate>();
            }

            /// <param name="onlyPlayer">-1 any player (and crates), 0 = P1 only, 1 = P2 only.</param>
            public PressurePlate Plate(Vector3 surface, int onlyPlayer, params Activatable[] targets)
            {
                var go = new GameObject(onlyPlayer < 0 ? "Plate" : $"Plate_P{onlyPlayer + 1}Only");
                go.transform.SetParent(_mech);
                go.transform.position = surface;
                var trigger = go.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = new Vector3(0, 0.45f, 0);
                trigger.size = new Vector3(1.5f, 0.8f, 1.5f);

                var visual = Box("Visual", surface + new Vector3(0, 0.04f, 0), new Vector3(1.6f, 0.1f, 1.6f), PlateMat, go.transform, false);
                var plate = go.AddComponent<PressurePlate>();
                plate.targets = targets;
                plate.onlyPlayer = onlyPlayer;
                plate.acceptCrates = onlyPlayer < 0;
                plate.plateRenderer = visual.GetComponent<Renderer>();
                plate.idleColor = onlyPlayer == 0 ? P1 : onlyPlayer == 1 ? P2 : AnyPlate;
                plate.pressedColor = Color.Lerp(plate.idleColor, Color.white, 0.6f);

                var cables = new List<LineRenderer>();
                foreach (var t in targets)
                {
                    var c = new GameObject("Cable").AddComponent<LineRenderer>();
                    c.transform.SetParent(go.transform);
                    c.useWorldSpace = true;
                    c.sharedMaterial = CableMat;
                    c.widthMultiplier = 0.07f;
                    c.shadowCastingMode = ShadowCastingMode.Off;
                    Vector3 a = surface + Vector3.up * 0.06f;
                    Vector3 b = t.GetComponent<Renderer>() ? t.GetComponent<Renderer>().bounds.center : t.transform.position;
                    Vector3 mid = new Vector3(b.x, a.y, b.z);
                    c.positionCount = 3;
                    c.SetPositions(new[] { a, mid, b });
                    cables.Add(c);
                }
                plate.cables = cables.ToArray();
                return plate;
            }

            // ---------- flow ----------

            public void Players(Vector3 feetCenter)
            {
                _players.Add(Player(0, feetCenter + Vector3.left * 1.5f));
                _players.Add(Player(1, feetCenter + Vector3.right * 1.5f));
            }

            PlayerController Player(int index, Vector3 feet)
            {
                var go = new GameObject($"Player{index + 1}");
                go.transform.position = feet + Vector3.up * 0.85f;
                var col = go.AddComponent<CapsuleCollider>();
                col.height = 1.6f; col.radius = 0.4f;
                col.sharedMaterial = NoFriction();
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 1f;
                rb.useGravity = false;
                rb.constraints = RigidbodyConstraints.FreezeRotation;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(go.transform, false);
                body.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
                body.GetComponent<Renderer>().sharedMaterial = index == 0 ? P1Mat : P2Mat;
                // Visor shows which way the player faces.
                Box("Visor", go.transform.position + new Vector3(0, 0.35f, 0.33f), new Vector3(0.55f, 0.2f, 0.2f), Dark, go.transform, false);

                var pc = go.AddComponent<PlayerController>();
                pc.playerIndex = index;
                pc.keyboardScheme = index == 0 ? PlayerController.KeyboardScheme.WASD : PlayerController.KeyboardScheme.Arrows;
                return pc;
            }

            public void Checkpoint(float x, float top, float z, float width)
            {
                var go = new GameObject("Checkpoint");
                go.transform.SetParent(_pickups);
                go.transform.position = new Vector3(x, top, z);
                var col = go.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0, 1.5f, 0);
                col.size = new Vector3(width, 3f, 1.5f);
                float side = width * 0.5f - 0.4f;
                Box("Pole", new Vector3(x - side, top + 1.1f, z), new Vector3(0.12f, 2.2f, 0.12f), Wall, go.transform, false);
                var flag = Box("Flag", new Vector3(x - side + 0.4f, top + 1.9f, z), new Vector3(0.7f, 0.45f, 0.05f), FlagMat, go.transform, false);
                go.AddComponent<Checkpoint>().flag = flag.GetComponent<Renderer>();
            }

            public void Coin(float x, float y, float z)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Coin";
                go.transform.SetParent(_pickups);
                go.transform.position = new Vector3(x, y, z);
                go.transform.rotation = Quaternion.Euler(90, 0, 0);
                go.transform.localScale = new Vector3(0.5f, 0.06f, 0.5f);
                go.GetComponent<Renderer>().sharedMaterial = CoinMat;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                var trigger = go.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 1.2f;
                go.AddComponent<Coin>();
            }

            public void Goal(Vector3 floorCenter)
            {
                var go = Box("Goal", floorCenter + Vector3.up * 1.5f, new Vector3(4, 3, 3), GoalMat, _pickups);
                go.GetComponent<Collider>().isTrigger = true;
                go.AddComponent<Goal>();
            }

            public void Hint(string text, Vector3 position)
            {
                var go = new GameObject("Hint: " + text);
                go.transform.SetParent(_hints);
                go.transform.position = position;
                go.transform.rotation = Quaternion.Euler(50f, 0f, 0f); // matches the camera pitch
                var tm = go.AddComponent<TextMesh>();
                tm.text = text;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.fontSize = 64;
                tm.characterSize = 0.06f;
                tm.color = Color.white;
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tm.font = font;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }

            public void Finish(string title, string hint)
            {
                // Kill plane well below every level.
                var kill = new GameObject("KillZone");
                kill.transform.position = new Vector3(0, -12, 30);
                var kc = kill.AddComponent<BoxCollider>();
                kc.isTrigger = true;
                kc.size = new Vector3(400, 4, 400);
                kill.AddComponent<KillZone>();

                var lm = new GameObject("LevelManager").AddComponent<LevelManager>();
                lm.levelTitle = title;
                lm.hint = hint;

                var cam = Camera.main;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.62f, 0.78f, 0.92f);
                cam.fieldOfView = 45f;
                cam.farClipPlane = 300f;
                var coop = cam.gameObject.AddComponent<CoopCamera>();
                coop.players = _players.ToArray();
                cam.transform.SetPositionAndRotation(new Vector3(0, 11, -14), Quaternion.Euler(50, 0, 0));

                var light = Object.FindAnyObjectByType<Light>();
                if (light != null)
                {
                    light.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
                    light.shadows = LightShadows.Soft;
                    light.intensity = 1.3f;
                }
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.7f);
            }

            // ---------- assets ----------

            static Material Mat(string name, Color color, bool transparent = false)
            {
                string path = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(m, path);
                }
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", 0.25f);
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
                Debug.Log("[Coop3D] URP now uses the 3D Universal Renderer (the 2D renderer asset is kept, unused).");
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
