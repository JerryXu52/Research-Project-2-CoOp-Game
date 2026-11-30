using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Edit-mode preview of the cat model on the level kit's placeholder cats. Never saved (HideFlags.DontSave);
// placeholders are hidden with forceRenderingOff, which is not serialized, so the scenes stay untouched.
[InitializeOnLoad]
static class CatSkinPreview
{
    const string Name = CatSkin.Model + " (preview)";

    static CatSkinPreview()
    {
        EditorApplication.delayCall += Apply;
        EditorSceneManager.sceneOpened += (s, m) => Apply();
        EditorApplication.hierarchyChanged += () => EditorApplication.delayCall += Apply;
        EditorApplication.playModeStateChanged += st =>
        {
            if (st == PlayModeStateChange.ExitingEditMode) Remove();
            else if (st == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Apply;
        };
        AssemblyReloadEvents.beforeAssemblyReload += Remove;
    }

    [MenuItem("Tools/Characters/Refresh Cat Preview")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var prefab = Resources.Load<GameObject>(CatSkin.Model);
        if (prefab == null) return;
        bool clay = CatSkin.Blockout();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!CatSkin.IsCat(t) || t.Find(Name) != null) continue;
            SetPlaceholder(t, false);
            var m = Object.Instantiate(prefab);
            m.name = Name;
            foreach (var c in m.GetComponentsInChildren<Transform>(true)) c.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            m.transform.SetParent(t, false);
            CatSkin.Place(m.transform, t);
            if (clay) CatSkin.MakeClay(m);
        }
    }

    static void Remove()
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null || !CatSkin.IsCat(t)) continue;
            var p = t.Find(Name);
            if (p != null) Object.DestroyImmediate(p.gameObject);
            SetPlaceholder(t, true);
        }
    }

    static void SetPlaceholder(Transform cat, bool visible)
    {
        foreach (var n in CatSkin.Placeholder)
        {
            var p = cat.Find(n);
            if (p != null) foreach (var r in p.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = !visible;
        }
    }
}
