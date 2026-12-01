using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pipeline
{
    /// <summary>
    /// Scene changes with a soft fade through the poster's plum and a spinning paw, instead of a hard
    /// cut. Survives the scene load, then fades back in and removes itself.
    /// </summary>
    public class Transition : MonoBehaviour
    {
        public static bool Busy { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Busy = false;
        public const float FadeTime = 0.45f;

        float _alpha;
        float _spin;

        public static void Load(int buildIndex)
        {
            if (Busy) return;
            var go = new GameObject("Transition");
            DontDestroyOnLoad(go);
            go.AddComponent<Transition>().StartCoroutine(go.GetComponent<Transition>().Run(buildIndex));
        }

        public static void Load(string sceneName) => Load(SceneUtility.GetBuildIndexByScenePath(sceneName));

        IEnumerator Run(int buildIndex)
        {
            Busy = true;
            for (float t = 0; t < FadeTime; t += Time.unscaledDeltaTime) { _alpha = t / FadeTime; yield return null; }
            _alpha = 1f;
            Time.timeScale = 1f;
            var op = buildIndex >= 0 ? SceneManager.LoadSceneAsync(buildIndex) : null;
            while (op != null && !op.isDone) yield return null;
            yield return null;
            for (float t = 0; t < FadeTime; t += Time.unscaledDeltaTime) { _alpha = 1f - t / FadeTime; yield return null; }
            Busy = false;
            Destroy(gameObject);
        }

        void OnGUI()
        {
            GUI.depth = -100; // above everything
            if (_alpha <= 0f) return;
            _spin += Time.unscaledDeltaTime * 240f;
            UiSkin.Fill(new Rect(0, 0, Screen.width, Screen.height), Palette.WithAlpha(Palette.PlumDeep, _alpha));
            float s = Screen.height * 0.07f;
            var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Sin(_spin * Mathf.Deg2Rad) * 18f, c);
            UiSkin.Icon(new Rect(c.x - s * 0.5f, c.y - s * 0.5f, s, s), UiSkin.Paw, Palette.WithAlpha(Palette.Coral, _alpha));
            GUI.matrix = m;
        }

        void OnDestroy() { if (Busy) Busy = false; }
    }
}
