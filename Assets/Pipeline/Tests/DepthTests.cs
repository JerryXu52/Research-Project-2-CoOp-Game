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
    /// v0.28 (benchmark review): the systems added for depth and fairness.
    /// - Treats: one per room, saved when found, and a treat keeps the kitten away for a while.
    /// - High fives: act together, side by side.
    /// - Deadline modes: studio (crash recovery to the autosave with extra time), relaxed, crunch.
    /// - Hints on request; the room intro and the survey camera show the room's goal.
    /// - Banter; the final frame captured for the end card; the end card on the title screen.
    /// </summary>
    public class DepthTests
    {
        [SetUp] public void SetUp() { Progress.Prefix = "PipelineTest."; Treat.ResetAll(); Session.ResetRun(); }

        [TearDown]
        public void TearDown()
        {
            Release();
            Treat.Enabled = false;
            ShotCamera.RoomIntros = false;
            ShotCamera.SurveyOverride = false;
            Session.Deadline = DeadlineMode.Studio;
            Session.Hints = HintMode.OnRequest;
            Session.EndingPending = false;
            Kitten.Enabled = false;
        }

        static readonly string[] Departments = { "0_GettingStarted", "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" };

        static IEnumerator Until(System.Func<bool> cond, float timeout, string what)
        {
            float t = 0f;
            while (!cond() && t < timeout) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(cond(), $"timed out waiting for: {what}");
        }

        // ---------------- treats ----------------

        [UnityTest]
        public IEnumerator Treats_OnePerRoom_InEveryDepartment()
        {
            foreach (var scene in Departments)
            {
                yield return Load(scene, treats: true);
                yield return null;
                var treats = Treat.All.Where(t => t != null).ToList();
                int expected = scene == "0_GettingStarted" ? 1 : Room.All.Count;
                Assert.AreEqual(expected, treats.Count, $"{scene}: one treat per room");
                var rooms = treats.Select(t => Room.At(t.transform.position)).ToList();
                Assert.IsTrue(rooms.All(r => r != null), $"{scene}: every treat sits inside a room");
                Assert.AreEqual(treats.Count, rooms.Distinct().Count(), $"{scene}: no two treats share a room");
                // Nothing solid inside a treat (it must be touchable).
                foreach (var t in treats)
                    Assert.IsFalse(Physics.CheckSphere(t.transform.position, 0.25f, ~0, QueryTriggerInteraction.Ignore),
                        $"{scene}: treat {t.index} is buried in geometry");
            }
        }

        [UnityTest]
        public IEnumerator Treat_PickedUpByTouch_SavedAndKeepsTheKittenAway()
        {
            yield return Load("1_Modeling", treats: true);
            Kitten.Enabled = true;
            Kitten.Current.SetNextVisit(5f);
            var treat = Treat.All.First(t => t.index == 3); // Turnaround: on the rack
            var p = treat.transform.position;
            Put(Rick, p.x, p.y - 0.8f, p.z);
            yield return Until(() => treat == null || treat.Collected, 2f, "Rick touches the treat");
            Assert.IsTrue(Treat.IsFound("1_Modeling", 3), "found treats are saved");
            Assert.AreEqual(1, Treat.Found("1_Modeling"));
            Assert.Greater(Kitten.Current.NextVisitIn, Treat.KittenBreak - 1f, "a treat keeps the kitten busy");

            // Next time, the found treat is a faded outline that can't be picked up again.
            yield return Load("1_Modeling", treats: true);
            yield return null;
            var again = Treat.All.First(t => t.index == 3);
            Assert.IsTrue(again.Collected);
        }

        // ---------------- high five ----------------

        [UnityTest]
        public IEnumerator HighFive_ActTogetherSideBySide()
        {
            yield return Load("1_Modeling");
            Put(Polly, -1f, 0f, -5f, 90f);
            Put(Rick, 0.1f, 0f, -5f, -90f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Polly);
            StringAssert.Contains("together", Belt(Polly).Feedback, "alone, act next to your partner invites a high five");
            Assert.AreEqual(0, Session.HighFives);
            yield return Act(Rick);
            Assert.AreEqual(1, Session.HighFives, "both pressing act side by side is a high five");
            // Far apart it's the usual explanation.
            Put(Rick, 5f, 0f, -5f);
            yield return new WaitForSeconds(0.8f);
            yield return Act(Rick);
            StringAssert.Contains("Nothing to use", Belt(Rick).Feedback);
        }

        // ---------------- deadline modes ----------------

        [UnityTest]
        public IEnumerator Deadline_Studio_RecoversTheAutosaveWithMoreTime()
        {
            yield return Load("1_Modeling");
            Session.Deadline = DeadlineMode.Studio;
            var head = Find<Grabbable>("HeadBlock");
            Put(Polly, -4f, 0f, 3.2f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.right, 1f);
            Assert.Greater(head.Position.x, -3.6f);
            Level.AddElapsed(Level.deadline + 1f);
            yield return null;
            yield return null;
            Assert.IsFalse(Level.Failed, "studio mode doesn't throw the department away");
            Assert.AreEqual(1, Session.Recoveries);
            Assert.Greater(Level.Remaining, 100f, "the client grants more time");
            Assert.AreEqual(-4f, head.Position.x, 0.01f, "the crash recovers the autosave");
            Assert.AreEqual(SceneManager.GetActiveScene().name, "1_Modeling");
        }

        [UnityTest]
        public IEnumerator Deadline_Relaxed_NeverRunsOut_Crunch_RestartsTheDepartment()
        {
            yield return Load("2_Rigging");
            Session.Deadline = DeadlineMode.Relaxed;
            Level.AddElapsed(Level.deadline * 3f);
            yield return null;
            Assert.IsFalse(Level.Failed);
            Assert.AreEqual(0, Session.Recoveries);
            Session.Deadline = DeadlineMode.Crunch;
            yield return null;
            Assert.IsTrue(Level.Failed, "crunch keeps the original rule");
        }

        // ---------------- guidance ----------------

        [UnityTest]
        public IEnumerator Hints_OnRequest_WaitForTheHintKey()
        {
            yield return Load("1_Modeling");
            Session.Hints = HintMode.OnRequest;
            var guide = Object.FindFirstObjectByType<Guide>();
            yield return new WaitForSeconds(0.2f);
            var g = guide.CurrentGuide;
            Assert.IsNotNull(g);
            guide.SkipTime(g.tier2After + 1f);
            yield return null;
            Assert.IsTrue(guide.HintReady, "a second hint is ready...");
            Assert.AreEqual(1, guide.ShownTier, "...but not shown until asked for");
            guide.RequestHint();
            Assert.AreEqual(2, guide.ShownTier);
            Session.Hints = HintMode.Automatic;
            guide.SkipTime(g.tier3After + 1f);
            yield return null;
            Assert.AreEqual(guide.AvailableTier, guide.ShownTier, "automatic hints show by themselves");
            Assert.IsFalse(guide.HintReady);
        }

        [UnityTest]
        public IEnumerator RoomIntro_ShowsTheGoal_ThenComesBackToThePlayers()
        {
            ShotCamera.RoomIntros = true;
            yield return Load("1_Modeling");
            ShotCamera.RoomIntros = true;
            var cam = Camera.main;
            // Polly and Rick walk into the Tail room: its goal (the tail's ghost) is 14 m ahead of them.
            var body = Room.All.First(r => r.order == 2);
            foreach (var a in Level.Avatars) a.Revert(body.SpawnFor(a) + Vector3.up * (a.HalfHeight + 0.05f));
            yield return new WaitForSeconds(1.6f);
            var bodyGoal = SlotNamed("Tail").transform.position;
            var v = cam.WorldToViewportPoint(bodyGoal);
            Assert.IsTrue(v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1, $"the intro frames the room's goal ({v})");
            var shot = cam.GetComponent<ShotCamera>();
            Assert.IsTrue(shot.InIntro);
            float wide = Vector3.Distance(cam.transform.position, Level.Midpoint());
            yield return new WaitForSeconds(ShotCamera.IntroSeconds + 1.2f);
            Assert.IsFalse(shot.InIntro, "the intro ends by itself");
            float close = Vector3.Distance(cam.transform.position, Level.Midpoint());
            Assert.Less(close, wide - 0.5f, "after the intro the camera comes back in");

            // The survey view (hold C / pad Y) shows the whole room.
            ShotCamera.SurveyOverride = true;
            yield return new WaitForSeconds(1.5f);
            var b = body.Bounds;
            foreach (var corner in new[] { new Vector3(b.min.x + 2, 0, b.min.z + 2), new Vector3(b.max.x - 2, 0, b.max.z - 2) })
            {
                var c = cam.WorldToViewportPoint(corner);
                Assert.IsTrue(c.z > 0 && c.x > -0.05f && c.x < 1.05f && c.y > -0.05f && c.y < 1.05f, $"survey shows the room's corner {corner} ({c})");
            }
        }

        [UnityTest]
        public IEnumerator Banter_TheyTalkWhenADepartmentOpens()
        {
            Session.Banter = true;
            yield return Load("2_Rigging");
            int before = Banter.Spoken; // the counter runs across the whole play session
            yield return Until(() => Banter.Spoken > before, 7f, "an opening line");
            Assert.IsTrue(Banter.Current.HasValue);
        }

        // ---------------- the ending ----------------

        [UnityTest]
        public IEnumerator FinalFrame_IsCapturedForTheEndCard()
        {
            yield return Load("5_Rendering");
            var cam = Find<RenderCam>("FilmCam");
            var tex = cam.Snapshot(320, 180);
            Assert.IsNotNull(tex);
            Assert.AreEqual(320, tex.width);
            var px = tex.GetPixels();
            float min = px.Min(c => c.grayscale), max = px.Max(c => c.grayscale);
            Assert.Greater(max - min, 0.1f, "the snapshot has a picture in it, not a flat colour");
            Assert.IsFalse(cam.Cam.enabled, "the film camera goes back to maths-only");
        }

        [UnityTest]
        public IEnumerator EndCard_ShowsOnTheTitleAfterDelivery()
        {
            Session.EndingPending = true;
            SceneManager.LoadScene("00_Title");
            yield return null;
            yield return null;
            Assert.IsTrue(EndCard.Showing, "the end card comes first");
        }
    }
}
