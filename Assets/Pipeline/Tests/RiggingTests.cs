using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>Department 2, Rigging: Rick poses bones and controls, Polly's weight frees and shows things.</summary>
    public class RiggingTests
    {
        const string Scene = "2_Rigging";

        [TearDown] public void TearDown() => Release();

        [UnityTest]
        public IEnumerator RickPosesSpineIntoBridge_PollyCannotPose()
        {
            yield return Load(Scene);
            var spine = Find<Rotatable>("SpineBone");
            Assert.AreEqual(-90f, spine.Angle, 0.01f, "spine starts standing up");
            Put(Polly, 1.5f, 0f, 2f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Polly);
            Assert.IsNull(Belt(Polly).Active, "Polly holds no rigging tools");

            Put(Rick, -1.5f, 0f, 2f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Rick, Vector2.up, 90f / 70f + 0.1f);
            Assert.AreEqual(0f, spine.Angle, 0.01f);
            Assert.IsTrue(SlotNamed("Spine").Done);

            yield return Go(Polly, Vector3.forward, 3.5f, until: () => Polly.transform.position.z > 13f);
            Assert.Greater(Polly.transform.position.z, 12.5f, "Polly walks across the spine");
            Assert.Greater(Feet(Polly), -0.3f);
        }

        [UnityTest]
        public IEnumerator ShinNeedsPollysWeight_LegBecomesRamp()
        {
            yield return Load(Scene);
            var thigh = Find<Rotatable>("Thigh");
            var shin = Find<Rotatable>("Shin");
            Assert.IsTrue(shin.Constrained, "shin has no weights until Polly pins it");

            Put(Rick, -3f, 0f, 23.8f);
            Put(Polly, 0f, 0f, 18f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Rick, Vector2.down, 30f / 70f + 0.05f);
            Assert.AreEqual(-30f, thigh.Angle, 0.01f);

            // Rick stands on the thigh, next to the shin's joint.
            Put(Rick, -3f, 1.3f, 28.3f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Rick);
            Assert.IsNull(Belt(Rick).Active, "the shin can't be posed without weights");

            Put(Polly, 3f, 0f, 22f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(shin.Constrained);
            yield return Operate(Rick, Vector2.down, 30f / 70f + 0.05f);
            Assert.AreEqual(30f, shin.Angle, 0.01f);
            Assert.IsTrue(SlotNamed("Leg").Done);

            // Polly walks up the leg onto the 3 m shelf (Rick stays close: the artists can't split up).
            Put(Rick, 0f, 0f, 25f);
            Put(Polly, -3f, 0f, 24.5f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 4f, jumpEvery: 0.8f, until: () => Polly.transform.position.z > 35f && Feet(Polly) > 2.9f);
            Assert.Greater(Feet(Polly), 2.9f, "Polly reaches the shelf by the leg ramp");
        }

        /// <summary>
        /// PLAYTEST #11 (TongLin): with Rick still at the tail control, Polly couldn't walk onto the weight
        /// pin: it's about 20 m from him, past the 17 m leash, and the islands he needs only appear once
        /// she's on it. Tail allows 28 m while both artists are in it. (The test above puts Polly on the
        /// pin directly, which skips the leash.)
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest11_PollyWalksOntoThePin_WhileRickIsAtTheTailControl()
        {
            yield return Load(Scene);
            Put(Rick, 5f, 3f, 40.6f);     // at the tail control
            Put(Polly, 1f, 3f, 59f);      // just landed
            yield return new WaitForSeconds(0.3f);
            var island = Find<Visibility>("Island1");
            Assert.IsFalse(island.solid.activeSelf);
            var toPin = new Vector3(-3f - 1f, 0f, 61f - 59f).normalized;
            yield return Go(Polly, toPin, 3f, until: () => island.solid.activeSelf);
            Assert.IsTrue(island.solid.activeSelf, $"Polly reached the pin (at {Polly.transform.position}, Rick at {Rick.transform.position})");
        }

        [UnityTest]
        public IEnumerator TailControlCarriesPolly_PollysWeightShowsRicksIslands()
        {
            yield return Load(Scene);
            var tail = Find<Rotatable>("TailBone");
            Assert.AreEqual(180f, tail.Angle, 0.01f);
            Put(Polly, 0f, 3f, 48f);   // on the tail, which points back at the shelf
            Put(Rick, 5f, 3f, 40.6f);  // at the tail control
            yield return new WaitForSeconds(0.3f);
            yield return Operate(Rick, Vector2.left, 180f / 70f + 0.15f);
            Assert.AreEqual(0f, tail.Angle, 0.01f);
            Assert.IsTrue(SlotNamed("Tail").Done);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(Polly.transform.position.z, 51.5f, "the tail carried Polly across");
            Assert.Greater(Feet(Polly), 2.7f);

            // Polly hops to the landing and stands on the weight pin: Rick's islands appear.
            yield return Go(Polly, Vector3.forward, 2f, jumpAt: 0.02f, until: () => Polly.transform.position.z > 59.5f);
            Put(Polly, -3f, 3f, 61f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Find<Visibility>("Island1").solid.activeSelf);

            // Rick hops shelf -> island -> island -> landing, one leap at a time.
            yield return Leap(Rick, new Vector3(-5, 3, 43.7f), Vector3.forward, 0.7f);
            Assert.AreEqual(3f, Feet(Rick), 0.15f, "leap 1 lands on island 1");
            Assert.That(Rick.transform.position.z, Is.InRange(47f, 49.2f));
            yield return Leap(Rick, new Vector3(-5, 3, 48.6f), Vector3.forward, 0.7f);
            Assert.AreEqual(3f, Feet(Rick), 0.15f, "leap 2 lands on island 2");
            yield return Leap(Rick, new Vector3(-5, 3, 53.6f), Vector3.forward, 0.8f);
            Assert.Greater(Rick.transform.position.z, 58.2f, "leap 3 reaches the landing");
            Assert.AreEqual(3f, Feet(Rick), 0.15f);

            // Polly can't make the same first leap.
            yield return Leap(Polly, new Vector3(-5, 3, 43.7f), Vector3.forward, 0.6f);
            bool onIsland = Feet(Polly) > 2.5f && Polly.transform.position.z > 46.5f;
            Assert.IsFalse(onIsland, "the islands are too far apart for Polly (she falls short or the air wall holds her)");
        }

        /// <summary>
        /// PLAYTEST #2 (TongLin), case 1: Polly has crossed on the tail and then falls off the landing.
        /// She used to be sent back to the room start, behind the finished (locked) tail, and was stranded.
        /// Now she comes back where she last stood safely: the landing.
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest2_FallAfterCrossing_ReturnsToTheLandingNotTheStart()
        {
            yield return Load(Scene);
            Put(Polly, 0f, 3f, 48f);
            Put(Rick, 5f, 3f, 40.6f);
            yield return new WaitForSeconds(0.3f);
            yield return Operate(Rick, Vector2.left, 180f / 70f + 0.15f);
            Assert.IsTrue(SlotNamed("Tail").Done);
            yield return new WaitForSeconds(0.3f);
            yield return Go(Polly, Vector3.forward, 2f, jumpAt: 0.02f, until: () => Polly.transform.position.z > 59.5f);
            Put(Polly, -3f, 3f, 61f); // as in the tail test: on the landing
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Polly.transform.position.z, 58f, $"Polly is on the landing (room {Level.CurrentRoom?.name}, msg {Level.Message})");

            // She walks to the side of the landing: the air wall holds her at the edge.
            Rick.Revert(new Vector3(0f, 3f + Rick.HalfHeight + 0.02f, 52f)); // keep the leash slack
            yield return Go(Polly, Vector3.left, 2.5f);
            Assert.AreEqual(3f, Feet(Polly), 0.2f, "the air wall keeps her on the landing");
            Assert.Greater(Polly.AirWallHits, 0);

            // A fall still happens if something drops her (e.g. a short jump): put her over the void
            // (moved directly, not reverted, so she keeps her last safe footing).
            var over = Polly.transform.position + Vector3.left * 3f;
            Polly.Body.position = over; Polly.transform.position = over;
            yield return Go(Polly, Vector3.zero, 4f, until: () => Feet(Polly) < -1f);
            Assert.Less(Feet(Polly), 2f, "repro: Polly fell off the landing");
            yield return new WaitForSeconds(3f);
            Assert.Greater(Polly.transform.position.z, 58f, "back on the landing, not behind the locked tail");
            Assert.AreEqual(3f, Feet(Polly), 0.2f);
        }

        /// <summary>
        /// PLAYTEST #2 (TongLin), case 2: Polly falls off before reaching the landing, but the tail is
        /// finished and locks. Undo used to keep finished parts locked, so the room was stuck for good.
        /// Now undo reopens what was finished since the autosave, and the room can be solved again.
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest2_StrandedBehindLockedTail_UndoReopensTheRoom()
        {
            yield return Load(Scene);
            var tail = Find<Rotatable>("TailBone");
            var control = Find<Rotatable>("TailControl");
            Put(Polly, 0f, 3f, 48f);
            Put(Rick, 5f, 3f, 40.6f);
            yield return new WaitForSeconds(0.3f); // both in the Tail room: autosave

            yield return Operate(Rick, Vector2.left, 180f / 70f + 0.15f);
            Assert.IsTrue(SlotNamed("Tail").Done);
            Assert.IsTrue(control.Locked);

            // Polly drops into the void before stepping off the tail: she goes back to the room start.
            Polly.Revert(new Vector3(-6f, -2f, 50f));
            yield return new WaitForSeconds(2f);
            Assert.That(Polly.transform.position.z, Is.InRange(34f, 44f), $"repro: Polly is back on the start shelf (room {Level.CurrentRoom?.name})");
            yield return Act(Rick);
            StringAssert.Contains("locked", Belt(Rick).Feedback, "repro: the finished tail can't be swung back");

            Level.Undo();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(SlotNamed("Tail").Done, "undo reopens the tail finished since the autosave");
            Assert.IsFalse(control.Locked);
            Assert.AreEqual(180f, tail.Angle, 0.01f, "the tail swings back to its autosaved pose");
            StringAssert.Contains("reopened", Level.Message);

            // The room can be solved again.
            Put(Polly, 0f, 3f, 48f);
            Put(Rick, 5f, 3f, 40.6f);
            yield return new WaitForSeconds(0.3f);
            yield return Operate(Rick, Vector2.left, 180f / 70f + 0.15f);
            Assert.IsTrue(SlotNamed("Tail").Done);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(Polly.transform.position.z, 51.5f, "the tail carries Polly across again");
        }

        /// <summary>A part finished before the autosave stays finished: undo only rewinds to the autosave.</summary>
        [UnityTest]
        public IEnumerator UndoKeepsPartsFinishedBeforeTheAutosave()
        {
            yield return Load(Scene);
            var spine = Find<Rotatable>("SpineBone");
            Put(Rick, -1.5f, 0f, 2f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Rick, Vector2.up, 90f / 70f + 0.1f);
            Assert.IsTrue(SlotNamed("Spine").Done);
            Put(Polly, -1f, 0f, 14f);
            Put(Rick, 1f, 0f, 14f);
            yield return new WaitForSeconds(0.3f); // both in the Leg room: autosave
            Level.Undo();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(SlotNamed("Spine").Done, "the spine was finished before this autosave");
            Assert.IsTrue(spine.Locked);
        }

        [UnityTest]
        public IEnumerator UndoRestoresBoneChain()
        {
            yield return Load(Scene);
            var thigh = Find<Rotatable>("Thigh");
            Put(Rick, -3f, 0f, 23.8f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Rick, Vector2.down, 0.3f);
            Assert.Less(thigh.Angle, -10f);
            Level.Undo();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0f, thigh.Angle, 0.01f);
            var shinPos = Find<Motion>("Shin").Position;
            Assert.AreEqual(31f, shinPos.z, 0.05f, "the shin follows its thigh back");
        }

        [UnityTest]
        public IEnumerator FullRig_Publishes()
        {
            yield return Load(Scene);
            Find<Rotatable>("SpineBone").Set(0f);
            Find<Rotatable>("Thigh").Set(-30f);
            Find<Rotatable>("Shin").Set(30f);
            Find<Rotatable>("TailControl").Set(0f);
            Find<Rotatable>("Femur").Set(0f);
            Find<Rotatable>("Tibia").Set(0f);
            Find<Rotatable>("WhipControl").Set(0f);
            yield return new WaitForFixedUpdate();
            foreach (var s in Object.FindObjectsByType<Slot>(FindObjectsSortMode.None)) s.Check();
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, 1f, 3f, 95f);
            Put(Rick, 3f, 3f, 95f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Level.Published);
        }

        /// <summary>
        /// PLAYTEST #1 (TongLin): Rick half-poses the spine, Polly runs up it and tries to jump off the tip
        /// into the next room. That shortcut is now closed by a barrier that only clears when the spine
        /// matches its ghost; both artists stay in view throughout, and the intended solution still works.
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest1_HalfPosedSpineShortcutIsBlocked_BothStayInView()
        {
            yield return Load(Scene);
            var spine = Find<Rotatable>("SpineBone");
            var barrier = GameObject.Find("SpineBarrier");
            Assert.IsNotNull(barrier, "spine barrier exists");
            Put(Rick, -1.5f, 0f, 2f);
            Put(Polly, 1.5f, 0f, 2f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Rick, Vector2.up, 50f / 70f);
            Assert.AreEqual(-45f, spine.Angle, 0.01f, "half-posed spine");

            // Try the shortcut at several part-poses: run up and keep jumping toward the far side.
            foreach (float extra in new[] { 0f, 15f, 30f })
            {
                if (extra > 0f) yield return Operate(Rick, Vector2.up, 15f / 70f);
                Put(Polly, 1.5f, 0f, 2f);
                yield return new WaitForSeconds(0.2f);
                float furthest = 0f;
                yield return Go(Polly, Vector3.forward, 5f, jumpEvery: 0.8f, until: () =>
                {
                    furthest = Mathf.Max(furthest, Polly.transform.position.z);
                    return false;
                });
                yield return new WaitForSeconds(1f);
                Assert.Less(furthest, 12.4f, $"Polly must not get past the barrier with the spine at {spine.Angle}°");
                Assert.Less(Polly.transform.position.z, 12.2f, "Polly is still on the Spine side");
                AssertVisible(Polly);
                AssertVisible(Rick);
            }

            Assert.AreNotEqual(0f, spine.Angle, "not posed yet");
            Assert.IsFalse(SlotNamed("Spine").Done);
            Put(Polly, 1.5f, 0f, 2f);
            Put(Rick, -1.5f, 0f, 2f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Rick, Vector2.up, 90f / 70f);
            Assert.AreEqual(0f, spine.Angle, 0.01f);
            Assert.IsTrue(SlotNamed("Spine").Done);
            yield return null;
            Assert.IsFalse(barrier.GetComponent<Visibility>().solid.activeSelf, "barrier clears once the spine matches");
            yield return Go(Polly, Vector3.forward, 4f, until: () => Polly.transform.position.z > 13f);
            Assert.Greater(Polly.transform.position.z, 12.5f, "Polly crosses the posed spine");
            yield return Go(Rick, Vector3.forward, 4f, until: () => Rick.transform.position.z > 13f);
            Assert.Greater(Rick.transform.position.z, 12.5f, "Rick follows");
            AssertVisible(Polly);
            AssertVisible(Rick);
        }

        static void AssertVisible(Avatar a)
        {
            var cam = Camera.main;
            Vector3 v = cam.WorldToViewportPoint(a.transform.position);
            Assert.IsTrue(v.z > 0 && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f,
                          $"{a.artist} is off-screen (viewport {v})");
            var shot = cam.GetComponent<ShotCamera>();
            Vector3 from = cam.transform.position, d = a.transform.position - from;
            foreach (var h in Physics.RaycastAll(from, d.normalized, d.magnitude - 0.8f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.rigidbody != null && h.rigidbody.GetComponent<Avatar>() != null) continue;
                foreach (var r in h.collider.GetComponentsInChildren<Renderer>())
                    Assert.IsTrue(!r.enabled || shot.IsFaded(r), $"{h.collider.name} hides {a.artist}");
            }
        }

        // ---------------- Room 4, "Pounce" (review) ----------------

        [UnityTest]
        public IEnumerator Pounce_WhipThenPinThenForeleg()
        {
            yield return Load(Scene);
            var femur = Find<Rotatable>("Femur");
            var tibia = Find<Rotatable>("Tibia");
            Assert.IsTrue(tibia.Constrained, "the tibia has no weights yet");

            // 1. Polly rides the whip; Rick turns its control.
            Put(Polly, 4.5f, 3f, 73.4f);
            Put(Rick, 6f, 3f, 71.6f, 180f);
            yield return new WaitForSeconds(0.3f);
            yield return Operate(Rick, Vector2.left, 180f / 70f + 0.15f);
            Assert.IsTrue(SlotNamed("Whip").Done);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(Polly.transform.position.z, 84f, "the whip carried Polly over");
            Assert.Greater(Feet(Polly), 2.7f);

            // 2. Polly walks to the pin in the den.
            yield return Go(Polly, Vector3.forward, 1.5f, until: () => Polly.transform.position.z > 86.6f);
            Put(Polly, -4f, 3f, 87.6f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(tibia.Constrained, "Polly's weight frees the tibia");

            // 3. Rick poses the femur flat from the landing, walks out and poses the tibia from the tip.
            Put(Rick, -4f, 3f, 71f, 0f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Rick, Vector2.up, 80f / 70f + 0.1f);
            Assert.AreEqual(0f, femur.Angle, 0.01f);
            Put(Rick, -4f, 3f, 77.8f, 0f);
            yield return new WaitForSeconds(0.3f);
            yield return Operate(Rick, Vector2.down, 80f / 70f - 0.05f); // the 15° snap lands it on 0
            Assert.AreEqual(0f, tibia.Angle, 0.01f);
            Assert.IsTrue(SlotNamed("Foreleg").Done);
            yield return Go(Rick, Vector3.forward, 4f, until: () => Rick.transform.position.z > 87f);
            Assert.Greater(Rick.transform.position.z, 86.5f, "Rick walks the foreleg into the den");
            Assert.AreEqual(3f, Feet(Rick), 0.2f);
        }

        [UnityTest]
        public IEnumerator Pounce_Shortcuts_Fail()
        {
            yield return Load(Scene);
            var femur = Find<Rotatable>("Femur");
            Put(Polly, 0f, 3f, 66f);
            femur.Set(0f);
            Find<Rotatable>("WhipControl").Set(0f);
            yield return new WaitForFixedUpdate();

            // The tibia can't be posed without Polly on the pin.
            Put(Rick, -4f, 3f, 77.8f, 0f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Rick);
            Assert.IsNull(Belt(Rick).Active, "no weights, no posing");

            // From the femur's tip: not to the den (7 m), not to the whip (6 m to the side).
            yield return Leap(Rick, new Vector3(-4, 3, 78.6f), Vector3.forward, 0.8f);
            Assert.IsFalse(Feet(Rick) > 2.5f && Rick.transform.position.z > 82f, "Rick can't jump 7 m to the den");
            yield return Leap(Rick, new Vector3(-3f, 3, 80f), Vector3.right, 0.8f);
            Assert.IsFalse(Feet(Rick) > 2.5f && Rick.transform.position.x > 3f, "Rick can't jump across to the whip");

            // Rick can't ride the whip: he is the only one who can turn it.
            Find<Rotatable>("WhipControl").Set(180f);
            yield return new WaitForFixedUpdate();
            Put(Rick, 4.5f, 3f, 74f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Rick);
            Assert.IsNull(Belt(Rick).Active, "the whip control is out of reach from the whip");
        }
    }
}
