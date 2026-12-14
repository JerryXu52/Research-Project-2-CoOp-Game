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
    /// Undo (Ctrl+Z / Backspace / pad View): reopens anything finished since the last autosave, restores
    /// every unfinished object to that autosave and puts both artists back at the room's start, so a
    /// puzzle can never get stuck (PLAYTEST #2: a finished, locked part used to survive undo).
    /// Falling into the void puts only that artist back where they last stood safely.
    /// The deadline's rule is a setting (v0.28, <see cref="Session.Deadline"/>): in studio mode (the
    /// default) a missed deadline "crashes" Blender, recovers the last autosave and grants two more
    /// minutes; relaxed has no limit; crunch loses the whole department, as before.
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
        /// <summary>The department has a time budget (the practice file doesn't).</summary>
        public bool HasDeadline => deadline > 0f;
        /// <summary>The budget is on but the player chose to play without the time limit.</summary>
        public bool Relaxed => HasDeadline && Session.Deadline == DeadlineMode.Relaxed;
        public float Remaining => HasDeadline ? Mathf.Max(0f, deadline + _extension + _bonus - _elapsed) : float.PositiveInfinity;
        /// <summary>Seconds the client granted after a crash recovery.</summary>
        public const float Extension = 120f;
        public bool Published { get; private set; }
        public bool Failed { get; private set; }
        public string Message { get; private set; }
        public float MessageTime { get; private set; } = -99f;

        float _elapsed, _extension, _bonus;

        /// <summary>
        /// Time won back by the assistant (v0.30: fixed glitches). Moves the deadline like the
        /// crash-recovery extension, and counts towards "on time" in relaxed mode.
        /// </summary>
        public void AddBonus(float seconds) { if (!Published && !Failed) _bonus += seconds; }
        public float BonusSeconds => _bonus;
        Dictionary<Selectable, object> _save = new Dictionary<Selectable, object>();
        HashSet<IDeliverable> _doneAtSave = new HashSet<IDeliverable>();

        void Awake()
        {
            Current = this;
            Time.timeScale = 1f; // never start a department frozen
            Avatars = FindObjectsByType<Avatar>(FindObjectsSortMode.None).OrderBy(a => a.slot).ToArray();
            foreach (var a in Avatars)
            {
                var belt = a.GetComponent<ToolBelt>();
                if (belt != null) belt.tools = a.artist == Artist.Polly ? pollyTools : rickTools;
            }
            if (Avatars.Length == 2) { Avatars[0].partner = Avatars[1]; Avatars[1].partner = Avatars[0]; }
            Deliverables = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IDeliverable>()
                .OrderBy(d => ((MonoBehaviour)d).transform.position.z).ToList();
            if (GetComponent<Music>() == null) gameObject.AddComponent<Music>();
            if (GetComponent<PauseMenu>() == null) gameObject.AddComponent<PauseMenu>();
            if (GetComponent<Banter>() == null) gameObject.AddComponent<Banter>();
            if (GetComponent<Ping>() == null) gameObject.AddComponent<Ping>();
            if (GetComponent<TargetHint>() == null) gameObject.AddComponent<TargetHint>();
        }

        void Start()
        {
            Autosave(Room.At(Midpoint()));
            if (Treat.Enabled) Treat.SpawnFor(SceneManager.GetActiveScene().name);
            if (Glitch.Enabled) Glitch.SpawnFor(SceneManager.GetActiveScene().name);
        }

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
                Session.PlaySeconds += Time.deltaTime;
                if (HasDeadline && !Relaxed && _elapsed >= deadline + _extension + _bonus)
                {
                    if (Session.Deadline == DeadlineMode.Crunch) Fail();
                    else Recover();
                }
            }

            // Autosave when both artists have moved on to a later room.
            Room a = Avatars.Length > 0 ? Room.At(Avatars[0].transform.position) : null;
            Room b = Avatars.Length > 1 ? Room.At(Avatars[1].transform.position) : a;
            if (a != null && a == b && (CurrentRoom == null || a.order > CurrentRoom.order)) Autosave(a);

            var kb = Keyboard.current;
            bool undo = kb != null && ((kb.zKey.wasPressedThisFrame && (kb.leftCtrlKey.isPressed || kb.leftCommandKey.isPressed))
                                       || kb.backspaceKey.wasPressedThisFrame);
            foreach (var pad in Gamepad.all) undo |= pad.selectButton.wasPressedThisFrame;
            if (undo && Time.timeScale > 0f) { Session.Undos++; Undo(); }
            if (kb != null && kb.rKey.wasPressedThisFrame && !kb.leftCtrlKey.isPressed && Time.timeScale > 0f) Restart();
            if (kb != null && kb.nKey.wasPressedThisFrame && kb.leftShiftKey.isPressed) LoadNext(); // debug skip
            if (kb != null && kb.jKey.wasPressedThisFrame && kb.leftShiftKey.isPressed) SkipRoom();  // debug: next room (TongLin)
        }

        /// <summary>
        /// Debug (Shift+J, TongLin): finishes the room the artists are in (every part placed and keyed, as
        /// if solved) and puts both at the next room's start, so a playtest can pick up in the middle of a
        /// department and still publish at the end.
        /// </summary>
        public void SkipRoom()
        {
            var here = Room.At(Midpoint()) ?? CurrentRoom;
            if (here == null) return;
            Room next = null;
            foreach (var r in Room.All)
                if (r.order > here.order && (next == null || r.order < next.order)) next = r;
            if (next == null) { Report("Debug: no room after this one (Shift+N skips the department)"); return; }
            var goals = here.GetComponent<RoomGuide>() is RoomGuide guide && guide.goals != null && guide.goals.Length > 0
                ? guide.goals
                : FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m is IDeliverable && here.Bounds.Contains(m.transform.position)).ToArray();
            foreach (var m in goals)
                if (m is IDebugSkippable d && !((IDeliverable)m).Done) d.DebugComplete();
            foreach (var a in Avatars)
            {
                a.GetComponent<ToolBelt>()?.Abort();
                a.ForgetSafeSpot();
                a.Revert(next.SpawnFor(a) + Vector3.up * (a.HalfHeight + 0.05f));
            }
            Autosave(next);
            Report($"Debug: skipped to {(next.GetComponent<RoomGuide>() is RoomGuide g && g.title.Length > 0 ? g.title : next.name.Replace("Room_", ""))}");
        }

        public void Autosave(Room room)
        {
            if (room != null) CurrentRoom = room;
            // Hidden parts too (PLAYTEST #10): Turnaround's tail tip is hidden when the room autosaves,
            // and Selectable.All only lists enabled parts, so undo couldn't put it back after it was shown.
            _save = FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(s => !s.Locked && s.Seen).ToDictionary(s => s, s => s.Capture());
            _doneAtSave = new HashSet<IDeliverable>(Deliverables.Where(d => d.Done));
            if (room != null && _elapsed > 0.5f) Report($"Autosave: {(room.GetComponent<RoomGuide>() is RoomGuide g && g.title.Length > 0 ? g.title : room.name.Replace("Room_", ""))}");
        }

        public void Undo()
        {
            foreach (var a in Avatars) a.GetComponent<ToolBelt>()?.Abort();
            Kitten.Current?.Scram();
            var reopened = new List<string>();
            foreach (var d in Deliverables)
                if (d.Done && !_doneAtSave.Contains(d) && d is IReopenable r) { r.Reopen(); reopened.Add(d.Label); }
            // Parts that locked on arrival since the autosave (v0.32) go back too; earlier ones stay put.
            foreach (var d in Deliverables)
                if (d is Slot slot && !slot.Done) slot.ReleaseHolds(x => _save.ContainsKey(x));
            foreach (var kv in _save)
                if (kv.Key != null && !kv.Key.Locked) kv.Key.Restore(kv.Value);
            foreach (var a in Avatars) { a.ForgetSafeSpot(); RevertAvatar(a, false, toSafeSpot: false); }
            Timeline.Current?.Stop();
            Sfx.Play(Sfx.Cue.Undo);
            Report(reopened.Count > 0 ? $"Undo: back to autosave (reopened {string.Join(", ", reopened)})" : "Undo: back to autosave");
        }

        /// <summary>
        /// Puts an artist back on solid ground: where they last stood safely if that ground still exists
        /// (so someone who already crossed isn't sent back behind a finished part), else the room start.
        /// </summary>
        public void RevertAvatar(Avatar a, bool report = true, bool toSafeSpot = true)
        {
            a.GetComponent<ToolBelt>()?.Abort();
            if (Kitten.Current != null && Kitten.Current.Riding == a) Kitten.Current.Scram();
            Vector3 p = default;
            bool safe = toSafeSpot && a.TrySafeSpot(out p);
            if (!safe) p = CurrentRoom != null ? CurrentRoom.SpawnFor(a) : transform.position;
            if (report) { Session.Falls++; Sfx.Play(Sfx.Cue.Fall); Fx.Poof(p + Vector3.up * a.HalfHeight); }
            a.Revert(p + Vector3.up * (a.HalfHeight + 0.05f));
            if (report)
                Report(safe ? $"{a.artist} fell: back on solid ground · stuck? Ctrl+Z / Backspace undoes the room"
                            : $"{a.artist} fell: back to the room start · stuck? Ctrl+Z / Backspace undoes the room");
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
            Progress.Complete(SceneManager.GetActiveScene().buildIndex, Clock, HasDeadline ? Remaining : 0f);
            string scene = SceneManager.GetActiveScene().name;
            OnTime = !HasDeadline || (_recoveries == 0 && (!Relaxed || _elapsed <= deadline + _bonus));
            AllTreats = Treat.Total(scene) == 0 || Treat.Found(scene) >= Treat.Total(scene);
            Rating = 1 + (OnTime ? 1 : 0) + (AllTreats ? 1 : 0);
            Progress.Rate(SceneManager.GetActiveScene().buildIndex, Rating);
            Sfx.Play(Sfx.Cue.Publish);
            foreach (var a in Avatars) Fx.Confetti(a.transform.position);
            if (Music.Current != null) Music.Current.FadeOut(2.5f);
            bool last = !IsDepartment(SceneManager.GetActiveScene().buildIndex + 1);
            if (last && index >= 0) Session.EndingPending = true;
            Report((last ? "Saved MEOW-MUNCH_final.blend · delivered to the client at 08:59 · you're out!"
                         : $"Published {deliverable} to the next department") + (index >= 0 ? $" · client rating {Rating}/3" : ""));
            Invoke(nameof(LoadNext), last ? 7f : 4.5f);   // v0.29: time to read the rating
        }

        void Fail()
        {
            Failed = true;
            Sfx.Play(Sfx.Cue.Fail);
            if (Music.Current != null) Music.Current.FadeOut(1.5f);
            foreach (var a in Avatars) a.GetComponent<ToolBelt>()?.Abort();
            Report("Deadline! Blender closed without saving. Reopening the file...");
            Invoke(nameof(Restart), 3f);
        }

        /// <summary>
        /// Studio mode's deadline: Blender "crashes" and recovers the last autosave (like Undo), and the
        /// client grants <see cref="Extension"/> more seconds. Nothing finished before the autosave is lost.
        /// </summary>
        void Recover()
        {
            _extension += Extension;
            _recoveries++;
            Session.Recoveries++;
            Undo();
            Sfx.Play(Sfx.Cue.Fail, 0.6f);
            Report("Deadline missed! Blender crashed and recovered the autosave · the client gave you 2 more minutes");
            Recovered = Time.time;
        }

        // ---------- the client's rating (v0.29) ----------
        int _recoveries;
        /// <summary>Paws the client gave this delivery (1-3), set on publish. See <see cref="Progress.Rating"/>.</summary>
        public int Rating { get; private set; }
        public bool OnTime { get; private set; }
        public bool AllTreats { get; private set; }

        /// <summary>When the last crash recovery happened (the HUD shows a card for a moment).</summary>
        public float Recovered { get; private set; } = -99f;

        public void Restart() => Transition.Load(SceneManager.GetActiveScene().buildIndex);

        /// <summary>The next department (after the last one, back to the title screen).</summary>
        void LoadNext()
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            Transition.Load(IsDepartment(next) ? next : 0);
        }

        /// <summary>Is the build entry at <paramref name="buildIndex"/> one of the game's department scenes?</summary>
        public static bool IsDepartment(int buildIndex)
        {
            if (buildIndex < 1 || buildIndex >= SceneManager.sceneCountInBuildSettings) return false;
            string path = SceneUtility.GetScenePathByBuildIndex(buildIndex);
            return path.StartsWith("Assets/Pipeline/Scenes/") && !path.EndsWith("00_Title.unity");
        }

        /// <summary>The story clock shown in the status bar, from clockFrom to clockTo over the budget.</summary>
        public string Clock
        {
            get
            {
                int from = Minutes(clockFrom), to = Minutes(clockTo);
                if (to < from) to += 24 * 60;
                float t = HasDeadline ? Mathf.Clamp01(_elapsed / (deadline + _extension + _bonus)) : 0f;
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
