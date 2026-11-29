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
            yield return new WaitForFixedUpdate();
            foreach (var s in Object.FindObjectsByType<Slot>(FindObjectsSortMode.None)) s.Check();
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, 1f, 3f, 50.5f);
            Put(Rick, 2f, 3f, 50.5f);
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

            Level.AddElapsed(Level.deadline + 1f);
            yield return null;
            Assert.IsTrue(Level.Failed, "running out of time fails the department");
        }
    }
}
