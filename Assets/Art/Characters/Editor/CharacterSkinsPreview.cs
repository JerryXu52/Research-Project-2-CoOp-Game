using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Edit-mode preview of Elle's models on the game's avatars. Never saved into the scene (HideFlags.DontSave);
// placeholders are hidden with forceRenderingOff, which is not serialized, so Jerry's scenes stay untouched.
[InitializeOnLoad]
static class CharacterSkinsPreview
{
    const string Suffix = " (preview)";

    static CharacterSkinsPreview()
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

    [MenuItem("Tools/Characters/Refresh Model Preview")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var a in Object.FindObjectsByType<Pipeline.Avatar>(FindObjectsSortMode.None))
        {
            var skin = CharacterSkins.For(a.artist);
            if (skin == null || a.transform.Find(skin.model + Suffix) != null) continue;
            var prefab = Resources.Load<GameObject>(skin.model);
            if (prefab == null) continue;
            SetPlaceholder(a.transform, skin, false);
            var m = Object.Instantiate(prefab);
            m.name = skin.model + Suffix;
            foreach (var t in m.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            m.transform.SetParent(a.transform, false);
            m.transform.localPosition = new Vector3(0, CharacterSkins.Feet(a), 0);
            m.transform.localRotation = Quaternion.identity;
            m.transform.localScale = Vector3.one * skin.scale;
        }
    }

    static void Remove()
    {
        foreach (var a in Object.FindObjectsByType<Pipeline.Avatar>(FindObjectsSortMode.None))
        {
            var skin = CharacterSkins.For(a.artist);
            if (skin == null) continue;
            var p = a.transform.Find(skin.model + Suffix);
            if (p != null) Object.DestroyImmediate(p.gameObject);
            SetPlaceholder(a.transform, skin, true);
        }
    }

    static void SetPlaceholder(Transform avatar, CharacterSkins.Skin skin, bool visible)
    {
        foreach (var n in skin.placeholder)
        {
            var t = avatar.Find(n);
            if (t != null) foreach (var r in t.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = !visible;
        }
    }
}
