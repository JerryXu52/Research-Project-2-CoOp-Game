using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Coop3D
{
    /// <summary>
    /// Per-level flow. Rooms act as checkpoints; the level ends when both players reach the goal.
    /// UI is deliberately minimal (no puzzle prompts) and styled like Blender's interface: a header
    /// whose workspace tabs are the levels, and a status bar with short info reports on the left
    /// (autosave on entering a room, "Saved" on completion) and the controls on the right.
    /// The level title fades in at the start. Keys: R restart (revert), N skip level, Tab controls.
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
        GUIStyle _big, _small, _tab;
        string _info;
        float _infoTime = -99f;
        string[] _tabs;
        static Texture2D _white;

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
            Report($"Autosave: {room.name.Replace("Room_", "")}");
        }

        /// <summary>Shows a short Blender-style info report in the status bar.</summary>
        public void Report(string message)
        {
            _info = message;
            _infoTime = Time.time;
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
            Report("Saved \"" + levelTitle + "\"");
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
            _white ??= Texture2D.whiteTexture;
            _big ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _small ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, richText = true };
            _tab ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            _big.fontSize = Mathf.RoundToInt(44 * u);
            _small.fontSize = Mathf.RoundToInt(13 * u);
            _tab.fontSize = Mathf.RoundToInt(13 * u);
            float bar = Mathf.Round(24 * u);

            // ---- header: workspace tabs = levels ----
            Fill(new Rect(0, 0, Screen.width, bar), BlenderTheme.HeaderDark);
            _tabs ??= BuildTabs();
            int current = SceneManager.GetActiveScene().buildIndex;
            float x = 10 * u;
            for (int i = 0; i < _tabs.Length; i++)
            {
                float w = (_tabs[i].Length * 7.5f + 22f) * u;
                var r = new Rect(x, 3 * u, w, bar - 3 * u);
                if (i == current) Fill(r, BlenderTheme.TabActive);
                _tab.normal.textColor = i == current ? BlenderTheme.Text : BlenderTheme.TextMuted;
                GUI.Label(r, _tabs[i], _tab);
                x += w + 2 * u;
            }

            // ---- status bar ----
            var status = new Rect(0, Screen.height - bar, Screen.width, bar);
            Fill(status, BlenderTheme.Header);
            float infoAge = Time.time - _infoTime;
            if (!string.IsNullOrEmpty(_info) && infoAge < 3.5f)
            {
                _small.normal.textColor = BlenderTheme.Text.WithAlpha(Mathf.Clamp01((3.5f - infoAge) / 0.5f));
                GUI.Label(new Rect(12 * u, status.y, Screen.width * 0.4f, bar), _info, _small);
            }

            float t = Time.timeSinceLevelLoad;
            bool tab = Keyboard.current != null && Keyboard.current.tabKey.isPressed;
            bool full = t < controlsVisibleSeconds || tab;
            string polly = Tint("Polly", BlenderTheme.PollyOrange), rick = Tint("Rick", BlenderTheme.RickBlueLight);
            string controls = full
                ? $"{polly}  WASD · Space · E      {rick}  Arrows · Right Shift · Enter      R revert · N next level"
                : $"{polly} P1   {rick} P2      hold Tab for controls";
            _small.normal.textColor = BlenderTheme.TextMuted;
            var size = _small.CalcSize(new GUIContent(controls));
            GUI.Label(new Rect(Screen.width - size.x - 12 * u, status.y, size.x, bar), controls, _small);

            // ---- level title ----
            float titleAlpha = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((4f - t) / 1f);
            if (titleAlpha > 0f) Label(new Rect(0, -Screen.height * 0.3f, Screen.width, Screen.height), levelTitle, _big, titleAlpha);
        }

        static string[] BuildTabs()
        {
            int n = SceneManager.sceneCountInBuildSettings;
            var tabs = new string[n];
            for (int i = 0; i < n; i++)
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
                int us = name.IndexOf('_');
                if (us >= 0) name = name.Substring(us + 1);
                tabs[i] = System.Text.RegularExpressions.Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ");
            }
            return tabs;
        }

        static string Tint(string text, Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}><b>{text}</b></color>";

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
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
