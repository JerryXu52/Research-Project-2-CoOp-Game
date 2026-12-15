using UnityEngine;
using UnityEngine.SceneManagement;
using Pipeline;

/// <summary>
/// TongLin (PLAYTEST #17): a faint beam cone in front of every stage lamp, so players can see where a
/// lamp points and how far it reaches. In the dark Lighting rooms the spot's pool alone was hard to read,
/// and in the Tower nobody could tell which ledges the work light was about to light.
///
/// - The cone is the lamp's own range and cone angle (what StageLamp.Illuminates tests), in the light's
///   colour, fading from the bulb to nothing at the far end. It turns with the lamp and shows only while
///   the lamp is on.
/// - Visual only: no collider, no shadow, and it ignores walls (the floor pool still shows real occlusion).
/// - It's on the camera's see-through list (Pipeline.Decor) and named KitProp, so K switches it off with
///   the rest of the kit.
/// </summary>
public static class LevelLightBeams
{
    public static bool Enabled = true;
    /// <summary>Opacity at the bulb (it fades to 0 at the end of the range).</summary>
    public static float Opacity = 0.16f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Apply();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Apply();

    static Material _mat;

    public static void Apply()
    {
        if (!Enabled) return;
        foreach (var lamp in Object.FindObjectsByType<StageLamp>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (lamp.GetComponent<Beam>() != null) continue;
            // not ??=: Play mode keeps statics between runs (no domain reload), and the material is destroyed when a run
            // ends; Unity's == null sees that, ??= doesn't, and a destroyed material renders magenta (PLAYTEST #17)
            if (_mat == null) _mat = new Material(Shader.Find("Sprites/Default")) { name = "LampBeam" };   // vertex colour, alpha blended, both sides
            var holder = new GameObject("KitProp");   // K switches every KitProp
            holder.transform.SetParent(lamp.transform, false);
            var go = new GameObject("Beam");
            go.transform.SetParent(holder.transform, false);
            go.transform.localPosition = Vector3.forward * 0.25f;   // from the bulb
            go.AddComponent<MeshFilter>().sharedMesh = Cone(lamp.range, lamp.coneAngle);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            holder.AddComponent<Decor>();
            var b = lamp.gameObject.AddComponent<Beam>();
            b.lamp = lamp; b.r = r;
        }
    }

    // Shows the beam only while its lamp is on (the controller sits on the lamp, which is always active).
    class Beam : MonoBehaviour
    {
        public StageLamp lamp;
        public Renderer r;

        void LateUpdate()
        {
            if (r == null || lamp == null) return;
            bool on = Enabled && lamp.Emitting && lamp.isActiveAndEnabled;
            if (r.enabled != on) r.enabled = on;
        }
    }

    // An open cone along +Z: a small ring at the bulb, widening to the cone's edge at the lamp's range.
    static Mesh Cone(float range, float coneAngle)
    {
        const int Seg = 40;
        float rEnd = Mathf.Tan(coneAngle * 0.5f * Mathf.Deg2Rad) * range;
        float[] t = { 0f, 0.35f, 1f };                 // three rings: bright core near the bulb, then the fade
        float[] a = { Opacity, Opacity * 0.55f, 0f };
        var verts = new Vector3[Seg * t.Length];
        var cols = new Color[verts.Length];
        Color light = Palette.Light;
        for (int k = 0; k < t.Length; k++)
        {
            float z = t[k] * range, rad = Mathf.Lerp(0.15f, rEnd, t[k]);
            for (int i = 0; i < Seg; i++)
            {
                float ang = i * Mathf.PI * 2f / Seg;
                verts[k * Seg + i] = new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, z);
                var c = light; c.a = a[k];
                cols[k * Seg + i] = c;
            }
        }
        var tris = new int[(t.Length - 1) * Seg * 6];
        int n = 0;
        for (int k = 0; k < t.Length - 1; k++)
            for (int i = 0; i < Seg; i++)
            {
                int i0 = k * Seg + i, i1 = k * Seg + (i + 1) % Seg, j0 = i0 + Seg, j1 = i1 + Seg;
                tris[n++] = i0; tris[n++] = j0; tris[n++] = i1;
                tris[n++] = i1; tris[n++] = j0; tris[n++] = j1;
            }
        var m = new Mesh { name = "LampBeam" };
        m.vertices = verts; m.colors = cols; m.triangles = tris;
        m.RecalculateBounds();
        return m;
    }
}
