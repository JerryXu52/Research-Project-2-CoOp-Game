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
            ("1_Modeling", Modeling),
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

            k.Finish(0, "Modeling", "Cat blockout", "23:47", "01:30", 420f,
                     polly: Op.Grab | Op.Scale | Op.Extrude, rick: Op.None);
        }
    }
}
