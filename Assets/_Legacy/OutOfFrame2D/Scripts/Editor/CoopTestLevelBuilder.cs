using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OutOfFrame.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/CoopTest.unity: a greybox level for testing the core co-op mechanics.
    ///   1. Door + two pressure plates: one player holds a plate so the other gets through, then swap.
    ///   2. A shelf too high for one jump: stack on your partner to reach a latching plate that opens door 2.
    ///   3. Goal: both players must stand in it.
    /// Re-running the menu item overwrites the scene.
    /// </summary>
    public static class CoopTestLevelBuilder
    {
        const string ScenePath = "Assets/Scenes/CoopTest.unity";
        const string TemplateScene = "Assets/Scenes/SampleScene.unity";
        const string ArtDir = "Assets/Art/Greybox";
        const string SquarePath = ArtDir + "/Square.png";
        const string NoFrictionPath = ArtDir + "/PlayerNoFriction.physicsMaterial2D";

        static readonly Color Ground = new Color(0.32f, 0.34f, 0.40f);
        static readonly Color DoorColor = new Color(0.85f, 0.3f, 0.3f);
        static readonly Color GoalColor = new Color(0.3f, 0.85f, 0.45f, 0.45f);
        static readonly Color P1Color = new Color(1f, 0.6f, 0.2f);
        static readonly Color P2Color = new Color(0.25f, 0.75f, 1f);

        [MenuItem("Out of Frame/Build Co-op Test Level")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Sprite square = EnsureSquareSprite();
            PhysicsMaterial2D noFriction = EnsureNoFrictionMaterial();

            // Copy the template scene so we keep its URP 2D Global Light and camera setup.
            if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
            AssetDatabase.CopyAsset(TemplateScene, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // ---- Level geometry (ground top is y = 0) ----
            var level = new GameObject("Level").transform;
            Block("Floor", level, square, new Vector2(10f, -0.5f), new Vector2(46f, 1f), Ground);
            Block("Wall_Left", level, square, new Vector2(-13.5f, 5f), new Vector2(1f, 12f), Ground);
            Block("Wall_Right", level, square, new Vector2(33.5f, 5f), new Vector2(1f, 12f), Ground);

            // Section 1: hold-the-door
            var door1 = MakeDoor("Door_1", level, square, new Vector2(2f, 3.5f), new Vector2(0.6f, 7f));
            MakePlate("Plate_1A", level, square, new Vector2(-1.5f, 0f), door1);
            MakePlate("Plate_1B", level, square, new Vector2(5.5f, 0f), door1);

            // Section 2: stack to reach the shelf (single jump ~2.6, shelf top 3.3, stacked reach ~3.8)
            Block("Shelf", level, square, new Vector2(13f, 3.05f), new Vector2(2.4f, 0.5f), Ground);
            var door2 = MakeDoor("Door_2", level, square, new Vector2(19f, 3.5f), new Vector2(0.6f, 7f));
            door2.latch = true;
            MakePlate("Plate_2", level, square, new Vector2(13f, 3.3f), door2);

            // Section 3: goal
            var goal = Block("Goal", level, square, new Vector2(27f, 1.5f), new Vector2(4f, 3f), GoalColor);
            goal.GetComponent<BoxCollider2D>().isTrigger = true;
            goal.AddComponent<Goal>();
            goal.GetComponent<SpriteRenderer>().sortingOrder = -1;

            var kill = new GameObject("KillZone");
            kill.transform.SetParent(level);
            kill.transform.position = new Vector3(10f, -12f, 0f);
            var killCol = kill.AddComponent<BoxCollider2D>();
            killCol.size = new Vector2(80f, 4f);
            killCol.isTrigger = true;
            kill.AddComponent<KillZone>();

            // ---- Players ----
            var p1 = MakePlayer("Player1", square, noFriction, new Vector2(-9f, 0.6f), P1Color, 0, PlayerController.KeyboardScheme.WASD);
            var p2 = MakePlayer("Player2", square, noFriction, new Vector2(-7.5f, 0.6f), P2Color, 1, PlayerController.KeyboardScheme.Arrows);

            // ---- Camera + managers ----
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.orthographic = true;
            cam.transform.position = new Vector3(-8f, 2f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.12f, 0.16f);
            if (!cam.TryGetComponent(out CoopCamera coopCam)) coopCam = cam.gameObject.AddComponent<CoopCamera>();
            coopCam.players = new[] { p1, p2 };

            new GameObject("LevelManager").AddComponent<LevelManager>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings(ScenePath);
            Debug.Log($"[OutOfFrame] Built {ScenePath}. P1: A/D + W/Space, P2: arrows. Gamepads map to players in connection order. R restarts.");
        }

        // ---------- helpers ----------

        static GameObject Block(string name, Transform parent, Sprite sprite, Vector2 center, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            go.AddComponent<BoxCollider2D>();
            return go;
        }

        static Door MakeDoor(string name, Transform parent, Sprite sprite, Vector2 center, Vector2 size)
        {
            var go = Block(name, parent, sprite, center, size, DoorColor);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var door = go.AddComponent<Door>();
            door.openOffset = new Vector2(0f, size.y - 0.3f);
            return door;
        }

        static PressurePlate MakePlate(string name, Transform parent, Sprite sprite, Vector2 surface, Activatable target)
        {
            // Thin visual on the surface, trigger volume just above it. Not solid.
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = surface + new Vector2(0f, 0.25f);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.size = new Vector2(1.3f, 0.5f);
            trigger.isTrigger = true;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, -0.17f, 0f);
            visual.transform.localScale = new Vector3(1.5f, 0.16f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 1;

            var plate = go.AddComponent<PressurePlate>();
            plate.targets = new[] { target };
            plate.plateSprite = sr;
            sr.color = plate.idleColor;
            return plate;
        }

        static PlayerController MakePlayer(string name, Sprite sprite, PhysicsMaterial2D mat, Vector2 feet, Color color,
            int index, PlayerController.KeyboardScheme scheme)
        {
            var size = new Vector2(0.9f, 1.2f);
            var go = new GameObject(name);
            go.transform.position = feet + new Vector2(0f, size.y * 0.5f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 2;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = go.AddComponent<BoxCollider2D>();
            col.sharedMaterial = mat;

            var pc = go.AddComponent<PlayerController>();
            pc.playerIndex = index;
            pc.keyboardScheme = scheme;
            return pc;
        }

        static Sprite EnsureSquareSprite()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder(ArtDir)) AssetDatabase.CreateFolder("Assets/Art", "Greybox");

            if (!File.Exists(SquarePath))
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                tex.SetPixels(Enumerable.Repeat(Color.white, 16).ToArray());
                File.WriteAllBytes(SquarePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SquarePath);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(SquarePath);
            if (importer.textureType != TextureImporterType.Sprite || !Mathf.Approximately(importer.spritePixelsPerUnit, 4f))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 4f; // 4 px -> exactly 1 world unit
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
        }

        static PhysicsMaterial2D EnsureNoFrictionMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionPath);
            if (mat != null) return mat;
            mat = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(mat, NoFrictionPath);
            return mat;
        }

        static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
