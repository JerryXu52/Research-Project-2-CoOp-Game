using UnityEngine;
using UnityEngine.SceneManagement;

// Puts Elle's character models (Resources/PollyModel, Resources/RickModel) on the game's avatars at runtime.
// Colliders, physics and controls are untouched; only the placeholder props are hidden.
// No scene or Pipeline code is modified, so "Pipeline > Build Departments" can regenerate levels freely.
public static class CharacterSkins
{
    public class Skin
    {
        public Pipeline.Artist artist; public string model; public float scale; public string[] placeholder; public System.Type motion;
    }

    public static readonly Skin[] All =
    {
        new Skin { artist = Pipeline.Artist.Polly, model = "PollyModel", scale = 0.9f,  placeholder = new[] { "Body", "Head", "PhoneL", "PhoneR", "Visor" }, motion = typeof(PollyAnimator) },
        new Skin { artist = Pipeline.Artist.Rick,  model = "RickModel",  scale = 0.96f, placeholder = new[] { "Spine", "Skull", "LegL", "LegR", "Arms", "Control" }, motion = typeof(RickAnimator) },
    };

    public static Skin For(Pipeline.Artist a) { foreach (var s in All) if (s.artist == a) return s; return null; }

    public static float Feet(Pipeline.Avatar a)
    {
        var col = a.GetComponent<CapsuleCollider>();
        return col != null ? col.center.y - col.height * 0.5f : -0.6f;
    }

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
        foreach (var a in Object.FindObjectsByType<Pipeline.Avatar>(FindObjectsSortMode.None))
        {
            var skin = For(a.artist);
            if (skin == null || a.transform.Find(skin.model) != null) continue;
            var prefab = Resources.Load<GameObject>(skin.model);
            if (prefab == null) continue;
            foreach (var n in skin.placeholder)
            {
                var t = a.transform.Find(n);
                if (t != null) foreach (var r in t.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            var model = Object.Instantiate(prefab, a.transform);
            model.name = skin.model;
            model.transform.localPosition = new Vector3(0, Feet(a), 0);
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * skin.scale;
            if (skin.motion != null) model.AddComponent(skin.motion);
            LevelDressing.Brighten(model);
        }
    }
}
