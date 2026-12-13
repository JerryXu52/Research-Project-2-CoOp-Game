using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pipeline
{
    /// <summary>
    /// Smoke test for player builds: launch with <c>-smoke &lt;folder&gt;</c> and the game tours every
    /// scene by itself, saves a screenshot of each (plus a captured final frame and the end card), logs
    /// what it found and any errors, and quits. Use it before a showcase to check that a build really
    /// works outside the editor:
    /// <code>"MEOW-MUNCH.app/Contents/MacOS/Out of Frame" -screen-fullscreen 0 -smoke ~/Desktop/smoke</code>
    /// It does nothing without the flag. Progress is never saved during a smoke run.
    /// </summary>
    public class Smoke : MonoBehaviour
    {
        string _dir;
        int _errors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-smoke")
                {
                    if (FindFirstObjectByType<Smoke>() != null) return;
                    var go = new GameObject("Smoke");
                    DontDestroyOnLoad(go);
                    go.AddComponent<Smoke>()._dir = args[i + 1];
                    return;
                }
        }

        void Awake()
        {
            Application.logMessageReceived += Count;
            Progress.Prefix = "PipelineSmoke.";
        }

        void OnDestroy() => Application.logMessageReceived -= Count;

        void Count(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors++;
        }

        IEnumerator Start()
        {
            System.IO.Directory.CreateDirectory(_dir);
            Debug.Log($"[Smoke] writing to {_dir}");
            yield return Shot("00_title");
            for (int b = 1; b < SceneManager.sceneCountInBuildSettings; b++)
            {
                SceneManager.LoadScene(b);
                yield return new WaitForSecondsRealtime(7f); // past the title card and the room intro
                var s = Stage.Current;
                string scene = SceneManager.GetActiveScene().name;
                Debug.Log($"[Smoke] {scene}: stage={(s != null)} rooms={Room.All.Count} treats={Treat.All.Count} " +
                          $"deliverables={(s != null ? s.Deliverables.Count : 0)} kitten={(Kitten.Current != null)} errors so far={_errors}");
                yield return Shot(scene);
                var film = GameObject.Find("FilmCam");
                if (film != null && film.GetComponent<RenderCam>() is RenderCam cam)
                {
                    Session.Commercial = cam.Snapshot();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(_dir, "commercial.png"), Session.Commercial.EncodeToPNG());
                }
            }
            Session.EndingPending = true;
            SceneManager.LoadScene(0);
            yield return new WaitForSecondsRealtime(2f);
            yield return Shot("end_card");
            Debug.Log($"[Smoke] done: {_errors} error(s)");
            // Clean up the smoke run's own keys only (prefix "PipelineSmoke."); a player's save is untouched.
            Progress.ResetAll();
            Treat.ResetAll();
            Application.Quit();
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_dir, name + ".png"));
            yield return null;
            yield return null;
        }
    }
}
