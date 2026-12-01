using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// A gentle music loop per department, generated at load (no audio files): a soft pad on a
    /// four-chord progression, a plucked arpeggio and a round bass. Key, tempo and progression change
    /// with the department's mood. The last 60 seconds before the deadline add a quiet ticking pulse.
    /// M mutes everything; - and = change the volume.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class Music : MonoBehaviour
    {
        public static float Volume = 0.35f;
        public static Music Current { get; private set; }

        AudioSource _src;
        int _lastTick = -1;

        struct Mood { public int root; public float bpm; public int[][] chords; public float arp; }

        // Chords are semitone offsets from the root (triads/sevenths), four bars, one chord per bar.
        static Mood MoodFor(string department)
        {
            int[] I = { 0, 4, 7, 11 }, vi = { -3, 0, 4, 7 }, IV = { 5, 9, 12, 16 }, V = { 7, 11, 14, 17 }, ii = { 2, 5, 9, 12 };
            int[] i_ = { 0, 3, 7, 10 }, VI = { -4, 0, 3, 7 }, III = { 3, 7, 10, 14 }, VII = { -2, 2, 5, 9 };
            switch (department)
            {
                case "Modeling":  return new Mood { root = -9, bpm = 92, chords = new[] { I, vi, IV, V }, arp = 0.5f };   // C, warm
                case "Rigging":   return new Mood { root = -7, bpm = 88, chords = new[] { I, IV, ii, V }, arp = 0.45f };  // D
                case "Animation": return new Mood { root = -4, bpm = 104, chords = new[] { I, V, vi, IV }, arp = 0.6f };  // F, bouncy
                case "Lighting":  return new Mood { root = -12, bpm = 72, chords = new[] { i_, VI, III, VII }, arp = 0.3f }; // A minor, hushed
                case "Rendering": return new Mood { root = -2, bpm = 96, chords = new[] { I, IV, vi, V }, arp = 0.55f };  // G, bright
                default:          return new Mood { root = -9, bpm = 84, chords = new[] { I, IV, I, V }, arp = 0.35f };   // practice file
            }
        }

        void Awake()
        {
            Current = this;
            Volume = Progress.MusicVolume;
            Sfx.Volume = Progress.SfxVolume;
            _src = GetComponent<AudioSource>();
            _src.loop = true;
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
        }

        void Start()
        {
            var stage = Stage.Current;
            _src.clip = Build(MoodFor(stage != null ? stage.department : ""));
            _src.volume = Volume;
            if (!Sfx.Muted) _src.Play();
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame) SetMuted(!Sfx.Muted);
                if (kb.minusKey.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame)
                {
                    float d = kb.equalsKey.wasPressedThisFrame ? 0.1f : -0.1f;
                    Volume = Mathf.Clamp(Volume + d * 0.7f, 0f, 0.7f); Sfx.Volume = Mathf.Clamp01(Sfx.Volume + d);
                    Progress.MusicVolume = Volume; Progress.SfxVolume = Sfx.Volume;
                }
            }
            _src.volume = Sfx.Muted ? 0f : Volume;

            // Deadline pulse: a tick each second in the final minute.
            var s = Stage.Current;
            if (s != null && s.HasDeadline && !s.Published && !s.Failed && s.Remaining < 60f)
            {
                int sec = Mathf.CeilToInt(s.Remaining);
                if (sec != _lastTick) { _lastTick = sec; Sfx.Play(Sfx.Cue.Tick, s.Remaining < 15f ? 1f : 0.55f, 0f); }
            }
        }

        public static void SetMuted(bool muted)
        {
            Sfx.Muted = muted;
            if (Current == null) return;
            if (muted) Current._src.Pause(); else if (!Current._src.isPlaying) Current._src.Play();
        }

        /// <summary>Fades the music out (e.g. before a scene change).</summary>
        public void FadeOut(float seconds) => StartCoroutine(Fade(seconds));

        System.Collections.IEnumerator Fade(float seconds)
        {
            float v = _src.volume;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) { _src.volume = v * (1f - t / seconds); yield return null; }
            _src.volume = 0f;
        }

        static AudioClip Build(Mood m)
        {
            const int rate = Sfx.Rate;
            float beat = 60f / m.bpm, bar = beat * 4f;
            int bars = m.chords.Length * 2;                 // each chord twice: 8 bars
            int n = Mathf.CeilToInt(bars * bar * rate);
            var data = new float[n];
            float Freq(int semi) => 440f * Mathf.Pow(2f, (m.root + semi) / 12f);

            for (int b = 0; b < bars; b++)
            {
                var chord = m.chords[(b / 2) % m.chords.Length];
                int start = Mathf.FloorToInt(b * bar * rate);
                int len = Mathf.FloorToInt(bar * rate);
                // pad: three chord tones an octave down, slow swell in and out across the bar
                for (int k = 0; k < 3; k++)
                {
                    float f = Freq(chord[k] - 12);
                    for (int i = 0; i < len && start + i < n; i++)
                    {
                        float t = i / (float)rate, x = t / bar;
                        float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(x)) * 0.9f + 0.1f;
                        data[start + i] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.2f * Mathf.Sin(2f * Mathf.PI * f * 2.003f * t)) * env * 0.055f;
                    }
                }
                // bass: root on beats 1 and 3
                for (int q = 0; q < 4; q += 2)
                {
                    float f = Freq(chord[0] - 24);
                    int s0 = start + Mathf.FloorToInt(q * beat * rate);
                    int l = Mathf.FloorToInt(beat * 1.8f * rate);
                    for (int i = 0; i < l && s0 + i < n; i++)
                    {
                        float t = i / (float)rate;
                        data[s0 + i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-2.2f * t) * Mathf.Clamp01(t / 0.01f) * 0.16f;
                    }
                }
                // arpeggio: eighth-note plucks up and down the chord, an octave up
                int[] order = { 0, 1, 2, 3, 2, 1, 2, 3 };
                for (int e = 0; e < 8; e++)
                {
                    float f = Freq(chord[order[e]] + 12);
                    int s0 = start + Mathf.FloorToInt(e * beat * 0.5f * rate);
                    int l = Mathf.FloorToInt(beat * 1.5f * rate);
                    float acc = e % 2 == 0 ? 1f : 0.7f;
                    for (int i = 0; i < l && s0 + i < n; i++)
                    {
                        float t = i / (float)rate;
                        float p = f * t; float tri = 4f * Mathf.Abs(p - Mathf.Floor(p + 0.5f)) - 1f;
                        data[s0 + i] += tri * Mathf.Exp(-5f * t) * Mathf.Clamp01(t / 0.004f) * 0.06f * m.arp * acc;
                    }
                }
            }
            // gentle limiter, and a short crossfade at the loop point
            float peak = 0f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float g = peak > 0.9f ? 0.9f / peak : 1f;
            int xf = Mathf.Min(rate / 20, n / 4);
            for (int i = 0; i < n; i++) data[i] *= g;
            for (int i = 0; i < xf; i++) { float a = i / (float)xf; data[i] = data[i] * a + data[n - xf + i] * (1f - a); }
            var clip = AudioClip.Create("music", n - xf, 1, rate, false);
            var trimmed = new float[n - xf];
            System.Array.Copy(data, trimmed, n - xf);
            clip.SetData(trimmed, 0);
            return clip;
        }
    }
}
