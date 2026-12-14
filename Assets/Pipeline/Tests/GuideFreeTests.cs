using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>
    /// v0.32, no see-through guides: targets aren't drawn anywhere. Parts with one place to go lock
    /// the moment they get there; parts that keep moving (the Modeling tail column, the Rigging whip,
    /// keyed objects) never lock.
    /// </summary>
    public class GuideFreeTests
    {
        [TearDown] public void TearDown() => Release();

        [UnityTest]
        public IEnumerator NoDepartment_DrawsASeeThroughGuide()
        {
            foreach (var scene in new[] { "0_GettingStarted", "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" })
            {
                yield return Load(scene);
                yield return null;
                foreach (var slot in Object.FindObjectsByType<Slot>(FindObjectsSortMode.None))
                    foreach (var g in slot.ghost)
                        Assert.IsFalse(g != null && g.enabled, $"{scene}: {slot.label} still draws its target");
                foreach (var check in Object.FindObjectsByType<KeyCheck>(FindObjectsSortMode.None))
                    foreach (var g in check.ghost)
                        Assert.IsFalse(g != null && g.enabled, $"{scene}: {check.label} still draws its key poses");
            }
        }

        [UnityTest]
        public IEnumerator HeadBlock_LocksTheMomentItArrives_WithoutConfirming()
        {
            yield return Load("1_Modeling");
            var head = Find<Grabbable>("HeadBlock");
            var slot = SlotNamed("Head");
            Put(Polly, -4f, 0f, 3.2f);
            Put(Rick, 2f, 0f, 0f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Polly);
            Assert.AreEqual(head, Belt(Polly).Active);
            yield return Hold(Polly, Vector2.right, 4f / 3.5f + 0.05f);
            Assert.IsFalse(slot.Done, "lined up, but not there yet");
            Polly.ScriptMove = Vector2.up;
            for (int i = 0; i < 200 && !slot.Done; i++) yield return new WaitForFixedUpdate();
            Polly.ScriptMove = Vector2.zero;
            Assert.IsTrue(slot.Done, $"the head locked on arrival (at {head.Position})");
            Assert.IsTrue(head.Locked);
            Assert.IsNull(Belt(Polly).Active, "arriving ends the operation: nothing to confirm");
            Assert.AreEqual(0f, Vector3.Distance(head.Position, new Vector3(0, -1, 7)), 0.01f, "snapped exactly into place");
        }

        [UnityTest]
        public IEnumerator TailColumn_KeepsMoving_ThroughItsTarget()
        {
            yield return Load("1_Modeling");
            var col = Find<Extrudable>("TailColumn");
            var slot = SlotNamed("Tail");
            Assert.IsFalse(slot.lockOnMatch, "the tail column is a stepping stone first: it must keep moving");
            Assert.IsFalse(SlotNamed("Head").ghost[0].enabled);
            Put(Polly, 0f, 0f, 35.6f);
            Put(Rick, 2f, 0f, 34f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Polly);
            Assert.AreEqual(col, Belt(Polly).Active);
            yield return Hold(Polly, Vector2.up, 3f);
            Assert.Greater(col.Height, 10.3f, "extruded straight past the tail's height");
            Assert.AreEqual(col, Belt(Polly).Active, "still operating: it didn't lock on the way");
            yield return Act(Polly);
            Assert.IsFalse(col.Locked);
        }

        [UnityTest]
        public IEnumerator Leg_EachBoneLocksOnItsOwn_AndUndoLetsItGo()
        {
            yield return Load("2_Rigging");
            var thigh = Find<Rotatable>("Thigh");
            var slot = SlotNamed("Leg");
            Put(Rick, -3f, 0f, 23.8f);
            Put(Polly, 0f, 0f, 18f);
            yield return new WaitForSeconds(0.2f);
            Level.Autosave(Level.CurrentRoom);
            yield return Act(Rick);
            Assert.AreEqual(thigh, Belt(Rick).Active);
            Rick.ScriptMove = Vector2.down;
            for (int i = 0; i < 200 && Belt(Rick).Active != null; i++) yield return new WaitForFixedUpdate();
            Rick.ScriptMove = Vector2.zero;
            Assert.AreEqual(-30f, thigh.Angle, 0.01f, "the thigh stopped at its pose");
            Assert.IsTrue(thigh.Locked, "and locked there");
            Assert.IsTrue(slot.Holds(thigh));
            Assert.IsFalse(slot.Done, "the shin is still to do");

            Level.Undo();
            yield return new WaitForSeconds(0.2f);
            Assert.AreNotEqual(-30f, thigh.Angle, "undo put the thigh back");
            Assert.IsFalse(thigh.Locked, "and let go of it");
            Assert.IsFalse(slot.Holds(thigh));
        }
    }
}
