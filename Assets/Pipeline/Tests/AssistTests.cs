using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>
    /// v0.30: room shapes and the assistant's verbs.
    /// - Every department room has a side area (balcony, terrace, sunken bay, L-wing or a deck with a
    ///   hole) and a file glitch in it. The shapes can be reached and left by the artist they're for.
    /// - Glitches: only the artist without tools fixes them where there is one; +10 s each.
    /// - Snap: the partner snaps an "almost" part into its ghost.
    /// (No-shortcut coverage for the new floors: AirWallTests sweeps their edges, and every
    /// department's puzzle tests still check the shortcuts that must stay impossible.)
    /// </summary>
    public class AssistTests
    {
        [SetUp] public void SetUp() { Progress.Prefix = "PipelineTest."; Session.ResetRun(); }
        [TearDown] public void TearDown() { Release(); Glitch.Enabled = true; }

        static readonly string[] Departments = { "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" };

        [UnityTest]
        public IEnumerator EveryRoom_HasASideArea_WithAGlitchInIt()
        {
            foreach (var scene in Departments)
            {
                yield return Load(scene, glitches: true);
                yield return null;
                var rooms = Object.FindObjectsByType<Room>(FindObjectsSortMode.None);
                Assert.AreEqual(rooms.Length, Glitch.All.Count, $"{scene}: one glitch per room");
                foreach (var g in Glitch.All)
                {
                    var room = Room.At(g.transform.position);
                    Assert.IsNotNull(room, $"{scene} glitch {g.index} is inside a room");
                    Assert.IsTrue(Physics.Raycast(g.transform.position, Vector3.down, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore),
                                  $"{scene} glitch {g.index} floats over nothing");
                    bool side = Mathf.Abs(hit.point.x) > 7.05f || hit.collider.name.Contains("Strip");
                    Assert.IsTrue(side, $"{scene} glitch {g.index} sits on {hit.collider.name}, not a side area");
                }
            }
        }

        [UnityTest]
        public IEnumerator Modeling_OnlyRick_FixesGlitches_AndWinsTime()
        {
            yield return Load("1_Modeling", glitches: true);
            var g = Glitch.All.First(x => x.index == 1);           // in the Body room's sunken bay
            Put(Polly, 8.5f, -1f, 14.2f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Polly);
            Assert.IsFalse(g.Fixed, "Polly holds the tools: glitches are Rick's job");
            StringAssert.Contains("Rick's job", Belt(Polly).Feedback);

            Put(Polly, 0f, 0f, 13f);
            Put(Rick, 8.5f, -1f, 14.2f);
            yield return new WaitForSeconds(0.2f);
            float before = Level.Remaining;
            yield return Act(Rick);
            yield return null;
            Assert.IsTrue(g == null || g.Fixed, "Rick fixed it");
            Assert.AreEqual(1, Session.Glitches);
            Assert.Greater(Level.Remaining, before + Glitch.Bonus - 1f, "+10 s on the clock");
        }

        [UnityTest]
        public IEnumerator Animation_EitherArtist_FixesGlitches()
        {
            yield return Load("3_Animation", glitches: true);
            var g = Glitch.All.First(x => x.index == 1);           // LiftAndPaw's sunken bay
            Put(Polly, -8.5f, -1f, 17.2f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Polly);
            yield return null;
            Assert.AreEqual(1, Session.Glitches, "both hold tools here, so either can fix");
        }

        [UnityTest]
        public IEnumerator Snap_ThePartnerSnapsAnAlmostPart_ButNotAFarOne()
        {
            yield return Load("1_Modeling");
            var head = Find<Grabbable>("HeadBlock");
            var slot = SlotNamed("Head");
            Put(Polly, -4f, 0f, 3.2f);
            Put(Rick, 1.5f, 0f, 3.3f);
            yield return new WaitForSeconds(0.2f);

            yield return Act(Polly);
            Assert.AreEqual(head, Belt(Polly).Active);
            yield return Hold(Polly, Vector2.right, 2f / 3.5f);      // half way: not almost
            Assert.IsFalse(slot.Almost);
            yield return Act(Rick);
            Assert.IsFalse(slot.Done, "nothing to snap while the part is far off");
            Assert.AreEqual(head, Belt(Polly).Active, "Polly is still driving");

            yield return Hold(Polly, Vector2.right, 2f / 3.5f + 0.05f);
            yield return Hold(Polly, Vector2.up, 2f / 3.5f - 0.1f);   // stop a little short of the ghost
            Assert.IsTrue(slot.Almost, $"almost ({head.Position})");
            Assert.IsFalse(slot.Done);
            yield return Act(Rick);
            yield return null;
            Assert.IsTrue(slot.Done, "Rick snapped it home");
            Assert.Less(Vector3.Distance(new Vector3(0, -1, 7), head.Position), 0.02f);
            Assert.IsNull(Belt(Polly).Active, "Polly's operation ended with the snap");
            Assert.IsFalse(Polly.Operating);
            Assert.AreEqual(1, Session.Snaps);
        }

        [UnityTest]
        public IEnumerator Balcony_RickJumpsUp_PollyCannot()
        {
            yield return Load("1_Modeling");
            Put(Polly, 0f, 0f, -5f);
            yield return Leap(Rick, new Vector3(-5.8f, 0f, -3.75f), Vector3.left, 0.7f);
            yield return Land(Rick);
            Assert.AreEqual(2.2f, Feet(Rick), 0.15f, "Rick reaches the 2.2 m balcony");
            yield return Leap(Polly, new Vector3(-5.8f, 0f, -3.75f), Vector3.left, 0.7f);
            yield return Land(Polly);
            Assert.AreEqual(0f, Feet(Polly), 0.15f, "Polly can't: the balcony is Rick's");
        }

        [UnityTest]
        public IEnumerator SunkenBay_PollyClimbsBackOut()
        {
            yield return Load("4_Lighting");
            Put(Rick, 0f, 0f, 19f);
            yield return Leap(Polly, new Vector3(8.3f, -1f, 21.5f), Vector3.left, 0.7f);
            yield return Land(Polly);
            Assert.AreEqual(0f, Feet(Polly), 0.15f, "out of the 1 m bay");
            Assert.Less(Polly.transform.position.x, 7f);
        }

        [UnityTest]
        public IEnumerator Terrace_PollyClimbsBothSteps_InRigging()
        {
            yield return Load("2_Rigging");
            Put(Rick, 0f, 0f, -5f);
            yield return Leap(Polly, new Vector3(6f, 0f, -1.5f), Vector3.right, 0.6f);
            yield return Land(Polly);
            Assert.AreEqual(0.6f, Feet(Polly), 0.15f, "first step");
            yield return Leap(Polly, new Vector3(8.5f, 0.6f, -2.5f), Vector3.back, 0.6f);
            yield return Land(Polly);
            Assert.AreEqual(1.2f, Feet(Polly), 0.15f, "top of the terrace, where the glitch is");
        }

        [UnityTest]
        public IEnumerator Yard_TheStripGoesRoundTheHole_AndNobodyWalksIntoIt()
        {
            yield return Load("2_Rigging");
            Put(Rick, 3f, 0f, 13f);
            Put(Polly, -6.25f, 0f, 14.5f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 1.6f);
            Assert.Greater(Polly.transform.position.z, 20f, "along the strip past the hole");
            Assert.AreEqual(0f, Feet(Polly), 0.15f);

            Put(Polly, -4f, 0f, 14.5f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 1.5f);
            Assert.Less(Polly.transform.position.z, 16.3f, "the air wall stops her at the hole");
            Assert.AreEqual(0f, Feet(Polly), 0.15f);
        }
    }
}
