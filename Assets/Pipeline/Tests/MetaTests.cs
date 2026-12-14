using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>Title screen, pause, saved progress and transitions (the game around the levels).</summary>
    public class MetaTests
    {
        string _prefix;

        [SetUp] public void SetUp() { _prefix = Progress.Prefix; Progress.Prefix = "PipelineTest."; Progress.ResetAll(); }
        [TearDown] public void TearDown() { Progress.ResetAll(); Progress.Prefix = _prefix; Time.timeScale = 1f; Release(); }

        [UnityTest]
        public IEnumerator TitleScreen_IsFirst_AndTheLastDepartmentReturnsToIt()
        {
            Assert.AreEqual("00_Title", System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(0)));
            Assert.AreEqual("0_GettingStarted", System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(1)));
            Assert.AreEqual("5_Rendering", System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(6)));
            Assert.IsTrue(Stage.IsDepartment(6));
            Assert.IsFalse(Stage.IsDepartment(7), "after Rendering comes no department, so it returns to the title");
            Assert.IsFalse(Stage.IsDepartment(0), "the title isn't a department");
            SceneManager.LoadScene("00_Title");
            yield return null;
            yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<TitleScreen>(), "title menu");
            Assert.IsNotNull(Music.Current, "title music");
        }

        [Test]
        public void Progress_UnlocksChaptersInOrder_AndRemembersTheBestDelivery()
        {
            Assert.IsTrue(Progress.IsUnlocked(1) && Progress.IsUnlocked(2), "tutorial and Modeling are always open");
            Assert.IsFalse(Progress.IsUnlocked(3), "Rigging waits for Modeling");
            Assert.AreEqual(1, Progress.ContinueChapter());
            Progress.Complete(1, "23:40", 0f);
            Progress.Complete(2, "01:10", 60f);
            Assert.IsTrue(Progress.IsUnlocked(3));
            Assert.AreEqual(3, Progress.ContinueChapter());
            Progress.Complete(2, "01:25", 10f);   // slower: not the best
            Assert.AreEqual("01:10", Progress.BestClock(2));
            Progress.Complete(2, "00:55", 200f);  // faster: new best
            Assert.AreEqual("00:55", Progress.BestClock(2));
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTheWorldAndTheClock_ResumeRestoresIt()
        {
            yield return Load("1_Modeling");
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            Assert.IsNotNull(pause, "every department has a pause menu");
            float before = Level.Remaining;
            pause.Open();
            Assert.IsTrue(pause.Paused);
            Assert.AreEqual(0f, Time.timeScale);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(before, Level.Remaining, 0.001f, "the deadline clock stops while paused");
            Polly.ScriptJump = true;   // menu keys must not leak into the game
            pause.Resume();
            Polly.ScriptJump = false;
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Level.Remaining, before, "the clock runs again");
        }

        [UnityTest]
        public IEnumerator Publishing_SavesProgress_AndFadesToTheNextDepartment()
        {
            yield return Load("0_GettingStarted");
            Find<Grabbable>("PracticeBlock").TryMoveTo(new Vector3(0, 0.5f, 23));
            Find<Rotatable>("BridgeBone").Set(0f);
            Find<Grabbable>("DefaultCube").TryMoveTo(new Vector3(-5, 1.5f, 60));
            yield return new WaitForFixedUpdate();
            foreach (var s in Object.FindObjectsByType<Slot>(FindObjectsSortMode.None)) s.Check();
            foreach (var z in Object.FindObjectsByType<ReachZone>(FindObjectsSortMode.None))
                typeof(ReachZone).GetProperty("Done").SetValue(z, true);
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, -1f, 1f, 62f);
            Put(Rick, 1f, 1f, 62f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Level.Published);
            Assert.IsTrue(Progress.IsComplete(1), "publishing saves the chapter");
            float t = 0f;
            while (SceneManager.GetActiveScene().name != "1_Modeling" && t < 8f) { yield return null; t += Time.unscaledDeltaTime; }
            Assert.AreEqual("1_Modeling", SceneManager.GetActiveScene().name, "faded on to Modeling");
            while (Transition.Busy && t < 10f) { yield return null; t += Time.unscaledDeltaTime; }
            Assert.IsFalse(Transition.Busy, "the fade finishes and cleans up");
        }
    }
}
