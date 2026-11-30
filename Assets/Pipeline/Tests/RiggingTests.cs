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
            Assert.Less(Feet(Polly), 2.5f, "the islands are too far apart for Polly");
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
            yield return new WaitForFixedUpdate();
            foreach (var s in Object.FindObjectsByType<Slot>(FindObjectsSortMode.None)) s.Check();
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, 1f, 3f, 66f);
            Put(Rick, 3f, 3f, 66f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Level.Published);
        }

        /// <summary>
        /// PLAYTEST #1 (TongLin): Rick half-poses the spine, Polly runs up it and jumps off the tip into
        /// the next room. Both artists used to leave the frame. Now the camera keeps both in view with
        /// nothing hiding them, and Rick can still pose the spine flat.
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest1_SplitAcrossRooms_BothStayInViewAndSpineStillPoses()
        {
            yield return Load(Scene);
            var spine = Find<Rotatable>("SpineBone");
            Put(Rick, -1.5f, 0f, 2f);
            Put(Polly, 1.5f, 0f, 2f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Rick, Vector2.up, 50f / 70f);
            Assert.AreEqual(-45f, spine.Angle, 0.01f, "half-posed spine");

            yield return Go(Polly, Vector3.forward, 5f, jumpEvery: 0.8f);
            yield return new WaitForSeconds(2f); // let the camera settle
            Assert.Greater(Polly.transform.position.z, 12f, "repro: Polly jumped off the tip into the next room");
            AssertVisible(Polly);
            AssertVisible(Rick);

            yield return Operate(Rick, Vector2.up, 45f / 70f + 0.1f);
            Assert.AreEqual(0f, spine.Angle, 0.01f);
            Assert.IsTrue(SlotNamed("Spine").Done);
            yield return Go(Rick, Vector3.forward, 4f, until: () => Rick.transform.position.z > 13f);
            Assert.Greater(Rick.transform.position.z, 12.5f, "Rick follows across the posed spine");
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
    }
}
