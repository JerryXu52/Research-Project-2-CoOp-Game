using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Coop3D
{
    /// <summary>
    /// Per-level flow and HUD: checkpoints/respawn, coins, level complete -> next scene in Build Settings.
    /// Keys: R restart level, N skip to next level (for testing).
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        public string levelTitle = "Level";
        [TextArea] public string hint;
        public float nextLevelDelay = 2f;

        public PlayerController[] Players { get; private set; }
        public int PlayerCount => Players?.Length ?? 0;
        public bool IsComplete { get; private set; }

        Vector3 _checkpointPos;
        Vector3 _checkpointRight = Vector3.right;
        int _coins, _coinTotal;
        GUIStyle _big, _small;

        void Awake()
        {
            Instance = this;
            Players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            System.Array.Sort(Players, (a, b) => a.playerIndex.CompareTo(b.playerIndex));
            Vector3 mid = Vector3.zero;
            foreach (var p in Players) mid += p.transform.position;
            _checkpointPos = PlayerCount > 0 ? mid / PlayerCount : transform.position;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.rKey.wasPressedThisFrame) LoadScene(SceneManager.GetActiveScene().buildIndex);
            if (kb.nKey.wasPressedThisFrame) LoadNext();
        }

        public void SetCheckpoint(Transform t)
        {
            _checkpointPos = t.position;
            _checkpointRight = t.right;
        }

        public void RespawnPlayer(PlayerController p)
        {
            float side = p.playerIndex == 0 ? -1f : 1f;
            p.Teleport(_checkpointPos + _checkpointRight * side + Vector3.up * 1.2f);
        }

        public void RegisterCoin() => _coinTotal++;
        public void CollectCoin() => _coins++;

        public void CompleteLevel()
        {
            if (IsComplete) return;
            IsComplete = true;
            Debug.Log($"[Coop3D] Completed '{levelTitle}' ({_coins}/{_coinTotal} coins)");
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
            _small ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Bold };
            _big.fontSize = Mathf.RoundToInt(54 * u);
            _small.fontSize = Mathf.RoundToInt(20 * u);
            _small.normal.textColor = Color.white;
            _big.normal.textColor = Color.white;

            int index = SceneManager.GetActiveScene().buildIndex + 1;
            int total = SceneManager.sceneCountInBuildSettings;
            string coins = _coinTotal > 0 ? $"   Coins {_coins}/{_coinTotal}" : "";
            Shadowed(new Rect(16 * u, 12 * u, 900 * u, 30 * u), $"Level {index}/{total}: {levelTitle}{coins}", _small);
            if (!string.IsNullOrEmpty(hint))
                Shadowed(new Rect(16 * u, 40 * u, 900 * u, 60 * u), hint, _small);
            Shadowed(new Rect(16 * u, Screen.height - 36 * u, 1400 * u, 30 * u),
                "P1: WASD + Space    P2: Arrows + Right Shift/Enter    Gamepads supported    R: restart    N: skip level", _small);

            if (IsComplete)
            {
                bool last = index >= total;
                Shadowed(new Rect(0, 0, Screen.width, Screen.height), last ? "Demo complete!" : "Level complete!", _big);
            }
        }

        static void Shadowed(Rect r, string text, GUIStyle style)
        {
            var c = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
            style.normal.textColor = c;
            GUI.Label(r, text, style);
        }
    }
}
