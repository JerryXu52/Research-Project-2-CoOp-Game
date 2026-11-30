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
            var paths = new List<string>();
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
            EditorSceneManager.OpenScene(paths[0]);
            Debug.Log($"[Pipeline] Built {paths.Count} department scene(s).");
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
            var headBlock = k.Grab("HeadBlock", new Vector3(-4, -1, 5), Vector3.one * 2f,
                                   new Vector3(-5, -1, 5), new Vector3(5, -1, 9));
            var headGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, -1, 7), Vector3.one * 2f);
            var headSlot = k.Slot("Head", new[] { headGhost }, lockOnMatch: true, At(headBlock, new Vector3(0, -1, 7)));
            headSlot.targets = new Powered[] { head };

            // ---- Room 2, "Body": resize the body so Rick can reach the wall; Rick shows Polly's steps. ----
            k.Room("Body", 1, 10, 24, new Vector3(-1, 0, 11.5f), new Vector3(1, 0, 11.5f), yaw: 18f, pitch: 46f);
            k.Floor("Studio", 10, 22);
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
            var tailCol = k.Column("TailColumn", new Vector3(0, -8, 40), new Vector2(2, 5), 6f, 1f, 11f, reach: 5f);
            var tailGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, 1.5f, 40), new Vector3(2.05f, 1f, 5.05f));
            var tailSlot = k.Slot("Tail", new[] { tailGhost }, lockOnMatch: false, Value(tailCol, Slot.Kind.Height, 10f, 0.13f));
            tailSlot.targets = new Powered[] { tail };
            k.Block("Exit", new Vector3(0, -0.5f, 49), new Vector3(14, 7, 10), k.Clay);
            var ledge = k.Hidden("ExitLedge", new Vector3(0, 1f, 43.25f), new Vector3(4, 2, 1.5f));
            k.Button("ShowLedge", new Vector3(3.5f, 3, 45.5f), "Show ledge", toggle: true, ledge);
            k.Publish(new Vector3(1.5f, 3, 50.5f));
            k.Cat(new Vector3(-4.5f, 3, 53f), 0.8f);
            k.Can(new Vector3(5f, 3, 52f));

            k.Guide("Head", "Head", "Close the 6 m gap: the head block belongs in its ghost.",
                "Polly holds Move, Resize and Extrude here; Rick has no tools. Polly: walk to the bright block, E to select, WASD to drive it, E to confirm (Space cancels).",
                "Drive it right, then forward, until it sits inside the white ghost in the middle of the gap. It snaps in and turns green.");
            k.Guide("Body", "Body", "Get both of you onto the 4 m wall.",
                "Polly: resize the body box (E, then W/S) until it matches its ghost. Rick can jump from its top onto the wall.",
                "Up on the wall, Rick: press the button (Enter) to show the hidden steps for Polly.",
                "The box must be exactly ghost size. Overshot? Resize back down, or Ctrl+Z to undo the room.");
            k.Guide("Tail", "Tail", "Reach the exit platform. The tail must end 2 m above the floor.",
                "Polly: extrude the tail column out of the void (E, then W) to make a stepping stone about 1 m high.",
                "Rick can jump from the column up to the exit. Then Rick: press the button there to show a ledge for Polly.",
                "From the exit, Polly: extrude the tail up to its ghost to finish the blockout. Then both stand on the green pad.");
            k.Finish(0, "Modeling", "Cat blockout", "23:47", "01:30", 420f,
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
            var spine = k.Bone("SpineBone", new Vector3(0, 0, 4), Quaternion.identity, 8f, 3f, Vector3.right, -90f, 0f, label: "Pose spine");
            spine.startAngle = -90f;
            var spineGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, -0.25f, 8), new Vector3(3.05f, 0.55f, 8.05f));
            var spineSlot = k.Slot("Spine", new[] { spineGhost }, true, Value(spine, Slot.Kind.Angle, 0f, 4f));
            // PLAYTEST #1 follow-up: a half-posed spine is a ramp Polly could jump off into the next room.
            // The far edge stays closed until the spine matches its ghost.
            spineSlot.targets = new Powered[] { k.Barrier("SpineBarrier", new Vector3(0, 4f, 12.4f), new Vector3(20f, 22f, 0.4f)) };

            // ---- Room 2, "Leg": thigh + shin chain makes a ramp up to a 3 m shelf. ----
            k.Room("Leg", 1, 12, 34, new Vector3(-1, 0, 13.5f), new Vector3(1, 0, 13.5f), yaw: 28f, pitch: 40f, maxDistance: 25f);
            k.Floor("Yard", 12, 26);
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
            k.Room("Tail", 2, 34, 72, new Vector3(-1, 3, 36), new Vector3(1, 3, 36), yaw: -32f, pitch: 50f, maxDistance: 28f, floorY: 3f);
            k.Block("TailPost", new Vector3(0, -2.3f, 51), new Vector3(1, 9.5f, 1), k.ClayDark);
            var tail = k.Bone("TailBone", new Vector3(0, 3, 51), Quaternion.identity, 6f, 2.5f, Vector3.up, 0f, 180f, label: "Pose tail");
            tail.startAngle = 180f;
            tail.reach = 0f; // only posed through its control
            var tailCtl = k.Control("TailControl", new Vector3(5, 3, 42), 0f, 180f, 180f, "Tail control", tail);
            var tailGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, 2.75f, 54), new Vector3(2.55f, 0.55f, 6.05f));
            k.Slot("Tail", new[] { tailGhost }, true, Value(tailCtl, Slot.Kind.Angle, 0f, 4f));
            k.Block("Landing", new Vector3(0, -2, 65), new Vector3(14, 10, 14), k.Clay); // top 3, z 58..72
            var i1 = k.Hidden("Island1", new Vector3(-5, 1.5f, 48), new Vector3(1.6f, 3f, 2f));
            var i2 = k.Hidden("Island2", new Vector3(-5, 1.5f, 53), new Vector3(1.6f, 3f, 2f));
            k.Plate(new Vector3(-3, 3, 61), i1, i2);
            k.Publish(new Vector3(2, 3, 66));
            k.Cat(new Vector3(-4.5f, 3, 68f), 1f, 160f);

            k.Guide("Spine", "Spine", "Bridge the 8 m void with the spine.",
                "Rick owns Rigging. Rick: walk to the upright bone's joint, press Enter, then the up/down arrows to pose it. Polly has no tools here.",
                "Lay it flat like its ghost and confirm with Enter. The see-through wall on the far side only clears when the spine matches, so jumping off a half-posed spine won't work.",
                "Both cross together once the ghost turns green.");
            k.Guide("Leg", "Leg", "Turn the leg into a ramp up to the 3 m shelf.",
                "Rick: raise the thigh (pose it about 30° up). The shin's red lamp means it has no weights yet.",
                "Polly: stand on the orange weight pin. The lamp turns orange, and Rick can pose the shin flat.",
                "Rick: stand on the thigh near the knee to reach the shin. Match both ghosts, then walk up the ramp.");
            k.Guide("Tail", "Tail", "Cross 14 m to the landing.",
                "Polly: step onto the tail (it points at you). Rick: turn the blue tail-control ring with left/right to swing her across.",
                "On the landing, Polly: stand on the weight pin. Two islands appear that only Rick can jump.",
                "Leave the tail control at 0° (its ghost) to finish the rig, then publish together.");
            k.Finish(1, "Rigging", "Cat rig", "01:30", "03:15", 480f, polly: Op.None, rick: Op.Rotate);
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
            var carrier = k.Keyed("Carrier", new Vector3(0, -0.25f, 5.5f), plate, new Vector3(0, -0.25f, 5.5f), new Vector3(0, -0.25f, 12.5f), false, false, true);
            k.Check("Carrier", carrier, new Vector3(0, -0.25f, 5.5f), new Vector3(0, -0.25f, 12.5f), plate);
            k.TimelineButtons(new Vector3(3.6f, 0, 1.2f), new Vector3(1.2f, 0, 0));
            k.TimelineButtons(new Vector3(3.6f, 0, 16.2f), new Vector3(1.2f, 0, 0));

            // ---- Room 2, "Lift and Paw": two motions whose phases must line up. ----
            k.Room("LiftAndPaw", 1, 16, 37, new Vector3(-1, 0, 17), new Vector3(1, 0, 17), yaw: 30f, pitch: 38f, maxDistance: 26f);
            k.Floor("Studio", 14, 24.5f);
            var liftSize = new Vector3(2.5f, 0.5f, 2.5f);
            var lift = k.Keyed("Lift", new Vector3(4, -0.25f, 26), liftSize, new Vector3(4, -0.25f, 26), new Vector3(4, 4.75f, 26), false, true, false);
            k.Check("Lift", lift, new Vector3(4, -0.25f, 26), new Vector3(4, 4.75f, 26), liftSize);
            k.Block("Shelf", new Vector3(4.5f, 0, 29.5f), new Vector3(5, 10, 3), k.Clay); // top 5, z 28..31
            var paw = k.Keyed("Paw", new Vector3(4.5f, 4.75f, 35.5f), plate, new Vector3(4.5f, 4.75f, 32.5f), new Vector3(4.5f, 4.75f, 35.5f), false, false, true, reach: 5.5f);
            k.Check("Paw", paw, new Vector3(4.5f, 4.75f, 35.5f), new Vector3(4.5f, 4.75f, 32.5f), plate);
            k.TimelineButtons(new Vector3(-4.2f, 0, 22f), new Vector3(1.2f, 0, 0));
            k.TimelineButtons(new Vector3(2.9f, 5, 30.4f), new Vector3(1.2f, 0, 0));

            // ---- Room 3, "Relay": two paws keyed in opposite phase carry the artists over 18 m. ----
            k.Room("Relay", 2, 37, 74, new Vector3(-1, 5, 39), new Vector3(1, 5, 39), yaw: -28f, pitch: 46f, maxDistance: 30f, floorY: 5f);
            k.Block("Deck", new Vector3(0, 0, 40.5f), new Vector3(14, 10, 7), k.Clay);     // top 5, z 37..44
            k.TimelineButtons(new Vector3(3.6f, 5, 38.4f), new Vector3(1.2f, 0, 0));
            var pawA = k.Keyed("PawA", new Vector3(-2.5f, 4.75f, 48.5f), plate, new Vector3(-2.5f, 4.75f, 45.5f), new Vector3(-2.5f, 4.75f, 51.5f), false, false, true, reach: 8f);
            var pawB = k.Keyed("PawB", new Vector3(2.5f, 4.75f, 55f), plate, new Vector3(2.5f, 4.75f, 51.5f), new Vector3(2.5f, 4.75f, 60.5f), false, false, true, reach: 8f);
            k.Check("PawA", pawA, new Vector3(-2.5f, 4.75f, 45.5f), new Vector3(-2.5f, 4.75f, 51.5f), plate);
            k.Check("PawB", pawB, new Vector3(2.5f, 4.75f, 60.5f), new Vector3(2.5f, 4.75f, 51.5f), plate);
            k.Block("FinalDeck", new Vector3(0, 0, 68), new Vector3(14, 10, 12), k.Clay); // top 5, z 62..74
            k.TimelineButtons(new Vector3(3.6f, 5, 63.4f), new Vector3(1.2f, 0, 0));
            k.Publish(new Vector3(0, 5, 69));
            k.Cat(new Vector3(-4.5f, 5, 71f), 1f, 170f);
            k.Can(new Vector3(4.5f, 5, 71.5f));

            k.Guide("TwoKeys", "Two Keys", "Key the carrier across the 10 m void and ride it.",
                "Polly poses objects (Move); Rick inserts keyframes (Enter at an object). The three buttons are the timeline: go to start, play/pause, go to end. The frame is shown bottom right.",
                "Rick: key the carrier at frame 1. Press 'go to end' (frame 48). Ride it while Polly slides it across, hop off, key it again.",
                "Press play: keyed objects follow the timeline. Polly can only cross by riding the playback.");
            k.Guide("LiftAndPaw", "Lift and Paw", "Climb to the shelf and cross the 6 m gap.",
                "Same workflow: pose, key frame 1, go to end, pose, key frame 48, play.",
                "Ghosts are colour-coded: warm = frame 1, cool = frame 48. Lift: low at 1, high at 48. Paw: by the exit at 1, by the shelf at 48.",
                "Rick reaches poses far away by riding what Polly moves, then keying from where he lands.");
            k.Guide("Relay", "Relay", "Cross 18 m on two paws keyed in opposite phase.",
                "Paw A: frame 1 at this deck, frame 48 in the middle. Paw B: frame 48 in the middle, frame 1 at the far deck.",
                "Playback rests for a second at each end: hop sideways from A to B at frame 48.",
                "Here you can select the paws from up to 8 m away.");
            k.Finish(2, "Animation", "Walk cycle", "03:15", "05:00", 540f, polly: Op.Grab, rick: Op.Keyframe);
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
            for (int i = 0; i < 5; i++)
                k.LitTile($"Tile{i}", new Vector3(0, -0.2f, 5.2f + i * 2.4f), new Vector3(3f, 0.4f, 2.4f));
            var key1 = k.Lamp("KeyLamp", new Vector3(-6, 2.6f, 2), new Vector3(-6, 0, 8), 18f, 34f,
                              rail: true, railMin: -6f, railMax: 0f, aim: true, startYaw: -75f);
            var probe = k.Prop(PrimitiveType.Sphere, "Probe", new Vector3(0, 0.6f, 11), Vector3.one * 0.35f, k.Ghost);
            k.LightProbe("Key test", new Vector3(0, 0.6f, 11), new[] { probe.GetComponent<Renderer>() }, key1);

            // ---- Room 2, "Exposure": the door opens only while its sensor is in shadow. ----
            k.Room("Exposure", 1, 18, 33, new Vector3(-1, 0, 19), new Vector3(1, 0, 19), yaw: 22f, pitch: 44f);
            k.Floor("Studio", 16, 30);
            k.Block("WallL", new Vector3(-4.125f, 3, 30.5f), new Vector3(5.75f, 6, 1), k.Clay);
            k.Block("WallR", new Vector3(4.125f, 3, 30.5f), new Vector3(5.75f, 6, 1), k.Clay);
            var door = k.Hidden("Door", new Vector3(0, 3, 30.5f), new Vector3(2.5f, 6, 1), startVisible: true);
            var exposure = k.Lamp("ExposureLamp", new Vector3(-4, 1.2f, 22), new Vector3(-4, 1.0f, 29.7f), 14f, 24f);
            k.Block("LampStand", new Vector3(-4, 0.4f, 21.8f), new Vector3(0.3f, 0.8f, 0.3f), k.ClayDark);
            k.Sensor(new Vector3(-4, 1.0f, 29.7f), door);
            k.Button("LampOff", new Vector3(2.5f, 0, 33.5f), "Lamp off", toggle: true, exposure);

            // ---- Room 3, "Three-Point": key, fill and rim must all reach the cat at once. ----
            k.Room("ThreePoint", 2, 33, 72, new Vector3(-1, 0, 35), new Vector3(1, 0, 35), yaw: -20f, pitch: 48f, maxDistance: 30f);
            k.Floor("Set", 31, 72);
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
            k.Publish(new Vector3(0, 0, 67));
            k.Can(new Vector3(1.8f, 0, 52.6f));

            k.Guide("KeyLight", "Key Light", "Make the light-only bridge real.",
                "Only lit geometry exists. Polly slides lamps on rails (Move); Rick aims them (Rotate, left/right).",
                "Polly: slide the lamp to the end of its rail first. Rick: then aim it straight down the bridge.",
                "Lit tiles turn solid white; ghost tiles can't hold you.");
            k.Guide("Exposure", "Exposure", "Get through the door.",
                "The door only opens while its sensor (the glowing ball) is in shadow. Rick casts no shadow; Polly does.",
                "Polly: stand in the beam between the lamp and the sensor. Rick: go through the open door.",
                "Inside, Rick: press 'Lamp off'. The sensor stays dark and the door stays open for Polly.");
            k.Guide("ThreePoint", "Three-Point", "Light the cat with key, fill and rim at the same time.",
                "Rick: aim the fill at the white stair tile to climb up to the rim lamp, then aim the rim at the cat.",
                "Then turn the fill to the cat too (the stair vanishes; jump down). Polly slides the low key lamp; Rick aims it.",
                "Polly: stay out of the key beam, or your shadow spoils the shot. The cat's eyes glow when it's approved.");
            k.Finish(3, "Lighting", "Lit shot", "05:00", "07:00", 540f, polly: Op.Grab, rick: Op.Rotate, dark: true);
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
            k.Room("ClipRange", 0, -7, 18, new Vector3(-1, 0, -3), new Vector3(1, 0, -3), yaw: 0f, pitch: 52f);
            k.Floor("Start", -7, 4);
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
            k.Room("Frustum", 1, 18, 44, new Vector3(-1, 0, 19), new Vector3(1, 0, 19), yaw: 0f, pitch: 55f, maxDistance: 26f);
            k.Floor("Studio", 16, 26);
            var cam2 = k.RenderCamera("DollyCam", new Vector3(0, 4, 20), new Vector3(0, 0, 32), 17f, dolly: true, railMin: -6f, railMax: 6f, pan: true, startPan: 0f);
            for (int i = 0; i < 6; i++)
                k.FramedTile($"FrameTile{i}", new Vector3(-5f + i * 2f, -0.2f, 27.5f + i * 2.4f), new Vector3(2.6f, 0.4f, 2.6f), frame: cam2);
            k.Floor("Stage", 40, 74);
            k.Checkpoint("Camera test", new Vector3(0, 0, 42.5f), new Vector3(14, 3, 2));

            // ---- Room 3, "Final Frame": compose the commercial, keep Polly out of it, render. ----
            k.Room("FinalFrame", 2, 44, 74, new Vector3(-1, 0, 45.5f), new Vector3(1, 0, 45.5f), yaw: 25f, pitch: 50f, maxDistance: 28f);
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
            k.Publish(new Vector3(3, 0, 70));

            k.Guide("ClipRange", "Clip Range", "Cross where only a 5 m clip range exists.",
                "Only geometry between the red clip lines is rendered. Polly's orange slider (Move) and Rick's dial (Rotate) both move it.",
                "Polly: walk the clip range forward under Rick as he crosses. Then Rick: turn the dial on the far side to walk it back under Polly.",
                "Whoever moves the window can't cross at the same time: take turns.");
            k.Guide("Frustum", "Frustum", "Cross the diagonal path that exists only inside the camera's frame.",
                "The white lines show what the dolly camera sees. Polly moves the dolly (Move); Rick pans (Rotate).",
                "No single setup frames the whole path. Frame a few tiles, cross them, then re-frame.",
                "While Rick walks, Polly dollies; while Polly walks, Rick pans.");
            k.Guide("FinalFrame", "Final Frame", "Render the commercial's final frame.",
                "Polly: move the bowl and the MEOW-MUNCH can next to the cat. Rick: pan the film camera until all three are inside the frame lines.",
                "Polly shows up in renders: walk behind the camera before Rick presses Render.",
                "The render takes 4 seconds, and Polly must not walk into the shot meanwhile. Then publish together.");
            k.Finish(4, "Rendering", "Final frame", "07:00", "08:59", 600f, polly: Op.Grab, rick: Op.Rotate);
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

            // ---- Room 2, "Selecting": Polly drives a block into its ghost. ----
            k.Room("Selecting", 1, 15.5f, 30, new Vector3(-1, 1, 17), new Vector3(1, 1, 17), yaw: 0f, pitch: 50f);
            var block = k.Grab("PracticeBlock", new Vector3(-3, 0.5f, 21), new Vector3(2, 1, 2), new Vector3(-3, 0.5f, 21), new Vector3(3, 0.5f, 25));
            var ghost = k.GhostShape(PrimitiveType.Cube, new Vector3(0, 0.5f, 23), new Vector3(2, 1, 2));
            k.Slot("Practice block", new[] { ghost }, true, At(block, new Vector3(0, 0.5f, 23)));
            k.Floor("Far", 26, 34, top: 1f, thickness: 3f);
            k.Guide("Selecting", "2 · Selecting and moving", "Fill the gap: put the block into its white ghost.",
                "Polly: walk up to the bright block until a prompt appears, then press E to select it. Now WASD drives the block, not you. Press E again to confirm, Space to cancel.",
                "Line the block up with the ghost in the middle of the gap and confirm: it snaps in and turns green.",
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
                "Nobody can operate what they stand on, so Polly can't ferry herself. Rick holds Rotate: on the far side, walk to the raised bridge's joint, press Enter, then the up/down arrows to lower it, Enter to confirm.",
                "Lower the bridge until it matches its flat ghost. Then Polly walks across.");

            // ---- Room 4, "Publish": a last part, undo, and the publish pad. ----
            k.Room("Publish", 3, 46, 66, new Vector3(-1, 1, 47), new Vector3(1, 1, 47), yaw: -12f, pitch: 48f);
            var cube = k.Grab("DefaultCube", new Vector3(-4, 1.5f, 52), Vector3.one, new Vector3(-5, 1.5f, 48), new Vector3(5, 1.5f, 60));
            var cubeGhost = k.GhostShape(PrimitiveType.Cube, new Vector3(2, 1.5f, 56), Vector3.one);
            k.Slot("Cube", new[] { cubeGhost }, true, At(cube, new Vector3(2, 1.5f, 56)));
            k.Publish(new Vector3(0, 1, 62));
            k.Cat(new Vector3(-4.5f, 1, 63), 0.8f, 160f);
            k.Guide("Publish", "4 · Undo and publish", "Put the cube into its ghost, then both step onto the publish pad.",
                "Every department ends by publishing its deliverable: fill every ghost (progress is bottom right), then stand on the pad together. It glows green when it's ready.",
                "Made a mess? Ctrl+Z or Backspace (pad: View) puts the room back the way it was when you entered. R reopens the whole file.",
                "In the real departments a clock runs (bottom right). If it reaches the deadline, Blender closes without saving and the department restarts.");

            k.Finish(-1, "Getting Started", "Practice file", "23:30", "23:47", 0f, polly: Op.Grab, rick: Op.Rotate, tutorial: true);
        }
    }
}
