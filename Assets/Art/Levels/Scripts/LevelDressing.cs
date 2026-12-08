using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// Colours the grey-box levels in the MEOW-MUNCH commercial palette so the parts read apart while testing:
//   the top of every clay block (where you stand) -> cream      its sides -> lavender
//   dark clay details (posts, rails, frames, lamp heads) -> plum
//   things you can operate (bright clay: grab, extrude, scale, lit tiles...) -> coral pink
// It only swaps materials at runtime (copies of Jerry's materials with a new base colour, emission kept,
// so the hover/operate glow still works) and points the Pipeline components that switch materials
// (LitSurface, FramedSurface...) at the copies. Scenes, material assets and Pipeline code stay untouched,
// and "Pipeline > Build Departments" can still regenerate the levels.
public static class LevelDressing
{
    public static bool Enabled = true;

    // base poster colours; each department tints the set towards its own accent (see Tint below)
    static readonly Color Cream = Hex("FFF0DC");
    static readonly Color Lavender = Hex("A58ED0");
    static readonly Color Plum = Hex("4A3560");

    public static Color Floor = Cream;                      // cream (tinted per department)
    public static Color Wall = Lavender;                    // lavender (tinted per department)
    public static Color Detail = Plum;                      // plum (tinted per department)
    public static readonly Color Operable = Hex("FF7A85");  // coral pink: the same everywhere, it means "you can use this"

    // One colour per department, so every level reads apart at a glance. Same values as
    // Blender/make_kit.py (DEPARTMENTS), so the set kit and the dressed grey-box match.
    public static readonly Dictionary<string, Color> Accent = new Dictionary<string, Color>
    {
        { "GettingStarted", Hex("A58ED0") },   // lavender
        { "Modeling",       Hex("A8D672") },   // sage green (Blender's Y axis; coral is kept for "you can use this")
        { "Rigging",        Hex("B7C8EE") },   // bone blue
        { "Animation",      Hex("FFD36E") },   // keyframe yellow
        { "Lighting",       Hex("FFE2B0") },   // lamp warm
        { "Rendering",      Hex("7EE0B5") },   // mint (done)
    };

    static void Tint()
    {
        Floor = Cream; Wall = Lavender; Detail = Plum;
        string scene = SceneManager.GetActiveScene().name;
        foreach (var kv in Accent)
        {
            if (!scene.Contains(kv.Key)) continue;
            Floor = Color.Lerp(Cream, kv.Value, 0.28f);
            Wall = Color.Lerp(Lavender, kv.Value, 0.50f);
            Detail = Color.Lerp(Plum, kv.Value, 0.25f);
            return;
        }
    }
    public static float SelfLight = 0.3f;

    static readonly Dictionary<Material, Material> _floor = new Dictionary<Material, Material>();
    static readonly Dictionary<Material, Material> _swap = new Dictionary<Material, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Apply();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Apply();

    static Color? TargetFor(Material m)
    {
        if (m == null) return null;
        switch (m.name.Replace(" (Instance)", ""))
        {
            case "Clay": return Wall;
            case "ClayDark": return Detail;
            case "ClayLight": return Operable;
            default: return null;
        }
    }

    static Material Copy(Material src, Color c, Dictionary<Material, Material> cache, string suffix)
    {
        if (cache.TryGetValue(src, out var m) && m != null) return m;   // scene loads unload unused copies
        m = new Material(src) { name = src.name + suffix, hideFlags = HideFlags.DontSave };
        Color old = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
        c.a = old.a;
        m.SetColor("_BaseColor", c);
        if (src.HasProperty("_EmissionColor"))
        {
            // keep at least the original self-glow; the sets are lit dimly (Blender viewport mood),
            // so a little self-light keeps the colours clear. Hover/operate glow still adds on top.
            float ratio = old.maxColorComponent > 0.001f && src.IsKeywordEnabled("_EMISSION") ? src.GetColor("_EmissionColor").maxColorComponent / old.maxColorComponent : 0f;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", c * Mathf.Max(ratio, SelfLight));
        }
        cache[src] = m;
        return m;
    }

    static Material Swap(Material src)
    {
        var c = TargetFor(src);
        return c.HasValue ? Copy(src, c.Value, _swap, " (Dressed)") : src;
    }

    // a cream lid on the face of a clay cube that points up, so walkable tops read apart from walls
    static void Cap(Renderer r, Material lid)
    {
        if (r.transform.Find("DressCap") != null) return;
        var mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.name.StartsWith("Cube")) return;
        Vector3 best = Vector3.up; float bd = -2;
        foreach (var ax in new[] { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
        {
            float d = Vector3.Dot(r.transform.TransformDirection(ax).normalized, Vector3.up);
            if (d > bd) { bd = d; best = ax; }
        }
        if (bd < 0.7f) return;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "DressCap";
        q.hideFlags = HideFlags.DontSave;
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(r.transform, false);
        q.transform.localPosition = best * 0.501f;
        q.transform.localRotation = Quaternion.FromToRotation(Vector3.back, best);
        q.transform.localScale = Vector3.one;
        var qr = q.GetComponent<MeshRenderer>();
        qr.sharedMaterial = lid;
        qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public static void Apply()
    {
        var stage = Object.FindFirstObjectByType<Pipeline.Stage>();
        if (!Enabled || stage == null) return;
        // the Lighting set must stay dark: there, only real light should make things readable
        SelfLight = stage.department == "Lighting" ? 0.07f : 0.12f;   // was 0.3: low enough that sun and shadow read (Lighting 0.04 -> 0.07: parts blended into the dark floor)
        Tint();
        _floor.Clear(); _swap.Clear();

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            var ms = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < ms.Length; i++)
            {
                var src = ms[i];
                if (src == null || src.name.EndsWith("(Dressed)") || src.name.EndsWith("(Floor)")) continue;
                if (src.name == "Clay" && r.name != "DressCap") Cap(r, Copy(src, Floor, _floor, " (Floor)"));
                Material dst = Swap(src);
                if (dst != src) { ms[i] = dst; changed = true; }
            }
            if (changed) r.sharedMaterials = ms;
        }

        // Pipeline components that switch materials themselves (lit / ghost tiles, framed / unframed...)
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb == null || mb.GetType().Namespace != "Pipeline") continue;
            foreach (var f in mb.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (f.FieldType != typeof(Material)) continue;
                var m = f.GetValue(mb) as Material;
                var d = Swap(m);
                if (d != m) f.SetValue(mb, d);
            }
        }
    }

    // Characters (and the cat) get a little self-light too, so they don't look dull next to the
    // self-lit set. Copies of their lit materials only; outlines, lines and effects are left alone.
    static readonly Dictionary<Material, Material> _bright = new Dictionary<Material, Material>();
    static readonly Dictionary<Material, float> _brightK = new Dictionary<Material, float>();
    public static float CharacterLight = 0.35f;

    public static void Brighten(GameObject model)
    {
        if (!Enabled || model == null) return;
        var stage = Object.FindFirstObjectByType<Pipeline.Stage>();
        // Lighting keeps the set dark, but Polly and Rick must stand out from it (0.08 made them blend in)
        float k = stage != null && stage.department == "Lighting" ? 0.28f : CharacterLight;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
            var ms = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < ms.Length; i++)
            {
                var src = ms[i];
                if (src == null || src.shader == null || src.shader.name != "Universal Render Pipeline/Lit" || src.name.EndsWith("(Bright)")) continue;
                if (!_bright.TryGetValue(src, out var m) || m == null || !Mathf.Approximately(_brightK[src], k))
                {
                    m = new Material(src) { name = src.name + " (Bright)", hideFlags = HideFlags.DontSave };
                    Color c = src.GetColor("_BaseColor");
                    Color e = src.IsKeywordEnabled("_EMISSION") ? src.GetColor("_EmissionColor") : Color.black;
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    m.SetColor("_EmissionColor", e + c * k);
                    _bright[src] = m; _brightK[src] = k;
                }
                ms[i] = m; changed = true;
            }
            if (changed) r.sharedMaterials = ms;
        }
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
}
