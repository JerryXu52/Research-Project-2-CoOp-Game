using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>Department 3, Animation: keyframes, the shared timeline, riding playback, phases.</summary>
    public class AnimationTests
    {
        const string Scene = "3_Animation";
        static Timeline TL => Timeline.Current;

        [TearDown] public void TearDown() => Release();

        static IEnumerator WaitFrame(int frame, float timeout = 5f)
        {
            float t = 0f;
            while (TL.FrameInt != frame && t < timeout) { yield return new WaitForFixedUpdate(); t += Time.fixedDeltaTime; }
            Assert.AreEqual(frame, TL.FrameInt, $"timeline never reached frame {frame}");
        }

        [UnityTest]
        public IEnumerator ToolsAreSplit_RickKeysPollyPoses()
        {
            yield return Load(Scene);
            var carrier = Find<Animated>("Carrier");
            Put(Polly, 0f, 0f, 3.3f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(Op.Grab, Belt(Polly).Target.Operation, "Polly targets the carrier's Grab");
            Put(Polly, -5f, 0f, -4f);
            Put(Rick, 0f, 0f, 3.3f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.AreEqual(1, carrier.KeyCount, "Rick inserts a keyframe");
            Assert.IsNull(Belt(Rick).Active, "keyframing is instant, not modal");
        }

        [UnityTest]
        public IEnumerator UnkeyedPoseIsLostOnFrameChange()
        {
            yield return Load(Scene);
            var carrier = Find<Animated>("Carrier");
            var grab = carrier.GetComponent<Grabbable>();
            carrier.InsertKey(1);
            Put(Polly, 0f, 0f, 3.3f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.up, 0.8f);
            Assert.Greater(grab.Position.z, 7f);
            TL.SetFrame(20);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(5.5f, grab.Position.z, 0.01f, "the key wins on the next frame change");
        }

        [UnityTest]
        public IEnumerator CarrierKeyedAcross_PollyRidesThePlayback()
        {
            yield return Load(Scene);
            var carrier = Find<Animated>("Carrier");
            // Key frame 1 where it stands.
            Put(Rick, 0f, 0f, 3.3f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            // Jump to the end with the timeline button.
            Put(Rick, 6.0f, 0f, 0.5f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.AreEqual(48, TL.FrameInt);
            // Rick rides while Polly slides it across, hops off, keys frame 48.
            Put(Rick, 0f, 0f, 5.5f);
            Put(Polly, 0f, 0f, 3.3f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.up, 7f / 3.5f + 0.1f);
            Assert.AreEqual(12.5f, carrier.GetComponent<Grabbable>().Position.z, 0.01f);
            Assert.Greater(Rick.transform.position.z, 11f, "Rick rode the grabbed carrier");
            Put(Rick, 0f, 0f, 15.2f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsTrue(Find<KeyCheck>("KeyCheck_Carrier").Done);
            // Play, and Polly rides from the near side to the far side.
            Put(Rick, 4.8f, 0f, 15.4f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsTrue(TL.Playing);
            yield return WaitFrame(1);
            Put(Polly, 0f, 0f, 5.5f);
            yield return WaitFrame(48);
            yield return new WaitForFixedUpdate();
            Assert.Greater(Polly.transform.position.z, 11.4f, "Polly rides the animation across");
            Assert.Greater(Feet(Polly), -0.3f);
        }

        [UnityTest]
        public IEnumerator WrongPhaseIsNotAccepted_RightPhaseIs()
        {
            yield return Load(Scene);
            var paw = Find<Animated>("Paw");
            var grab = paw.GetComponent<Grabbable>();
            var check = Find<KeyCheck>("KeyCheck_Paw");
            // Wrong: frame 1 at the shelf, frame 48 at the exit.
            grab.ForcePosition(new Vector3(4.5f, 4.75f, 32.5f)); paw.InsertKey(1);
            grab.ForcePosition(new Vector3(4.5f, 4.75f, 35.5f)); paw.InsertKey(48);
            check.Check();
            Assert.IsFalse(check.Done, "keys in the wrong phase don't match the ghosts");
            // Right: frame 1 at the exit, frame 48 at the shelf.
            paw.InsertKeyAt(1, new Vector3(4.5f, 4.75f, 35.5f));
            paw.InsertKeyAt(48, new Vector3(4.5f, 4.75f, 32.5f));
            check.Check();
            Assert.IsTrue(check.Done);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RelayInOppositePhase_CarriesBothOver18m()
        {
            yield return Load(Scene);
            var a = Find<Animated>("PawA");
            var b = Find<Animated>("PawB");
            a.InsertKeyAt(1, new Vector3(-2.5f, 4.75f, 45.5f));
            a.InsertKeyAt(48, new Vector3(-2.5f, 4.75f, 51.5f));
            b.InsertKeyAt(1, new Vector3(2.5f, 4.75f, 60.5f));
            b.InsertKeyAt(48, new Vector3(2.5f, 4.75f, 51.5f));
            Find<KeyCheck>("KeyCheck_PawA").Check();
            Find<KeyCheck>("KeyCheck_PawB").Check();
            TL.SetFrame(1);
            yield return new WaitForSeconds(0.1f);
            Put(Polly, -2.5f, 5f, 45.8f);
            Put(Rick, -2.5f, 5f, 42f);
            TL.TogglePlay();
            yield return WaitFrame(48);
            Assert.Greater(Polly.transform.position.z, 50.5f, "paw A carried Polly to the middle");
            yield return Go(Polly, Vector3.right, 0.8f, jumpAt: 0.22f); // walk to A's edge, then hop
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(Polly.transform.position.x, 1f, "Polly hopped across to paw B");
            yield return WaitFrame(1);
            Assert.Greater(Polly.transform.position.z, 59f, $"paw B carried Polly to the far deck (Polly {Polly.transform.position}, B {Find<Grabbable>("PawB").Position}, grounded {Polly.Grounded} on {Polly.StandingOn})");
            Assert.Greater(Feet(Polly), 4.7f);
        }

        [UnityTest]
        public IEnumerator FullWalk_Publishes()
        {
            yield return Load(Scene);
            (string name, Vector3 f1, Vector3 f48)[] keys =
            {
                ("Carrier", new Vector3(0, -0.25f, 5.5f), new Vector3(0, -0.25f, 12.5f)),
                ("Lift", new Vector3(4, -0.25f, 26), new Vector3(4, 4.75f, 26)),
                ("Paw", new Vector3(4.5f, 4.75f, 35.5f), new Vector3(4.5f, 4.75f, 32.5f)),
                ("PawA", new Vector3(-2.5f, 4.75f, 45.5f), new Vector3(-2.5f, 4.75f, 51.5f)),
                ("PawB", new Vector3(2.5f, 4.75f, 60.5f), new Vector3(2.5f, 4.75f, 51.5f)),
            };
            foreach (var (name, f1, f48) in keys)
            {
                var an = Find<Animated>(name);
                an.InsertKeyAt(1, f1);
                an.InsertKeyAt(48, f48);
                Find<KeyCheck>("KeyCheck_" + name).Check();
            }
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, -1f, 5f, 69f);
            Put(Rick, 1f, 5f, 69f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Level.Published);
        }
    }
}
