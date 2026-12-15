using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Pipeline.Building.Kit;

namespace Pipeline.Building
{
    /// <summary>
    /// Builds one scene per pipeline department (Pipeline ▸ Build Departments). Each department is a
    /// separate step of the production: Modeling → Rigging → Animation → Lighting → Rendering.
    /// Reach used for layouts: Polly jumps ~1.25 m up / ~2.7 m across, Rick ~2.4 m up / ~5 m across.
    /// </summary>
    public static partial class Factory
    {
        const string SceneDir = Root + "/Scenes";

        static readonly (string file, System.Action<Kit> build)[] Departments =
        {
            ("0_GettingStarted", GettingStarted),
            ("1_Modeling", Modeling),
            ("2_Rigging", Rigging),
            ("3_Animation", Animation),
            ("4_Lighting", Lighting),
            ("5_Rendering", Rendering),
        };

        [MenuItem("Pipeline/Build Departments")]
        public static void BuildAll()
        {
            EnsureFolders();
            EnsureForwardRenderer();
            var paths = new List<string> { BuildTitle() };
            foreach (var (file, build) in Departments)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                build(new Kit());
                string path = $"{SceneDir}/{file}.unity";
                EditorSceneManager.SaveScene(scene, path);
                paths.Add(path);
            }
            EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(paths[1]);
            Debug.Log($"[Pipeline] Built {paths.Count} department scene(s).");
        }

        /// <summary>The title screen (build index 0): poster, file name, menu, chapter select, settings.</summary>
        static string BuildTitle()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            cam.orthographic = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.PlumDeep;
            var title = new GameObject("Title");
            title.AddComponent<TitleScreen>();
            title.AddComponent<Music>();
            string path = $"{SceneDir}/00_Title.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder(Root, "Scenes");
        }

        /// <summary>The project started from the 2D template; make sure URP renders 3D.</summary>
        static void EnsureForwardRenderer()
        {
            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/UniversalRenderer.asset");
            if (data == null) return;
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_RendererDataList");
            if (list.arraySize > 0 && list.GetArrayElementAtIndex(0).objectReferenceValue == data) return;
            list.arraySize = Mathf.Max(1, list.arraySize);
            list.GetArrayElementAtIndex(0).objectReferenceValue = data;
            so.FindProperty("m_DefaultRendererIndex").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =====================================================================================
        // 1. MODELING: Polly holds Grab, Scale and Extrude. Rick holds no tools yet: he is the one
        //    who has to move through the half-built scene. Deliverable: the cat's blockout
        //    (head, body, tail), assembled part by part at the exit.
        // =====================================================================================
        static void Modeling(Kit k)
        {
            k.Artists(new Vector3(-1, 0, -3), new Vector3(1, 0, -3));

            // Preview of the deliverable on the exit platform; each part appears when its slot is done.
            var head = k.Hidden("Preview_Head", new Vector3(-4.5f, 4.0f, 51.2f), new Vector3(0.9f, 0.9f, 0.9f));
            var body = k.Hidden("Preview_Body", new Vector3(-4.5f, 3.5f, 50f), new Vector3(1.2f, 1f, 1.8f));
            var tail = k.Hidden("Preview_Tail", new Vector3(-4.5f, 4.1f, 48.9f), new Vector3(0.25f, 1.2f, 0.25f));
            foreach (var p in new[] { head, body, tail }) Object.DestroyImmediate(p.solid.GetComponent<Collider>());

            // ---- Room 1, "Head": grab the head block into its slot to close a 6 m gap. ----
            k.Room("Head", 0, -7, 10, new Vector3(-1, 0, -3), new Vector3(1, 0, -3), yaw: 0f, pitch: 50f);
            k.Floor("Start", -7, 4);
            k.Wing("Balcony", -1, -6.5f, -1f, 2.2f, 4.2f);      // shape: a raised side balcony only Rick can jump up to
            var headBlock = k.Grab("HeadBlock", new Vector3(-4, -1, 5), Vector3.one * 2f,
                                   new Vector3(-5, -1, 5), new Vector3(5, -1, 9));
            var headGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, -1, 7), Vector3.one * 2f);
            var headSlot = k.Slot("Head", new[] { headGhost }, lockOnMatch: true, At(headBlock, new Vector3(0, -1, 7)));
            headSlot.targets = new Powered[] { head };

            // ---- Room 2, "Body": resize the body so Rick can reach the wall; Rick shows Polly's steps. ----
            k.Room("Body", 1, 10, 24, new Vector3(-1, 0, 11.5f), new Vector3(1, 0, 11.5f), yaw: 18f, pitch: 46f);
            k.Floor("Studio", 10, 22);
            k.Wing("Bay", 1, 12f, 18f, -1f);                      // shape: a sunken bay (1 m down, both can climb out)
            k.Block("Wall", new Vector3(0, 0, 23), new Vector3(14, 8, 2), k.Clay);
            var bodyBox = k.ScaleBox("BodyBox", new Vector3(-3, 0, 19), 1f, 1f, 0.5f, 2.5f);
            var bodyGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(-3, 1, 19), Vector3.one * 2f);
            var bodySlot = k.Slot("Body", new[] { bodyGhost }, lockOnMatch: true, Value(bodyBox, Slot.Kind.Scale, 2f, 0.13f));
            bodySlot.targets = new Powered[] { body };
            var s0 = k.Hidden("Step0", new Vector3(3, 0.5f, 16.75f), new Vector3(2, 1f, 1.5f));
            var s1 = k.Hidden("Step1", new Vector3(3, 1.0f, 18.25f), new Vector3(2, 2f, 1.5f));
            var s2 = k.Hidden("Step2", new Vector3(3, 1.5f, 20.5f), new Vector3(2, 3f, 3f));
            k.Button("ShowSteps", new Vector3(4.8f, 4, 23.2f), "Show steps", toggle: true, s0, s1, s2);

            // ---- Room 3, "Tail": extrude the tail out of the void as a stepping column. ----
            k.Room("Tail", 2, 24, 56, new Vector3(-1, 0, 26), new Vector3(1, 0, 26), yaw: -14f, pitch: 42f, maxDistance: 26f);
            k.Floor("Ledge", 24, 36);
            k.Wing("Wing", -1, 26f, 33f, 0f);                     // shape: an L-shaped deck
            var tailCol = k.Column("TailColumn", new Vector3(0, -8, 40), new Vector2(2, 5), 6f, 1f, 11f, reach: 5f);
            var tailGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, 1.5f, 40), new Vector3(2.05f, 1f, 5.05f));
            var tailSlot = k.Slot("Tail", new[] { tailGhost }, lockOnMatch: false, Value(tailCol, Slot.Kind.Height, 10f, 0.13f));
            tailSlot.targets = new Powered[] { tail };
            k.Block("Exit", new Vector3(0, -0.5f, 49), new Vector3(14, 7, 10), k.Clay);
            var ledge = k.Hidden("ExitLedge", new Vector3(0, 1f, 43.25f), new Vector3(4, 2, 1.5f));
            k.Button("ShowLedge", new Vector3(3.5f, 3, 45.5f), "Show ledge", toggle: true, ledge);

            // ---- Room 4, "Turnaround" (review): everything Modeling taught, chained, with hand-offs. ----
            // Polly can't reach any deck without parts she places, and Rick, who has no tools, opens
            // each next step from ahead. Order: Jaw (Polly) -> plank (Rick) -> Haunch (Polly) ->
            // tail tip shown (Rick, from the top) -> tail tip extruded from the Haunch (Polly).
            k.Room("Turnaround", 3, 52, 84, new Vector3(-1, 3, 52.5f), new Vector3(1, 3, 52.5f), yaw: 20f, pitch: 44f, maxDistance: 28f, floorY: 3f);
            var jaw = k.Grab("JawBlock", new Vector3(-4, 2, 56.5f), Vector3.one * 2f, new Vector3(-5, 2, 56.5f), new Vector3(5, 2, 56.5f), x: true, y: false, z: false);
            var jawGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, 2, 56.5f), Vector3.one * 2.02f);
            k.Slot("Jaw", new[] { jawGhost }, true, At(jaw, new Vector3(0, 2, 56.5f)));
            k.Block("Rack", new Vector3(0, -0.5f, 63.75f), new Vector3(14, 7, 4.5f), k.Clay);          // top 3, z 61.5..66
            var plank = k.Hidden("Plank", new Vector3(0, 2.75f, 59.5f), new Vector3(2, 0.5f, 4));      // jaw -> rack
            k.Button("ShowPlank", new Vector3(5, 3, 62.5f), "Show plank", toggle: true, plank);
            var haunch = k.ScaleBox("Haunch", new Vector3(-3, 3, 64), 1f, 1f, 0.5f, 3f);
            var haunchGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(-3, 4, 64), Vector3.one * 2.02f);
            k.Slot("Haunch", new[] { haunchGhost }, true, Value(haunch, Slot.Kind.Scale, 2f, 0.13f));
            k.Block("Review", new Vector3(0, 0, 74), new Vector3(14, 14, 16), k.Clay);                // top 7, z 66..82
            k.Wing("Lookout", 1, 70f, 80f, 7f, 3f);                // shape: a lookout off the review deck
            var tip = k.Column("TailTip", new Vector3(-0.5f, 3, 64), new Vector2(2, 2), 1f, 0.5f, 4.5f);
            var tipGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(-0.5f, 4.5f, 64), new Vector3(2.02f, 3f, 2.02f));
            // The tip is a stepping stone first (1 m, Polly's way onto the haunch), so like Modeling's tail
            // column it never locks: locking on arrival stranded Polly on the rack when she raised it to its
            // full height before climbing (PLAYTEST #10).
            k.Slot("Tail tip", new[] { tipGhost }, false, Value(tip, Slot.Kind.Height, 3f, 0.13f));
            var showTip = k.HideUntilShown("TailTipHidden", tip.gameObject);
            k.Button("ShowTailTip", new Vector3(3, 7, 67.5f), "Show tail tip", toggle: true, showTip);
            k.Publish(new Vector3(1.5f, 7, 76));
            k.Cat(new Vector3(-4.5f, 7, 79f), 0.8f);
            k.Can(new Vector3(5f, 7, 78f));

            k.Guide("Head", "Head", "Close the 6 m gap: the head block belongs in the middle of it.",
                "Polly holds Move, Resize and Extrude here; Rick is the assistant: he fixes file glitches (the flickering bits, one per room) and snaps Polly's parts home when they're almost there (Enter). Polly: walk to the bright block, E to select, WASD to drive it, E to confirm (Space cancels).",
                "Drive it right, then forward, into the middle of the gap. When it reaches the right spot it locks in place.");
            k.Guide("Body", "Body", "Get both of you onto the 4 m wall.",
                "Polly: resize the body box (E, then W/S). It locks when it reaches the right size, and Rick can jump from its top onto the wall.",
                "Up on the wall, Rick: press the button (Enter) to show the hidden steps for Polly.",
                "Grow it to about twice its size and it locks there. Ctrl+Z undoes the room if anything goes wrong.");
            k.Guide("Tail", "Tail", "Reach the exit platform. The tail must end 2 m above the floor.",
                "Polly jumps about 1 m, Rick about 2.4 m. The tail column grows out of the void (Extrude), and it doesn't have to go straight to its full height.",
                "A low column is a stepping stone for Rick. Up at the exit there's a button only he can reach.",
                "Polly: extrude the column to about 1 m. Rick jumps from it to the exit and presses the button to show a ledge for Polly. From the exit, Polly extrudes the tail until its top is 2 m above the floor.");
            k.Guide("Turnaround", "Turnaround (review)", "Climb to the review deck. Every part must lock into place.",
                "Everything you learned, in one climb. Every part you finish is somewhere to stand, so the order matters: who needs to be up high first?",
                "Start with the jaw: it's Rick's step up to the rack. Buttons up high show parts for Polly, and the tail tip waits to be shown from the very top.",
                "Polly slides the jaw into the middle of the gap; Rick jumps to the rack and shows the plank. Polly resizes the haunch for Rick to climb to the deck, where he shows the tail tip. Polly extrudes the tip to 1 m to climb onto the haunch, then extrudes it until it locks and steps up.");
            k.Kitten(20f, 45f, 60f, 18f, pounces: false);
            k.Finish(0, "Modeling", "Cat blockout", "23:47", "01:30", 645f,
                     polly: Op.Grab | Op.Scale | Op.Extrude, rick: Op.None);
        }

        // =====================================================================================
        // 2. RIGGING: Rick holds Rotate (posing bones and rig controls). Polly holds no tools;
        //    her weight "assigns" bones so they can deform, and shows Rick's path. Deliverable:
        //    the cat rig (spine, leg, tail) posed to its ghosts.
        // =====================================================================================
        static void Rigging(Kit k)
        {
            k.Artists(new Vector3(-1, 0, -3), new Vector3(1, 0, -3));

            // ---- Room 1, "Spine": one bone stands straight up; pose it flat to bridge the void. ----
            k.Room("Spine", 0, -7, 12, new Vector3(-1, 0, -3), new Vector3(1, 0, -3), yaw: 0f, pitch: 46f);
            k.Floor("Start", -7, 4);
            k.Wing("TerraceLow", 1, -3.5f, 1f, 0.6f, 2.6f);       // shape: a two-step terrace Polly can climb
            k.Wing("TerraceHigh", 1, -6.5f, -3.5f, 1.2f, 3.2f);
            var spine = k.Bone("SpineBone", new Vector3(0, 0, 4), Quaternion.identity, 8f, 3f, Vector3.right, -90f, 0f, label: "Pose spine");
            spine.startAngle = -90f;
            var spineGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, -0.25f, 8), new Vector3(3.05f, 0.55f, 8.05f));
            var spineSlot = k.Slot("Spine", new[] { spineGhost }, true, Value(spine, Slot.Kind.Angle, 0f, 4f));
            // PLAYTEST #1 follow-up: a half-posed spine is a ramp Polly could jump off into the next room.
            // The far edge stays closed until the spine matches its ghost.
            spineSlot.targets = new Powered[] { k.Barrier("SpineBarrier", new Vector3(0, 4f, 12.4f), new Vector3(20f, 22f, 0.4f)) };

            // ---- Room 2, "Leg": thigh + shin chain makes a ramp up to a 3 m shelf. ----
            k.Room("Leg", 1, 12, 34, new Vector3(-1, 0, 13.5f), new Vector3(1, 0, 13.5f), yaw: 28f, pitch: 40f, maxDistance: 25f);
            // shape: a yard with a hole in it; a narrow strip runs round the far side of the hole
            k.Floor("Yard", 12, 16);
            k.Floor("YardEast", 16, 20, 0f, 4.75f, 2.25f);
            k.Floor("YardStrip", 16, 20, 0f, 0.75f, -6.25f);
            k.Floor("Yard2", 20, 26);
            var thigh = k.Bone("Thigh", new Vector3(-3, 0, 26), Quaternion.identity, 5f, 2.5f, Vector3.right, -45f, 0f, label: "Pose thigh");
            var shin = k.Bone("Shin", new Vector3(-3, 0, 31), Quaternion.identity, 4f, 2.5f, Vector3.right, 0f, 90f,
                              follow: thigh.GetComponent<Motion>(), label: "Pose shin");
            shin.startAngle = 60f;
            var shinLock = k.Lock(shin, new Vector3(3, 1.4f, 22));
            k.Plate(new Vector3(3, 0, 22), shinLock);
            var legGhostA = k.GhostShape(PrimitiveType.Cube, new Vector3(-3, 1.25f - 0.22f, 28.17f), new Vector3(2.55f, 0.5f, 5f), Quaternion.Euler(-30, 0, 0));
            var legGhostB = k.GhostShape(PrimitiveType.Cube, new Vector3(-3, 2.25f, 32.33f), new Vector3(2.55f, 0.5f, 4f));
            k.Slot("Leg", new[] { legGhostA, legGhostB }, true,
                   Value(thigh, Slot.Kind.Angle, -30f, 4f), Value(shin, Slot.Kind.Angle, 30f, 4f));
            k.Block("Shelf", new Vector3(0, -2, 39), new Vector3(14, 10, 10), k.Clay); // top 3, z 34..44

            // ---- Room 3, "Tail": a rig control swings the tail and carries Polly; her weight shows Rick's islands. ----
            var tailRoom = k.Room("Tail", 2, 34, 72, new Vector3(-1, 3, 36), new Vector3(1, 3, 36), yaw: -32f, pitch: 50f, maxDistance: 28f, floorY: 3f);
            tailRoom.leash = 28f;   // Polly reaches the weight pin from anywhere Rick stands on the shelf (PLAYTEST #11)
            k.Block("TailPost", new Vector3(0, -2.3f, 51), new Vector3(1, 9.5f, 1), k.ClayDark);
            var tail = k.Bone("TailBone", new Vector3(0, 3, 51), Quaternion.identity, 6f, 2.5f, Vector3.up, 0f, 180f, label: "Pose tail");
            tail.startAngle = 180f;
            tail.reach = 0f; // only posed through its control
            var tailCtl = k.Control("TailControl", new Vector3(5, 3, 42), 0f, 180f, 180f, "Tail control", tail);
            var tailGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, 2.75f, 54), new Vector3(2.55f, 0.55f, 6.05f));
            k.Slot("Tail", new[] { tailGhost }, true, Value(tailCtl, Slot.Kind.Angle, 0f, 4f));
            k.Block("Landing", new Vector3(0, -2, 65), new Vector3(14, 10, 14), k.Clay); // top 3, z 58..72
            k.Wing("Bay", 1, 62f, 69f, 2f);                       // shape: a sunken bay off the landing
            var i1 = k.Hidden("Island1", new Vector3(-5, 1.5f, 48), new Vector3(1.6f, 3f, 2f));
            var i2 = k.Hidden("Island2", new Vector3(-5, 1.5f, 53), new Vector3(1.6f, 3f, 2f));
            k.Plate(new Vector3(-3, 3, 61), i1, i2);

            // ---- Room 4, "Pounce" (review): a whip, a two-bone foreleg and a weight pin, in order. ----
            // The tibia has no weights until Polly stands on the pin on the far side, so Polly must be
            // swung over first; then Rick poses the femur, walks it and poses the tibia from its tip.
            k.Room("Pounce", 3, 70, 100, new Vector3(-1, 3, 70.5f), new Vector3(1, 3, 70.5f), yaw: 24f, pitch: 48f, maxDistance: 30f, floorY: 3f).leash = 24f;   // the solution splits the artists past 17 m (leash audit)
            var femur = k.Bone("Femur", new Vector3(-4, 3, 72), Quaternion.identity, 7f, 2.5f, Vector3.right, -90f, 0f, label: "Pose femur");
            femur.startAngle = -80f;
            var tibia = k.Bone("Tibia", new Vector3(-4, 3, 79), Quaternion.identity, 7f, 2.5f, Vector3.right, -10f, 90f,
                               follow: femur.GetComponent<Motion>(), label: "Pose tibia");
            tibia.startAngle = 80f;
            var femurGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(-4, 2.75f, 75.5f), new Vector3(2.55f, 0.55f, 7.05f));
            var tibiaGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(-4, 2.75f, 82.5f), new Vector3(2.55f, 0.55f, 7.05f));
            k.Slot("Foreleg", new[] { femurGhost, tibiaGhost }, true, Value(femur, Slot.Kind.Angle, 0f, 4f), Value(tibia, Slot.Kind.Angle, 0f, 4f));
            k.Block("Den", new Vector3(0, -2, 93), new Vector3(14, 10, 14), k.Clay);              // top 3, z 86..100
            k.Wing("NapStep", 1, 88f, 92f, 4f, 3f);               // shape: steps up to a nap shelf
            k.Wing("NapShelf", 1, 92f, 98f, 5f, 3f);
            var tibiaLock = k.Lock(tibia, new Vector3(-6.6f, 4.4f, 86.6f));
            k.Plate(new Vector3(-4, 3, 87.6f), tibiaLock);
            k.Block("WhipPost", new Vector3(4.5f, -2.3f, 79), new Vector3(1, 9.5f, 1), k.ClayDark);
            var whip = k.Bone("WhipBone", new Vector3(4.5f, 3, 79), Quaternion.identity, 6.5f, 2.5f, Vector3.up, 0f, 180f, label: "Pose whip");
            whip.startAngle = 180f;
            whip.reach = 0f; // only through its control
            var whipCtl = k.Control("WhipControl", new Vector3(6, 3, 70.6f), 0f, 180f, 180f, "Whip control", whip);
            var whipGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(4.5f, 2.75f, 82.25f), new Vector3(2.55f, 0.55f, 6.55f));
            k.Slot("Whip", new[] { whipGhost }, false, Value(whipCtl, Slot.Kind.Angle, 0f, 4f)); // no lock: it can fetch Polly again
            k.Publish(new Vector3(2, 3, 95));
            k.Cat(new Vector3(-4.5f, 3, 97f), 1f, 160f);

            k.Guide("Spine", "Spine", "Bridge the 8 m void with the spine.",
                "Rick owns Rigging. Rick: walk up next to the upright bone, press Enter, then the up/down arrows to pose it. Polly is the assistant here: she fixes the file glitches (E) and snaps almost-matched bones home.",
                "Lay it flat across the void: it locks when it's flat. The see-through wall on the far side only clears when the spine matches, so jumping off a half-posed spine won't work.",
                "Both cross together once it has locked.");
            k.Guide("Leg", "Leg", "Turn the leg into a ramp up to the 3 m shelf.",
                "Each bone locks when it reaches its pose, and together they make a ramp. A red lamp means a bone has no weights: it won't pose until somebody fixes that.",
                "An orange weight pin only works while someone stands on it. Rick can only pose what he can reach, and the shin is out past the knee.",
                "Rick raises the thigh about 30°. Polly stands on the weight pin (the lamp turns orange). Rick walks up the thigh to the knee, poses the shin flat, and you both walk up the ramp.");
            k.Guide("Tail", "Tail", "Cross 14 m to the landing.",
                "14 m is too far for either of you to jump. The tail points at Polly, and a bone carries whoever stands on it.",
                "The blue ring swings the tail. Whoever lands first will find a weight pin there that opens a way for the other.",
                "Polly steps onto the tail; Rick turns the ring (left/right) to swing her over. On the landing she stands on the weight pin, and two islands appear for Rick. Leave the ring at 0° (the tail pointing at the landing, where it locks) before he jumps.");
            k.Guide("Pounce", "Pounce (review)", "Get both of you to the den, with the whole foreleg posed.",
                "The tibia has no weights (red lamp) until Polly stands on the pin in the den. How does Polly get there first?",
                "Polly: step onto the whip. Rick: turn the whip control to swing her over, then Polly stands on the pin.",
                "Rick: pose the femur flat, walk out to its tip, and pose the tibia flat to complete the bridge.");
            k.Kitten(18f, 40f, 55f, 20f, pounces: true);
            k.Finish(1, "Rigging", "Cat rig", "01:30", "03:15", 705f, polly: Op.None, rick: Op.Rotate);
        }

        // =====================================================================================
        // 3. ANIMATION: Rick holds Insert Keyframe; Polly holds Grab to pose. A shared timeline
        //    (frames 1-48, ping-pong) drives every keyed object. Only playback moves things with
        //    nobody operating them, so it's the only way Polly can ride anything.
        //    Deliverable: the walk's motions, keyed to their onion-skin ghosts
        //    (warm ghost = frame 1, cool ghost = frame 48).
        // =====================================================================================
        static void Animation(Kit k)
        {
            new GameObject("Timeline").AddComponent<Timeline>();
            k.Artists(new Vector3(-1, 0, -3), new Vector3(1, 0, -3));
            var plate = new Vector3(3, 0.5f, 3);

            // ---- Room 1, "Two Keys": key a platform across a 10 m void, then ride the playback. ----
            k.Room("TwoKeys", 0, -7, 16, new Vector3(-1, 0, -3), new Vector3(1, 0, -3), yaw: 0f, pitch: 48f);
            k.Floor("Start", -7, 4);
            k.Wing("Terrace", -1, -6.5f, 0f, 1f, 3f);              // shape: a raised terrace
            var carrier = k.Keyed("Carrier", new Vector3(0, -0.25f, 5.5f), plate, new Vector3(0, -0.25f, 5.5f), new Vector3(0, -0.25f, 12.5f), false, false, true);
            k.Check("Carrier", carrier, new Vector3(0, -0.25f, 5.5f), new Vector3(0, -0.25f, 12.5f), plate);
            k.TimelineButtons(new Vector3(3.6f, 0, 1.2f), new Vector3(1.2f, 0, 0));
            k.TimelineButtons(new Vector3(3.6f, 0, 16.2f), new Vector3(1.2f, 0, 0));

            // ---- Room 2, "Lift and Paw": two motions whose phases must line up. ----
            k.Room("LiftAndPaw", 1, 16, 37, new Vector3(-1, 0, 17), new Vector3(1, 0, 17), yaw: 30f, pitch: 38f, maxDistance: 26f);
            k.Floor("Studio", 14, 24.5f);
            k.Wing("Bay", -1, 15f, 21f, -1f);                     // shape: a sunken bay
            var liftSize = new Vector3(2.5f, 0.5f, 2.5f);
            var lift = k.Keyed("Lift", new Vector3(4, -0.25f, 26), liftSize, new Vector3(4, -0.25f, 26), new Vector3(4, 4.75f, 26), false, true, false);
            k.Check("Lift", lift, new Vector3(4, -0.25f, 26), new Vector3(4, 4.75f, 26), liftSize);
            // It rises 5 m: let Polly (move) and Rick (key) reach it from the floor too, so a lift left up
            // there by mistake can always be brought back down (PLAYTEST #13).
            lift.verticalReach = 6f;
            lift.GetComponent<Grabbable>().verticalReach = 6f;
            lift.pinStart = true;   // comes keyed low at frame 1: "go to start" always brings it down
            k.Block("Shelf", new Vector3(4.5f, 0, 29.5f), new Vector3(5, 10, 3), k.Clay); // top 5, z 28..31
            var paw = k.Keyed("Paw", new Vector3(4.5f, 4.75f, 35.5f), plate, new Vector3(4.5f, 4.75f, 32.5f), new Vector3(4.5f, 4.75f, 35.5f), false, false, true, reach: 5.5f);
            k.Check("Paw", paw, new Vector3(4.5f, 4.75f, 35.5f), new Vector3(4.5f, 4.75f, 32.5f), plate);
            k.TimelineButtons(new Vector3(-4.2f, 0, 22f), new Vector3(1.2f, 0, 0));
            k.TimelineButtons(new Vector3(2.9f, 5, 30.4f), new Vector3(1.2f, 0, 0));

            // ---- Room 3, "Relay": two paws keyed in opposite phase carry the artists over 18 m. ----
            var relayRoom = k.Room("Relay", 2, 37, 74, new Vector3(-1, 5, 39), new Vector3(1, 5, 39), yaw: -28f, pitch: 46f, maxDistance: 30f, floorY: 5f);
            relayRoom.leash = 30f;   // one artist on each deck, 18 m of void between (PLAYTEST #15)
            k.Block("Deck", new Vector3(0, 0, 40.5f), new Vector3(14, 10, 7), k.Clay);     // top 5, z 37..44
            k.TimelineButtons(new Vector3(3.6f, 5, 38.4f), new Vector3(1.2f, 0, 0));
            var pawA = k.Keyed("PawA", new Vector3(-2.5f, 4.75f, 48.5f), plate, new Vector3(-2.5f, 4.75f, 45.5f), new Vector3(-2.5f, 4.75f, 51.5f), false, false, true, reach: 8f);
            var pawB = k.Keyed("PawB", new Vector3(2.5f, 4.75f, 55f), plate, new Vector3(2.5f, 4.75f, 51.5f), new Vector3(2.5f, 4.75f, 60.5f), false, false, true, reach: 8f);
            k.Check("PawA", pawA, new Vector3(-2.5f, 4.75f, 45.5f), new Vector3(-2.5f, 4.75f, 51.5f), plate);
            k.Check("PawB", pawB, new Vector3(2.5f, 4.75f, 60.5f), new Vector3(2.5f, 4.75f, 51.5f), plate);
            k.Block("FinalDeck", new Vector3(0, 0, 68), new Vector3(14, 10, 12), k.Clay); // top 5, z 62..74
            k.Wing("Wing", 1, 64f, 72f, 5f, 3f);                  // shape: an L-shaped deck
            k.TimelineButtons(new Vector3(3.6f, 5, 63.4f), new Vector3(1.2f, 0, 0));

            // ---- Room 4, "Cycle" (review): a hoist and a stride in opposite phase, staged from a perch. ----
            // Nobody can key what they stand on and Polly can only pose what she can reach, so the order
            // matters: key the hoist low; ride it up while Polly raises it and key it high from the perch;
            // key the stride high; bring Polly up by playback; she slides the stride to the ridge with Rick
            // aboard; Rick keys it there at frame 1; playback carries Polly over on the stride.
            k.Room("Cycle", 3, 72, 106, new Vector3(-1, 5, 72.5f), new Vector3(1, 5, 72.5f), yaw: 26f, pitch: 44f, maxDistance: 30f, floorY: 5f);
            var hoistSize = new Vector3(2.5f, 0.5f, 2.5f);
            var hoist = k.Keyed("Hoist", new Vector3(4, 4.75f, 76.5f), hoistSize, new Vector3(4, 4.75f, 76.5f), new Vector3(4, 9.75f, 76.5f), false, true, false);
            k.Check("Hoist", hoist, new Vector3(4, 4.75f, 76.5f), new Vector3(4, 9.75f, 76.5f), hoistSize);
            // The perch sits beside the hoist: its south end is next to the hoist, its north end next to the
            // stride's frame-48 pose, so Rick can key either from it. Its timeline buttons line the west edge.
            k.Block("Perch", new Vector3(0.8f, 9.25f, 77.25f), new Vector3(3, 1.5f, 2.5f), k.Clay);    // top 10, x -0.7..2.3, z 76..78.5
            k.TimelineButtons(new Vector3(-0.35f, 10, 76.4f), new Vector3(0, 0, 0.95f));
            var stride = k.Keyed("Stride", new Vector3(4, 9.75f, 80.5f), plate, new Vector3(4, 9.75f, 80.5f), new Vector3(4, 9.75f, 87.5f), false, false, true);
            k.Check("Stride", stride, new Vector3(4, 9.75f, 87.5f), new Vector3(4, 9.75f, 80.5f), plate);
            k.Block("Ridge", new Vector3(0, 5, 97), new Vector3(14, 10, 16), k.Clay);                   // top 10, z 89..105
            k.Wing("Crest", -1, 93f, 101f, 11f, 3f);              // shape: a crest one step above the ridge
            k.TimelineButtons(new Vector3(-3.6f, 10, 90.4f), new Vector3(1.2f, 0, 0));
            k.TimelineButtons(new Vector3(-4.2f, 5, 72.8f), new Vector3(1.2f, 0, 0));
            k.Publish(new Vector3(0, 10, 98));
            k.Cat(new Vector3(-4.5f, 10, 101f), 1f, 170f);
            k.Can(new Vector3(4.5f, 10, 101.5f));

            k.Guide("TwoKeys", "Two Keys", "Key the carrier across the 10 m void and ride it.",
                "Polly poses objects (Move); Rick inserts keyframes (Enter at an object). The three buttons are the timeline: go to start, play/pause, go to end. The frame is shown bottom right.",
                "Rick: key the carrier at frame 1. Press 'go to end' (frame 48). Ride it while Polly slides it across, hop off, key it again.",
                "Press play: keyed objects follow the timeline. Polly can only cross by riding the playback.");
            k.Guide("LiftAndPaw", "Lift and Paw", "Climb to the shelf and cross the 6 m gap.",
                "Same workflow: pose, key frame 1, go to end, pose, key frame 48, play.",
                "Lift: low at frame 1, high at frame 48. Paw: by the exit at frame 1, by the shelf at frame 48.",
                "Rick reaches poses far away by riding what Polly moves, then keying from where he lands.");
            k.Guide("Relay", "Relay", "Cross 18 m on two paws keyed in opposite phase.",
                "One paw can't cover 18 m, but two can if they meet in the middle at the same moment. (Here you can select the paws from up to 8 m away.)",
                "At frame 48 both paws must sit side by side in the middle, and playback rests a second at each end.",
                "Paw A: key frame 1 at this deck, frame 48 in the middle. Paw B: frame 48 in the middle, frame 1 at the far deck. Ride A and hop sideways onto B at frame 48.");
            k.Guide("Cycle", "Cycle (review)", "Get both of you up to the ridge, with the hoist and the stride keyed.",
                "You can't key what you stand on, and Polly can only pose what she can reach. The perch up top has its own timeline buttons.",
                "Hoist: low at frame 1, high at 48. Ride it up while Polly raises it, then key it from the perch. Key the stride at 48 next to the perch too.",
                "Bring Polly up by playback. At frame 1 she slides the stride to the ridge with Rick aboard; Rick keys it there. Play: the stride carries Polly over.");
            k.Kitten(16f, 36f, 50f, 22f, pounces: true);
            k.Finish(2, "Animation", "Walk cycle", "03:15", "05:00", 825f, polly: Op.Grab, rick: Op.Keyframe);
        }

        // =====================================================================================
        // 4. LIGHTING: only what a lamp lights is real. Lit tiles are solid; unlit ones are ghosts.
        //    Polly holds Grab (slide lamps on rails), Rick holds Rotate (aim lamps). Polly is a mesh
        //    and casts a shadow; Rick, an armature, never does. Deliverable: the lit shot (a key test,
        //    then key + fill + rim on the cat at once).
        // =====================================================================================
        static void Lighting(Kit k)
        {
            k.Artists(new Vector3(-1, 0, -3), new Vector3(1, 0, -3));

            // ---- Room 1, "Key Light": slide and aim the lamp to make the bridge real. ----
            k.Room("KeyLight", 0, -7, 18, new Vector3(-1, 0, -3), new Vector3(1, 0, -3), yaw: 0f, pitch: 50f);
            k.Floor("Start", -7, 4);
            k.Wing("Wing", -1, -6f, 1f, 0f);                      // shape: an L-shaped deck
            for (int i = 0; i < 5; i++)
                k.LitTile($"Tile{i}", new Vector3(0, -0.2f, 5.2f + i * 2.4f), new Vector3(3f, 0.4f, 2.4f));
            var key1 = k.Lamp("KeyLamp", new Vector3(-6, 2.6f, 2), new Vector3(-6, 0, 8), 18f, 34f,
                              rail: true, railMin: -6f, railMax: 0f, aim: true, startYaw: -75f);
            var probe = k.Prop(PrimitiveType.Sphere, "Probe", new Vector3(0, 0.6f, 11), Vector3.one * 0.35f, k.Ghost);
            k.LightProbe("Key test", new Vector3(0, 0.6f, 11), new[] { probe.GetComponent<Renderer>() }, key1);

            // ---- Room 2, "Exposure": the door opens only while its sensor is in shadow. ----
            k.Room("Exposure", 1, 18, 33, new Vector3(-1, 0, 19), new Vector3(1, 0, 19), yaw: 22f, pitch: 44f);
            k.Floor("Studio", 16, 31); // up to the next floor: no hole under the doorway
            k.Wing("Bay", 1, 18f, 25f, -1f);                      // shape: a sunken bay
            k.Block("WallL", new Vector3(-4.125f, 3, 30.5f), new Vector3(5.75f, 6, 1), k.Clay);
            k.Block("WallR", new Vector3(4.125f, 3, 30.5f), new Vector3(5.75f, 6, 1), k.Clay);
            var door = k.Hidden("Door", new Vector3(0, 3, 30.5f), new Vector3(2.5f, 6, 1), startVisible: true);
            var exposure = k.Lamp("ExposureLamp", new Vector3(-4, 1.2f, 22), new Vector3(-4, 1.0f, 29.7f), 14f, 24f);
            k.Block("LampStand", new Vector3(-4, 0.4f, 21.8f), new Vector3(0.3f, 0.8f, 0.3f), k.ClayDark);
            k.Sensor(new Vector3(-4, 1.0f, 29.7f), door).armOnFirstLight = true;   // no flicker open before the lamp's first light
            k.Button("LampOff", new Vector3(2.5f, 0, 33.5f), "Lamp off", toggle: true, exposure);

            // ---- Room 3, "Three-Point": key, fill and rim must all reach the cat at once. ----
            k.Room("ThreePoint", 2, 33, 72, new Vector3(-1, 0, 35), new Vector3(1, 0, 35), yaw: -20f, pitch: 48f, maxDistance: 30f).leash = 24f;   // the solution splits the artists past 17 m (leash audit)
            // shape: the set has a pit in its front corner; a strip runs past it on the outside
            k.Floor("Set", 31, 36);
            k.Floor("SetWest", 36, 41, 0f, 4.25f, -2.75f);
            k.Floor("SetStrip", 36, 41, 0f, 0.75f, 6.25f);
            k.Floor("Set2", 41, 72);
            k.Block("Pedestal", new Vector3(0, 0.5f, 52), new Vector3(2, 1, 2), k.ClayDark);
            var cat = k.Cat(new Vector3(0, 1, 52), 1f, 180f);
            Vector3 subject = new Vector3(0, 1.3f, 52.2f);
            var key = k.Lamp("Key", new Vector3(0, 1.2f, 46), subject, 16f, 30f, rail: true, railMin: -6f, railMax: 6f, aim: true, startYaw: 70f);
            var fill = k.Lamp("Fill", new Vector3(6.2f, 2.5f, 55), subject, 16f, 30f, aim: true, startYaw: -100f);
            k.Block("FillStand", new Vector3(6.2f, 1f, 55), new Vector3(0.3f, 2f, 0.3f), k.ClayDark);
            k.Block("RimLedge", new Vector3(-4.5f, 2, 62), new Vector3(3, 4, 3), k.Clay); // top 4
            var rim = k.Lamp("Rim", new Vector3(-4.5f, 5.2f, 62), subject, 16f, 30f, aim: true, startYaw: 120f);
            k.LitTile("StairTile", new Vector3(-4.5f, 1.8f, 57.5f), new Vector3(2.5f, 0.4f, 2f)); // top 2
            var eyes = new[] { cat.Find("EyeL").GetComponent<Renderer>(), cat.Find("EyeR").GetComponent<Renderer>() };
            k.LightProbe("Three-point", subject, eyes, key, fill, rim);
            k.Can(new Vector3(1.8f, 0, 52.6f));

            // ---- Room 4, "Golden Hour" (review): one sun on a rail along the bridge, sent ahead and turned back. ----
            // The sun (range 12 m) lights the first half from the rail's start or, aimed back, from past
            // the island; the second half from beside the island or, aimed back, from the terrace; the hero
            // shot only from the terrace. No setting lights both halves (tested), only Polly slides it and
            // only Rick aims it, so whoever crosses first must have the light sent ahead and turn it back.
            k.Room("GoldenHour", 3, 70, 106, new Vector3(-1, 0, 70.5f), new Vector3(1, 0, 70.5f), yaw: 24f, pitch: 48f, maxDistance: 30f).leash = 26f;   // the solution splits the artists past 17 m (leash audit)
            for (int i = 0; i < 3; i++)
                k.LitTile($"SunTileA{i}", new Vector3(0, -0.2f, 73 + i * 2f), new Vector3(3f, 0.4f, 2f));      // z 72..78
            k.Block("Island", new Vector3(0, -1, 79.5f), new Vector3(4, 2, 3), k.Clay);                         // top 0, z 78..81
            for (int i = 0; i < 2; i++)
                k.LitTile($"SunTileB{i}", new Vector3(0, -0.2f, 82 + i * 2f), new Vector3(3f, 0.4f, 2f));      // z 81..85
            k.Floor("Terrace", 85, 106);
            k.Wing("Bay", -1, 86f, 93f, -1f);                     // shape: a sunken bay in front of the stage
            var sun = k.Lamp("Sun", new Vector3(3.8f, 1.6f, 70), new Vector3(3.8f, 0f, 80f), 12f, 34f,
                             rail: true, railMin: 70f, railMax: 90f, aim: true, startYaw: 60f, railAlongZ: true);
            var heroCat = k.Cat(new Vector3(-5, 0, 92.5f), 1f, 120f);
            Vector3 hero = new Vector3(-5, 1.3f, 92.6f);
            var heroEyes = new[] { heroCat.Find("EyeL").GetComponent<Renderer>(), heroCat.Find("EyeR").GetComponent<Renderer>() };
            k.LightProbe("Golden hour", hero, heroEyes, sun);
            k.Block("StageWallL", new Vector3(-4.125f, 3, 95.5f), new Vector3(5.75f, 6, 1), k.Clay);
            k.Block("StageWallR", new Vector3(4.125f, 3, 95.5f), new Vector3(5.75f, 6, 1), k.Clay);
            var stageDoor = k.Hidden("StageDoor", new Vector3(0, 3, 95.5f), new Vector3(2.5f, 6, 1), startVisible: true);
            k.Sensor(new Vector3(1f, 1.0f, 90f), stageDoor).armOnFirstLight = true;   // shut until the sun first reaches it (PLAYTEST #16)
            k.Button("HoldDoor", new Vector3(2.5f, 0, 97f), "Hold door", toggle: true, stageDoor);

            // ---- Room 5, "The Tower" (finale): a round 13 m shaft, one floor per craft, publish on the roof. ----
            // Modeling floor: Polly slides a crate into its ghost; Rick climbs it to the mezzanine and shows
            //   her a hidden step. Rigging floor: the ramp bone is unweighted until Polly stands on its pin;
            //   Rick poses it up to the gallery. Lighting floor: six light-only ledges spiral round the wall.
            //   Rick goes first while Polly, back on the floor, slides the work light to keep the ledges
            //   ahead of him lit; from the roof, Rick turns the hanging pendant round to light Polly's
            //   way up, ledge by ledge. No light setting lets either artist climb alone (tested).
            Vector3 C = new Vector3(0, 0, 116);                  // the shaft's axis; inner radius 6, wall to 7.5
            const float TowerTop = 13f;
            k.Room("Tower", 4, 104, 130, new Vector3(-1, 0, 105.5f), new Vector3(1, 0, 105.5f), yaw: -18f, pitch: 30f, maxDistance: 34f);
            k.Floor("TowerBase", 106, 124);
            k.Wing("Porch", 1, 106f, 110f, 0f);                  // shape: a side porch by the tower door
            for (int i = 0; i < 18; i++)                         // a 270° wall, open toward the camera
            {
                float th = -127.5f + i * 15f;
                var seg = k.Block($"TowerWall{i:00}", C + Quaternion.Euler(0, th, 0) * new Vector3(0, TowerTop * 0.5f, 6.75f),
                                  new Vector3(2f, TowerTop, 1.5f), k.Clay);
                seg.transform.rotation = Quaternion.Euler(0, th, 0);
            }
            k.Block("Roof", new Vector3(0, TowerTop - 0.5f, 125.5f), new Vector3(14, 1, 5), k.Clay);    // top 13, z 123..128

            // Modeling floor: crate, mezzanine (top 3), the hidden step.
            k.Block("Mezzanine", new Vector3(-3.5f, 1.5f, 112.5f), new Vector3(5, 3, 4), k.Clay);       // x -6..-1, z 110.5..114.5
            var crate = k.Grab("Crate", new Vector3(2, 1, 108), Vector3.one * 2f, new Vector3(-4.5f, 1, 106.5f), new Vector3(3.5f, 1, 110.5f));
            var crateGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(-3.5f, 1, 109.5f), Vector3.one * 2.02f);
            k.Slot("Crate", new[] { crateGhost }, true, At(crate, new Vector3(-3.5f, 1, 109.5f)));
            var step = k.Hidden("TowerStep", new Vector3(-1.3f, 0.5f, 109.5f), new Vector3(2, 1, 2));
            k.Button("ShowStep", new Vector3(-1.7f, 3, 111.2f), "Show step", toggle: true, step);

            // Rigging floor: the ramp bone, its weight pin, the gallery (top 6).
            k.Block("Gallery", new Vector3(-3.5f, 5.5f, 120.6f), new Vector3(2.5f, 1, 2), k.Clay);      // a slab: x -4.75..-2.25, z 119.6..121.6, where the ramp tops out
            var ramp = k.Bone("RampBone", new Vector3(-3.5f, 3, 114.5f), Quaternion.identity, 6f, 2.5f, Vector3.right, -45f, 0f, label: "Pose ramp");
            var rampGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(-3.5f, 4.28f, 117.22f), new Vector3(2.55f, 0.5f, 6f), Quaternion.Euler(-30, 0, 0));
            k.Slot("Ramp", new[] { rampGhost }, true, Value(ramp, Slot.Kind.Angle, -30f, 4f));
            var rampLock = k.Lock(ramp, new Vector3(-5.6f, 4.4f, 114f));
            k.Plate(new Vector3(-5f, 3, 111.5f), rampLock);

            // Lighting floor: six ledges, 22° apart, each 1 m higher, from the back-left round to the right.
            for (int i = 0; i < 6; i++)
            {
                float th = -15f + i * 22f;
                var ledge = k.LitTile($"TowerLedge{i + 1}", C + Quaternion.Euler(0, th, 0) * new Vector3(0, 6.8f + i, 5.2f), new Vector3(2f, 0.4f, 1.6f));
                ledge.transform.rotation = Quaternion.Euler(0, th, 0);
            }
            Vector3 work = new Vector3(3, 2.5f, 112);              // on the floor's rail (clear of the mezzanine), for Polly
            k.Lamp("WorkLight", work, work + new Vector3(0, Mathf.Sin(45f * Mathf.Deg2Rad), Mathf.Cos(45f * Mathf.Deg2Rad)),
                   18f, 34f, rail: true, railMin: 0f, railMax: 3f);
            Vector3 pend = new Vector3(0, 18f, 116);               // hangs over the shaft, turned from the roof
            var pendant = k.Lamp("Pendant", pend, pend + new Vector3(0, -Mathf.Sin(50f * Mathf.Deg2Rad), Mathf.Cos(50f * Mathf.Deg2Rad)),
                                 20f, 34f, aim: true, startYaw: -120f);
            var pendantAim = pendant.GetComponent<Rotatable>();
            pendantAim.reach = 0f; pendantAim.minAngle = -135f; pendantAim.maxAngle = 135f; // only through its ring
            k.Block("PendantCable", new Vector3(0, 19.9f, 116), new Vector3(0.08f, 3.2f, 0.08f), k.ClayDark, null, false);
            k.Block("Gantry", new Vector3(0, 21.6f, 116), new Vector3(15f, 0.35f, 0.35f), k.ClayDark, null, false);
            k.Control("PendantRing", new Vector3(3.5f, TowerTop, 124.5f), -135f, 135f, -120f, "Turn pendant", pendantAim).snap = 7.5f;
            k.Publish(new Vector3(0, TowerTop, 126));
            k.Cat(new Vector3(-4.5f, TowerTop, 127f), 1f, 160f);

            k.Guide("KeyLight", "Key Light", "Make the light-only bridge real.",
                "Only lit geometry exists. Polly slides lamps on rails (Move); Rick aims them (Rotate, left/right).",
                "Polly: slide the lamp to the end of its rail first. Rick: then aim it straight down the bridge.",
                "Lit tiles turn solid white; unlit, see-through tiles can't hold you.");
            k.Guide("Exposure", "Exposure", "Get through the door.",
                "The door only opens while its sensor (the glowing ball) is in shadow. Rick casts no shadow; Polly does.",
                "Polly: stand in the beam between the lamp and the sensor. Rick: go through the open door.",
                "Inside, Rick: press 'Lamp off'. The sensor stays dark and the door stays open for Polly.");
            k.Guide("ThreePoint", "Three-Point", "Light the cat with key, fill and rim at the same time.",
                "Key, fill and rim must all light the cat at once. The rim lamp is out of reach, and lit tiles are solid.",
                "Spend the fill on a stair first, then on the cat. Polly casts a shadow: where she stands matters.",
                "Rick aims the fill at the white stair tile, climbs to the rim lamp and aims the rim at the cat, then turns the fill to the cat (jump down as the stair vanishes). Polly slides the key lamp, Rick aims it, and Polly stays out of its beam.");
            k.Guide("GoldenHour", "Golden Hour (review)", "Cross on light, light the hero cat, and get both of you through the stage door.",
                "One sun on a rail does everything, and no setting lights both halves of the bridge. Cross together and nobody can reach the sun to move it on.",
                "Rick crosses first. Polly sends the sun ahead along the rail; Rick turns it back to light her way. Do it once per half.",
                "From the terrace, aim the sun at the cat. The door opens while its sensor is in shadow: Polly stands just in front of the sensor, Rick goes through and presses 'Hold door'.");
            k.Guide("Tower", "The Tower (finale)", "Climb the tower, floor by floor, and publish from the roof.",
                "Three floors, three crafts. Build a way up, rig a way up, then light a way up. Light-only ledges spiral round the top, and nobody can steer a light from a ledge.",
                "Whoever climbs the ledges first needs the work light on the floor slid along under them. Up on the roof, a ring turns the hanging pendant round the shaft for whoever is still below.",
                "Polly: push the crate flush against the middle of the mezzanine (it locks there). Rick: climb it and show Polly the step. Polly stands on the weight pin; Rick poses the ramp to the gallery and goes up. Polly: back on the floor, slide the work light left so he can jump to the second ledge, then back right as he climbs. Rick, on the roof: turn the ring to follow Polly round the ledges.");
            k.Kitten(15f, 32f, 46f, 22f, pounces: true);
            k.Finish(3, "Lighting", "Lit shot", "05:00", "07:00", 990f, polly: Op.Grab, rick: Op.Rotate, dark: true);
        }

        // =====================================================================================
        // 5. RENDERING: only what the render sees is real. Clipped or out-of-frame geometry is
        //    culled. Polly holds Grab (camera dolly, clip slider, props), Rick holds Rotate (camera
        //    pan, clip dial). Polly is a mesh and shows up in renders; Rick never does.
        //    Deliverable: two test renders and the final frame.
        // =====================================================================================
        static void Rendering(Kit k)
        {
            k.Artists(new Vector3(-1, 0, -3), new Vector3(1, 0, -3));

            // ---- Room 1, "Clip Range": a 5 m clip window walks each artist across, run by the other. ----
            k.Room("ClipRange", 0, -7, 18, new Vector3(-1, 0, -3), new Vector3(1, 0, -3), yaw: 0f, pitch: 52f).leash = 22f;   // the solution splits the artists past 17 m (leash audit)
            k.Floor("Start", -7, 4);
            k.Wing("Terrace", -1, -6.5f, 0f, 1f, 3f);              // shape: a raised terrace
            var clipGo = new GameObject("ClipWindow");
            var clip = clipGo.AddComponent<ClipWindow>();
            for (int i = 0; i < 5; i++)
                k.FramedTile($"ClipTile{i}", new Vector3(0, -0.2f, 5.2f + i * 2.4f), new Vector3(3f, 0.4f, 2.4f), clip: clip);
            clip.slider = k.Grab("ClipSlider", new Vector3(-6, 0.4f, 2), Vector3.one * 0.8f, new Vector3(-6, 0.4f, 2), new Vector3(3, 0.4f, 2), x: true, y: false, z: false, mat: k.PollyMat);
            k.Block("SliderTrack", new Vector3(-1.5f, 0.02f, 2), new Vector3(10, 0.04f, 0.3f), k.ClayDark, null, false);
            clip.dial = k.Control("ClipDial", new Vector3(4, 0, 17.5f), 0f, 180f, 180f, "Clip start");
            clip.startMarker = k.Prop(PrimitiveType.Cube, "ClipStartMarker", new Vector3(0, 0.15f, 3), new Vector3(4, 0.05f, 0.08f), k.AxisX).transform;
            clip.endMarker = k.Prop(PrimitiveType.Cube, "ClipEndMarker", new Vector3(0, 0.15f, 8), new Vector3(4, 0.05f, 0.08f), k.AxisX).transform;
            k.Checkpoint("Clip test", new Vector3(0, 0, 17.5f), new Vector3(14, 3, 2));

            // ---- Room 2, "Frustum": diagonal tiles exist only inside the camera's frame. ----
            k.Room("Frustum", 1, 18, 44, new Vector3(-1, 0, 19), new Vector3(1, 0, 19), yaw: 0f, pitch: 55f, maxDistance: 26f).leash = 28f;   // the solution splits the artists past 17 m (leash audit)
            k.Floor("Studio", 16, 26);
            k.Wing("Bay", 1, 18f, 24f, -1f);                      // shape: a sunken bay
            var cam2 = k.RenderCamera("DollyCam", new Vector3(0, 4, 20), new Vector3(0, 0, 32), 17f, dolly: true, railMin: -6f, railMax: 6f, pan: true, startPan: 0f);
            for (int i = 0; i < 6; i++)
                k.FramedTile($"FrameTile{i}", new Vector3(-5f + i * 2f, -0.2f, 27.5f + i * 2.4f), new Vector3(2.6f, 0.4f, 2.6f), frame: cam2);
            k.Floor("Stage", 40, 74);
            k.Checkpoint("Camera test", new Vector3(0, 0, 42.5f), new Vector3(14, 3, 2));

            // ---- Room 3, "Final Frame": compose the commercial, keep Polly out of it, render. ----
            k.Room("FinalFrame", 2, 44, 74, new Vector3(-1, 0, 45.5f), new Vector3(1, 0, 45.5f), yaw: 25f, pitch: 50f, maxDistance: 28f);
            k.Wing("Wings", 1, 49f, 55f, 0f);                     // shape: an off-stage wing (a place to stay out of shot)
            var cam3 = k.RenderCamera("FilmCam", new Vector3(-5, 2.2f, 47), new Vector3(0, 0.8f, 58), 30f, pan: true, startPan: 35f);
            var cat = k.Cat(new Vector3(-2.5f, 0, 59), 1f, 200f);
            var bowl = k.Grab("Bowl", new Vector3(5.5f, 0.15f, 51), new Vector3(0.9f, 0.3f, 0.9f), new Vector3(-6, 0.15f, 49), new Vector3(6, 0.15f, 66), mat: k.Cream);
            k.Prop(PrimitiveType.Cylinder, "Kibble", new Vector3(5.5f, 0.32f, 51), new Vector3(0.6f, 0.04f, 0.6f), k.Coral, bowl.transform);
            var can = k.Grab("Can", new Vector3(6, 0.36f, 64), new Vector3(0.55f, 0.7f, 0.55f), new Vector3(-6, 0.36f, 49), new Vector3(6, 0.36f, 66), mat: k.Coral);
            k.Prop(PrimitiveType.Cube, "Label", new Vector3(6, 0.36f, 64), new Vector3(0.57f, 0.3f, 0.57f), k.Plum, can.transform);
            var button = new GameObject("RenderButton");
            button.transform.position = new Vector3(-6.3f, 0, 45.2f);
            k.Prop(PrimitiveType.Cylinder, "Post", button.transform.position + Vector3.up * 0.45f, new Vector3(0.2f, 0.45f, 0.2f), k.ClayDark, button.transform);
            var icon = k.Prop(PrimitiveType.Cube, "Icon", button.transform.position + Vector3.up * 1.05f, new Vector3(0.7f, 0.45f, 0.12f), k.Icon, button.transform);
            var shot = button.AddComponent<RenderShot>();
            shot.cam = cam3;
            shot.subjects = new[] { cat.Find("Head"), bowl.transform, can.transform };
            shot.icon = icon.GetComponent<Renderer>();
            shot.highlight = new[] { shot.icon };
            shot.reach = 1.8f;
            k.Floor("FinalStage", 74, 76.5f, top: 0f);

            // ---- Room 4, "Turntable" (review): every tile needs the clip range AND the camera frame. ----
            // So every step takes two operations from the partner, in order: Polly holds the clip slider
            // (near side) and the dolly, Rick the clip dial (far side) and the pan. The camera is worked
            // remotely, like a viewport camera, from anywhere in the room; the clip controls are not, so
            // Rick must cross first (Polly carries him with slider + dolly) and then carry her back.
            k.Room("Turntable", 3, 74, 108, new Vector3(-1, 0, 75.5f), new Vector3(1, 0, 75.5f), yaw: -24f, pitch: 50f, maxDistance: 30f).leash = 24f;   // the solution splits the artists past 17 m (leash audit)
            var clip2Go = new GameObject("TurntableClip");
            var clip2 = clip2Go.AddComponent<ClipWindow>();
            clip2.depth = 3.5f; clip2.minStart = 76.5f; clip2.maxStart = 85f;
            var turnCam = k.RenderCamera("TurnCam", new Vector3(-4.5f, 4, 76), new Vector3(0, 0, 76), 26f, dolly: true, railMin: 74f, railMax: 92f,
                                         pan: true, startPan: 0f, railAlongZ: true);
            turnCam.GetComponent<Grabbable>().reach = 40f;   // remote: dolly from anywhere in the room
            turnCam.GetComponent<Rotatable>().reach = 40f;   // remote: pan from anywhere in the room
            // It hangs 4 m up: with the normal 3.5 m vertical reach Rick (the shorter one) was told "too high"
            // from most of the far deck, where he has to pan it for Polly.
            turnCam.GetComponent<Grabbable>().verticalReach = turnCam.GetComponent<Rotatable>().verticalReach = 6f;
            for (int i = 0; i < 6; i++)
                k.FramedTile($"TurnTile{i}", new Vector3(0, -0.2f, 77.5f + i * 2f), new Vector3(3f, 0.4f, 2f), clip: clip2, frame: turnCam);   // z 76.5..88.5
            clip2.slider = k.Grab("ClipSlider2", new Vector3(-6, 0.4f, 75.2f), Vector3.one * 0.8f, new Vector3(-6, 0.4f, 75.2f), new Vector3(3, 0.4f, 75.2f), x: true, y: false, z: false, mat: k.PollyMat);
            k.Block("SliderTrack2", new Vector3(-1.5f, 0.02f, 75.2f), new Vector3(10, 0.04f, 0.3f), k.ClayDark, null, false);
            clip2.dial = k.Control("ClipDial2", new Vector3(4, 0, 90f), 0f, 180f, 0f, "Clip start");
            clip2.startMarker = k.Prop(PrimitiveType.Cube, "ClipStartMarker2", new Vector3(0, 0.15f, 76.5f), new Vector3(4, 0.05f, 0.08f), k.AxisX).transform;
            clip2.endMarker = k.Prop(PrimitiveType.Cube, "ClipEndMarker2", new Vector3(0, 0.15f, 80.5f), new Vector3(4, 0.05f, 0.08f), k.AxisX).transform;
            k.Floor("PackshotDeck", 88.5f, 108);
            k.Wing("Wing", 1, 96f, 104f, 0f);                     // shape: an L-shaped deck
            k.Checkpoint("Turntable test", new Vector3(0, 0, 92f), new Vector3(14, 3, 2));
            k.Publish(new Vector3(3, 0, 101));

            k.Guide("ClipRange", "Clip Range", "Cross where only a 5 m clip range exists.",
                "Only geometry between the red clip lines is rendered. Polly's orange slider (Move) and Rick's dial (Rotate) both move it.",
                "Polly: walk the clip range forward under Rick as he crosses. Then Rick: turn the dial on the far side to walk it back under Polly.",
                "Whoever moves the window can't cross at the same time: take turns.");
            k.Guide("Frustum", "Frustum", "Cross the diagonal path that exists only inside the camera's frame.",
                "The white lines show what the dolly camera sees. Polly moves the dolly (Move); Rick pans (Rotate).",
                "No single setup frames the whole path. Frame a few tiles, cross them, then re-frame.",
                "While Rick walks, Polly dollies; while Polly walks, Rick pans.");
            k.Guide("FinalFrame", "Final Frame", "Render the commercial's final frame.",
                "The client wants the cat, the bowl and the MEOW-MUNCH can together in one frame. Polly shows up in renders; Rick never does.",
                "Polly moves the props; Rick pans the film camera. The white lines show what it sees, and the render takes 4 seconds.",
                "Polly: move the bowl and the can next to the cat, then walk behind the camera. Rick: pan until all three are inside the frame lines and press Render. Polly stays out of the shot until it's done.");
            k.Guide("Turntable", "Turntable (review)", "Both of you cross where a tile only exists inside the clip range and the camera's frame.",
                "Each tile needs both: between the red clip lines and inside the white frame lines. Every step takes two moves from your partner.",
                "Rick crosses first: Polly works the clip slider and dollies the camera along beside him.",
                "Then Polly: Rick works the clip dial and pans the camera. Park the camera mid-rail first, so panning can frame every tile.");
            k.Kitten(14f, 28f, 42f, 24f, pounces: true);
            k.Finish(4, "Rendering", "Final frame", "07:00", "08:59", 825f, polly: Op.Grab, rick: Op.Rotate);
        }

        // =====================================================================================
        // 0. GETTING STARTED: a practice file with no deadline. Teaches moving and jumping, the
        //    difference between the artists, buttons, selecting/driving/confirming/cancelling,
        //    the hand-off (you can't operate what you stand on), Rick's Rotate, undo and publishing.
        // =====================================================================================
        static void GettingStarted(Kit k)
        {
            k.Artists(new Vector3(-1, 0, -3), new Vector3(1, 0, -3));

            // ---- Room 1, "Moving": walk, jump a step; only Rick reaches the ledge with the door button. ----
            k.Room("Moving", 0, -7, 15.5f, new Vector3(-1, 0, -3), new Vector3(1, 0, -3), yaw: 0f, pitch: 48f);
            k.Floor("Start", -7, 4);
            k.Floor("Step", 4, 8, top: 1f, thickness: 3f);
            k.Floor("Landing", 8, 20, top: 1f, thickness: 3f);
            k.Block("HighLedge", new Vector3(5, 1, 10.5f), new Vector3(4, 4, 3), k.Clay); // top 3
            var door = k.Hidden("DoorWall", new Vector3(0, 3, 14.5f), new Vector3(14, 4, 1), startVisible: true);
            k.Button("OpenDoor", new Vector3(5, 3, 11), "Open door", toggle: false, door);
            k.Checkpoint("Warm-up", new Vector3(0, 1, 15.2f), new Vector3(14, 3, 0.6f));
            k.Guide("Moving", "1 · Moving", "Get both artists through the door.",
                "Polly: WASD to move, Space to jump. Rick: arrow keys to move, Right Shift to jump. (Gamepad: left stick + A.) Jump onto the 1 m step.",
                "The door opens with the button on the high ledge to the right. Polly jumps about 1 m; Rick jumps about 2.4 m, so only Rick gets up there.",
                "Rick: from the step, jump onto the ledge, walk up to the button and press Enter (Rick's act key).");

            // ---- Room 2, "Selecting": Polly drives a block into the middle of the gap. ----
            k.Room("Selecting", 1, 15.5f, 30, new Vector3(-1, 1, 17), new Vector3(1, 1, 17), yaw: 0f, pitch: 50f);
            var block = k.Grab("PracticeBlock", new Vector3(-3, 0.5f, 21), new Vector3(2, 1, 2), new Vector3(-3, 0.5f, 21), new Vector3(3, 0.5f, 25));
            var ghost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, 0.5f, 23), new Vector3(2, 1, 2));
            k.Slot("Practice block", new[] { ghost }, true, At(block, new Vector3(0, 0.5f, 23)));
            k.Floor("Far", 26, 34, top: 1f, thickness: 3f);
            k.Guide("Selecting", "2 · Selecting and moving", "Fill the gap: put the block in the middle of it.",
                "Polly: walk up to the bright block until a prompt appears, then press E to select it. Now WASD drives the block, not you. Press E again to confirm, Space to cancel.",
                "Drive the block into the middle of the gap. When it reaches the right spot it locks in place.",
                "Only Polly can move blocks. In each department, its owner holds the tools and the other artist gets across.");

            // ---- Room 3, "Hand-off": Polly ferries Rick; Rick lowers the bridge for Polly. ----
            k.Room("HandOff", 2, 30, 46, new Vector3(-1, 1, 31), new Vector3(1, 1, 31), yaw: 15f, pitch: 46f, maxDistance: 26f);
            k.Grab("Ferry", new Vector3(0, 0.75f, 35.5f), new Vector3(3, 0.5f, 3), new Vector3(0, 0.75f, 35.5f), new Vector3(0, 0.75f, 42.5f), x: false, y: false, z: true);
            var bridge = k.Bone("BridgeBone", new Vector3(3.5f, 1, 44), Quaternion.Euler(0, 180, 0), 10f, 2.5f, Vector3.right, 0f, 90f, label: "Pose bridge");
            bridge.startAngle = 90f;
            var bridgeGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(3.5f, 0.75f, 39), new Vector3(2.55f, 0.55f, 10.05f));
            k.Slot("Bridge", new[] { bridgeGhost }, true, Value(bridge, Slot.Kind.Angle, 0f, 4f));
            k.Floor("Island", 44, 66, top: 1f, thickness: 3f);
            k.Guide("HandOff", "3 · Hand-off", "Cross the 10 m void together.",
                "Rick: stand on the platform. Polly: select it and drive it across, and Rick rides along.",
                "Nobody can operate what they stand on, so Polly can't ferry herself. Rick holds Rotate: on the far side, walk up next to the raised bridge, press Enter, then the up/down arrows to lower it, Enter to confirm.",
                "Lower the bridge until it's flat: it locks there. Then Polly walks across.");

            // ---- Room 4, "Publish": a last part, undo, and the publish pad. ----
            k.Room("Publish", 3, 46, 66, new Vector3(-1, 1, 47), new Vector3(1, 1, 47), yaw: -12f, pitch: 48f);
            var cube = k.Grab("DefaultCube", new Vector3(-4, 1.5f, 52), Vector3.one, new Vector3(-5, 1.5f, 48), new Vector3(5, 1.5f, 60));
            var cubeGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(-5, 1.5f, 60), Vector3.one);   // its rail's far corner, by the cat
            k.Slot("Cube", new[] { cubeGhost }, true, At(cube, new Vector3(-5, 1.5f, 60)));
            k.Publish(new Vector3(0, 1, 62));
            k.Cat(new Vector3(-4.5f, 1, 63), 0.8f, 160f);
            k.Guide("Publish", "4 · Undo and publish", "Push the cube into the far corner by the cat, then both step onto the publish pad.",
                "Every department ends by publishing its deliverable: finish every part (progress is bottom right), then stand on the pad together. It glows green when it's ready.",
                "Made a mess? Ctrl+Z or Backspace (pad: View) puts the room back the way it was when you entered. R reopens the whole file.",
                "In the real departments a clock runs (bottom right). Miss the deadline and Blender crashes back to the autosave (Settings can make it gentler or harsher). Hidden off the path in every room: a golden MEOW-MUNCH treat.");

            k.Finish(-1, "Getting Started", "Practice file", "23:30", "23:47", 0f, polly: Op.Grab, rick: Op.Rotate, tutorial: true);
        }
    }
}
