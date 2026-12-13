using UnityEngine;

namespace Pipeline
{
    /// <summary>How the department deadline behaves (a setting, saved with the others).</summary>
    public enum DeadlineMode
    {
        /// <summary>No clock pressure: the story clock still runs, but nothing happens at the deadline.</summary>
        Relaxed,
        /// <summary>Default. At the deadline Blender "crashes" and recovers the last autosave with extra time.</summary>
        Studio,
        /// <summary>The original rule: at the deadline the whole department is lost and starts over.</summary>
        Crunch,
    }

    /// <summary>How room hints after the first tip are shown (a setting).</summary>
    public enum HintMode
    {
        /// <summary>Default. A "hint ready" badge appears; the players press H to read it.</summary>
        OnRequest,
        /// <summary>Hints appear by themselves after a while (the pre-v0.28 behaviour).</summary>
        Automatic,
    }

    /// <summary>
    /// Player settings that change the rules (deadline, hints) and the stats of the current run
    /// (falls, undos, kitten shoos, high fives, treats, the rendered commercial), shown on the end card.
    /// Settings live in PlayerPrefs through <see cref="Progress"/>'s prefix, so tests never touch a
    /// player's real choices.
    /// </summary>
    public static class Session
    {
        // ---- settings ----
        public static DeadlineMode Deadline
        {
            get => (DeadlineMode)PlayerPrefs.GetInt(Progress.Prefix + "DeadlineMode", (int)DeadlineMode.Studio);
            set { PlayerPrefs.SetInt(Progress.Prefix + "DeadlineMode", (int)value); PlayerPrefs.Save(); }
        }

        public static HintMode Hints
        {
            get => (HintMode)PlayerPrefs.GetInt(Progress.Prefix + "HintMode", (int)HintMode.OnRequest);
            set { PlayerPrefs.SetInt(Progress.Prefix + "HintMode", (int)value); PlayerPrefs.Save(); }
        }

        /// <summary>Speech bubbles between Polly and Rick (a setting).</summary>
        public static bool Banter
        {
            get => PlayerPrefs.GetInt(Progress.Prefix + "Banter", 1) == 1;
            set { PlayerPrefs.SetInt(Progress.Prefix + "Banter", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static string Describe(DeadlineMode m) => m switch
        {
            DeadlineMode.Relaxed => "Deadline: relaxed",
            DeadlineMode.Crunch => "Deadline: crunch",
            _ => "Deadline: studio",
        };

        public static string Explain(DeadlineMode m) => m switch
        {
            DeadlineMode.Relaxed => "no time limit",
            DeadlineMode.Crunch => "miss it: restart the department",
            _ => "miss it: back to the autosave, +2 min",
        };

        // ---- stats of the current run (reset by New game / Continue) ----
        public static int Falls, Undos, Shoos, HighFives, Recoveries, Glitches, Snaps;
        public static float PlaySeconds;
        /// <summary>The final frame as the players composed it (captured when the render finishes).</summary>
        public static Texture2D Commercial;
        /// <summary>Set when the last department is published: the title screen shows the end card first.</summary>
        public static bool EndingPending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ResetRun();
            EndingPending = false;
        }

        public static void ResetRun()
        {
            Falls = Undos = Shoos = HighFives = Recoveries = Glitches = Snaps = 0;
            PlaySeconds = 0f;
            Commercial = null;
        }
    }
}
