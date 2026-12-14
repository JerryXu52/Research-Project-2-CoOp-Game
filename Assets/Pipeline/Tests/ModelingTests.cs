using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>Department 1, Modeling: Polly's grab/scale/extrude, Rick's traversal, the deliverable.</summary>
    public class ModelingTests
    {
        const string Scene = "1_Modeling";

        [TearDown] public void TearDown() => Release();

        [UnityTest]
        public IEnumerator OnlyPollyHoldsModelingTools()
        {
            yield return Load(Scene);
            Put(Rick, -4f, 0f, 3.2f);
            Put(Polly, 3f, 0f, -4f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsNull(Belt(Rick).Active, "Rick has no modeling tools");
            Assert.IsFalse(Belt(Rick).Holds(Op.Grab));
            Assert.IsTrue(Belt(Polly).Holds(Op.Grab | Op.Scale));
        }

        [UnityTest]
        public IEnumerator GrabHeadIntoSlot_ThenCancelRestores()
        {
            yield return Load(Scene);
            var headBlock = Find<Grabbable>("HeadBlock");
            Put(Polly, -4f, 0f, 3.2f);
            yield return new WaitForSeconds(0.2f);

            // Cancel puts it back where it started.
            yield return Act(Polly);
            Assert.AreEqual(headBlock, Belt(Polly).Active);
            yield return Hold(Polly, Vector2.right, 0.5f);
            Assert.Greater(headBlock.Position.x, -3.5f);
            yield return Cancel(Polly);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(-4f, headBlock.Position.x, 0.01f);
            Assert.IsFalse(Polly.Operating);

            // Move it 4 m right and 2 m forward: the slot snaps and locks it.
            yield return Act(Polly);
            yield return Hold(Polly, Vector2.right, 4f / 3.5f + 0.05f);
            yield return Hold(Polly, Vector2.up, 2f / 3.5f + 0.05f);
            yield return Act(Polly);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(SlotNamed("Head").Done, $"head at {headBlock.Position}");
            Assert.IsTrue(headBlock.Locked);
            Assert.AreEqual(1, Level.DoneCount);
        }

        [UnityTest]
        public IEnumerator ScaleBodyLetsRickOntoTheWall_AndRickShowsPollysSteps()
        {
            yield return Load(Scene);
            var bodyBox = Find<Scalable>("BodyBox");
            Put(Polly, -3f, 0f, 16.4f);
            Put(Rick, 0f, 0f, 14f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.up, 1.15f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(2f, bodyBox.Factor, 0.01f);
            Assert.IsTrue(SlotNamed("Body").Done);

            // Rick: on top of the 2 m body, jump forward onto the 4 m wall.
            Put(Rick, -3f, 2f, 19.4f);
            yield return new WaitForSeconds(0.3f);
            yield return Go(Rick, Vector3.forward, 0.55f, jumpAt: 0.02f);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Feet(Rick), 3.9f, "Rick should reach the wall top from the body");

            // Polly can't follow without the steps.
            var step = Find<Visibility>("Step0");
            Assert.IsFalse(step.solid.activeSelf);
            Put(Rick, 4.8f, 4f, 22.4f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsTrue(step.solid.activeSelf, "Rick's switch shows the steps");

            Put(Polly, 3f, 0f, 15.2f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 4f, jumpEvery: 0.5f, until: () => Feet(Polly) > 3.95f);
            Assert.Greater(Feet(Polly), 3.9f, "Polly climbs the steps onto the wall");
        }

        [UnityTest]
        public IEnumerator TailColumn_CrossingAndDeliverable_ThenPublish()
        {
            yield return Load(Scene);
            var col = Find<Extrudable>("TailColumn");
            // Polly raises the column from the near ledge to top 1 (height 9).
            Put(Polly, 0f, 0f, 35.6f);
            Put(Rick, 2f, 0f, 34f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.up, 3f / 1.6f + 0.02f);
            Assert.AreEqual(9f, col.Height, 0.13f);

            // Rick: ledge -> column -> exit.
            Put(Rick, 0.6f, 0f, 35.6f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Rick, Vector3.forward, 0.6f, jumpAt: 0.02f);
            yield return new WaitForSeconds(0.45f);
            Assert.AreEqual(1f, Feet(Rick), 0.2f, "Rick lands on the column");
            Put(Rick, 0.6f, 1f, 41.9f);
            yield return new WaitForSeconds(0.15f);
            yield return Go(Rick, Vector3.forward, 0.6f, jumpAt: 0.02f);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(Feet(Rick), 2.9f, "Rick reaches the exit platform");
            Assert.Greater(Rick.transform.position.z, 44f);

            // Polly can't make the 2 m step from the column to the exit...
            Put(Polly, 0f, 1f, 41.8f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 0.8f, jumpAt: 0.02f);
            Assert.Less(Feet(Polly), 2.5f, "Polly can't jump 2 m");

            // ...until Rick shows the ledge.
            Put(Rick, 3.5f, 3f, 44.9f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsTrue(Find<Visibility>("ExitLedge").solid.activeSelf);
            Put(Polly, 0f, 0f, 35.7f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 0.6f, jumpAt: 0.02f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1f, Feet(Polly), 0.2f, "Polly lands on the column");
            Put(Polly, 0f, 1f, 41.8f);
            yield return new WaitForSeconds(0.15f);
            yield return Go(Polly, Vector3.forward, 2f, jumpEvery: 0.55f, until: () => Feet(Polly) > 2.95f);
            Assert.Greater(Feet(Polly), 2.9f, "Polly reaches the exit via the ledge");

            // From the exit, Polly extrudes the tail to its final height (top at 2 m).
            Put(Polly, 0f, 3f, 44.6f, 180f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.up, 1f / 1.6f + 0.02f);
            Assert.IsTrue(SlotNamed("Tail").Done, $"tail height {col.Height}");

            // Not publishable until the whole blockout is done.
            Put(Polly, 1f, 3f, 50.5f);
            Put(Rick, 2f, 3f, 50.5f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(Level.Published);
        }

        [UnityTest]
        public IEnumerator FullDeliverable_Publishes()
        {
            yield return Load(Scene);
            // Finish every slot through the tools' own API, then stand on the pad.
            Find<Grabbable>("HeadBlock").TryMoveTo(new Vector3(0, -1, 7));
            Find<Scalable>("BodyBox").TrySet(2f);
            Find<Extrudable>("TailColumn").TrySet(10f);
            Find<Grabbable>("JawBlock").TryMoveTo(new Vector3(0, 2, 56.5f));
            Find<Scalable>("Haunch").TrySet(2f);
            Find<Visibility>("TailTipHidden").AddPower(true);
            yield return null;
            Find<Extrudable>("TailTip").TrySet(3f);
            yield return new WaitForFixedUpdate();
            foreach (var s in Object.FindObjectsByType<Slot>(FindObjectsSortMode.None)) s.Check();
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, 1f, 7f, 76f);
            Put(Rick, 2f, 7f, 76f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Level.Published);
        }

        [UnityTest]
        public IEnumerator UndoRestoresAutosave_DeadlineReopensFile()
        {
            yield return Load(Scene);
            var headBlock = Find<Grabbable>("HeadBlock");
            Put(Polly, -4f, 0f, 3.2f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.right, 1f);
            Assert.Greater(headBlock.Position.x, -3.6f);
            Level.Undo();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(-4f, headBlock.Position.x, 0.01f, "undo restores the autosave");

            Session.Deadline = DeadlineMode.Crunch; // the original rule (studio mode recovers instead: DepthTests)
            Level.AddElapsed(Level.deadline + 1f);
            yield return null;
            Assert.IsTrue(Level.Failed, "running out of time fails the department");
            Session.Deadline = DeadlineMode.Studio;
        }

        // ---------------- Room 4, "Turnaround" (review) ----------------

        [UnityTest]
        public IEnumerator Turnaround_ChainedSolution_AndEveryShortcutFails()
        {
            yield return Load(Scene);
            var jaw = Find<Grabbable>("JawBlock");
            var haunch = Find<Scalable>("Haunch");
            var tip = Find<Visibility>("TailTipHidden").solid.GetComponent<Extrudable>();
            Assert.IsFalse(tip.gameObject.activeInHierarchy, "the tail tip starts hidden");

            // 1. Polly slides the jaw into its ghost from the exit deck.
            Put(Rick, 1.5f, 3f, 52.5f);
            Put(Polly, -3f, 3f, 53.4f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Polly);
            Assert.AreEqual(jaw, Belt(Polly).Active);
            Polly.ScriptMove = Vector2.right; // drive until it's over the ghost, then confirm
            for (int i = 0; i < 400 && jaw.Position.x < -0.12f; i++) yield return new WaitForFixedUpdate();
            Polly.ScriptMove = Vector2.zero;
            yield return Act(Polly);
            Assert.IsTrue(SlotNamed("Jaw").Done, $"jaw at {jaw.Position}");

            // Shortcut: Polly can't jump from the jaw to the rack (4 m).
            yield return Leap(Polly, new Vector3(0, 3, 57.2f), Vector3.forward, 0.7f);
            Assert.Less(Feet(Polly), 2.5f, "Polly can't make the 4 m jump to the rack");
            // Rick can.
            yield return Leap(Rick, new Vector3(0, 3, 57.2f), Vector3.forward, 0.7f);
            Assert.AreEqual(3f, Feet(Rick), 0.2f, "Rick jumps from the jaw to the rack");
            Assert.Greater(Rick.transform.position.z, 61.5f);

            // 2. Rick shows the plank; Polly walks jaw -> plank -> rack.
            Put(Rick, 4.2f, 3f, 62.5f, 90f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsTrue(Find<Visibility>("Plank").On, "Rick showed the plank");
            Put(Polly, 0f, 3f, 53.4f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 4f, jumpEvery: 0.7f, until: () => Polly.transform.position.z > 62.3f);
            Assert.AreEqual(3f, Feet(Polly), 0.2f, "Polly stays up on the jaw and plank");
            Assert.Greater(Polly.transform.position.z, 62f, "Polly walks the plank to the rack");

            // Shortcut: nobody climbs the 4 m review wall from the rack.
            yield return Leap(Rick, new Vector3(2.5f, 3, 64.8f), Vector3.forward, 0.6f);
            Assert.Less(Feet(Rick), 5f, "Rick can't jump 4 m up");

            // 3. Polly resizes the haunch; Rick climbs rack -> haunch -> review deck. Polly can't.
            Put(Polly, -3f, 3f, 62.1f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.up, 1.2f);
            Assert.IsTrue(SlotNamed("Haunch").Done, $"haunch scale {haunch.Factor}");
            yield return Leap(Polly, new Vector3(-3, 3, 62.1f), Vector3.forward, 0.5f);
            Assert.Less(Feet(Polly), 4.5f, "Polly can't jump 2 m onto the haunch");
            yield return Leap(Rick, new Vector3(-3, 3, 62.1f), Vector3.forward, 0.5f);
            Assert.AreEqual(5f, Feet(Rick), 0.2f, "Rick jumps onto the haunch");
            yield return Leap(Rick, new Vector3(-3, 5, 64.5f), Vector3.forward, 0.5f);
            Assert.AreEqual(7f, Feet(Rick), 0.2f, "Rick reaches the review deck");

            // 4. Rick shows the tail tip from the top.
            Put(Rick, 3f, 7f, 68.6f, 180f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsTrue(tip.gameObject.activeInHierarchy, "Rick showed the tail tip");

            // 5. Polly: tip at 1 m -> climb tip -> haunch -> extrude tip to its ghost -> tip -> deck.
            Put(Polly, -0.5f, 3f, 62.1f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, tip.Height, 0.05f);
            yield return Leap(Polly, new Vector3(-0.5f, 3, 62.1f), Vector3.forward, 0.45f);
            Assert.AreEqual(4f, Feet(Polly), 0.2f, "Polly climbs onto the 1 m tail tip");
            yield return Leap(Polly, new Vector3(-0.3f, 4, 64f), Vector3.left, 0.45f);
            Assert.AreEqual(5f, Feet(Polly), 0.2f, "and onto the haunch");
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.up, 2f / 1.6f + 0.05f);
            Assert.IsTrue(SlotNamed("Tail tip").Done, $"tip height {tip.Height}");
            yield return Leap(Polly, new Vector3(-2.7f, 5, 64f), Vector3.right, 0.45f);
            Assert.AreEqual(6f, Feet(Polly), 0.2f, "Polly steps up onto the finished tip");
            yield return Leap(Polly, new Vector3(-0.5f, 6, 64.4f), Vector3.forward, 0.45f);
            Assert.AreEqual(7f, Feet(Polly), 0.2f, "and up to the review deck");
        }

        [UnityTest]
        public IEnumerator Turnaround_PollyNeedsTheTailTip_ToReachTheTop()
        {
            yield return Load(Scene);
            Find<Scalable>("Haunch").TrySet(2f);
            yield return new WaitForFixedUpdate();
            Put(Rick, 2f, 3f, 62.2f);
            // From the haunch (5 m) the review deck (7 m) is 2 m up: too high for Polly without the tip.
            yield return Leap(Polly, new Vector3(-3, 5, 64.4f), Vector3.forward, 0.5f);
            Assert.Less(Feet(Polly), 6.5f, "Polly can't climb from the haunch to the deck");
        }

        /// <summary>
        /// PLAYTEST #10 (TongLin): Polly, still on the rack, extruded the shown tail tip straight to its
        /// full height. It locked there, 2 m above her, and undo left it at that height because the tip
        /// was hidden when the room autosaved. Now the tip stays movable (a stepping stone first), and
        /// autosaves keep hidden parts, so undo puts it back.
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest10_TipRaisedFromTheRack_StaysMovable_AndUndoPutsItBack()
        {
            yield return Load(Scene);
            var tip = Find<Visibility>("TailTipHidden").solid.GetComponent<Extrudable>();
            Assert.IsFalse(tip.gameObject.activeInHierarchy, "the tail tip starts hidden");

            // Both artists walk into Turnaround: the room autosaves with the tip still hidden.
            Put(Rick, 1.5f, 3f, 52.5f);
            Put(Polly, -1.5f, 3f, 52.5f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual("Room_Turnaround", Level.CurrentRoom.name, "autosaved in Turnaround");

            // Rick shows the tip; Polly, on the rack, extrudes it straight to its full height.
            Find<Visibility>("TailTipHidden").AddPower(true);
            yield return null;
            Put(Polly, -0.5f, 3f, 62.1f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.up, 2f / 1.6f + 0.05f);
            Assert.IsTrue(SlotNamed("Tail tip").Done, $"tip height {tip.Height}");
            Assert.IsFalse(tip.Locked, "the tip is a stepping stone first: it never locks");

            // She can bring it back down to 1 m and climb it, as the hints describe.
            yield return Operate(Polly, Vector2.down, 2f / 1.6f + 0.05f);
            Assert.AreEqual(1f, tip.Height, 0.15f, "Polly lowers the tip back to 1 m");

            // Undo puts the tip back to its autosaved height, even though it was hidden then.
            yield return Operate(Polly, Vector2.up, 1f);
            Assert.Greater(tip.Height, 1.5f);
            Level.Undo();
            yield return null;
            Assert.AreEqual(1f, tip.Height, 0.05f, "undo puts the tip back to its autosaved height");
            Assert.IsFalse(tip.Locked);
        }
    }
}
