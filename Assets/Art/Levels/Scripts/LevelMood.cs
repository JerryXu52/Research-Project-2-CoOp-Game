using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// One post-processing mood per department (Isaac's point 8): a soft plum vignette that pulls the eye
// to the middle of the room, a little bloom on the glowing tools, and a light colour grade that leans
// towards the department's own colour. Runtime only, like LevelDressing / KitSkin; follows KitSkin's
// K toggle so before / after can be compared in Play. Also tunes the sun / ambient so shadows read.
public static class LevelMood
{
    struct Mood
    {
        public string key;
        public float vignette, bloom, contrast, saturation, exposure, tint;
    }

    static readonly Mood[] Moods =
    {
        new Mood { key = "GettingStarted", vignette = 0.30f, bloom = 0.35f, contrast = 10, saturation = 6,  exposure = 0.00f, tint = 0.05f },
        new Mood { key = "Modeling",       vignette = 0.30f, bloom = 0.35f, contrast = 12, saturation = 8,  exposure = 0.00f, tint = 0.06f },
        new Mood { key = "Rigging",        vignette = 0.32f, bloom = 0.30f, contrast = 12, saturation = 4,  exposure = 0.00f, tint = 0.06f },
        new Mood { key = "Animation",      vignette = 0.30f, bloom = 0.40f, contrast = 10, saturation = 10, exposure = 0.05f, tint = 0.06f },
        // Lighting: dark is the theme, but players and parts must still read (Jerry's playtest note):
        // a lighter vignette (was 0.45) and a touch of exposure (was 0) lift the mid-tones without washing out the lamps
        new Mood { key = "Lighting",       vignette = 0.30f, bloom = 0.90f, contrast = 18, saturation = 8,  exposure = 0.25f, tint = 0.04f },
        new Mood { key = "Rendering",      vignette = 0.30f, bloom = 0.45f, contrast = 14, saturation = 8,  exposure = 0.05f, tint = 0.06f },
    };

    static Volume _volume;
    static Light _sun;
    struct LightState { public Color ambient; public float intensity, strength; }
    static LightState _orig, _lit;
    static bool _shown, _addedSun, _dark;

    static void SetLight(bool on)
    {
        _shown = on;
        var s = on ? _lit : _orig;
        RenderSettings.ambientLight = s.ambient;
        LevelBackdrop.SetCalm(on);
        // distance fog in the sky colour: the poster far below melts back, the platforms stay crisp
        RenderSettings.fog = on;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = _dark ? new Color(0.08f, 0.06f, 0.1f) : LevelBackdrop.Sky;
        // in Lighting the fog is near-black, so start it further out: it was dimming the rooms the players stand in
        RenderSettings.fogStartDistance = _dark ? 40f : 24f;
        RenderSettings.fogEndDistance = _dark ? 100f : 75f;
        if (_sun != null)
        {
            _sun.intensity = s.intensity;
            _sun.shadowStrength = s.strength;
            _sun.shadows = s.intensity > 0f ? LightShadows.Soft : LightShadows.None;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Apply();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Apply();

    static void Apply()
    {
        if (Object.FindFirstObjectByType<Pipeline.Stage>() == null) return;
        string scene = SceneManager.GetActiveScene().name;
        Mood? found = null;
        foreach (var m in Moods) if (scene.Contains(m.key)) found = m;
        if (found == null) return;
        var mood = found.Value;
        Color accent = LevelDressing.Accent.TryGetValue(mood.key, out var a) ? a : Color.white;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var v = profile.Add<Vignette>(true);
        v.intensity.Override(mood.vignette);
        v.smoothness.Override(0.45f);
        v.color.Override(new Color32(0x21, 0x16, 0x2E, 255));      // ink plum, not black

        var b = profile.Add<Bloom>(true);
        b.threshold.Override(1.3f);                                // only the glowing tools, not the cream floors
        b.intensity.Override(mood.bloom * 0.35f);
        b.scatter.Override(0.5f);
        b.tint.Override(Color.Lerp(Color.white, accent, 0.3f));

        var c = profile.Add<ColorAdjustments>(true);
        c.contrast.Override(mood.contrast);
        c.saturation.Override(mood.saturation);
        c.postExposure.Override(mood.exposure);
        c.colorFilter.Override(Color.Lerp(Color.white, accent, mood.tint));

        var go = new GameObject("LevelMood");
        _volume = go.AddComponent<Volume>();
        _volume.isGlobal = true;
        _volume.priority = 10;
        _volume.sharedProfile = profile;
        go.AddComponent<Follow>();

        // Make light and shadow readable: less self-glow (LevelDressing / KitSkin) and ambient, and a real sun.
        _dark = mood.key == "Lighting";
        _sun = null;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { _sun = l; break; }
        _orig = new LightState { ambient = RenderSettings.ambientLight };
        if (mood.key != "Lighting")
        {
            // The project began from the 2D template, so most department scenes have no 3D sun at all:
            // everything was lit by flat ambient + self-light, which is why nothing cast a shadow.
            // Add a sun (only while the kit is shown) so tops read bright, sides darker, and parts and
            // characters drop shadows on the floor.
            if (_sun == null)
            {
                var sunGo = new GameObject("KitSun");
                _sun = sunGo.AddComponent<Light>();
                _sun.type = LightType.Directional;
                _sun.transform.rotation = Quaternion.Euler(58f, -35f, 0f);   // same angle Kit.cs uses
                _sun.color = new Color32(0xFF, 0xF6, 0xEC, 255);
                _sun.intensity = 0f;
                _addedSun = true;
            }
            else _addedSun = false;
            _orig.intensity = _addedSun ? 0f : _sun.intensity;
            _orig.strength = _sun.shadowStrength;
            _lit = new LightState { ambient = RenderSettings.ambientLight * 0.75f, intensity = _addedSun ? 0.65f : _sun.intensity, strength = 0.9f };
        }
        else
        {
            if (_sun != null) { _orig.intensity = _sun.intensity; _orig.strength = _sun.shadowStrength; }
            _lit = _orig;   // Lighting keeps its own dark setup (its puzzles depend on it)
        }
        SetLight(true);

        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var data)) data.renderPostProcessing = true;
            else cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
    }

    class Follow : MonoBehaviour
    {
        void Update()
        {
            if (_volume != null) _volume.weight = KitSkin.Enabled ? 1f : 0f;
            if (_shown != KitSkin.Enabled) SetLight(KitSkin.Enabled);
        }
    }
}
