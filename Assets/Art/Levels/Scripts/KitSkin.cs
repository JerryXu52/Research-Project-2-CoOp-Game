using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Dresses the grey-box levels with the Blender set kit (Blender/make_kit.py -> Assets/Art/Kit/Resources):
//   - every walkable clay slab gets a top of 2 x 2 floor tiles (laid flush, no grout or ink lines),
//     a stepped edge along each side and a corner piece at each corner;
//   - Jerry's floating decor props are swapped for this department's Blender props
//     (gizmo, 3D cursor, bones, keyframes, lamps, camera frustum...);
//   - TongLin's sketched props (Blender/make_props.py, own palette Textures/Kit_Props): scale boxes and
//     extrude columns are taped "Meow" cardboard boxes, Rick's bones are tapered cones with joint balls
//     (the spine in four vertebrae), weight plates are orange pads with a floating pink dot, the publish
//     pad gets a frame of bones with pencils behind it, and rig controls are Blender's rotate gizmo;
//   - parts the artists operate get cat-themed looks: flat moving / keyed platforms become cat beds
//     (five kinds: round, donut, cardboard box, basket, pillow),
//     anything that floats or fills a gap is a cat bed too, small blocks resting on the floor
//     become bags of cat food, posable bridges / tail / whip bones become
//     striped cat tails. Their colliders, selection
//     glow and orange/blue "who is driving" tint keep working (mirrored onto the new mesh).
// Runtime only, like LevelDressing and CatSkin: the collider boxes, scenes and Pipeline code stay
// as they are, so puzzles play exactly the same and "Pipeline > Build Departments" still works.
// Press K in Play mode to switch the kit on and off and compare.
public static class KitSkin
{
    public static bool Enabled = true;

    const float Inset = 0.38f;   // edge pieces are 0.4 deep; they overhang the slab side by 2 cm
    const float Lift = 0.02f;    // tiles sit 2 cm above the collider top (no z-fighting)
    const float Gap = 0f;        // floor tiles sit flush: no grout lines on the platforms (was 0.06)
    const float Ink = 0.035f;    // outline thickness, metres

    static readonly Dictionary<string, string[]> Props = new Dictionary<string, string[]>
    {
        { "GettingStarted", new[] { "Prop_Cursor3D", "Prop_WireCube" } },
        { "Modeling",       new[] { "Prop_Gizmo", "Prop_WireCube", "Prop_Cursor3D" } },
        { "Rigging",        new[] { "Prop_Bone", "Prop_ControlRing" } },
        { "Animation",      new[] { "Prop_Keyframe", "Prop_Timeline" } },
        { "Lighting",       new[] { "Prop_PointLamp", "Prop_Sun", "Prop_SpotCone" } },
        { "Rendering",      new[] { "Prop_CameraFrustum", "Prop_FilmReel" } },
    };

    static GameObject _root;
    static readonly List<GameObject> _hiddenDecor = new List<GameObject>();
    static Material _mat, _ink, _shade, _decoMat;

    // v0.29 (benchmark review 2): the cat toys and rugs used the kit's full palette, so blue paw rugs
    // and mice read as Rick's blue "operating" colour and coral fish as "you can use this". Decor now
    // takes one calm department tone (between the set's wall and floor), with its ink outline, so the
    // colours that carry meaning are only on things that matter.
    public static bool CalmDecor = true;
    public static Color DecorTone => Color.Lerp(LevelDressing.Wall, LevelDressing.Floor, 0.4f);
    static GameObject _runner;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Spawn();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Spawn();

    // run one frame later (Start), after LevelDressing and the other scene-load hooks
    static void Spawn()
    {
        if (Object.FindFirstObjectByType<Pipeline.Stage>() == null) return;
        if (_runner != null) Object.Destroy(_runner);
        _runner = new GameObject("KitSkinRunner") { hideFlags = HideFlags.HideInHierarchy };
        _runner.AddComponent<Runner>();
    }

    class Runner : MonoBehaviour
    {
        void Start() { Apply(); }
        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.kKey.wasPressedThisFrame) { Enabled = !Enabled; Show(Enabled); }
        }
    }

    static string Department()
    {
        string scene = SceneManager.GetActiveScene().name;
        foreach (var k in Props.Keys) if (scene.Contains(k)) return k;
        return null;
    }

    static Mesh MeshOf(string name)
    {
        var go = Resources.Load<GameObject>(name);
        var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
        if (mf == null) Debug.LogWarning("KitSkin: missing kit piece " + name);
        return mf != null ? mf.sharedMesh : null;
    }

    public static void Apply()
    {
        string dept = Department();
        if (dept == null) return;
        if (_root != null) Object.Destroy(_root);
        _hiddenDecor.Clear();
        _placed.Clear();
        _gameplay.Clear();
        var propsRoot = GameObject.Find("Props");                    // Jerry parents every gameplay object here
        if (propsRoot != null)
            foreach (var pr in propsRoot.GetComponentsInChildren<Renderer>(true)) _gameplay.Add(pr.bounds);
        _root = new GameObject("KitSkin");

        var tex = Resources.Load<Texture2D>("Textures/Kit_" + dept);
        _mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Kit_" + dept };
        _mat.SetTexture("_BaseMap", tex);
        _mat.SetColor("_BaseColor", Color.white);
        _mat.SetFloat("_Smoothness", 0.1f);
        _mat.EnableKeyword("_EMISSION");
        _mat.SetTexture("_EmissionMap", tex);
        _mat.SetColor("_EmissionColor", Color.white * (dept == "Lighting" ? 0.07f : 0.12f)); // same self-light as LevelDressing
        _decoMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "KitDecor_" + dept };
        _decoMat.SetColor("_BaseColor", DecorTone);
        _decoMat.SetFloat("_Smoothness", 0.1f);
        _decoMat.EnableKeyword("_EMISSION");
        _decoMat.SetColor("_EmissionColor", DecorTone * 0.12f);
        _ink = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "KitInk" };
        _ink.SetColor("_BaseColor", new Color32(0x21, 0x16, 0x2E, 255));
        _ink.SetFloat("_Cull", 1f); // front faces culled: inside-out hull

        _shade = new Material(Shader.Find("Sprites/Default")) { name = "KitSideShade" };   // vertex colour, alpha blended
        var floor = MeshOf("Kit_Floor_2x2");
        var edge = MeshOf("Kit_Floor_Edge_2");
        var corner = MeshOf("Kit_Floor_Corner");
        int slabs = 0, tiles = 0, decos = 0;
        var slabBounds = new List<Bounds>();
        if (floor != null && edge != null && corner != null)
        {
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!IsSlab(r)) continue;
                tiles += Dress(r.bounds, floor, edge, corner);
                slabBounds.Add(r.bounds);
                var cap = r.transform.Find("DressCap");
                if (cap != null) cap.gameObject.SetActive(false);   // the grout shows the slab's own colour
                slabs++;
            }
        }
        int revealed = DressRevealed(floor, edge, corner);
        // keep the halftone dots on top of the new tiles
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "FloorPrint") t.position += Vector3.up * 0.03f;

        foreach (var b in slabBounds) decos += Furnish(b, slabBounds);
        int props = SwapDecor(dept);
        int parts = SwapParts();
        int sketched = SwapSketchedProps();
        // The camera's see-through list (Jerry's Decor): ShotCamera fades any of these that come between it and
        // Polly or Rick, and CameraTests checks them like Jerry's own decor. Leaving the kit off this list is
        // what let raised platforms' tiles and the cat tails hide the players. Turning the kit off (K)
        // deactivates the root, which takes these renderers off the list again.
        _root.AddComponent<Pipeline.Decor>();
        Show(Enabled);
        Debug.Log($"KitSkin {dept}: {slabs} slabs, {revealed} revealed platforms, {tiles} pieces, {decos} decos, {props} props, {parts} parts, {sketched} sketched props");
    }

    // ------------------------------------------------------------------ revealed platforms
    // Platforms a switch shows (Rick's steps in Body, the plank and ledges) were left plain: they're hidden
    // when the kit is laid, and the small steps are under 2 m. They get the same tiles, edges and corners in
    // their own colour, parented to the platform so they appear and disappear with it.

    /// <summary>Tint of revealed platforms' kit (multiplies the department's kit texture).</summary>
    public static Color RevealedTint = new Color(0.78f, 0.72f, 1f);

    static Transform _into;                                  // where new pieces go (null: the kit root)
    static Transform Into => _into != null ? _into : _root.transform;

    static int DressRevealed(Mesh floor, Mesh edge, Mesh corner)
    {
        if (floor == null || edge == null || corner == null) return 0;
        var tinted = new Material(_mat) { name = _mat.name + "_Revealed" };
        tinted.SetColor("_BaseColor", RevealedTint);
        tinted.SetColor("_EmissionColor", _mat.GetColor("_EmissionColor") * RevealedTint);
        int n = 0;
        foreach (var v in Object.FindObjectsByType<Pipeline.Visibility>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (v.invert || v.solid == null) continue;      // doors (shown until opened) aren't platforms
            var old = v.solid.transform.Find("KitProp");
            if (old != null) Object.Destroy(old.gameObject);
            if (!IsRevealedPlatform(v.solid, out var b)) continue;

            var holder = new GameObject("KitProp");          // the K toggle switches every KitProp
            holder.transform.SetParent(_root.transform, false);
            var kitMat = _mat;
            _mat = tinted; _into = holder.transform;
            Dress(b, floor, edge, corner);
            _mat = kitMat; _into = null;
            holder.AddComponent<Pipeline.Decor>();            // the camera sees through it, like the rest of the kit
            holder.transform.SetParent(v.solid.transform, true);

            var cap = v.solid.transform.Find("DressCap");
            if (cap != null && cap.gameObject.activeSelf) { cap.gameObject.SetActive(false); _hiddenDecor.Add(cap.gameObject); }
            n++;
        }
        return n;
    }

    // Like IsSlab, but for a box that may be hidden (a hidden renderer has no bounds, so they come from
    // the mesh and transform), and down to 1 m wide.
    static bool IsRevealedPlatform(GameObject go, out Bounds b)
    {
        b = default;
        var mf = go.GetComponent<MeshFilter>();
        var r = go.GetComponent<MeshRenderer>();
        if (mf == null || r == null || mf.sharedMesh == null || !mf.sharedMesh.name.StartsWith("Cube")) return false;
        var m = r.sharedMaterial;
        if (m == null) return false;
        string name = m.name.Replace(" (Instance)", "");
        if (name != "Clay" && name != "Clay (Dressed)") return false;
        if (go.GetComponentInParent<Pipeline.Selectable>(true) != null) return false;
        if (Quaternion.Angle(go.transform.rotation, Quaternion.identity) > 0.5f) return false;
        if (go.GetComponent<Collider>() == null) return false;
        var t = go.transform;
        b = new Bounds(t.TransformPoint(mf.sharedMesh.bounds.center), Vector3.Scale(t.lossyScale, mf.sharedMesh.bounds.size));
        return b.size.x >= 1f && b.size.z >= 1f;
    }

    // a walkable clay box of the set: axis-aligned, wide, not a part anyone can move or reshape
    static bool IsSlab(MeshRenderer r)
    {
        var mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.name.StartsWith("Cube")) return false;
        var m = r.sharedMaterial;
        if (m == null) return false;
        string n = m.name.Replace(" (Instance)", "");
        if (n != "Clay" && n != "Clay (Dressed)") return false;
        if (r.GetComponentInParent<Pipeline.Selectable>() != null) return false;
        if (r.GetComponentInParent<Pipeline.Decor>() != null) return false;
        if (Quaternion.Angle(r.transform.rotation, Quaternion.identity) > 0.5f) return false;
        var b = r.bounds;
        return b.size.x >= 2f && b.size.z >= 2f && r.GetComponent<Collider>() != null;
    }

    static int Dress(Bounds b, Mesh floor, Mesh edge, Mesh corner)
    {
        int count = 0;
        SideShade(b);
        float top = b.max.y + Lift;
        float x0 = b.min.x + Inset, x1 = b.max.x - Inset, z0 = b.min.z + Inset, z1 = b.max.z - Inset;
        float w = x1 - x0, d = z1 - z0;

        // floor tiles
        int nx = Mathf.Max(1, Mathf.RoundToInt(w / 2f)), nz = Mathf.Max(1, Mathf.RoundToInt(d / 2f));
        float tw = w / nx, td = d / nz;
        for (int i = 0; i < nx; i++)
        for (int k = 0; k < nz; k++)
        {
            var p = new Vector3(x0 + tw * (i + 0.5f), top, z0 + td * (k + 0.5f));
            Piece(floor, p, Quaternion.identity, new Vector3((tw - Gap) / 2f, 1f, (td - Gap) / 2f), ink: false);
            count++;
        }

        // edges: the mesh runs 2 m along local X and sticks out 0.4 m to one side of local Z
        Vector3 outLocal = new Vector3(0, 0, Mathf.Sign(edge.bounds.center.z));
        void Side(Vector3 dir, Vector3 a, Vector3 bEnd)
        {
            float len = Vector3.Distance(a, bEnd);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
            var rot = Quaternion.Euler(0, Vector3.SignedAngle(outLocal, dir, Vector3.up), 0);
            for (int i = 0; i < n; i++)
            {
                var p = Vector3.Lerp(a, bEnd, (i + 0.5f) / n);
                Piece(edge, p, rot, new Vector3(len / n / 2f, 1f, 1f));
                count++;
            }
        }
        Side(Vector3.forward, new Vector3(x0, top, z1), new Vector3(x1, top, z1));
        Side(Vector3.back, new Vector3(x0, top, z0), new Vector3(x1, top, z0));
        Side(Vector3.right, new Vector3(x1, top, z0), new Vector3(x1, top, z1));
        Side(Vector3.left, new Vector3(x0, top, z0), new Vector3(x0, top, z1));

        // corners: the mesh fills one quadrant of its pivot
        var c = corner.bounds.center;
        Vector3 diagLocal = new Vector3(Mathf.Sign(c.x), 0, Mathf.Sign(c.z));
        foreach (var (px, pz) in new[] { (x1, z1), (x0, z1), (x0, z0), (x1, z0) })
        {
            var diag = new Vector3(px > b.center.x ? 1 : -1, 0, pz > b.center.z ? 1 : -1);
            Piece(corner, new Vector3(px, top, pz), Quaternion.Euler(0, Vector3.SignedAngle(diagLocal, diag, Vector3.up), 0), Vector3.one);
            count++;
        }
        return count;
    }


    // Fake light from above: each side of a slab darkens towards the bottom (plum, alpha 0 -> 0.7).
    // A thin vertex-coloured skin 6 mm outside the box; the stepped edge pieces cover its top.
    static void SideShade(Bounds b)
    {
        const int Rows = 6;
        const float Out = 0.006f, Dark = 0.7f;
        var ink = new Color32(0x21, 0x16, 0x2E, 255);
        var verts = new List<Vector3>();
        var cols = new List<Color>();
        var tris = new List<int>();
        Vector3 mn = b.min - new Vector3(Out, 0, Out), mx = b.max + new Vector3(Out, 0, Out);
        var corners = new[] { new Vector3(mn.x, 0, mn.z), new Vector3(mx.x, 0, mn.z), new Vector3(mx.x, 0, mx.z), new Vector3(mn.x, 0, mx.z) };
        for (int s = 0; s < 4; s++)
        {
            Vector3 p0 = corners[s], p1 = corners[(s + 1) % 4];
            int start = verts.Count;
            for (int r = 0; r <= Rows; r++)
            {
                float t = r / (float)Rows;                       // 0 at the top, 1 at the bottom
                float y = Mathf.Lerp(b.max.y, b.min.y, t);
                var c = (Color)ink; c.a = Dark * Mathf.Pow(t, 0.9f);
                verts.Add(new Vector3(p0.x, y, p0.z)); cols.Add(c);
                verts.Add(new Vector3(p1.x, y, p1.z)); cols.Add(c);
            }
            for (int r = 0; r < Rows; r++)
            {
                int i = start + r * 2;
                tris.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
        }
        var mesh = new Mesh { name = "SideShade" };
        mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        var go = new GameObject("SideShade");
        go.transform.SetParent(Into, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r2 = go.AddComponent<MeshRenderer>();
        r2.sharedMaterial = _shade;
        r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ink: false for floor tiles, whose outlines would draw a dark line between every pair of tiles
    static GameObject Piece(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent = null, bool ink = true)
    {
        var go = new GameObject(mesh.name);
        go.transform.SetParent(parent != null ? parent : Into, false);
        if (parent == null) { go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = scale; }
        else { go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale; }
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = _mat;
        if (ink) Outline(go, mesh);
        return go;
    }

    // inside-out hull around the mesh's own centre (kit pivots sit on a face, not in the middle)
    static void Outline(GameObject go, Mesh mesh)
    {
        var hull = new GameObject("Ink");
        hull.transform.SetParent(go.transform, false);
        hull.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = hull.AddComponent<MeshRenderer>();
        r.sharedMaterial = _ink;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Vector3 ws = Vector3.Scale(go.transform.lossyScale, mesh.bounds.size);
        Vector3 s = new Vector3(Grow(ws.x), Grow(ws.y), Grow(ws.z));
        hull.transform.localScale = s;
        Vector3 c = mesh.bounds.center;
        hull.transform.localPosition = c - Vector3.Scale(s, c);
    }

    // thin axes (rugs, cushions) get no extra thickness, or the ink hull would swallow them
    static float Grow(float size) => Mathf.Abs(size) < 0.25f ? 1f : 1f + 2f * Ink / Mathf.Abs(size);

    static int SwapDecor(string dept)
    {
        var names = Props[dept];
        int i = 0;
        foreach (var d in Object.FindObjectsByType<Pipeline.Decor>(FindObjectsSortMode.None))
        {
            if (!d.name.StartsWith("Decor_") || d.name == "Decor_LampStand") continue;
            var mesh = MeshOf(names[i++ % names.Length]);
            if (mesh == null) continue;
            foreach (Transform child in d.transform)
            {
                if (!child.gameObject.activeSelf) continue;
                child.gameObject.SetActive(false);
                _hiddenDecor.Add(child.gameObject);
            }
            var holder = new GameObject("KitProp");
            holder.transform.SetParent(d.transform, false);
            Piece(mesh, -mesh.bounds.center * 0.9f, Quaternion.identity, Vector3.one * 0.9f, holder.transform);
        }
        return i;
    }



    // ------------------------------------------------------------------ set dressing
    static readonly string[] EdgeDecos = { "Deco_Yarn", "Deco_Mouse", "Deco_FishToy", "Deco_ScratchPost", "Deco_Cushion" };

    // Scatter small cat things along the edges of a slab, and a paw rug or two on open floor.
    // Visual only (no colliders). Skips: edges that face another platform (that's where players cross),
    // anything within 1.2 m of a collider that isn't the set (parts, buttons, characters, ghosts' targets).
    static int Furnish(Bounds b, List<Bounds> all)
    {
        var meshes = new List<Mesh>();
        foreach (var n in EdgeDecos) { var m = MeshOf(n); if (m != null) meshes.Add(m); }
        var rug = MeshOf("Deco_PawRug");
        if (meshes.Count == 0) return 0;
        int seed = Mathf.RoundToInt(b.center.x * 73 + b.center.z * 131 + b.center.y * 17);
        foreach (char ch in SceneManager.GetActiveScene().name) seed = seed * 31 + ch;   // each department its own layout
        var rnd = new System.Random(seed);
        float top = b.max.y + Lift + 0.005f;
        int n0 = 0;
        float x0 = b.min.x + Inset + 0.55f, x1 = b.max.x - Inset - 0.55f, z0 = b.min.z + Inset + 0.55f, z1 = b.max.z - Inset - 0.55f;
        if (x1 <= x0 || z1 <= z0) return 0;

        void Side(Vector3 outward, Vector3 a, Vector3 c)
        {
            if (FacesNeighbour(b, outward, all)) return;
            float len = Vector3.Distance(a, c);
            for (float d = 1.5f; d < len - 1.0f; d += 3.5f + (float)rnd.NextDouble() * 2.5f)
            {
                if (rnd.NextDouble() < 0.35) continue;
                var p = Vector3.Lerp(a, c, d / len);
                if (!Clear(p, top, 1.2f)) continue;
                var mesh = meshes[rnd.Next(meshes.Count)];
                Deco(mesh, new Vector3(p.x, top, p.z), (float)rnd.NextDouble() * 360f);
                n0++;
            }
        }
        Side(Vector3.forward, new Vector3(x0, 0, z1), new Vector3(x1, 0, z1));
        Side(Vector3.back, new Vector3(x0, 0, z0), new Vector3(x1, 0, z0));
        Side(Vector3.right, new Vector3(x1, 0, z0), new Vector3(x1, 0, z1));
        Side(Vector3.left, new Vector3(x0, 0, z0), new Vector3(x0, 0, z1));

        // rugs: one per ~45 m2 of floor, max two, on open floor
        if (rug != null)
        {
            int want = Mathf.Min(2, Mathf.FloorToInt((x1 - x0) * (z1 - z0) / 45f));
            for (int i = 0, tries = 0; i < want && tries < 12; tries++)
            {
                var p = new Vector3(Mathf.Lerp(x0 + 1f, x1 - 1f, (float)rnd.NextDouble()), 0, Mathf.Lerp(z0 + 1f, z1 - 1f, (float)rnd.NextDouble()));
                if (!Clear(p, top, 1.6f)) continue;
                var rg = Deco(rug, new Vector3(p.x, top - 0.002f, p.z), (float)rnd.NextDouble() * 360f);
                var toy = rg.AddComponent<RugToy>();
                toy.area = new Rect(x0 + 1f, z0 + 1f, (x1 - x0) - 2f, (z1 - z0) - 2f);
                toy.top = top - 0.002f;
                i++; n0++;
            }
        }
        return n0;
    }

    // is there another platform within 9 m out of this side, at a height a player could reach?
    static bool FacesNeighbour(Bounds b, Vector3 outward, List<Bounds> all)
    {
        var probe = b;
        probe.center += outward * (b.extents.x * Mathf.Abs(outward.x) + b.extents.z * Mathf.Abs(outward.z) + 4.5f);
        probe.size = new Vector3(Mathf.Abs(outward.x) > 0 ? 9f : b.size.x, b.size.y + 12f, Mathf.Abs(outward.z) > 0 ? 9f : b.size.z);
        foreach (var o in all) if (o != b && o.Intersects(probe)) return true;
        foreach (var c in Physics.OverlapBox(probe.center, probe.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            if (c.GetComponentInParent<Pipeline.Selectable>() != null) return true;   // a bridge / bed that crosses from here
        return false;
    }

    static readonly List<Vector3> _placed = new List<Vector3>();
    static readonly List<Bounds> _gameplay = new List<Bounds>();

    static bool Clear(Vector3 p, float top, float radius)
    {
        foreach (var g in _gameplay)                                          // rails, tracks, pads without colliders
        {
            var e = g; e.Expand(new Vector3(radius * 2f, 2f, radius * 2f));
            if (e.Contains(new Vector3(p.x, Mathf.Clamp(top, e.min.y, e.max.y), p.z)) && g.max.y > top - 1f && g.min.y < top + 3f) return false;
        }
        foreach (var q in _placed)                                           // keep clear of other dressing too
            if (new Vector2(q.x - p.x, q.z - p.z).magnitude < radius + 0.9f && Mathf.Abs(q.y - top) < 1f) return false;
        var center = new Vector3(p.x, top + radius * 0.5f + 0.3f, p.z);
        foreach (var c in Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c.transform.IsChildOf(_root.transform)) continue;
            if (c.bounds.max.y <= top - Lift + 0.01f) continue;             // the slab itself / floors below
            return false;
        }
        return true;
    }

    static GameObject Deco(Mesh mesh, Vector3 pos, float yaw)
    {
        _placed.Add(pos);
        var go = Piece(mesh, pos, Quaternion.Euler(0, yaw, 0), Vector3.one);
        go.name = mesh.name;
        if (CalmDecor && _decoMat != null) go.GetComponent<MeshRenderer>().sharedMaterial = _decoMat;
        return go;
    }

    // ------------------------------------------------------------------ paw rug toy
    // Step on a paw rug and it pops into glowing dots that scamper off like a laser-pointer spot, then
    // gather somewhere else on the same platform and the rug pops back. Purely for fun: no gameplay.
    class RugToy : MonoBehaviour
    {
        public Rect area;          // x/z on the platform where it may land
        public float top;
        enum S { Idle, Burst, Run, Land }
        S _s = S.Idle;
        float _t, _cool;
        Vector3 _from, _to;
        readonly List<Transform> _dots = new List<Transform>();
        readonly List<Vector3> _kick = new List<Vector3>();
        static Material _dotA, _dotB;
        static Collider[] _players;
        static float _playersAt = -1f;

        static Collider[] Players()
        {
            if (Time.time - _playersAt < 2f && _players != null) return _players;
            _playersAt = Time.time;
            var list = new List<Collider>();
            foreach (var n in new[] { "Polly", "Rick" })
            {
                var go = GameObject.Find(n);
                if (go != null) list.AddRange(go.GetComponentsInChildren<Collider>());
            }
            _players = list.ToArray();
            return _players;
        }

        static Material Glow(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "RugDot" };
            m.SetColor("_BaseColor", c);                 // > 1: picked up by LevelMood's bloom
            return m;
        }

        void Update()
        {
            if (!KitSkin.Enabled) return;
            _t += Time.deltaTime;
            _cool -= Time.deltaTime;
            switch (_s)
            {
                case S.Idle:
                    if (_cool <= 0f && SteppedOn()) Burst();
                    break;
                case S.Burst:                                                    // rug shrinks, dots pop out
                {
                    float k = Mathf.Clamp01(_t / 0.15f);
                    transform.localScale = Vector3.one * (1f - k);
                    for (int i = 0; i < _dots.Count; i++)
                        _dots[i].position = _from + _kick[i] * Mathf.Sin(Mathf.Clamp01(_t / 0.35f) * Mathf.PI * 0.5f) + Vector3.up * Mathf.Sin(Mathf.Clamp01(_t / 0.35f) * Mathf.PI) * 0.6f;
                    if (_t > 0.35f) { _s = S.Run; _t = 0f; }
                    break;
                }
                case S.Run:                                                      // laser-pointer scamper to the new spot
                {
                    float k = Mathf.Clamp01(_t / 0.8f);
                    Vector3 path = _to - _from;
                    Vector3 side = Vector3.Cross(Vector3.up, path.normalized);
                    for (int i = 0; i < _dots.Count; i++)
                    {
                        float ki = Mathf.Clamp01(k * 1.15f - i * 0.008f);
                        float hop = Mathf.Floor(ki * 6f) / 6f;                     // darts in little jumps
                        float e = Mathf.Lerp(hop, ki, 0.35f);
                        Vector3 spread = _kick[i] * (1f - e);
                        _dots[i].position = _from + path * e + spread + side * Mathf.Sin(ki * 19f + i) * 0.35f * (1f - e)
                                          + Vector3.up * (0.08f + Mathf.Abs(Mathf.Sin(ki * 30f + i)) * 0.12f);
                    }
                    if (k >= 1f) { _s = S.Land; _t = 0f; transform.position = _to; }
                    break;
                }
                case S.Land:                                                     // dots sink in, rug pops back
                {
                    float k = Mathf.Clamp01(_t / 0.3f);
                    foreach (var d in _dots) d.localScale = Vector3.one * 0.12f * (1f - k);
                    float pop = k < 1f ? Mathf.Sin(k * Mathf.PI * 0.5f) * (1f + 0.2f * Mathf.Sin(k * Mathf.PI)) : 1f;
                    transform.localScale = Vector3.one * pop;
                    if (k >= 1f)
                    {
                        foreach (var d in _dots) Destroy(d.gameObject);
                        _dots.Clear(); _kick.Clear();
                        _s = S.Idle; _cool = 2f;
                    }
                    break;
                }
            }
        }

        bool SteppedOn()
        {
            foreach (var c in Players())
            {
                if (c == null || c.isTrigger) continue;
                var b = c.bounds;
                Vector2 d = new Vector2(b.center.x - transform.position.x, b.center.z - transform.position.z);
                if (d.magnitude < 0.85f && Mathf.Abs(b.min.y - top) < 0.6f) return true;
            }
            return false;
        }

        void Burst()
        {
            _s = S.Burst; _t = 0f;
            _from = transform.position;
            _to = _from;
            for (int i = 0; i < 25; i++)                                        // somewhere clear on the same platform
            {
                var p = new Vector3(Random.Range(area.xMin, area.xMax), 0, Random.Range(area.yMin, area.yMax));
                if (new Vector2(p.x - _from.x, p.z - _from.z).magnitude < 3f) continue;
                _placed.Remove(_from);
                if (!Clear(p, top, 1.4f)) { _placed.Add(_from); continue; }
                _to = new Vector3(p.x, top, p.z);
                _placed.Add(_to);
                break;
            }
            if (_dotA == null) _dotA = Glow(new Color(1.6f, 2.2f, 3.2f));     // peri, glowing (not ??=: see LevelLightBeams)
            if (_dotB == null) _dotB = Glow(new Color(3.2f, 2.6f, 1.2f));     // butter, glowing
            var mesh = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            for (int i = 0; i < 16; i++)
            {
                var d = new GameObject("RugDot");
                d.transform.SetParent(_root.transform, true);
                d.transform.position = _from;
                d.transform.localScale = Vector3.one * Random.Range(0.08f, 0.15f);
                d.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = d.AddComponent<MeshRenderer>();
                r.sharedMaterial = i % 3 == 0 ? _dotB : _dotA;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _dots.Add(d.transform);
                float a = i / 16f * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                _kick.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Random.Range(0.6f, 1.2f));
            }
            try { Pipeline.Sfx.Play(Pipeline.Sfx.Cue.Snap, 0.5f); } catch { }
        }
    }

    // ------------------------------------------------------------------ operated parts
    static int SwapParts()
    {
        int n = 0;
        var bed = MeshOf("Kit_CatBed");
        var beds = new List<Mesh>();
        foreach (var b in new[] { "Kit_CatBed", "Kit_CatBed_Donut", "Kit_CatBed_Box", "Kit_CatBed_Basket", "Kit_CatBed_Pillow" })
        { var m = MeshOf(b); if (m != null) beds.Add(m); }
        var tail = MeshOf("Kit_CatTail");
        var bag = MeshOf("Kit_FoodBag");
        if (bed != null)
            foreach (var g in Object.FindObjectsByType<Pipeline.Grabbable>(FindObjectsSortMode.None))
            {
                var r = g.GetComponent<MeshRenderer>();
                var mf = g.GetComponent<MeshFilter>();
                if (r == null || mf == null || mf.sharedMesh == null || !mf.sharedMesh.name.StartsWith("Cube")) continue;
                var s = g.transform.lossyScale;
                bool flat = s.y <= 0.6f && s.x >= 2f && s.z >= 2f;
                if (flat || !RestsOnSet(r))
                {
                    // anything that floats or fills a gap is a cat bed: flat ones get one of the five beds,
                    // taller blocks the cardboard box (a box stays a box when stretched)
                    bool tall = s.y / Mathf.Max(0.01f, Mathf.Min(s.x, s.z)) > 0.4f;
                    Skin(r, tall && beds.Count > 2 ? beds[2] : beds[Pick(g.name, beds.Count)], null); n++;
                }
                else if (bag != null && !g.name.Contains("Slider") && Mathf.Max(s.x, s.z) <= 2.2f)
                { Skin(r, bag, null); n++; }                                                     // small blocks on the floor: cat food bags
            }
        if (tail != null)
            foreach (var rot in Object.FindObjectsByType<Pipeline.Rotatable>(FindObjectsSortMode.None))
            {
                string name = rot.name;
                if (!(name.Contains("Bridge") || name.Contains("Tail") || name.Contains("Whip"))) continue;
                var slab = rot.transform.Find("Slab");
                var r = slab != null ? slab.GetComponent<MeshRenderer>() : null;
                if (r == null) continue;
                var joint = rot.transform.Find("Joint");
                Skin(r, tail, joint != null ? joint.GetComponent<Renderer>() : null); n++;
            }
        return n;
    }

    // ------------------------------------------------------------------ TongLin's sketched props (2026-12-14)
    static Material _propMat;

    static int SwapSketchedProps()
    {
        var tex = Resources.Load<Texture2D>("Textures/Kit_Props");
        if (tex == null) { Debug.LogWarning("KitSkin: Textures/Kit_Props missing (run Blender/make_props.py)"); return 0; }
        _propMat = new Material(_mat) { name = "Kit_Props" };
        _propMat.SetTexture("_BaseMap", tex);
        _propMat.SetTexture("_EmissionMap", tex);
        var kitMat = _mat;
        _mat = _propMat;                       // Piece() and Skin() paint with _mat
        int n = 0;
        try { n = MeowBoxes() + Bones() + Plates() + Stages() + Controls(); }
        finally { _mat = kitMat; }
        return n;
    }

    // a holder that K switches with the kit (Show() toggles every "KitProp"), on the camera's see-through list
    static Transform PropHolder(Transform parent)
    {
        var h = new GameObject("KitProp").transform;
        h.SetParent(parent, false);
        h.gameObject.AddComponent<Pipeline.Decor>();
        return h;
    }

    // renderers drawn by Jerry's code that one of our pieces stands in for, plus their ink outlines
    static Renderer[] WithInk(params Renderer[] rs)
    {
        var all = new List<Renderer>();
        foreach (var r in rs) if (r != null) all.Add(r);
        foreach (var ink in Object.FindObjectsByType<Pipeline.InkOutline>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (all.Contains(ink.source) && ink.TryGetComponent<Renderer>(out var ir)) all.Add(ir);
        return all.ToArray();
    }

    // the new piece copies the selection glow and operator tint of src, and hides the listed renderers
    static void Follow(GameObject piece, Renderer src, Renderer[] hide)
    {
        var m = piece.AddComponent<Mirror>();
        m.src = src; m.hidden = hide;
        var ink = piece.transform.Find("Ink");
        m.ink = ink != null ? ink.GetComponent<Renderer>() : null;
        m.selfLight = SceneManager.GetActiveScene().name.Contains("Lighting") ? 0.07f : 0.12f;
    }

    // --- the "Meow" box: Polly's scale boxes and extrude columns
    static int MeowBoxes()
    {
        var body = MeshOf("Kit_MeowBox_Body");
        var tape = MeshOf("Kit_MeowBox_Tape");
        var meow = MeshOf("Kit_MeowBox_Meow");
        var paw = MeshOf("Kit_MeowBox_Paw");
        var cat = MeshOf("Kit_MeowBox_Cat");
        if (body == null || tape == null) return 0;
        int n = 0;
        foreach (var s in Object.FindObjectsByType<Pipeline.Selectable>(FindObjectsSortMode.None))
        {
            if (!(s is Pipeline.Scalable || s is Pipeline.Extrudable)) continue;
            var r = s.GetComponent<MeshRenderer>();
            var mf = s.GetComponent<MeshFilter>();
            if (r == null || mf == null || mf.sharedMesh == null || !mf.sharedMesh.name.StartsWith("Cube")) continue;
            Skin(r, body, null);
            var kv = r.transform.Find("KitVisual");
            if (kv == null || kv.GetComponent<MeowBox>() != null) continue;
            var box = kv.gameObject.AddComponent<MeowBox>();
            box.tape = Piece(tape, Vector3.zero, Quaternion.identity, Vector3.one, kv, ink: false).transform;
            var decals = new List<Transform>();
            foreach (int side in new[] { 1, -1 })
            {
                if (meow != null) decals.Add(Piece(meow, Vector3.zero, Quaternion.identity, Vector3.one, kv, ink: false).transform);
                if (paw != null) decals.Add(Piece(paw, Vector3.zero, Quaternion.identity, Vector3.one, kv, ink: false).transform);
                if (cat != null) decals.Add(Piece(cat, Vector3.zero, Quaternion.identity, Vector3.one, kv, ink: false).transform);
            }
            box.decals = decals.ToArray();
            box.perSide = decals.Count / 2;
            n++;
        }
        return n;
    }

    // keeps the tape 0.32 m wide and the lettering, paw print and cat face at a fixed size on both
    // side faces (Unity +X and -X) however the box is scaled or extruded
    class MeowBox : MonoBehaviour
    {
        public Transform tape;
        public Transform[] decals;
        public int perSide;
        MeshRenderer _self;
        Renderer[] _mine;

        void LateUpdate()
        {
            _self ??= GetComponent<MeshRenderer>();
            if (_mine == null)
            {
                var list = new List<Renderer>();
                if (tape != null) list.Add(tape.GetComponent<Renderer>());
                foreach (var d in decals) list.Add(d.GetComponent<Renderer>());
                _mine = list.ToArray();
            }
            foreach (var r in _mine) r.enabled = _self.enabled;      // Mirror decides (hidden, ghost, kit off)
            if (!_self.enabled) return;
            Vector3 S = transform.lossyScale;
            if (S.x < 0.01f || S.y < 0.01f || S.z < 0.01f) return;
            if (tape != null) tape.localScale = new Vector3(Mathf.Min(1f, 0.32f / S.x), 1f, 1f);
            float m = Mathf.Min(S.y, S.z);                          // the side face is S.z wide, S.y tall
            for (int i = 0; i < decals.Length; i++)
            {
                int side = i < perSide ? 1 : -1;                   // +X face first, then -X
                string kind = decals[i].name;
                float w; Vector2 at;                               // world width; (right, up) in face fractions of m
                if (kind.EndsWith("Meow")) { w = 0.39f * m; at = new Vector2(0f, 0f); }
                else if (kind.EndsWith("Paw")) { w = 0.17f * m; at = new Vector2(0.5f * S.z - 0.2f * m, 0.5f * S.y - 0.16f * m); }
                else { w = 0.17f * m; at = new Vector2(-0.5f * S.z + 0.2f * m, -0.5f * S.y + 0.15f * m); }
                // the viewer facing the +X face has +Z on their right; facing -X, -Z
                decals[i].localPosition = new Vector3(side * (0.5f + 0.012f / S.x), at.y / S.y, side * at.x / S.z);
                decals[i].localRotation = Quaternion.Euler(0f, -90f * side, 0f);
                decals[i].localScale = new Vector3(w / S.z, w / S.y, w / S.x);   // decal x lies along the box's z
            }
        }
    }

    // --- Rick's bones: a tapered cone (head at the pivot) with joint balls; the spine in four vertebrae
    static int Bones()
    {
        var cone = MeshOf("Kit_Bone_Cone");
        var spine = MeshOf("Kit_Bone_Spine");
        var ball = MeshOf("Kit_Bone_Ball");
        if (cone == null || ball == null) return 0;
        int n = 0;
        foreach (var rot in Object.FindObjectsByType<Pipeline.Rotatable>(FindObjectsSortMode.None))
        {
            string name = rot.name;
            if (name.Contains("Bridge") || name.Contains("Tail") || name.Contains("Whip")) continue;   // cat tails
            var slab = rot.transform.Find("Slab");
            var joint = rot.transform.Find("Joint");
            var r = slab != null ? slab.GetComponent<MeshRenderer>() : null;
            if (r == null || joint == null) continue;
            bool isSpine = name.Contains("Spine") && spine != null;
            Skin(r, isSpine ? spine : cone, joint.GetComponent<Renderer>());
            float length = slab.localScale.z;
            float y = slab.localPosition.y;                         // the slab's middle (its top is the pivot)
            var holder = PropHolder(rot.transform);
            var stops = isSpine ? new[] { 0f, 0.25f, 0.5f, 0.75f, 1f } : new[] { 0f, 1f };
            foreach (float f in stops)
            {
                float size = f == 0f ? 0.9f : f == 1f ? 0.7f : 0.6f;   // head, tip, vertebra joints
                var b = Piece(ball, new Vector3(0, f == 0f ? 0f : y, length * f), Quaternion.identity, Vector3.one * size, holder);
                Follow(b, r, new Renderer[0]);
            }
            n++;
        }
        return n;
    }

    // --- Polly's weight plates: an orange pad with a blue cross and pink corners, and a pink dot that
    // floats above it and drops onto the pad while it is pressed
    static int Plates()
    {
        var pad = MeshOf("Kit_Plate_Pad");
        var dot = MeshOf("Kit_Plate_Dot");
        if (pad == null || dot == null) return 0;
        int n = 0;
        foreach (var wp in Object.FindObjectsByType<Pipeline.WeightPlate>(FindObjectsSortMode.None))
        {
            if (wp.plate == null || wp.transform.Find("KitProp") != null) continue;
            var holder = PropHolder(wp.transform);
            var look = holder.gameObject.AddComponent<PlateLook>();
            look.plate = wp;
            look.hidden = WithInk(wp.plate);
            look.pad = Piece(pad, Vector3.zero, Quaternion.identity, Vector3.one, holder).transform;
            look.dot = Piece(dot, new Vector3(0, 1.6f, 0), Quaternion.identity, Vector3.one, holder).transform;
            n++;
        }
        return n;
    }

    class PlateLook : MonoBehaviour
    {
        public Pipeline.WeightPlate plate;
        public Transform pad, dot;
        public Renderer[] hidden;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock _mpb;
        float _press;

        void OnDisable() { foreach (var h in hidden) if (h != null) h.forceRenderingOff = false; }

        void LateUpdate()
        {
            foreach (var h in hidden) if (h != null) h.forceRenderingOff = KitSkin.Enabled;
            if (plate == null) return;
            _press = Mathf.MoveTowards(_press, plate.Pressed ? 1f : 0f, Time.deltaTime * 6f);
            pad.localPosition = Vector3.down * 0.05f * _press;
            float bob = Mathf.Sin(Time.time * 2.2f) * 0.12f * (1f - _press);
            dot.localPosition = new Vector3(0, Mathf.Lerp(1.6f, 0.3f, _press) + bob, 0);
            float s = 1f + 0.15f * _press;
            dot.localScale = new Vector3(s, 1f - 0.2f * _press, s);
            _mpb ??= new MaterialPropertyBlock();
            _mpb.SetColor(Emission, Color.white * (0.12f + 0.45f * _press));   // glows while pressed
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial == _propMat) r.SetPropertyBlock(_mpb);
        }
    }

    // --- the publish stage: Jerry's pad stays (it lights up when the shot is ready); his three frame bars
    // become a frame of bones with joint balls, with a row of sharpened pencils behind it
    static int Stages()
    {
        var stage = MeshOf("Kit_Publish_Stage");
        if (stage == null) return 0;
        int n = 0;
        foreach (var pp in Object.FindObjectsByType<Pipeline.PublishPad>(FindObjectsSortMode.None))
        {
            if (pp.transform.Find("KitProp") != null) continue;
            var frame = new List<Renderer>();
            foreach (var bar in new[] { "FrameL", "FrameR", "FrameTop" })
            {
                var t = pp.transform.Find(bar);
                if (t != null && t.TryGetComponent<Renderer>(out var br)) frame.Add(br);
            }
            var holder = PropHolder(pp.transform);
            Piece(stage, Vector3.zero, Quaternion.identity, Vector3.one, holder);
            holder.gameObject.AddComponent<HideWhileKit>().hidden = WithInk(frame.ToArray());
            n++;
        }
        return n;
    }

    class HideWhileKit : MonoBehaviour
    {
        public Renderer[] hidden;
        void LateUpdate() { foreach (var h in hidden) if (h != null) h.forceRenderingOff = KitSkin.Enabled; }
        void OnDisable() { foreach (var h in hidden) if (h != null) h.forceRenderingOff = false; }
    }

    // --- rig controls (tail, whip, pendant, clip dials): Blender's rotate gizmo on a navy post
    static int Controls()
    {
        var gizmo = MeshOf("Kit_Control_Gizmo");
        var post = MeshOf("Kit_Control_Post");
        if (gizmo == null) return 0;
        var posts = new List<MeshRenderer>();
        foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if (mr.name == "Post") posts.Add(mr);
        int n = 0;
        foreach (var rot in Object.FindObjectsByType<Pipeline.Rotatable>(FindObjectsSortMode.None))
        {
            var ring = rot.transform.Find("Ring");
            var pointer = rot.transform.Find("Pointer");
            if (ring == null || pointer == null || rot.transform.Find("KitProp") != null) continue;
            var ringR = ring.GetComponent<Renderer>();
            var holder = PropHolder(rot.transform);
            var g = Piece(gizmo, Vector3.zero, Quaternion.identity, Vector3.one, holder, ink: false);   // thin rings: no hull
            Follow(g, ringR, WithInk(ringR, pointer.GetComponent<Renderer>()));
            // Kit.Control puts the post in the set, 0.6 m under the ring's centre
            Vector3 floor = rot.transform.position - Vector3.up * 1.1f;
            foreach (var pr in posts)
            {
                if (post == null || Vector3.Distance(pr.transform.position, floor + Vector3.up * 0.5f) > 0.15f) continue;
                var ph = PropHolder(pr.transform.parent != null ? pr.transform.parent : _root.transform);
                Piece(post, floor, Quaternion.identity, Vector3.one, null).transform.SetParent(ph, true);
                ph.gameObject.AddComponent<HideWhileKit>().hidden = WithInk(pr);
                break;
            }
            n++;
        }
        return n;
    }

    // true if the block sits on something solid at the start (checked just under its bottom face)
    static bool RestsOnSet(MeshRenderer r)
    {
        var b = r.bounds;
        var from = new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);
        foreach (var hit in Physics.RaycastAll(from, Vector3.down, 0.25f, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(r.transform) && !r.transform.IsChildOf(hit.collider.transform)) return true;
        return false;
    }

    // which bed goes where (index into the beds list: 0 round, 1 donut, 2 box, 3 basket, 4 pillow);
    // Lift and Hoist ride up and down, so they are baskets. Anything else: picked from its name.
    static readonly Dictionary<string, int> BedFor = new Dictionary<string, int>
    {
        { "Ferry", 0 }, { "Carrier", 0 }, { "Lift", 3 }, { "Hoist", 3 },
        { "Paw", 1 }, { "PawA", 4 }, { "PawB", 2 }, { "Stride", 1 },
    };

    // stable across runs (string.GetHashCode is not)
    static int Pick(string name, int count)
    {
        if (BedFor.TryGetValue(name, out int i) && i < count) return i;
        int h = 0;
        foreach (char c in name) h = h * 31 + c;
        return (h & 0x7fffffff) % Mathf.Max(1, count);
    }

    static void Skin(MeshRenderer src, Mesh mesh, Renderer alsoHide)
    {
        if (src.transform.Find("KitVisual") != null) return;
        var go = new GameObject("KitVisual");
        go.transform.SetParent(src.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var self = go.AddComponent<MeshRenderer>();
        self.sharedMaterial = _mat;
        Outline(go, mesh);
        var hide = new List<Renderer>();
        foreach (var r in src.GetComponentsInChildren<Renderer>(true))
        {
            var ink = r.GetComponent<Pipeline.InkOutline>();
            if (r.transform == src.transform || (ink != null && ink.source == src)) hide.Add(r);   // keep e.g. the keyframe diamond
        }
        if (alsoHide != null) hide.AddRange(alsoHide.GetComponentsInChildren<Renderer>(true));
        var m = go.AddComponent<Mirror>();
        m.src = src; m.hidden = hide.ToArray(); m.ink = go.transform.Find("Ink").GetComponent<Renderer>();
        // the new mesh can be bigger than the box collider it stands in for (a cat tail curls up past its
        // bridge), so the camera's sphere-cast can miss it: put it on the see-through list as well
        go.AddComponent<Pipeline.Decor>();
        m.selfLight = SceneManager.GetActiveScene().name.Contains("Lighting") ? 0.07f : 0.12f;
    }

    // Copies what Jerry's selection code shows on the box (hover glow, operator tint, hidden/ghost)
    // onto the new mesh every frame, and hides the box while the new mesh stands in for it.
    class Mirror : MonoBehaviour
    {
        public Renderer src, ink;
        public Renderer[] hidden;
        public float selfLight;
        static readonly int Base = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MeshRenderer _self;
        MaterialPropertyBlock _in, _out;

        void LateUpdate()
        {
            _self ??= GetComponent<MeshRenderer>();
            _in ??= new MaterialPropertyBlock();
            _out ??= new MaterialPropertyBlock();
            var m = src.sharedMaterial;
            bool on = KitSkin.Enabled && src.enabled && src.gameObject.activeInHierarchy && m != null && m.renderQueue < 2900;
            _self.enabled = on;
            if (ink != null) ink.enabled = on;
            foreach (var h in hidden) if (h != null) h.forceRenderingOff = on;
            if (!on) return;
            src.GetPropertyBlock(_in);
            Color glow = _in.HasColor(Emission) ? _in.GetColor(Emission) : Color.black;
            Color tint = Color.white;
            if (_in.HasColor(Base) && m.HasProperty(Base))
            {
                Color c = _in.GetColor(Base), plain = m.GetColor(Base);
                if (Mathf.Abs(c.r - plain.r) + Mathf.Abs(c.g - plain.g) + Mathf.Abs(c.b - plain.b) > 0.02f)
                    tint = Color.Lerp(Color.white, c, 0.85f);              // the operator's orange / blue
            }
            _out.SetColor(Base, tint);
            _out.SetColor(Emission, Color.white * selfLight + glow);
            _self.SetPropertyBlock(_out);
        }
    }

    static void Show(bool on)
    {
        if (_root != null) _root.SetActive(on);
        foreach (var go in _hiddenDecor) if (go != null) go.SetActive(!on);
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == "KitProp") t.gameObject.SetActive(on);
            else if (t.name == "DressCap" && t.parent != null && t.parent.GetComponent<MeshRenderer>() != null && IsSlab(t.parent.GetComponent<MeshRenderer>()))
                t.gameObject.SetActive(!on);
        }
    }
}
