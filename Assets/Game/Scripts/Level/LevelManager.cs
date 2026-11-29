using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Coop3D
{
    /// <summary>
    /// Per-level flow. Rooms act as checkpoints; the level ends when both players reach the goal.
    /// UI is deliberately minimal (no puzzle prompts): the level title fades in, controls show for the
    /// first seconds or while Tab is held. Keys: R restart, N skip level.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        public string levelTitle = "Level";
        public float nextLevelDelay = 2.5f;
        public float controlsVisibleSeconds = 8f;

        public PlayerController[] Players { get; private set; }
        public int PlayerCount => Players?.Length ?? 0;
        public bool IsComplete { get; private set; }
        public Room CurrentRoom { get; private set; }

        Vector3 _spawn;
        float _completeTime;
        GUIStyle _big, _small;

        void Awake()
        {
            Instance = this;
            Players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            System.Array.Sort(Players, (a, b) => a.playerIndex.CompareTo(b.playerIndex));
            Vector3 mid = Vector3.zero;
            foreach (var p in Players) mid += p.transform.position;
            _spawn = PlayerCount > 0 ? mid / PlayerCount : transform.position;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.rKey.wasPressedThisFrame) LoadScene(SceneManager.GetActiveScene().buildIndex);
            if (kb.nKey.wasPressedThisFrame) LoadNext();
        }

        public void EnterRoom(Room room)
        {
            CurrentRoom = room;
            if (room.spawn != null) _spawn = room.spawn.position;
        }

        public void RespawnPlayer(PlayerController p)
        {
            float side = p.playerIndex == 0 ? -0.8f : 0.8f;
            p.Teleport(_spawn + Vector3.right * side + Vector3.up * (p.HalfHeight + 0.3f));
        }

        public void CompleteLevel()
        {
            if (IsComplete) return;
            IsComplete = true;
            _completeTime = Time.time;
            Debug.Log($"[Coop3D] Completed '{levelTitle}'");
            Invoke(nameof(LoadNext), nextLevelDelay);
        }

        void LoadNext()
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            LoadScene(next < SceneManager.sceneCountInBuildSettings ? next : 0);
        }

        static void LoadScene(int buildIndex)
        {
            if (buildIndex >= 0) SceneManager.LoadScene(buildIndex);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void OnGUI()
        {
            float u = Screen.height / 720f;
            _big ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _small ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft, fontStyle = FontStyle.Bold };
            _big.fontSize = Mathf.RoundToInt(48 * u);
            _small.fontSize = Mathf.RoundToInt(17 * u);

            float t = Time.timeSinceLevelLoad;
            float titleAlpha = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((4f - t) / 1f);
            if (titleAlpha > 0f) Label(new Rect(0, -Screen.height * 0.3f, Screen.width, Screen.height), levelTitle, _big, titleAlpha);

            bool showControls = t < controlsVisibleSeconds || (Keyboard.current != null && Keyboard.current.tabKey.isPressed);
            if (showControls)
            {
                float a = Mathf.Clamp01(controlsVisibleSeconds - t);
                if (Keyboard.current != null && Keyboard.current.tabKey.isPressed) a = 1f;
                Label(new Rect(16 * u, 0, Screen.width, Screen.height - 12 * u),
                    "Stone (P1): WASD, Space jump, E act      Sprout (P2): Arrows, Right Shift jump, Enter act\n" +
                    "Gamepad: South jump, West act      R restart   N skip   hold Tab for controls", _small, a);
            }

            if (IsComplete)
                Label(new Rect(0, 0, Screen.width, Screen.height), "~", _big, Mathf.Clamp01((Time.time - _completeTime) / 0.5f));
        }

        static void Label(Rect r, string text, GUIStyle style, float alpha)
        {
            style.normal.textColor = new Color(0f, 0f, 0f, 0.6f * alpha);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
            style.normal.textColor = new Color(1f, 1f, 1f, alpha);
            GUI.Label(r, text, style);
        }
    }
}
