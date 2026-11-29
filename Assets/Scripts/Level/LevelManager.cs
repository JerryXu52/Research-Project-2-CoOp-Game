using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace OutOfFrame
{
    /// <summary>Per-level flow: R restarts, completing shows a banner then loads the next scene in Build Settings.</summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Tooltip("Seconds between completing the level and loading the next one.")]
        public float nextLevelDelay = 2f;

        public bool IsComplete { get; private set; }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) Restart();
        }

        public void Restart()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        public void CompleteLevel()
        {
            if (IsComplete) return;
            IsComplete = true;
            Debug.Log("[OutOfFrame] Level complete!");
            Invoke(nameof(LoadNext), nextLevelDelay);
        }

        void LoadNext()
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            if (next < SceneManager.sceneCountInBuildSettings) SceneManager.LoadScene(next);
            else Restart();
        }

        void OnGUI()
        {
            if (!IsComplete) return;
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(Screen.height * 0.08f),
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
            };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "Level complete!", style);
        }
    }
}
