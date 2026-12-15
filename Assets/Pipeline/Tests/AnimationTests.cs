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

        /// <summary>
        /// PLAYTEST #13 (TongLin): the lift was left up at the shelf (5 m), out of Polly's 3.5 m reach from the
        /// floor and with no key to bring it down, so she was stranded. The lift can be reached from 6 m.
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest13_PollyCanBringTheLiftDown_FromTheFloor()
        {
            yield return Load(Scene);
            var lift = Find<Grabbable>("Lift");
            lift.ForcePosition(new Vector3(4, 4.75f, 26));
            Put(Rick, -4f, 0f, 18f);
            Put(Polly, 4f, 0f, 23.8f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(lift, Belt(Polly).Target, "Polly can select the raised lift from the floor");
            yield return Operate(Polly, Vector2.down, 5f / 3.5f + 1f);
            Assert.Less(lift.Position.y, 1f, $"and bring it back down (at {lift.Position})");
        }

        /// <summary>
        /// PLAYTEST #13 (TongLin): the lift comes keyed low at frame 1, and that key can't be replaced, so
        /// "go to start" always brings it down, even after a wrong key left it up at the shelf.
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest13_LiftIsKeyedLowAtFrame1_SoGoToStartAlwaysBringsItDown()
        {
            yield return Load(Scene);
            yield return null;
            var lift = Find<Animated>("Lift");
            var grab = lift.GetComponent<Grabbable>();
            var tl = Timeline.Current;
            Assert.IsTrue(lift.TryGetKey(tl.startFrame, out var low), "keyed at frame 1 from the start");
            Assert.AreEqual(-0.25f, low.y, 0.01f, "in its low pose");

            // A wrong key: raised and keyed at frame 12, then Rick tries to key it high at frame 1 as well.
            var high = new Vector3(4, 4.75f, 26);
            tl.SetFrame(12);
            grab.ForcePosition(high);
            lift.InsertKey(12);
            tl.SetFrame(tl.startFrame);
            grab.ForcePosition(high);
            lift.InsertKey(tl.startFrame);
            Assert.IsTrue(lift.TryGetKey(tl.startFrame, out var still));
            Assert.AreEqual(-0.25f, still.y, 0.01f, "the frame-1 key can't be replaced");

            // Go to start: back down.
            tl.SetFrame(20);
            tl.SetFrame(tl.startFrame);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(-0.25f, grab.Position.y, 0.05f, "go to start brings the lift down");
        }

        /// <summary>
        /// PLAYTEST #15 (TongLin): in Relay one artist ends up on each deck, more than 17 m apart, and the
        /// leash froze them. The room allows 30 m while both are in it.
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest15_RelayLetsTheArtistsBeOnOppositeDecks()
        {
            yield return Load(Scene);
            Put(Rick, 4f, 5f, 64f);      // far deck
            Put(Polly, 0f, 5f, 43.5f);   // start deck, ~20.5 m away
            yield return new WaitForSeconds(0.3f);
            yield return Go(Polly, Vector3.back, 0.8f);
            Vector3 apart = Rick.transform.position - Polly.transform.position;
            apart.y = 0f;
            Assert.Greater(apart.magnitude, 23f, $"Polly walks further back along the deck (at {Polly.transform.position})");
        }

        /// <summary>Debug Shift+J (TongLin): skipping a room finishes its parts, so the department can still publish.</summary>
        [UnityTest]
        public IEnumerator DebugSkipRoom_FinishesTheRoomsItSkips()
        {
            yield return Load(Scene);
            yield return null;
            for (int i = 0; i < 3; i++)
            {
                Level.SkipRoom();
                yield return new WaitForSeconds(0.2f);
            }
            Assert.AreEqual("Room_Cycle", Level.CurrentRoom.name, "three skips: Two Keys, Lift and Paw, Relay");
            Assert.AreEqual(5, Level.DoneCount, "carrier, lift, paw, paw A and paw B are done");
            Assert.IsTrue(Find<KeyCheck>("KeyCheck_PawB").Done);
        }

        /// <summary>
        /// PLAYTEST #12 (TongLin): "go to start" and "go to end" looked the same, so players pressed the
        /// wrong one. Start takes the first-frame colour, end the last-frame colour, and the prompt says
        /// what the button does instead of "use".
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest12_StartAndEndButtons_LookDifferent_AndSayWhatTheyDo()
        {
            yield return Load(Scene);
            yield return null;
            var start = Find<TimelineButton>("Timeline_ToStart");
            var end = Find<TimelineButton>("Timeline_ToEnd");
            AssertColor(Palette.OnionFirst, Selectable.ShownColor(start.icon), "go to start: the first frame's colour");
            AssertColor(Palette.OnionLast, Selectable.ShownColor(end.icon), "go to end: the last frame's colour");
            Assert.AreEqual("jump to start", Hud.Verb(start));
            Assert.AreEqual("jump to end", Hud.Verb(end));
        }

        // A colour read back from a MaterialPropertyBlock has been through gamma -> linear -> gamma, so it's a rounding error off.
        static void AssertColor(Color expected, Color actual, string message)
        {
            for (int i = 0; i < 4; i++) Assert.AreEqual(expected[i], actual[i], 0.002f, message);
        }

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
                ("Hoist", new Vector3(4, 4.75f, 76.5f), new Vector3(4, 9.75f, 76.5f)),
                ("Stride", new Vector3(4, 9.75f, 87.5f), new Vector3(4, 9.75f, 80.5f)),
            };
            foreach (var (name, f1, f48) in keys)
            {
                var an = Find<Animated>(name);
                an.InsertKeyAt(1, f1);
                an.InsertKeyAt(48, f48);
                Find<KeyCheck>("KeyCheck_" + name).Check();
            }
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, -1f, 10f, 98f);
            Put(Rick, 1f, 10f, 98f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Level.Published);
        }

        // ---------------- Room 4, "Cycle" (review) ----------------

        [UnityTest]
        public IEnumerator Cycle_FullSolution_StagedFromThePerch()
        {
            yield return Load(Scene);
            var hoist = Find<Animated>("Hoist");
            var hoistGrab = hoist.GetComponent<Grabbable>();
            var stride = Find<Animated>("Stride");
            var strideGrab = stride.GetComponent<Grabbable>();
            TL.SetFrame(1);

            // 1. Rick keys the hoist low at frame 1 from the deck.
            Put(Polly, 1.5f, 5f, 73.3f);
            Put(Rick, 4f, 5f, 73.6f, 0f);
            yield return new WaitForSeconds(0.25f);
            yield return Act(Rick);
            Assert.IsTrue(hoist.TryGetKey(1, out _), "hoist keyed at frame 1");

            // 2. Frame 48: Polly raises the hoist with Rick riding it.
            TL.SetFrame(48);
            yield return new WaitForFixedUpdate();
            yield return Leap(Rick, new Vector3(4f, 5, 73.6f), Vector3.forward, 0.35f);
            yield return Land(Rick);
            Assert.AreEqual(5f, Feet(Rick), 0.2f, "Rick hops onto the low hoist");
            Put(Polly, 4f, 5f, 73.3f, 0f);
            yield return new WaitForSeconds(0.25f);
            yield return Act(Polly);
            Assert.AreEqual(hoistGrab, Belt(Polly).Active);
            yield return DriveUntil(Polly, Vector3.up, () => hoistGrab.Position.y > 9.72f);
            yield return Act(Polly);
            Assert.AreEqual(9.75f, hoistGrab.Position.y, 0.1f);
            Assert.AreEqual(10f, Feet(Rick), 0.25f, "Rick rode the hoist up");

            // 3. Rick hops onto the perch and keys the hoist (south end) and the stride (north end) at 48.
            yield return Leap(Rick, new Vector3(3.2f, 10, 76.6f), Vector3.left, 0.3f);
            yield return Land(Rick);
            Assert.AreEqual(10f, Feet(Rick), 0.2f, "Rick is on the perch");
            Put(Rick, 2f, 10f, 76.6f, 90f);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(hoist, Belt(Rick).Target, "south end of the perch targets the hoist");
            yield return Act(Rick);
            Put(Rick, 2f, 10f, 78.3f, 30f);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(stride, Belt(Rick).Target, "north end targets the stride");
            yield return Act(Rick);
            Assert.IsTrue(stride.TryGetKey(48, out var s48) && Mathf.Abs(s48.z - 80.5f) < 0.1f, "stride keyed by the perch at 48");

            // 4. Polly comes up by playback: frame 1 (hoist low), she boards, play, hop to the perch at 48.
            TL.SetFrame(1);
            yield return new WaitForFixedUpdate();
            yield return Leap(Polly, new Vector3(4f, 5, 73.6f), Vector3.forward, 0.35f);
            yield return Land(Polly);
            Assert.AreEqual(5f, Feet(Polly), 0.2f, "Polly boards the low hoist");
            TL.TogglePlay();
            yield return WaitFrame(48, 4f);
            yield return Leap(Polly, new Vector3(3.2f, 10, 76.8f), Vector3.left, 0.3f);
            yield return Land(Polly);
            TL.TogglePlay(); // pause
            Assert.AreEqual(10f, Feet(Polly), 0.2f, "Polly is on the perch");

            // 5. Frame 1. Rick boards the stride; Polly slides it to the ridge; Rick keys it there.
            TL.SetFrame(1);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(80.5f, strideGrab.Position.z, 0.05f);
            Put(Rick, 4f, 10f, 80.6f);
            Put(Polly, 2f, 10f, 78.2f, 30f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Polly);
            Assert.AreEqual(strideGrab, Belt(Polly).Active, $"Polly targets {Belt(Polly).Target}");
            yield return DriveUntil(Polly, Vector3.forward, () => strideGrab.Position.z > 87.45f);
            yield return Act(Polly);
            Assert.Greater(Rick.transform.position.z, 86f, "Rick rode the stride");
            yield return Leap(Rick, Rick.transform.position - Vector3.up * Rick.HalfHeight, Vector3.forward, 0.4f);
            yield return Land(Rick);
            Assert.AreEqual(10f, Feet(Rick), 0.2f);
            Assert.Greater(Rick.transform.position.z, 89f, "Rick hops onto the ridge");
            Put(Rick, 4f, 10f, 89.6f, 180f);
            yield return new WaitForSeconds(0.25f);
            yield return Act(Rick);
            Assert.IsTrue(Find<KeyCheck>("KeyCheck_Stride").Done, "stride keyed at the ridge at frame 1");
            Assert.IsTrue(Find<KeyCheck>("KeyCheck_Hoist").Done);

            // 6. Play: the stride comes to the perch at 48; Polly boards in the hold and rides it over.
            TL.TogglePlay();
            yield return WaitFrame(48, 4f);
            yield return Leap(Polly, new Vector3(2f, 10, 78.2f), new Vector3(0.6f, 0, 0.8f).normalized, 0.3f);
            yield return Land(Polly);
            Assert.AreEqual(10f, Feet(Polly), 0.25f, "Polly boards the stride");
            yield return WaitFrame(1, 6f);
            yield return Go(Polly, Vector3.forward, 2f, until: () => Polly.transform.position.z > 90f);
            Assert.AreEqual(10f, Feet(Polly), 0.2f);
            Assert.Greater(Polly.transform.position.z, 89.5f, "Polly reaches the ridge");
        }

        [UnityTest]
        public IEnumerator Cycle_Shortcuts_Fail()
        {
            yield return Load(Scene);
            var hoistGrab = Find<Animated>("Hoist").GetComponent<Grabbable>();
            var stride = Find<Animated>("Stride");
            hoistGrab.TryMoveTo(new Vector3(4, 9.75f, 76.5f));
            yield return new WaitForFixedUpdate();
            Put(Polly, 0f, 5f, 73f);
            // Nobody keys what they stand on.
            Put(Rick, 4f, 10f, 80.6f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Rick);
            Assert.AreEqual(0, stride.KeyCount, "Rick can't key the stride he stands on");
            // The ridge is out of reach from the hoist, the perch and the stride's perch-side pose.
            yield return Leap(Rick, new Vector3(4, 10, 81.8f), Vector3.forward, 0.8f);
            yield return Land(Rick);
            Assert.IsFalse(Feet(Rick) > 8f && Rick.transform.position.z > 88f, "Rick can't jump 7 m from the stride to the ridge");
            yield return Leap(Rick, new Vector3(1.5f, 10, 78.3f), Vector3.forward, 0.8f);
            yield return Land(Rick);
            Assert.IsFalse(Rick.transform.position.z > 89f && Feet(Rick) > 9.5f, "nor from the perch");
            // The deck is 5 m below the perch: nobody climbs it.
            yield return Leap(Rick, new Vector3(0.8f, 5, 73.8f), Vector3.forward, 0.5f);
            yield return Land(Rick);
            Assert.Less(Feet(Rick), 9f, "Rick can't jump 5 m up to the perch");
        }
    }
}
