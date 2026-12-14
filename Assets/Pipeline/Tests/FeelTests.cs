using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>Audio and feedback ("game feel"): every cue exists and sounds, music loops, hooks fire.</summary>
    public class FeelTests
    {
        [TearDown] public void TearDown() => Release();

        static (float peak, float rms, float dc) Measure(AudioClip c)
        {
            var d = new float[c.samples * c.channels];
            c.GetData(d, 0);
            double sum = 0, sq = 0; float peak = 0f;
            foreach (var x in d) { peak = Mathf.Max(peak, Mathf.Abs(x)); sum += x; sq += x * x; }
            return (peak, (float)Math.Sqrt(sq / d.Length), (float)(sum / d.Length));
        }

        [Test]
        public void EveryCue_IsSynthesised_AudibleAndUnclipped()
        {
            foreach (Sfx.Cue cue in Enum.GetValues(typeof(Sfx.Cue)))
            {
                var clip = Sfx.Clip(cue);
                Assert.IsNotNull(clip, $"{cue}");
                Assert.That(clip.length, Is.InRange(0.03f, 2f), $"{cue} length");
                var (peak, rms, _) = Measure(clip);
                Assert.Greater(peak, 0.05f, $"{cue} is audible");
                Assert.LessOrEqual(peak, 1f, $"{cue} doesn't clip");
                Assert.Greater(rms, 0.005f, $"{cue} has body");
            }
        }

        [UnityTest]
        public IEnumerator EveryDepartment_HasALoopingMusicBed()
        {
            foreach (var scene in new[] { "0_GettingStarted", "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" })
            {
                yield return Load(scene);
                var music = Music.Current;
                Assert.IsNotNull(music, $"{scene}: music");
                var src = music.GetComponent<AudioSource>();
                Assert.IsTrue(src.loop, $"{scene}: loops");
                Assert.IsNotNull(src.clip, $"{scene}: clip");
                Assert.That(src.clip.length, Is.InRange(8f, 40f), $"{scene}: loop length");
                var (peak, rms, dc) = Measure(src.clip);
                Assert.That(peak, Is.InRange(0.1f, 0.95f), $"{scene}: level");
                Assert.Greater(rms, 0.02f, $"{scene}: not silent");
                Assert.Less(Mathf.Abs(dc), 0.01f, $"{scene}: no DC offset");
            }
        }

        [UnityTest]
        public IEnumerator GameplayEvents_PlayTheirCues_AndShowFeedback()
        {
            yield return Load("1_Modeling");
            int Count(Sfx.Cue c) => Sfx.Played.TryGetValue(c, out int n) ? n : 0;

            // Jump and land (with a dust puff).
            Put(Rick, 2f, 0f, -2f);
            Put(Polly, -1f, 0f, -3f);
            yield return new WaitForSeconds(0.3f);
            int jumps = Count(Sfx.Cue.Jump), lands = Count(Sfx.Cue.Land), bursts = Fx.Bursts;
            yield return Hold(Polly, Vector2.zero, 0.8f, jumpAt: 0.05f);
            yield return Land(Polly);
            Assert.Greater(Count(Sfx.Cue.Jump), jumps, "jump plays a sound");
            Assert.Greater(Count(Sfx.Cue.Land), lands, "landing plays a sound");
            Assert.Greater(Fx.Bursts, bursts, "landing kicks up dust");

            // Nothing to use: the explanation comes with a soft "denied".
            int denied = Count(Sfx.Cue.Denied);
            yield return Act(Rick);
            Assert.Greater(Count(Sfx.Cue.Denied), denied, "a failed act explains itself with a sound");

            // Select and confirm short of the spot; then the snap when the head block arrives (it locks itself).
            int select = Count(Sfx.Cue.Select), confirm = Count(Sfx.Cue.Confirm), snap = Count(Sfx.Cue.Snap);
            var head = Find<Grabbable>("HeadBlock");
            Put(Polly, -4f, 0f, 3.2f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Polly);
            Assert.Greater(Count(Sfx.Cue.Select), select, "selecting plays a sound");
            head.TryMoveTo(new Vector3(-2, -1, 7));
            yield return Act(Polly);
            Assert.Greater(Count(Sfx.Cue.Confirm), confirm, "confirming plays a sound");
            yield return Act(Polly);
            Assert.AreEqual(head, Belt(Polly).Active);
            bursts = Fx.Bursts;
            head.TryMoveTo(new Vector3(0, -1, 7));
            for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsNull(Belt(Polly).Active, "arriving ends the operation");
            Assert.Greater(Count(Sfx.Cue.Snap), snap, "a part that arrives snaps with a chime");
            Assert.Greater(Fx.Bursts, bursts, "and a sparkle");
        }
    }
}
