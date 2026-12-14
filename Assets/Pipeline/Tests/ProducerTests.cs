using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>
    /// v0.29 (producer review, docs/PRODUCER_REVIEW.md): feedback, communication, replay goals and art.
    /// - A part reads warmer as it nears its target and says "almost" (the target itself isn't drawn since v0.32).
    /// - Pings point things out to your partner.
    /// - The client rates every delivery 1-3 paws (delivered, on time, every treat).
    /// - The treat is the Blender token; set dressing no longer uses the gameplay colours.
    /// </summary>
    public class ProducerTests
    {
        const string Modeling = "1_Modeling";

        [SetUp] public void SetUp() { Progress.Prefix = "PipelineTest."; Progress.ResetAll(); Treat.ResetAll(); Session.ResetRun(); }

        [TearDown]
        public void TearDown()
        {
            Release();
            Treat.ResetAll();
            Progress.ResetAll();
            Session.Deadline = DeadlineMode.Studio;
        }

        [UnityTest]
        public IEnumerator Closeness_RisesAsThePartGetsClose_AndSaysAlmost()
        {
            yield return Load(Modeling);
            var head = Find<Grabbable>("HeadBlock");
            var slot = SlotNamed("Head");
            Put(Polly, -4f, 0f, 3.2f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(slot.Operated);

            yield return Act(Polly);
            Assert.AreEqual(head, Belt(Polly).Active);
            yield return null;
            Assert.IsTrue(slot.Operated);
            float far = slot.Closeness;
            Assert.IsFalse(slot.Almost, "the head starts 4.5 m from its spot");

            yield return Hold(Polly, Vector2.right, 4f / 3.5f + 0.05f);
            float halfway = slot.Closeness;
            Assert.Greater(halfway, far + 0.3f, "closer to its spot = warmer");

            yield return Hold(Polly, Vector2.up, 2f / 3.5f - 0.15f);              // short of the spot, or it locks
            Assert.IsTrue(slot.Almost, $"right next to its spot it says almost ({head.Position})");
            Assert.Greater(slot.Closeness, halfway);
            Assert.AreSame(slot, Slot.For(head));

            yield return Cancel(Polly);
            yield return null;
            Assert.IsFalse(slot.Operated);
            Assert.AreEqual(0f, slot.Closeness, "it cools down when nobody drives the part");
        }

        [UnityTest]
        public IEnumerator Ping_PointsAtThePartYouFace_ThenFades()
        {
            yield return Load(Modeling);
            var head = Find<Grabbable>("HeadBlock");
            // Rick, who holds no modeling tools, stands 5 m behind the head block and faces it.
            Put(Rick, head.Position.x, 0f, head.Position.z - 5f, 0f);
            yield return new WaitForSeconds(0.2f);
            var m = Ping.Drop(Rick);
            Assert.AreSame(head.transform, m.target, "the ping lands on the part Rick faces");
            Assert.AreEqual("move this", m.what);
            Assert.IsNotNull(Ping.Of(Rick.slot));
            Assert.IsNotNull(GameObject.Find("Ping_Rick"));

            // Facing away from everything: the ping lands on the floor ahead.
            Put(Rick, head.Position.x, 0f, head.Position.z - 5f, 180f);
            yield return null;
            m = Ping.Drop(Rick);
            Assert.IsNull(m.target);
            Assert.Less((m.Point - Rick.transform.position).magnitude, 4f);

            yield return new WaitForSeconds(Ping.Life + 0.2f);
            Assert.IsNull(Ping.Of(Rick.slot), "a ping lasts a few seconds");
            Assert.IsNull(GameObject.Find("Ping_Rick"));
        }

        static void FinishModeling()
        {
            Find<Grabbable>("HeadBlock").TryMoveTo(new Vector3(0, -1, 7));
            Find<Scalable>("BodyBox").TrySet(2f);
            Find<Extrudable>("TailColumn").TrySet(10f);
            Find<Grabbable>("JawBlock").TryMoveTo(new Vector3(0, 2, 56.5f));
            Find<Scalable>("Haunch").TrySet(2f);
            Find<Visibility>("TailTipHidden").AddPower(true);
        }

        [UnityTest]
        public IEnumerator Rating_ThreePaws_ForOnTimeWithEveryTreat()
        {
            yield return Load(Modeling, treats: true);
            int chapter = SceneManager.GetActiveScene().buildIndex;
            foreach (var t in Treat.All.ToList()) t.Pick(Polly);
            yield return null;
            Level.Publish();
            Assert.IsTrue(Level.OnTime);
            Assert.IsTrue(Level.AllTreats);
            Assert.AreEqual(3, Level.Rating);
            Assert.AreEqual(3, Progress.Rating(chapter));
            StringAssert.Contains("client rating 3/3", Level.Message);
        }

        [UnityTest]
        public IEnumerator Rating_LateAndNoTreats_IsOnePaw_AndTheBestIsKept()
        {
            yield return Load(Modeling);
            int chapter = SceneManager.GetActiveScene().buildIndex;
            Progress.Rate(chapter, 2);
            Level.AddElapsed(Level.deadline + 1f);   // studio mode: crash recovery, so not on time
            yield return null;
            Assert.AreEqual(1, Session.Recoveries);
            Level.Publish();
            Assert.IsFalse(Level.OnTime);
            Assert.IsFalse(Level.AllTreats);
            Assert.AreEqual(1, Level.Rating);
            Assert.AreEqual(2, Progress.Rating(chapter), "a worse delivery doesn't overwrite the best rating");
        }

        [UnityTest]
        public IEnumerator Rating_Relaxed_OnTimeMeansWithinTheDeadline()
        {
            Session.Deadline = DeadlineMode.Relaxed;
            yield return Load(Modeling);
            Level.AddElapsed(Level.deadline + 30f);
            yield return null;
            Assert.IsFalse(Level.Failed);
            Level.Publish();
            Assert.IsFalse(Level.OnTime, "relaxed mode still rates the clock");
        }

        [UnityTest]
        public IEnumerator Treat_IsTheBlenderToken()
        {
            Assert.IsNotNull(Treat.TokenPrefab, "Assets/Art/Props/Treat/Resources/TreatToken.fbx (Blender/make_treat.py)");
            yield return Load(Modeling, treats: true);
            yield return null;
            var t = Treat.All.First();
            var token = t.transform.Find("Token");
            Assert.IsNotNull(token, "treats use the Blender model");
            var mats = token.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            Assert.AreEqual(2, mats.Length, "gold coin + paw stamp");
            Assert.IsNotNull(token.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.name == "Ink"), "ink outline like the set");
        }

        [UnityTest]
        public IEnumerator SetDressing_UsesOneCalmTone_NotTheGameplayColours()
        {
            yield return Load(Modeling);
            yield return new WaitForSeconds(0.3f);
            var kit = GameObject.Find("KitSkin");
            Assume.That(kit != null, "the set kit is on");
            var decor = kit.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.name.StartsWith("Deco_")).ToList();
            Assert.Greater(decor.Count, 0, "the department has set dressing");
            foreach (var r in decor)
            {
                StringAssert.StartsWith("KitDecor_", r.sharedMaterial.name, r.name);
                Color c = r.sharedMaterial.GetColor("_BaseColor");
                Color.RGBToHSV(c, out _, out float sat, out _);
                Color.RGBToHSV(Palette.RickBright, out _, out float rickSat, out _);
                Assert.Less(sat, rickSat * 0.6f, $"{r.name} is calmer than the 'operating' colours");
            }
        }

        [UnityTest]
        public IEnumerator Hints_TheFirstTipNudges_TheLastTipSolves()
        {
            // The review found the first tip of several later rooms spelled out the whole solution.
            // A first tip now never gives more steps than the last one (a crude but useful measure:
            // fewer "Polly:"/"Rick:" instructions).
            foreach (var scene in new[] { "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" })
            {
                yield return Load(scene);
                foreach (var g in Object.FindObjectsByType<RoomGuide>(FindObjectsSortMode.None))
                {
                    if (g.GetComponent<Room>().order < 2) continue;   // first rooms teach the department's tool
                    int Steps(string s) => System.Text.RegularExpressions.Regex.Matches(s, "(Polly|Rick):").Count;
                    Assert.LessOrEqual(Steps(g.tip1), Steps(g.tip3), $"{scene} {g.title}: tip 1 gives more away than tip 3");
                    Assert.AreNotEqual(g.tip1, g.tip3);
                }
            }
        }
    }
}
