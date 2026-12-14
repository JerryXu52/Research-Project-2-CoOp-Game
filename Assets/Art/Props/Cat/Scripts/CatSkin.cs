using UnityEngine;
using UnityEngine.SceneManagement;

// Puts Elle's cat model (Resources/CatModel) on every placeholder cat the level kit builds (Kit.Cat).
// Only the placeholder renderers are hidden; Jerry's scenes and Pipeline code stay untouched.
// In the Modeling department the cat is still a blockout, so it is shown in clay grey there.
public static class CatSkin
{
    public const string Model = "CatModel";
    public const float Scale = 1.35f;
    public static readonly string[] Placeholder = { "Body", "LegFL", "LegFR", "LegBL", "LegBR", "Head", "EarL", "EarR", "EyeL", "EyeR", "Tail" };

    public static bool IsCat(Transform t) => t.name == "Cat" && t.Find("Head") != null && t.Find("EyeL") != null && t.Find("Tail") != null;

    // Kit.Cat scales every part by the same factor; the head is 0.42 wide at scale 1.
    public static float PlaceholderScale(Transform cat)
    {
        var h = cat.Find("Head");
        return h != null ? h.localScale.x / 0.42f : 1f;
    }

    public static bool Blockout()
    {
        var st = Object.FindFirstObjectByType<Pipeline.Stage>();
        return st != null && st.department == "Modeling";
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
        var prefab = Resources.Load<GameObject>(Model);
        if (prefab == null) return;
        bool clay = Blockout();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!IsCat(t) || t.Find(Model) != null) continue;
            foreach (var n in Placeholder)
            {
                var p = t.Find(n);
                if (p != null) foreach (var r in p.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            var m = Object.Instantiate(prefab, t);
            m.name = Model;
            Place(m.transform, t);
            if (clay) MakeClay(m);
            LevelDressing.Brighten(m);
            var eyes = m.AddComponent<CatEyes>();
            eyes.source = t.Find("EyeL") != null ? t.Find("EyeL").GetComponent<Renderer>() : null;
        }
    }

    public static void Place(Transform model, Transform cat)
    {
        model.localPosition = Vector3.zero;
        model.localRotation = Quaternion.identity;
        model.localScale = Vector3.one * PlaceholderScale(cat) * Scale;
    }

    static Material _clay;
    public static void MakeClay(GameObject model)
    {
        if (_clay == null)
        {
            _clay = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "CatClay" };
            _clay.SetColor("_BaseColor", new Color(0.62f, 0.62f, 0.63f));
            _clay.SetFloat("_Smoothness", 0.1f);
        }
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name == "Outline") continue;
            // a blockout has no face details yet: keep only the big forms
            if (r.transform.parent != null && (r.transform.parent.name.StartsWith("Eye") || r.transform.parent.name == "Face" || r.transform.parent.name == "Nose")
                && r.name != "Iris") { r.enabled = false; continue; }
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) ms[i] = _clay;
            r.sharedMaterials = ms;
        }
        // an outline whose part was hidden must go too
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name != "Outline" || r.transform.parent == null) continue;
            var owner = r.transform.parent.GetComponent<Renderer>();
            if (owner != null && !owner.enabled) r.enabled = false;
        }
    }
}

// The Lighting room makes the placeholder cat's eyes glow when the shot is approved; mirror that on the model.
public class CatEyes : MonoBehaviour
{
    public Renderer source;
    Renderer[] _irises;
    MaterialPropertyBlock _b;

    void Start()
    {
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name == "Iris") list.Add(r);
        _irises = list.ToArray();
        _b = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        if (source == null) { enabled = false; return; }
        _b ??= new MaterialPropertyBlock();   // LateUpdate can run before Start when the cat is set up mid-frame
        source.GetPropertyBlock(_b);
        if (_b.isEmpty) return;
        var c = _b.GetColor("_EmissionColor");
        foreach (var r in _irises)
        {
            var mb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mb);
            mb.SetColor("_EmissionColor", c);
            r.SetPropertyBlock(mb);
        }
        enabled = false;
    }
}
