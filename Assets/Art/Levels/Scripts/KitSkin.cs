using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Dresses the grey-box levels with the Blender set kit (Blender/make_kit.py -> Assets/Art/Kit/Resources):
//   - every walkable clay slab gets a top of 2 x 2 floor tiles (thin grout lines between them),
//     a stepped edge along each side and a corner piece at each corner;
//   - Jerry's floating decor props are swapped for this department's Blender props
//     (gizmo, 3D cursor, bones, keyframes, lamps, camera frustum...);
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
    const float Gap = 0.06f;     // grout between floor tiles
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
    static Material _mat, _ink, _shade;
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
        _root = new GameObject("KitSkin");

        var tex = Resources.Load<Texture2D>("Textures/Kit_" + dept);
        _mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Kit_" + dept };
        _mat.SetTexture("_BaseMap", tex);
        _mat.SetColor("_BaseColor", Color.white);
        _mat.SetFloat("_Smoothness", 0.1f);
        _mat.EnableKeyword("_EMISSION");
        _mat.SetTexture("_EmissionMap", tex);
        _mat.SetColor("_EmissionColor", Color.white * (dept == "Lighting" ? 0.04f : 0.12f)); // same self-light as LevelDressing
        _ink = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "KitInk" };
        _ink.SetColor("_BaseColor", new Color32(0x21, 0x16, 0x2E, 255));
        _ink.SetFloat("_Cull", 1f); // front faces culled: inside-out hull

        _shade = new Material(Shader.Find("Sprites/Default")) { name = "KitSideShade" };   // vertex colour, alpha blended
        var floor = MeshOf("Kit_Floor_2x2");
        var edge = MeshOf("Kit_Floor_Edge_2");
        var corner = MeshOf("Kit_Floor_Corner");
        int slabs = 0, tiles = 0;
        if (floor != null && edge != null && corner != null)
        {
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!IsSlab(r)) continue;
                tiles += Dress(r.bounds, floor, edge, corner);
                var cap = r.transform.Find("DressCap");
                if (cap != null) cap.gameObject.SetActive(false);   // the grout shows the slab's own colour
                slabs++;
            }
        }
        // keep the halftone dots on top of the new tiles
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "FloorPrint") t.position += Vector3.up * 0.03f;

        int props = SwapDecor(dept);
        int parts = SwapParts();
        Show(Enabled);
        Debug.Log($"KitSkin {dept}: {slabs} slabs, {tiles} pieces, {props} props, {parts} parts");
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
            Piece(floor, p, Quaternion.identity, new Vector3((tw - Gap) / 2f, 1f, (td - Gap) / 2f));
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
        go.transform.SetParent(_root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r2 = go.AddComponent<MeshRenderer>();
        r2.sharedMaterial = _shade;
        r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static GameObject Piece(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent = null)
    {
        var go = new GameObject(mesh.name);
        go.transform.SetParent(parent != null ? parent : _root.transform, false);
        if (parent == null) { go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = scale; }
        else { go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale; }
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = _mat;
        Outline(go, mesh);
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

    static float Grow(float size) => Mathf.Abs(size) < 1e-4f ? 1f : 1f + 2f * Ink / Mathf.Abs(size);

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
        m.selfLight = SceneManager.GetActiveScene().name.Contains("Lighting") ? 0.04f : 0.12f;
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
