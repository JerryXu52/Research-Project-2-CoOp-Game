using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>The Getting Started department and the guidance layer (room tips, hints, feedback).</summary>
    public class GuidanceTests
    {
        const string Tutorial = "0_GettingStarted";

        [TearDown] public void TearDown() => Release();

        static Guide G => Object.FindAnyObjectByType<Guide>();

        [UnityTest]
        public IEnumerator Tutorial_HasNoDeadline_AndShowsTheFirstRoomsTips()
        {
            yield return Load(Tutorial);
            Assert.IsFalse(Level.HasDeadline, "practice file has no deadline");
            Level.AddElapsed(9999f);
            yield return null;
            Assert.IsFalse(Level.Failed);
            Assert.IsTrue(G.tutorial);
            Assert.IsNotNull(G.CurrentGuide);
            Assert.AreEqual("1 · Moving", G.CurrentGuide.title);
        }

        [UnityTest]
        public IEnumerator Hints_EscalateWhileUnsolved()
        {
            yield return Load(Tutorial);
            var g = G.CurrentGuide;
            Assert.AreEqual(1, g.TierAfter(5f));
            Assert.AreEqual(2, g.TierAfter(g.tier2After + 1f));
            Assert.AreEqual(3, g.TierAfter(g.tier3After + 1f));
            StringAssert.Contains(g.tip3, g.TipsAfter(g.tier3After + 1f));
            StringAssert.DoesNotContain(g.tip3, g.TipsAfter(5f));
        }

        [UnityTest]
        public IEnumerator Feedback_ExplainsWhyAPressDidNothing()
        {
            yield return Load(Tutorial);
            // Rick presses act at Polly's block: it's not his tool.
            Put(Rick, -3f, 1f, 19.2f);
            Put(Polly, 2f, 1f, 17f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            StringAssert.Contains("Only Polly", Belt(Rick).Feedback);
            // Pressing act in empty space says so.
            Put(Rick, 0f, 0f, -5f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            StringAssert.Contains("Nothing to use", Belt(Rick).Feedback);
        }

        [UnityTest]
        public IEnumerator Tutorial_IsSolvable_AndPublishes()
        {
            yield return Load(Tutorial);
            // Room 1: Rick climbs to the ledge and opens the door.
            Put(Polly, 0f, 1f, 9f);
            Put(Rick, 5f, 1f, 7.4f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Rick, Vector3.forward, 1f, jumpAt: 0.02f, until: () => Rick.Grounded && Feet(Rick) > 2.8f);
            Assert.Greater(Feet(Rick), 2.8f, "Rick reaches the high ledge");
            Put(Rick, 5f, 3f, 10.3f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsFalse(Find<Visibility>("DoorWall").solid.activeSelf, "the door opened");
            Put(Polly, -1f, 1f, 13.5f);
            Put(Rick, 1f, 1f, 13.5f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 0.6f);
            yield return Go(Rick, Vector3.forward, 0.5f);
            Assert.IsTrue(Find<ReachZone>("Checkpoint_Warm-up").Done, "both walked through the door");

            // Room 2: Polly drives the block into its ghost (3 m right, 2 m forward).
            Put(Polly, -3f, 1f, 18.8f);
            Put(Rick, 2f, 1f, 17f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Polly);
            Assert.IsNotNull(Belt(Polly).Active, "Polly selected the block");
            yield return Go(Polly, Vector3.right, 3f / 3.5f + 0.05f);
            yield return Go(Polly, Vector3.forward, 2f / 3.5f + 0.05f);
            yield return Act(Polly);
            Assert.IsTrue(SlotNamed("Practice block").Done);

            // Room 3: Rick rides the ferry, then lowers the bridge for Polly.
            Put(Rick, 0f, 1f, 35.5f);
            Put(Polly, 0f, 1f, 33.2f);
            yield return new WaitForSeconds(0.3f);
            yield return Operate(Polly, Vector2.up, 7f / 3.5f + 0.1f);
            Assert.Greater(Rick.transform.position.z, 41f, "Rick rode the ferry");
            Put(Rick, 2f, 1f, 45.5f);
            yield return new WaitForSeconds(0.3f);
            yield return Operate(Rick, Vector2.down, 90f / 70f + 0.1f);
            Assert.IsTrue(SlotNamed("Bridge").Done, $"bridge angle {Find<Rotatable>("BridgeBone").Angle}");

            // Room 4: the cube, then publish.
            Find<Grabbable>("DefaultCube").TryMoveTo(new Vector3(2, 1.5f, 56));
            SlotNamed("Cube").Check();
            Put(Polly, -1f, 1f, 62f);
            Put(Rick, 1f, 1f, 62f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Level.DeliverableDone, "warm-up + block + bridge + cube");
            Assert.IsTrue(Level.Published);
        }

        [UnityTest]
        public IEnumerator EveryDepartmentRoomHasGuidance()
        {
            foreach (var scene in new[] { "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" })
            {
                yield return Load(scene);
                foreach (var room in Object.FindObjectsByType<Room>(FindObjectsSortMode.None))
                {
                    var g = room.GetComponent<RoomGuide>();
                    Assert.IsNotNull(g, $"{scene}/{room.name} has no guide");
                    Assert.IsNotEmpty(g.goal);
                    Assert.IsNotEmpty(g.tip1);
                }
            }
        }
    }
}
