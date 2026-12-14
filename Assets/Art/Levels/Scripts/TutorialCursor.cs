using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Pipeline;

/// <summary>
/// TongLin: a Blender-style 3D cursor on the floor where a tutorial part has to go.
///
/// v0.32 removed every see-through guide, so in Getting Started ▸ Publish the only clue for the
/// cube was "the far corner by the cat", and that corner (and the cat) is off screen while Polly
/// pushes. The cursor marks the spot on the floor instead of drawing the cube's ghost:
/// - a dashed ring in Polly's orange and cream (she's the one who moves it; coral stays reserved
///   for "you can use this") with Blender's ink crosshair through it,
/// - it breathes gently, and faster once the cube is "almost" there,
/// - it disappears when the cube locks and comes back if undo reopens the part.
/// Tutorial only: the real departments keep Jerry's no-guides rule.
/// </summary>
public static class TutorialCursor
{
    public static bool Enabled = true;

    /// <summary>Scene → slot labels that get a cursor.</summary>
    static readonly Dictionary<string, string[]> Marked = new Dictionary<string, string[]>
    {
        { "0_GettingStarted", new[] { "Cube" } },
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Apply();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Apply();

    public static void Apply()
    {
        if (!Enabled) return;
        if (!Marked.TryGetValue(SceneManager.GetActiveScene().name, out var labels)) return;
        foreach (var slot in Object.FindObjectsByType<Slot>(FindObjectsSortMode.None))
        {
            if (System.Array.IndexOf(labels, slot.label) < 0) continue;
            foreach (var r in slot.requirements)
                if (r.kind == Slot.Kind.Position && r.subject != null) Place(slot, r);
        }
    }

    static void Place(Slot slot, Slot.Requirement req)
    {
        // the floor under the target: the part's centre minus half its height
        float half = 0.5f;
        var rend = req.subject.GetComponentInChildren<Renderer>();
        if (rend != null) half = rend.bounds.extents.y;
        var floor = req.position - Vector3.up * half;

        var go = new GameObject("TutorialCursor_" + slot.label);
        go.transform.position = floor;
        var c = go.AddComponent<Mark>();
        c.slot = slot;
        c.Build(Mathf.Max(0.5f, rend != null ? Mathf.Max(rend.bounds.extents.x, rend.bounds.extents.z) : 0.5f));
    }

    class Mark : MonoBehaviour
    {
        public Slot slot;
        Transform _ring, _cross;
        GameObject _vis;

        public void Build(float size)   // size: half the part's footprint
        {
            _vis = new GameObject("Visual");
            _vis.transform.SetParent(transform, false);

            // ink outline under the ring, so it reads on the pale floor
            Child("Outline", Annulus(size * 0.74f, size * 1.14f, 0f, 360f, 48), Palette.Ink, 0.07f);

            // the dashed ring: alternating Polly orange and cream, slowly marching round
            _ring = new GameObject("Ring").transform;
            _ring.SetParent(_vis.transform, false);
            const int dashes = 12;
            float step = 360f / dashes;
            var orange = new List<Mesh>(); var cream = new List<Mesh>();
            for (int i = 0; i < dashes; i++)
                (i % 2 == 0 ? orange : cream).Add(Annulus(size * 0.82f, size * 1.06f, i * step, (i + 1) * step, 6));
            Child("Orange", Combine(orange), Palette.Polly, 0.085f, _ring);
            Child("Cream", Combine(cream), Palette.Cream, 0.085f, _ring);

            // Blender's crosshair: four ink ticks with a gap in the middle, reaching past the ring
            _cross = new GameObject("Crosshair").transform;
            _cross.SetParent(_vis.transform, false);
            var ticks = new List<Mesh>();
            float w = size * 0.07f, r0 = size * 0.3f, r1 = size * 1.6f;
            ticks.Add(Rect(new Vector2(r0, -w), new Vector2(r1, w)));
            ticks.Add(Rect(new Vector2(-r1, -w), new Vector2(-r0, w)));
            ticks.Add(Rect(new Vector2(-w, r0), new Vector2(w, r1)));
            ticks.Add(Rect(new Vector2(-w, -r1), new Vector2(w, -r0)));
            Child("Ticks", Combine(ticks), Palette.Ink, 0.10f, _cross);
        }

        void Update()
        {
            if (slot == null) { Destroy(gameObject); return; }
            bool show = TutorialCursor.Enabled && !slot.Done;
            if (_vis.activeSelf != show) _vis.SetActive(show);
            if (!show) return;

            float speed = slot.Almost ? 7f : 2.2f;
            float pulse = 1f + (slot.Almost ? 0.1f : 0.05f) * Mathf.Sin(Time.time * speed);
            _vis.transform.localScale = new Vector3(pulse, 1f, pulse);
            _ring.localRotation = Quaternion.Euler(0f, Time.time * 18f, 0f);
        }

        void Child(string name, Mesh mesh, Color color, float lift, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : _vis.transform, false);
            go.transform.localPosition = Vector3.up * lift;   // above the kit tiles (+2 cm) and the halftone print (+3 cm), stacked apart: no z-fighting
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "TutorialCursor_" + name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Cull", 0f);   // flat: draw both sides
            mr.sharedMaterial = m;
        }
    }

    // ------------------------------------------------------------------ meshes (XZ plane, y = 0)

    static Mesh Annulus(float r0, float r1, float a0, float a1, int steps)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= steps; i++)
        {
            float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, i / (float)steps);
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            v.Add(d * r0); v.Add(d * r1);
            if (i == 0) continue;
            int b = v.Count - 4;
            t.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 });
        }
        return Make(v, t);
    }

    static Mesh Rect(Vector2 min, Vector2 max)
    {
        var v = new List<Vector3>
        {
            new Vector3(min.x, 0f, min.y), new Vector3(min.x, 0f, max.y),
            new Vector3(max.x, 0f, max.y), new Vector3(max.x, 0f, min.y),
        };
        return Make(v, new List<int> { 0, 1, 2, 0, 2, 3 });
    }

    static Mesh Combine(List<Mesh> parts)
    {
        var ci = new CombineInstance[parts.Count];
        for (int i = 0; i < parts.Count; i++) ci[i] = new CombineInstance { mesh = parts[i], transform = Matrix4x4.identity };
        var m = new Mesh { name = "TutorialCursor" };
        m.CombineMeshes(ci, true, true);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static Mesh Make(List<Vector3> v, List<int> t)
    {
        var m = new Mesh();
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
