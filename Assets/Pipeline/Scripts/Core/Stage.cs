using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Pipeline
{
    /// <summary>
    /// One department of the pipeline (one level). Owns the deadline, the deliverable, autosaves and
    /// undo, and the hand-off to the next department.
    ///
    /// Deadline: every department has a time budget. If it runs out, Blender closes without saving,
    /// the file is lost and the department starts over from its beginning.
    /// Undo (Ctrl+Z / Backspace / pad View): restores every unfinished object to the last autosave
    /// and puts both artists back at the room's start, so a puzzle can never get stuck.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class Stage : MonoBehaviour
    {
        public static Stage Current { get; private set; }

        [Header("Department")]
        public int index;
        public string department = "Modeling";
        public string deliverable = "Cat blockout";
        public string clockFrom = "23:47";
        public string clockTo = "01:30";
        [Tooltip("Seconds of play before the deadline hits.")]
        public float deadline = 600f;
        public Op pollyTools;
        public Op rickTools;

        public Avatar[] Avatars { get; private set; }
        public Room CurrentRoom { get; private set; }
        public List<IDeliverable> Deliverables { get; private set; }
        public bool DeliverableDone => Deliverables.Count > 0 && Deliverables.All(d => d.Done);
        public int DoneCount => Deliverables.Count(d => d.Done);
        public bool HasDeadline => deadline > 0f;
        public float Remaining => HasDeadline ? Mathf.Max(0f, deadline - _elapsed) : float.PositiveInfinity;
        public bool Published { get; private set; }
        public bool Failed { get; private set; }
        public string Message { get; private set; }
        public float MessageTime { get; private set; } = -99f;

        float _elapsed;
        Dictionary<Selectable, object> _save = new Dictionary<Selectable, object>();

        void Awake()
        {
            Current = this;
            Avatars = FindObjectsByType<Avatar>(FindObjectsSortMode.None).OrderBy(a => a.slot).ToArray();
            foreach (var a in Avatars)
            {
                var belt = a.GetComponent<ToolBelt>();
                if (belt != null) belt.tools = a.artist == Artist.Polly ? pollyTools : rickTools;
            }
            if (Avatars.Length == 2) { Avatars[0].partner = Avatars[1]; Avatars[1].partner = Avatars[0]; }
            Deliverables = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IDeliverable>()
                .OrderBy(d => ((MonoBehaviour)d).transform.position.z).ToList();
        }

        void Start() => Autosave(Room.At(Midpoint()));

        void OnDestroy() { if (Current == this) Current = null; }

        public Vector3 Midpoint()
        {
            Vector3 m = Vector3.zero;
            foreach (var a in Avatars) m += a.transform.position;
            return Avatars.Length > 0 ? m / Avatars.Length : transform.position;
        }

        void Update()
        {
            if (!Published && !Failed)
            {
                _elapsed += Time.deltaTime;
                if (HasDeadline && _elapsed >= deadline) Fail();
            }

            // Autosave when both artists have moved on to a later room.
            Room a = Avatars.Length > 0 ? Room.At(Avatars[0].transform.position) : null;
            Room b = Avatars.Length > 1 ? Room.At(Avatars[1].transform.position) : a;
            if (a != null && a == b && (CurrentRoom == null || a.order > CurrentRoom.order)) Autosave(a);

            var kb = Keyboard.current;
            bool undo = kb != null && ((kb.zKey.wasPressedThisFrame && (kb.leftCtrlKey.isPressed || kb.leftCommandKey.isPressed))
                                       || kb.backspaceKey.wasPressedThisFrame);
            foreach (var pad in Gamepad.all) undo |= pad.selectButton.wasPressedThisFrame;
            if (undo) Undo();
            if (kb != null && kb.rKey.wasPressedThisFrame && !kb.leftCtrlKey.isPressed) Restart();
            if (kb != null && kb.nKey.wasPressedThisFrame && kb.leftShiftKey.isPressed) LoadNext(); // debug skip
        }

        public void Autosave(Room room)
        {
            if (room != null) CurrentRoom = room;
            _save = Selectable.All.Where(s => !s.Locked).ToDictionary(s => s, s => s.Capture());
            if (room != null && _elapsed > 0.5f) Report($"Autosave: {room.name.Replace("Room_", "")}");
        }

        public void Undo()
        {
            foreach (var a in Avatars) a.GetComponent<ToolBelt>()?.Abort();
            foreach (var kv in _save)
                if (kv.Key != null && !kv.Key.Locked) kv.Key.Restore(kv.Value);
            foreach (var a in Avatars) RevertAvatar(a, false);
            Timeline.Current?.Stop();
            Report("Undo: back to autosave");
        }

        public void RevertAvatar(Avatar a, bool report = true)
        {
            a.GetComponent<ToolBelt>()?.Abort();
            Vector3 p = CurrentRoom != null ? CurrentRoom.SpawnFor(a) : transform.position;
            a.Revert(p + Vector3.up * (a.HalfHeight + 0.05f));
            if (report) Report($"{a.artist}: reverted");
        }

        public void Report(string msg)
        {
            Message = msg;
            MessageTime = Time.time;
        }

        public void Publish()
        {
            if (Published || Failed) return;
            Published = true;
            bool last = SceneManager.GetActiveScene().buildIndex == SceneManager.sceneCountInBuildSettings - 1;
            Report(last ? "Saved MEOW-MUNCH_final.blend · delivered to the client at 08:59 · you're out!"
                        : $"Published {deliverable} to the next department");
            Invoke(nameof(LoadNext), last ? 7f : 3f);
        }

        void Fail()
        {
            Failed = true;
            foreach (var a in Avatars) a.GetComponent<ToolBelt>()?.Abort();
            Report("Deadline! Blender closed without saving. Reopening the file...");
            Invoke(nameof(Restart), 3f);
        }

        public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        void LoadNext()
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            SceneManager.LoadScene(next < SceneManager.sceneCountInBuildSettings ? next : 0);
        }

        /// <summary>The story clock shown in the status bar, from clockFrom to clockTo over the budget.</summary>
        public string Clock
        {
            get
            {
                int from = Minutes(clockFrom), to = Minutes(clockTo);
                if (to < from) to += 24 * 60;
                float t = HasDeadline ? Mathf.Clamp01(_elapsed / deadline) : 0f;
                int m = Mathf.FloorToInt(Mathf.Lerp(from, to, t)) % (24 * 60);
                return $"{m / 60:00}:{m % 60:00}";
            }
        }

        static int Minutes(string hhmm)
        {
            var p = hhmm.Split(':');
            return int.Parse(p[0]) * 60 + int.Parse(p[1]);
        }

        /// <summary>For tests: skip time.</summary>
        public void AddElapsed(float seconds) => _elapsed += seconds;
    }
}
