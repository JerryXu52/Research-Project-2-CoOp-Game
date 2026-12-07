using System.IO;
using UnityEditor;
using UnityEngine;

// Renders the Polly and Rick close-ups used by the department-clear interlude (LevelInterlude):
// the in-game models, posed in code (Polly points her pencil and winks, Rick strikes a hero pose),
// on a transparent background, into Assets/Art/Levels/Resources/Interlude. Rerun after a model changes.
public static class RenderInterludePortraits
{
    [MenuItem("Tools/MEOW-MUNCH/Render Interlude Portraits")]
    static void Menu() => Debug.Log("Render Interlude Portraits: " + Run());

    const string Dir = "Assets/Art/Levels/Resources/Interlude";

    public static string Run()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art/Levels/Resources")) AssetDatabase.CreateFolder("Assets/Art/Levels", "Resources");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art/Levels/Resources", "Interlude");
        string log = "";
        log += One("Assets/Art/Characters/Polly/Resources/PollyModel.prefab", "polly", new Vector3(0.55f, 0.12f, 1f));
        log += One("Assets/Art/Characters/Rick/Resources/RickModel.prefab", "rick", new Vector3(-0.55f, 0.12f, 1f));
        AssetDatabase.Refresh();
        foreach (var n in new[] { "polly", "rick" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{Dir}/{n}.png");
            if (ti == null) continue;
            ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        return log;
    }

    // ---------------------------------------------------------------- poses
    static Transform Pivot(Transform root, string name, Vector3 localPos, params Transform[] kids)
    {
        var p = new GameObject(name).transform;
        p.SetParent(root, false); p.localPosition = localPos;
        foreach (var k in kids) if (k != null) k.SetParent(p, true);
        return p;
    }

    static void Hide(Transform root, string path) { var t = root.Find(path); if (t != null) t.gameObject.SetActive(false); }

    // Polly: points the pencil at the viewer, other hand on the hip, winks
    static void PosePolly(Transform root)
    {
        var armR = root.Find("Arm_R"); var armL = root.Find("Arm_L");
        Vector3 point = new Vector3(0.8f, 0.45f, 0.4f).normalized;
        armR.localRotation = Quaternion.FromToRotation(Vector3.right, point);
        armL.localRotation = Quaternion.FromToRotation(Vector3.left, new Vector3(-0.35f, -0.9f, 0.25f).normalized);
        // the pencil goes from the hair into the hand
        var pencil = root.Find("Pencil");
        Vector3 pdir = new Vector3(0.85f, 0.38f, 0.36f).normalized;
        float k = 0.95f;
        pencil.localScale = Vector3.one * k;
        pencil.localRotation = Quaternion.FromToRotation(Vector3.up, pdir);
        Vector3 hand = armR.localPosition + point * 0.22f;
        pencil.localPosition = hand - pdir * 0.22f * k;
        // wink + cocky brows
        var face = root.Find("Face");
        var eyeL = face.Find("Eye_L");
        eyeL.localScale = new Vector3(eyeL.localScale.x * 1.15f, eyeL.localScale.y * 0.22f, eyeL.localScale.z);
        eyeL.localPosition += Vector3.down * 0.03f;
        Hide(face, "EyeShine_L1"); Hide(face, "EyeShine_L2");
        var bl = face.Find("Brow_L"); var br = face.Find("Brow_R");
        bl.localRotation = Quaternion.Euler(0, 0, -12f); bl.localPosition += Vector3.down * 0.03f;
        br.localRotation = Quaternion.Euler(0, 0, 38f); br.localPosition += Vector3.up * 0.04f;
        // lean into it
        root.localRotation = Quaternion.Euler(0, 18f, -7f);
        root.Find("Leg_L").localRotation = Quaternion.Euler(0, 0, -8f);
        root.Find("Leg_R").localRotation = Quaternion.Euler(-18f, 0, 6f);
    }

    // Rick: superhero pose — one fist up, the other out, feet apart, cape, determined brows
    static void PoseRick(Transform root)
    {
        var armR = root.Find("Arm_R"); var armL = root.Find("Arm_L");
        var shR = Pivot(root, "ShoulderR", new Vector3(-0.29f, 0.6f, 0f), armR);
        var shL = Pivot(root, "ShoulderL", new Vector3(0.29f, 0.6f, 0f), armL);
        shL.localRotation = Quaternion.Euler(-25f, 0, 128f);   // fist to the sky
        shR.localRotation = Quaternion.Euler(0, 0, -38f);     // out to the side
        var hipR = Pivot(root, "HipR", new Vector3(-0.134f, 0.4f, 0f), root.Find("Leg_R"));
        var hipL = Pivot(root, "HipL", new Vector3(0.134f, 0.4f, 0f), root.Find("Leg_L"));
        hipR.localRotation = Quaternion.Euler(0, 0, -14f);
        hipL.localRotation = Quaternion.Euler(0, 0, 14f);
        // brows: inner ends down
        var lines = root.Find("Lines");
        foreach (var (n, a) in new[] { ("Brow_R", 16f), ("Brow_L", -16f) })
        {
            var br = lines.Find(n); var r = br.GetComponent<Renderer>();
            var pv = Pivot(lines, n + "Pivot", lines.InverseTransformPoint(r.bounds.center), br);
            pv.localRotation = Quaternion.Euler(0, 0, a);
            pv.localPosition += Vector3.down * 0.012f;
        }
        foreach (var n in new[] { "Eye_R", "Eye_L" })
        {
            var e = lines.Find(n); var r = e.GetComponent<Renderer>();
            var pv = Pivot(lines, n + "Pivot", lines.InverseTransformPoint(r.bounds.center), e);
            pv.localScale = new Vector3(1.05f, 0.8f, 1f);
        }
        root.localRotation = Quaternion.Euler(0, -14f, 3f);
    }

    static string One(string path, string name, Vector3 dir)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var go = Object.Instantiate(prefab);
        go.transform.position = new Vector3(0, 2000, 0);
        if (name == "polly") PosePolly(go.transform); else PoseRick(go.transform);
        Bounds b = default; bool first = true;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        const int S = 1024;
        var camGo = new GameObject("PortraitCam"); var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.orthographic = true; cam.orthographicSize = b.extents.y * 1.08f; cam.nearClipPlane = 0.01f; cam.farClipPlane = 50f;
        cam.allowHDR = false;
        cam.transform.position = b.center + dir.normalized * 10f; cam.transform.LookAt(b.center);
        var lightGo = new GameObject("PortraitLight"); var l = lightGo.AddComponent<Light>(); l.type = LightType.Directional;
        l.transform.rotation = Quaternion.LookRotation(-dir.normalized + Vector3.down * 0.7f + Vector3.right * 0.2f); l.intensity = 1.35f;
        var rt = new RenderTexture(S, S, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, S, S), 0, 0); tex.Apply(); RenderTexture.active = null;
        // keep only what the model covers: anything still the clear colour becomes transparent
        var px = tex.GetPixels32(); int solid = 0;
        for (int i = 0; i < px.Length; i++) { if (px[i].a > 8) solid++; }
        File.WriteAllBytes($"{Dir}/{name}.png", tex.EncodeToPNG());
        cam.targetTexture = null; rt.Release();
        Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo); Object.DestroyImmediate(go); Object.DestroyImmediate(tex);
        return $"{name}: {solid * 100 / px.Length}% opaque; ";
    }
}
