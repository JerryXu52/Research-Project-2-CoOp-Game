using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Saved progress (PlayerPrefs): which departments have been published, and the best clock time
    /// each was delivered at. Getting Started and Modeling are always open; every later department
    /// opens once the one before it has been published.
    /// Chapters are numbered by build order: 1 = Getting Started, 2 = Modeling ... 6 = Rendering
    /// (0 is the title screen).
    /// </summary>
    public static class Progress
    {
        /// <summary>Save-key prefix. Tests switch it so they never touch a player's real progress.</summary>
        public static string Prefix = "Pipeline.";

        // The project enters play mode without a domain reload, so statics survive between sessions:
        // put them back at the start of every session (tests set their own prefix after this).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Prefix = "Pipeline.";
        public const int FirstChapter = 1, LastChapter = 6;

        public static bool IsComplete(int chapter) => PlayerPrefs.GetInt(Prefix + "Done." + chapter, 0) == 1;

        public static bool IsUnlocked(int chapter) =>
            chapter <= FirstChapter + 1 || PlayerPrefs.GetInt(Prefix + "UnlockAll", 0) == 1 || IsComplete(chapter - 1);

        /// <summary>Best (latest-remaining) delivery, as the story clock read when it was published.</summary>
        public static string BestClock(int chapter) => PlayerPrefs.GetString(Prefix + "Best." + chapter, "");

        public static void Complete(int chapter, string clock, float remaining)
        {
            PlayerPrefs.SetInt(Prefix + "Done." + chapter, 1);
            float best = PlayerPrefs.GetFloat(Prefix + "BestRemaining." + chapter, -1f);
            if (remaining > best)
            {
                PlayerPrefs.SetFloat(Prefix + "BestRemaining." + chapter, remaining);
                PlayerPrefs.SetString(Prefix + "Best." + chapter, clock);
            }
            PlayerPrefs.Save();
        }

        /// <summary>
        /// The client's rating of a delivery, 0-3 paws (v0.29): 1 for delivering, 1 for delivering on
        /// time (no crash recovery; in relaxed mode, within the department's deadline), 1 for finding
        /// every treat in the department. The best rating is kept.
        /// </summary>
        public static int Rating(int chapter) => PlayerPrefs.GetInt(Prefix + "Rating." + chapter, 0);

        public static void Rate(int chapter, int paws)
        {
            if (paws <= Rating(chapter)) return;
            PlayerPrefs.SetInt(Prefix + "Rating." + chapter, paws);
            PlayerPrefs.Save();
        }

        /// <summary>Paws earned over the five departments (out of 15).</summary>
        public static int RatingTotal()
        {
            int n = 0;
            for (int c = FirstChapter + 1; c <= LastChapter; c++) n += Rating(c);
            return n;
        }

        /// <summary>The first chapter that isn't published yet (or the last one).</summary>
        public static int ContinueChapter()
        {
            for (int c = FirstChapter; c <= LastChapter; c++)
                if (!IsComplete(c)) return c;
            return LastChapter;
        }

        public static bool AnyProgress()
        {
            for (int c = FirstChapter; c <= LastChapter; c++) if (IsComplete(c)) return true;
            return false;
        }

        public static void UnlockAll() { PlayerPrefs.SetInt(Prefix + "UnlockAll", 1); PlayerPrefs.Save(); }

        public static void ResetAll()
        {
            for (int c = 0; c <= LastChapter; c++)
            {
                PlayerPrefs.DeleteKey(Prefix + "Done." + c);
                PlayerPrefs.DeleteKey(Prefix + "Best." + c);
                PlayerPrefs.DeleteKey(Prefix + "BestRemaining." + c);
                PlayerPrefs.DeleteKey(Prefix + "Rating." + c);
            }
            PlayerPrefs.DeleteKey(Prefix + "UnlockAll");
            PlayerPrefs.Save();
        }

        // ---- settings ----
        public static float MusicVolume { get => PlayerPrefs.GetFloat(Prefix + "Music", 0.35f); set { PlayerPrefs.SetFloat(Prefix + "Music", value); PlayerPrefs.Save(); } }
        public static float SfxVolume { get => PlayerPrefs.GetFloat(Prefix + "Sfx", 0.8f); set { PlayerPrefs.SetFloat(Prefix + "Sfx", value); PlayerPrefs.Save(); } }
    }
}
