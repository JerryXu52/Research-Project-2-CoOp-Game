using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pipeline
{
    /// <summary>
    /// Polly and Rick talk. Short speech bubbles over the speaker carry the story between the puzzles:
    /// a few lines when a department opens, one when a room is solved, when the kitten first turns up,
    /// when time runs short, on a high five, and when the deliverable is published. Over the night the
    /// two go from "senior modeler stuck with the new rigger" to a team.
    /// Lines queue and never overlap; gameplay messages and prompts keep their own places on screen.
    /// Off in the settings (Session.Banter); tests can read <see cref="Current"/> and <see cref="Spoken"/>.
    /// </summary>
    public class Banter : MonoBehaviour
    {
        public struct Line { public Artist who; public string text; public float seconds; }

        static readonly Queue<Line> _queue = new Queue<Line>();
        static Banter _instance;
        public static Line? Current { get; private set; }
        public static int Spoken { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _queue.Clear(); _instance = null; Current = null; Spoken = 0; }

        float _lineAt = -99f, _endAt = -99f, _lastFallLine = -99f;
        bool _kittenSeen, _lowTimeSaid, _publishedSaid;
        readonly HashSet<RoomGuide> _solved = new HashSet<RoomGuide>();
        RoomGuide[] _guides;
        string _scene;
        GUIStyle _style, _name;
        int _falls;

        /// <summary>Queues a line (dropped if banter is off or the queue is long).</summary>
        public static void Say(Artist who, string text, float seconds = 3.2f)
        {
            if (!Session.Banter || _instance == null || _queue.Count > 3) return;
            _queue.Enqueue(new Line { who = who, text = text, seconds = seconds });
        }

        static void Script(params (Artist who, string text)[] lines)
        {
            foreach (var l in lines) Say(l.who, l.text, Mathf.Clamp(1.4f + l.text.Length * 0.055f, 2.4f, 5f));
        }

        const Artist P = Artist.Polly, R = Artist.Rick;

        void Awake()
        {
            _instance = this;
            _queue.Clear();
            Current = null;
        }

        void Start()
        {
            _scene = SceneManager.GetActiveScene().name;
            _guides = FindObjectsByType<RoomGuide>(FindObjectsSortMode.None);
            Invoke(nameof(Opening), 4.6f); // after the department's title card
        }

        void OnDestroy() { if (_instance == this) _instance = null; }

        void Opening()
        {
            switch (_scene)
            {
                case "0_GettingStarted":
                    Script((R, "Uh... Polly? Why is the viewport so... big?"),
                           (P, "We're IN the file, rookie. Don't touch anything you can't undo."),
                           (R, "Okay. Okay! Walking. I can do walking."));
                    break;
                case "1_Modeling":
                    Script((P, "Client wants the cat by nine. Blockout first. I model, you climb."),
                           (R, "I've got no tools here?"),
                           (P, "You've got legs. Go where I can't. And clean up those stray vertices."),
                           (R, "Assistant duty. And if you're almost there, I'll snap it in."));
                    break;
                case "2_Rigging":
                    Script((R, "My department! Bones, controls, all mine."),
                           (P, "And I'm the weight paint. Wonderful."),
                           (R, "Stand on the pins and the bones listen. You're essential!"),
                           (P, "Fine. I'll fix your flipped joints while I'm at it."));
                    break;
                case "3_Animation":
                    Script((P, "Animation. Nothing moves unless it's keyed."),
                           (R, "Pose it, I key it, the timeline carries us. Easy."),
                           (P, "Nobody keys what they stand on. Remember that."));
                    break;
                case "4_Lighting":
                    Script((R, "It's so dark... the floor's only real where the light hits it?"),
                           (P, "And I cast a shadow. You don't. Use that."),
                           (R, "Your shadow, my aim. Got it."));
                    break;
                case "5_Rendering":
                    Script((P, "Last department. Only what the camera sees is real."),
                           (R, "And you show up in renders. Don't photobomb the cat."),
                           (P, "Says the guy who's invisible. Let's finish this."));
                    break;
            }
        }

        string RoomLine(RoomGuide g, out Artist who)
        {
            string t = g.title;
            who = P;
            switch (_scene)
            {
                case "0_GettingStarted":
                    if (t.Contains("Moving")) { who = R; return "Look how high I jump!"; }
                    if (t.Contains("Selecting")) return "Select, drive, confirm. Just like the real thing.";
                    if (t.Contains("Hand")) { who = R; return "You carry me, I carry you. Teamwork!"; }
                    return "Practice file done. Now the real one.";
                case "1_Modeling":
                    if (t.Contains("Head")) return "Head's blocked in. Next.";
                    if (t.Contains("Body")) { who = R; return "Thanks for the steps... I mean, the body."; }
                    if (t.Contains("Tail")) return "Tail at two metres. Exactly on spec.";
                    who = R; return "That's a cat! A very square cat.";
                case "2_Rigging":
                    if (t.Contains("Spine")) { who = R; return "Spine posed. She bends!"; }
                    if (t.Contains("Leg")) return "Huh. Being the weight paint isn't so bad.";
                    if (t.Contains("Tail")) { who = R; return "Did you enjoy the ride?"; }
                    return "Clean rig, Rick. Really.";
                case "3_Animation":
                    if (t.Contains("Two")) { who = R; return "Two keys and it moves. Animation is magic."; }
                    if (t.Contains("Lift")) return "Phases lined up. Good timing.";
                    if (t.Contains("Relay")) { who = R; return "Hop! Did you see that hand-off?"; }
                    return "That's a walk cycle. Ship it to Lighting.";
                case "4_Lighting":
                    if (t.Contains("Key")) { who = R; return "Key light approved! I'm aiming like a pro."; }
                    if (t.Contains("Exposure")) return "My shadow held the door. You're welcome.";
                    if (t.Contains("Three")) { who = R; return "Key, fill, rim. Look at those eyes glow."; }
                    return "Golden hour. Even I'll admit it's pretty.";
                case "5_Rendering":
                    if (t.Contains("Clip")) { who = R; return "Clip test passed. Only what's in range exists!"; }
                    if (t.Contains("Frustum")) return "Camera test done. Stay in frame, Rick.";
                    if (t.Contains("Final")) { who = R; return "Rendered! And you weren't in it."; }
                    return "Turntable's clean. Pad, now. Let's deliver.";
            }
            return null;
        }

        void Update()
        {
            var s = Stage.Current;
            if (s == null) return;

            // ---- triggers ----
            if (_guides != null)
                foreach (var g in _guides)
                    if (g != null && g.Solved && _solved.Add(g) && Time.timeSinceLevelLoad > 1f)
                    {
                        string line = RoomLine(g, out var who);
                        if (line != null) Say(who, line);
                    }

            var k = Kitten.Current;
            if (!_kittenSeen && k != null && k.Visible)
            {
                _kittenSeen = true;
                if (_scene == "1_Modeling") Script((R, "Wait, is that... the cat? The STAR is in here?"),
                                                   (P, "Shoo it off the parts. Gently."));
                else Say(k.Mode == Kitten.State.Riding && k.Riding != null ? (k.Riding.artist == P ? R : P) : R,
                         _scene == "5_Rendering" ? "Kitty! We're SO close, please..." : "The kitten's back!");
            }

            if (s.HasDeadline && !_lowTimeSaid && !s.Published && s.Remaining < 75f)
            {
                _lowTimeSaid = true;
                Script((P, "We're running out of night, Rick."), (R, "Then let's move!"));
            }

            if (s.Published && !_publishedSaid)
            {
                _publishedSaid = true;
                _queue.Clear();
                Current = null;
                bool last = !Stage.IsDepartment(SceneManager.GetActiveScene().buildIndex + 1);
                if (last) Script((R, "We did it! Delivered!"), (P, "...Good work, partner."));
                else if (_scene == "0_GettingStarted") Script((P, "Okay. You're not useless."), (R, "That's the nicest thing you've ever said!"));
                else Say(_scene == "2_Rigging" || _scene == "4_Lighting" ? R : P, "Published! Next department.");
            }

            if (Session.Falls > _falls)
            {
                _falls = Session.Falls;
                if (Time.time - _lastFallLine > 40f && Random.value < 0.5f)
                {
                    _lastFallLine = Time.time;
                    string[] lines = { "Careful! There's no Ctrl+Z for falling... oh wait, there is.", "Back on solid ground. Breathe.", "Gravity's still on, apparently." };
                    Say(Random.value < 0.5f ? P : R, lines[Random.Range(0, lines.Length)]);
                }
            }

            // ---- playback ----
            if (Current.HasValue && Time.time - _lineAt > Current.Value.seconds) { Current = null; _endAt = Time.time; }
            if (!Current.HasValue && _queue.Count > 0 && Time.time - _endAt > 0.3f)
            {
                Current = _queue.Dequeue();
                _lineAt = Time.time;
                Spoken++;
            }
        }

        void OnGUI()
        {
            if (!Current.HasValue || !Session.Banter || PauseMenu.ShowControls) return;
            var s = Stage.Current;
            var cam = Camera.main;
            if (s == null || cam == null) return;
            var line = Current.Value;
            Avatar who = null;
            foreach (var a in s.Avatars) if (a.artist == line.who) who = a;
            if (who == null) return;
            GUI.depth = 1; // under prompts and feedback
            float u = Screen.height / 720f;
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, richText = true, wordWrap = true };
            _name ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            _style.fontSize = Mathf.RoundToInt(14 * u);
            _name.fontSize = Mathf.RoundToInt(11 * u);
            _style.normal.textColor = UiSkin.Ui(Palette.Ink);
            Color accent = line.who == P ? Palette.Polly : Palette.Rick;
            _name.normal.textColor = UiSkin.Ui(accent);

            float age = Time.time - _lineAt;
            float pop = Mathf.Clamp01(age / 0.15f) * Mathf.Clamp01((line.seconds - age) / 0.2f);
            // Above the name tags (Polly's at 1.6 m, Rick's at 2.5 m over the centre).
            Vector3 sp = cam.WorldToScreenPoint(who.transform.position + Vector3.up * (who.slot == 0 ? 3.0f : 3.6f));
            if (sp.z <= 0f) return;
            float w = Mathf.Min(300 * u, _style.CalcSize(new GUIContent(line.text)).x + 28 * u);
            float h = _style.CalcHeight(new GUIContent(line.text), w - 24 * u) + 26 * u;
            // Speech goes to the speaker's outer side so the two never cover each other.
            bool left = line.who == P;
            float x = left ? sp.x - w + 30 * u : sp.x - 30 * u;
            var r = new Rect(x, Screen.height - sp.y - h - 10 * u, w, h);
            r.x = Mathf.Clamp(r.x, 8, Screen.width - r.width - 8);
            r.y = Mathf.Clamp(r.y, 44 * u, Screen.height - r.height - 44 * u);
            // Keep clear of the room panel (top left): slide right of it, or below it if that's closer.
            var panel = Guide.PanelRect;
            if (panel.width > 0f && r.Overlaps(panel))
            {
                float right = panel.xMax + 10 * u - r.x, down = panel.yMax + 10 * u - r.y;
                if (right <= down) r.x += right; else r.y += down;
            }
            // ...and of the centre card (department title, Published + rating): go below it.
            var card = Hud.CardRect;
            if (card.width > 0f && r.Overlaps(card)) r.y = card.yMax + 12 * u;
            var c = GUI.color; GUI.color = new Color(1, 1, 1, pop);
            UiSkin.Sticker(r, Palette.WithAlpha(Palette.Cream, 0.98f), accent, 3f * u);
            // tail
            float tx = Mathf.Clamp(sp.x, r.x + 14 * u, r.xMax - 14 * u);
            UiSkin.Pill(new Rect(tx - 5 * u, r.yMax + 2 * u, 10 * u, 10 * u), accent);
            UiSkin.Pill(new Rect(tx - 3 * u + (left ? 6 : -6) * u, r.yMax + 13 * u, 6 * u, 6 * u), accent);
            GUI.Label(new Rect(r.x + 12 * u, r.y + 3 * u, r.width - 24 * u, 14 * u), line.who.ToString().ToUpper(), _name);
            GUI.Label(new Rect(r.x + 12 * u, r.y + 15 * u, r.width - 24 * u, r.height - 18 * u), line.text, _style);
            GUI.color = c;
        }
    }
}
