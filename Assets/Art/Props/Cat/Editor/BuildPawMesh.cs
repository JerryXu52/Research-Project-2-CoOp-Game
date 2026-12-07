using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Cuts the right front leg (shoulder, forearm, paw) out of Elle's cat model (Assets/Art/Props/Cat/Resources/CatModel.prefab):
// every triangle whose vertices are mostly weighted to ShoulderR / ElbowR / WristR, from the fur body and from its
// ink outline, with the original materials. Rerun from Tools > MEOW-MUNCH if the cat model changes. Saves Assets/Art/Kit/Resources/CatPaw/CatPawSlam.prefab,
// pivot at the shoulder, paw pointing down (-Y) as in the rest pose. LevelBillboard swings it at the doors.
public static class BuildPawMesh
{
    const string Dir = "Assets/Art/Kit/Resources/CatPaw";

    [MenuItem("Tools/MEOW-MUNCH/Rebuild Cat Paw (billboard)")]
    static void Menu() => Debug.Log("BuildPawMesh: " + Run());

    public static string Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Props/Cat/Resources/CatModel.prefab");
        if (prefab == null) return "cat prefab not found";
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art/Kit/Resources", "CatPaw");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var log = new System.Text.StringBuilder();
        try
        {
            inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            inst.transform.localScale = Vector3.one;
            Transform elbow = null, wrist = null;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "ShoulderR") elbow = t;            // pivot at the shoulder: the whole front leg
                if (t.name == "WristR") wrist = t;
            }
            if (elbow == null) return "no ElbowR bone";
            Vector3 pivot = elbow.position;

            var root = new GameObject("CatPawSlam");
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh;
                var bones = smr.bones;
                var keep = new HashSet<int>();
                for (int i = 0; i < bones.Length; i++)
                    if (bones[i] != null && (bones[i].name == "ShoulderR" || bones[i].name == "ElbowR" || bones[i].name == "WristR")) keep.Add(i);
                if (keep.Count == 0) { log.AppendLine(smr.name + ": no arm bones"); continue; }

                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                var bw = mesh.boneWeights;
                var verts = baked.vertices; var norms = baked.normals; var uvs = mesh.uv;
                bool[] sel = new bool[verts.Length];
                for (int v = 0; v < bw.Length; v++)
                {
                    var w = bw[v]; float s = 0f;
                    if (keep.Contains(w.boneIndex0)) s += w.weight0;
                    if (keep.Contains(w.boneIndex1)) s += w.weight1;
                    if (keep.Contains(w.boneIndex2)) s += w.weight2;
                    if (keep.Contains(w.boneIndex3)) s += w.weight3;
                    sel[v] = s > 0.5f;
                }
                var map = new Dictionary<int, int>();
                var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>();
                var subs = new List<List<int>>();
                var mats = new List<Material>();
                var toWorld = smr.transform.localToWorldMatrix;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    var tris = mesh.GetTriangles(sm);
                    var outTris = new List<int>();
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        if (!(sel[tris[i]] && sel[tris[i + 1]] && sel[tris[i + 2]])) continue;
                        for (int k = 0; k < 3; k++)
                        {
                            int o = tris[i + k];
                            if (!map.TryGetValue(o, out int n))
                            {
                                n = nv.Count; map[o] = n;
                                nv.Add(toWorld.MultiplyPoint3x4(verts[o]) - pivot);
                                nn.Add(toWorld.MultiplyVector(norms.Length > o ? norms[o] : Vector3.up).normalized);
                                nu.Add(uvs.Length > o ? uvs[o] : Vector2.zero);
                            }
                            outTris.Add(n);
                        }
                    }
                    if (outTris.Count == 0) continue;
                    subs.Add(outTris);
                    mats.Add(smr.sharedMaterials[Mathf.Min(sm, smr.sharedMaterials.Length - 1)]);
                }
                Object.DestroyImmediate(baked);
                if (subs.Count == 0) { log.AppendLine(smr.name + ": nothing selected"); continue; }

                var outMesh = new Mesh { name = "CatPaw_" + smr.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                outMesh.SetVertices(nv); outMesh.SetNormals(nn); outMesh.SetUVs(0, nu);
                outMesh.subMeshCount = subs.Count;
                for (int i = 0; i < subs.Count; i++) outMesh.SetTriangles(subs[i], i);
                outMesh.RecalculateBounds();
                string path = $"{Dir}/CatPaw_{smr.name}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(outMesh, path);

                var part = new GameObject(smr.name);
                part.transform.SetParent(root.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = outMesh;
                var mr = part.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mats.ToArray();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                log.AppendLine($"{smr.name}: {nv.Count} verts, {subs.Count} materials, size {outMesh.bounds.size}");
            }
            AddMitt(root, log);
            PrefabUtility.SaveAsPrefabAsset(root, Dir + "/CatPawSlam.prefab");
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }
        finally { Object.DestroyImmediate(inst); }
        return log.ToString();
    }

    // The model's own paw is a small ball (fine at cat size, unreadable at billboard size), so give the
    // leg a chunky mitt: a round paw with four toes, pink beans underneath and a round shoulder that hides
    // the cut. Built from spheres with the cat's own materials and outline, so it matches the model.
    static void AddMitt(GameObject root, System.Text.StringBuilder log)
    {
        var body = root.transform.Find("Body");
        if (body == null) return;
        var mesh = body.GetComponent<MeshFilter>().sharedMesh;
        var verts = mesh.vertices;
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (var v in verts) { minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y); }
        Vector3 tip = Vector3.zero, top = Vector3.zero; int nt = 0, nTop = 0;
        float width = 0f;
        foreach (var v in verts)
        {
            if (v.y < minY + 0.04f) { tip += v; nt++; }
            if (v.y > maxY - 0.06f) { top += v; nTop++; }
        }
        tip /= Mathf.Max(1, nt); top /= Mathf.Max(1, nTop);
        foreach (var v in verts) if (Mathf.Abs(v.y - (minY + 0.15f)) < 0.02f) width = Mathf.Max(width, Mathf.Abs(v.x - tip.x) * 2f);
        width = Mathf.Max(width, 0.07f);

        var fur = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Props/Cat/Materials/CatFur.mat");
        var pawM = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Props/Cat/Materials/CatPaw.mat");
        var pink = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Props/Cat/Materials/CatInnerEar.mat");
        var ink = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Props/Cat/Materials/Outline.mat");
        var sphere = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");

        var mitt = new GameObject("Mitt").transform;
        mitt.SetParent(root.transform, false);
        float w = width * 1.9f;                                                   // cartoon-big paw
        Vector3 c = new Vector3(tip.x, minY + w * 0.25f, tip.z);
        Ball(mitt, "Palm", sphere, pawM, ink, c, new Vector3(w, w * 0.62f, w * 1.05f));
        for (int i = 0; i < 4; i++)                                               // four toes around the front rim
        {
            float a = Mathf.Lerp(-55f, 55f, i / 3f) * Mathf.Deg2Rad;
            Vector3 p = c + new Vector3(Mathf.Sin(a) * w * 0.42f, -w * 0.18f, Mathf.Cos(a) * w * 0.38f);
            Ball(mitt, "Toe" + i, sphere, pawM, ink, p, Vector3.one * w * 0.36f);
            Ball(mitt, "Bean" + i, sphere, pink, null, p + new Vector3(0, -w * 0.13f, 0), new Vector3(w * 0.2f, w * 0.08f, w * 0.2f));
        }
        Ball(mitt, "Pad", sphere, pink, null, c + new Vector3(0, -w * 0.29f, -w * 0.05f), new Vector3(w * 0.5f, w * 0.1f, w * 0.42f));
        Ball(mitt, "Shoulder", sphere, fur, ink, new Vector3(top.x, maxY - width * 0.75f, top.z), Vector3.one * width * 2.4f);
        log.AppendLine($"mitt: width {w:F3} at {c}");
    }

    static void Ball(Transform parent, string name, Mesh sphere, Material m, Material ink, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.AddComponent<MeshFilter>().sharedMesh = sphere;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (ink == null) return;
        var hull = new GameObject("Outline");
        hull.transform.SetParent(go.transform, false);
        hull.transform.localScale = new Vector3(1f + 0.012f / size.x, 1f + 0.012f / size.y, 1f + 0.012f / size.z);
        hull.AddComponent<MeshFilter>().sharedMesh = sphere;
        var hr = hull.AddComponent<MeshRenderer>();
        hr.sharedMaterial = ink;
        hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
