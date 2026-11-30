using UnityEditor;
using UnityEngine;

// Play-mode shortcuts to watch the publish celebration without finishing a level.
static class CelebrationMenu
{
    [MenuItem("Tools/Characters/Preview Celebration")]
    static void Preview() => Run(false);

    [MenuItem("Tools/Characters/Preview Finale Celebration")]
    static void PreviewFinale() => Run(true);

    static void Run(bool finale)
    {
        if (!Application.isPlaying) { Debug.Log("Enter Play mode first to preview the celebration."); return; }
        var c = Object.FindFirstObjectByType<Celebration>();
        if (c != null) c.StartCoroutine(c.Party(finale));
    }
}
