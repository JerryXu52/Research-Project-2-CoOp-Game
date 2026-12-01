using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Every sound in the game, synthesised in code (no audio files, so nothing to license): soft
    /// sines, triangles and filtered noise shaped with short envelopes, tuned to the same major-pentatonic
    /// palette as the music so feedback always sounds "in key". Played through a small pool of 2D
    /// sources with a little pitch variation so repeats don't sound mechanical.
    /// </summary>
    public static class Sfx
    {
        public enum Cue
        {
            Jump, Land, Select, Confirm, Cancel, Denied, Switch, Key, Timeline,
            Snap, Unlock, Undo, Fall, Hint, Tick, Render, Publish, Fail,
        }

        public const int Rate = 44100;
        public static float Volume = 0.8f;
        public static bool Muted;

        /// <summary>For tests and debugging: how many times each cue has played.</summary>
        public static readonly Dictionary<Cue, int> Played = new Dictionary<Cue, int>();
        public static Cue? Last { get; private set; }

        static readonly Dictionary<Cue, AudioClip> _clips = new Dictionary<Cue, AudioClip>();
        static AudioSource[] _pool;
        static int _next;
        static readonly Dictionary<Cue, float> _lastAt = new Dictionary<Cue, float>();

        public static void Play(Cue cue, float volume = 1f, float jitter = 0.04f)
        {
            Played[cue] = Played.TryGetValue(cue, out int n) ? n + 1 : 1;
            Last = cue;
            // Don't stack the same cue within a few milliseconds (two artists landing together).
            float now = Time.unscaledTime;
            if (_lastAt.TryGetValue(cue, out float t) && now - t < 0.03f) return;
            _lastAt[cue] = now;
            if (Muted || Volume <= 0f) return;
            var src = Source();
            if (src == null) return;
            src.pitch = 1f + UnityEngine.Random.Range(-jitter, jitter);
            src.PlayOneShot(Clip(cue), Mathf.Clamp01(volume) * Volume);
        }

        public static AudioClip Clip(Cue cue)
        {
            if (_clips.TryGetValue(cue, out var c) && c != null) return c;
            c = Make(cue);
            _clips[cue] = c;
            return c;
        }

        static AudioSource Source()
        {
            if (_pool == null || _pool.Length == 0 || _pool[0] == null)
            {
                var go = new GameObject("Sfx") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                _pool = new AudioSource[8];
                for (int i = 0; i < _pool.Length; i++)
                {
                    _pool[i] = go.AddComponent<AudioSource>();
                    _pool[i].playOnAwake = false;
                    _pool[i].spatialBlend = 0f;
                }
            }
            _next = (_next + 1) % _pool.Length;
            return _pool[_next];
        }

        // ---------------- synthesis ----------------

        // Notes of C major pentatonic across a few octaves (the music uses the same palette).
        public static float Note(int semitonesFromA4) => 440f * Mathf.Pow(2f, semitonesFromA4 / 12f);
        const int C5 = 3, D5 = 5, E5 = 7, G5 = 10, A5 = 12, C6 = 15, E6 = 19, G6 = 22, C4 = -9, G4 = -2, E4 = -5, A3 = -12, C3 = -21;

        static AudioClip Make(Cue cue)
        {
            switch (cue)
            {
                case Cue.Jump:     return Build("jump", 0.16f, (t, d) => Tri(Lerp(Note(G4), Note(D5), t / d), t) * Env(t, d, 0.005f, 6f) * 0.5f);
                case Cue.Land:     return Build("land", 0.12f, (t, d) => (Sine(Lerp(140f, 60f, t / d), t) * 0.8f + Noise() * 0.25f) * Env(t, d, 0.002f, 14f) * 0.6f);
                case Cue.Select:   return Build("select", 0.12f, (t, d) => Sine(Note(E5), t) * Env(t, d, 0.003f, 18f) * 0.45f + Sine(Note(A5), t) * Env(t - 0.04f, d, 0.003f, 18f) * 0.35f);
                case Cue.Confirm:  return Seq("confirm", new[] { G5, C6 }, 0.07f, 0.45f);
                case Cue.Cancel:   return Seq("cancel", new[] { E5, C5 }, 0.07f, 0.4f);
                case Cue.Denied:   return Build("denied", 0.16f, (t, d) => Tri(Note(C4), t) * Env(t, d, 0.004f, 12f) * 0.35f + Tri(Note(C4) * 1.06f, t) * Env(t - 0.06f, d, 0.004f, 12f) * 0.3f);
                case Cue.Switch:   return Build("switch", 0.09f, (t, d) => (Square(Note(C6), t) * 0.25f + Noise() * 0.2f) * Env(t, d, 0.001f, 40f));
                case Cue.Key:      return Build("key", 0.22f, (t, d) => (Sine(Note(E6), t) + 0.4f * Sine(Note(E6) * 2.01f, t)) * Env(t, d, 0.002f, 16f) * 0.4f);
                case Cue.Timeline: return Build("timeline", 0.07f, (t, d) => (Sine(Note(A5), t) * 0.4f + Noise() * 0.15f) * Env(t, d, 0.001f, 45f));
                case Cue.Snap:     return Chord("snap", new[] { C5, E5, G5, C6 }, 0.035f, 0.55f, 0.4f);
                case Cue.Unlock:   return Seq("unlock", new[] { C5, G5 }, 0.09f, 0.4f, square: true);
                case Cue.Undo:     return Build("undo", 0.35f, (t, d) => Tri(Lerp(Note(C6), Note(C4), t / d), t) * Env(t, d, 0.01f, 4f) * 0.4f);
                case Cue.Fall:     return Build("fall", 0.5f, (t, d) => (Sine(Lerp(Note(E5), Note(C3), t / d), t) * 0.5f + Noise() * 0.12f * (1f - t / d)) * Env(t, d, 0.01f, 3f) * 0.5f);
                case Cue.Hint:     return Build("hint", 0.6f, (t, d) => (Sine(Note(A5), t) + 0.3f * Sine(Note(A5) * 3f, t)) * Env(t, d, 0.004f, 5f) * 0.3f);
                case Cue.Tick:     return Build("tick", 0.05f, (t, d) => Square(Note(E6), t) * Env(t, d, 0.001f, 70f) * 0.25f);
                case Cue.Render:   return Build("render", 0.18f, (t, d) => Noise() * (Env(t, d, 0.001f, 50f) + Env(t - 0.09f, d, 0.001f, 50f)) * 0.5f);
                case Cue.Publish:  return Seq("publish", new[] { C5, E5, G5, C6, E6, G6 }, 0.09f, 0.5f, tail: 0.6f);
                case Cue.Fail:     return Seq("fail", new[] { G4, E4, C4, A3 }, 0.16f, 0.45f, tail: 0.5f);
            }
            return Build("silence", 0.01f, (t, d) => 0f);
        }

        static float Lerp(float a, float b, float x) => a + (b - a) * Mathf.Clamp01(x);
        static float Sine(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);
        static float Tri(float f, float t) { float p = f * t; return 4f * Mathf.Abs(p - Mathf.Floor(p + 0.5f)) - 1f; }
        static float Square(float f, float t) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * 0.6f;
        static readonly System.Random _rng = new System.Random(7);
        static float Noise() => (float)(_rng.NextDouble() * 2.0 - 1.0);

        /// <summary>Attack, then exponential decay (k per second); zero before t = 0.</summary>
        static float Env(float t, float d, float attack, float k)
        {
            if (t < 0f) return 0f;
            float a = attack > 0f ? Mathf.Clamp01(t / attack) : 1f;
            float fade = Mathf.Clamp01((d - t) / 0.01f); // click-free end
            return a * Mathf.Exp(-k * t) * fade;
        }

        static AudioClip Build(string name, float seconds, Func<float, float, float> f)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(seconds * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate, seconds), -1f, 1f);
            var clip = AudioClip.Create("sfx_" + name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Notes one after another, each a soft pluck that rings on.</summary>
        static AudioClip Seq(string name, int[] notes, float step, float gain, float tail = 0.25f, bool square = false)
        {
            float d = notes.Length * step + tail;
            return Build(name, d, (t, dur) =>
            {
                float s = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float lt = t - i * step;
                    if (lt < 0f) break;
                    float f = Note(notes[i]);
                    s += (square ? Square(f, lt) * 0.5f : Tri(f, lt) * 0.6f + Sine(f, lt) * 0.4f) * Env(lt, dur - i * step, 0.004f, 7f);
                }
                return s * gain / Mathf.Sqrt(notes.Length * 0.5f + 1f);
            });
        }

        /// <summary>A quick upward strum of a chord.</summary>
        static AudioClip Chord(string name, int[] notes, float strum, float seconds, float gain) =>
            Build(name, seconds, (t, d) =>
            {
                float s = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float lt = t - i * strum;
                    if (lt < 0f) break;
                    float f = Note(notes[i]);
                    s += (Sine(f, lt) + 0.25f * Sine(f * 2f, lt)) * Env(lt, d - i * strum, 0.003f, 6f);
                }
                return s * gain / notes.Length * 1.6f;
            });
    }
}
