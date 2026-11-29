using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Coop3D.Tests
{
    /// <summary>
    /// Play-mode regression tests for the three demo levels: each character's abilities and limits,
    /// vines, pillars, water (sinking, drowning, valves, rising water and floaters), push blocks,
    /// heavy plates and level completion. Players are driven with ScriptedMove/Jump/Act, or
    /// teleported when only a mechanism is under test.
    /// </summary>
    public class DemoLevelTests
    {
        const string L1 = "Level01_TwoShapes";
        const string L2 = "Level02_Riverbed";
        const string L3 = "Level03_StoneAndStem";

        static PlayerController Stone => LevelManager.Instance.Players[0];
        static PlayerController Sprout => LevelManager.Instance.Players[1];
        static T Find<T>(string name) where T : Component => GameObject.Find(name).GetComponent<T>();
        static float Feet(PlayerController p) => p.transform.position.y - p.HalfHeight;

        static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.IsNotNull(LevelManager.Instance, $"{scene} has no LevelManager");
            Assert.AreEqual(PlayerController.Character.Stone, Stone.character);
            Assert.AreEqual(PlayerController.Character.Sprout, Sprout.character);
        }

        static void Put(PlayerController p, float x, float floorTop, float z) =>
            p.Teleport(new Vector3(x, floorTop + p.HalfHeight + 0.02f, z));

        /// <summary>Holds a direction for some seconds; optionally presses jump at a time or repeatedly.</summary>
        static IEnumerator Run(PlayerController p, Vector2 dir, float seconds, float jumpAt = -1f, float jumpEvery = 0f)
        {
            p.ScriptedMove = dir;
            float t = 0f;
            while (t < seconds)
            {
                bool jump = jumpAt >= 0f && t >= jumpAt && t < jumpAt + 0.3f;
                if (jumpEvery > 0f) jump |= Mathf.Repeat(t, jumpEvery) < jumpEvery * 0.5f;
                p.ScriptedJump = jump;
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
            }
            p.ScriptedMove = Vector2.zero;
            p.ScriptedJump = false;
        }

        static IEnumerator Act(PlayerController p)
        {
            p.ScriptedAct = true;
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            p.ScriptedAct = false;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (LevelManager.Instance == null) return;
            foreach (var p in LevelManager.Instance.Players)
            {
                p.ScriptedMove = null; p.ScriptedJump = false; p.ScriptedAct = false;
            }
        }

        // ---------------- Level 1: Two Shapes ----------------

        [UnityTest]
        public IEnumerator L1_SproutJumpsTheLedge_StoneCannot()
        {
            yield return Load(L1);
            Put(Sprout, -3f, 0f, 6.2f);
            Put(Stone, -5.5f, 0f, 6.2f);
            yield return new WaitForSeconds(0.3f);
            Sprout.ScriptedMove = Vector2.up; Sprout.ScriptedJump = true;
            yield return Run(Stone, Vector2.up, 1.2f, jumpAt: 0.05f);
            Sprout.ScriptedMove = Vector2.zero; Sprout.ScriptedJump = false;
            Assert.Greater(Feet(Sprout), 1.4f, "Sprout should jump up the 1.6 ledge");
            Assert.Less(Feet(Stone), 0.5f, "Stone should not be able to jump the 1.6 ledge");
        }

        [UnityTest]
        public IEnumerator L1_SeedGrowsVineThatStoneClimbs()
        {
            yield return Load(L1);
            VineGrowth vine = null;
            foreach (var v in Object.FindObjectsByType<VineGrowth>(FindObjectsSortMode.None))
                if (vine == null || Vector3.Distance(v.transform.position, new Vector3(3, 0, 8)) <
                    Vector3.Distance(vine.transform.position, new Vector3(3, 0, 8))) vine = v;
            Put(Sprout, -1f, 0f, 6.8f);
            Put(Stone, 3f, 0f, 5.5f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Stone); // wrong character: nothing happens
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(vine.IsActive, "Stone must not be able to use a seed glyph");
            Put(Sprout, 2.2f, 0f, 6.8f);
            yield return Act(Sprout);
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(vine.IsActive);
            yield return Run(Stone, Vector2.up, 2.5f);
            Assert.Greater(Feet(Stone), 1.4f, "Stone should climb the vine onto the terrace");
            Assert.Greater(Stone.transform.position.z, 8f);
        }

        [UnityTest]
        public IEnumerator L1_StoneRaisesPillarUnderSprout()
        {
            yield return Load(L1);
            Put(Sprout, -3.5f, 1.62f, 26f);
            Put(Stone, 0.5f, 1.6f, 23.5f);
            yield return new WaitForSeconds(0.4f);
            yield return Act(Stone);
            yield return new WaitForSeconds(2.4f);
            Assert.Greater(Feet(Sprout), 4.4f, "pillar should lift Sprout to the shelf height");
            yield return Run(Sprout, Vector2.up, 0.6f);
            Assert.Greater(Sprout.transform.position.z, 27.2f, "Sprout should step onto the shelf");
            Assert.Greater(Feet(Sprout), 4.4f);
        }

        [UnityTest]
        public IEnumerator L1_GoalNeedsBoth()
        {
            yield return Load(L1);
            Put(Stone, -1f, 4.6f, 31f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(LevelManager.Instance.IsComplete);
            Put(Sprout, 1f, 4.6f, 31f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(LevelManager.Instance.IsComplete);
        }

        // ---------------- Level 2: Riverbed ----------------

        [UnityTest]
        public IEnumerator L2_StoneSinks_SproutRespawnsFromWater()
        {
            yield return Load(L2);
            Put(Stone, -4f, 0.3f, 7.5f);
            Put(Sprout, 2f, 0.3f, 7.5f);
            yield return new WaitForSeconds(1.2f);
            Assert.Less(Feet(Stone), -1.8f, "Stone should sink to the riverbed");
            Assert.IsTrue(Stone.IsSubmerged);
            Assert.Less(Sprout.transform.position.z, 4f, "Sprout should be sent back to the room spawn");
            Assert.Greater(Feet(Sprout), -0.1f);
        }

        [UnityTest]
        public IEnumerator L2_UnderwaterValveRaisesLogBridge()
        {
            yield return Load(L2);
            var log = Find<PoweredMover>("LogBridge");
            Put(Stone, -5f, -2f, 6.5f);
            Put(Sprout, -2f, 0f, 3f);
            yield return new WaitForSeconds(0.6f);
            yield return Act(Stone);
            yield return new WaitForSeconds(1.8f);
            Assert.IsTrue(log.IsActive);
            Assert.Greater(log.transform.position.y + 0.2f, -0.05f, "log top should be level with the banks");
            yield return Run(Sprout, Vector2.up, 2f);
            Assert.Greater(Sprout.transform.position.z, 11.2f, "Sprout should cross on the log");
            Assert.Greater(Feet(Sprout), -0.1f);
        }

        [UnityTest]
        public IEnumerator L2_StoneClimbsStepsOutOfRiver()
        {
            yield return Load(L2);
            Put(Stone, 5.5f, -2f, 5.5f);
            Put(Sprout, 3f, 0f, 3f);
            yield return new WaitForSeconds(0.5f);
            yield return Run(Stone, Vector2.up, 4f, jumpEvery: 0.6f);
            Assert.Greater(Stone.transform.position.z, 11f, "Stone should reach the far bank");
            Assert.Greater(Feet(Stone), -0.2f);
        }

        [UnityTest]
        public IEnumerator L2_SluiceRaisesWaterAndLilyPads()
        {
            yield return Load(L2);
            var water = GameObject.Find("Water").GetComponent<WaterVolume>();
            foreach (var w in Object.FindObjectsByType<WaterVolume>(FindObjectsSortMode.None))
                if (w.raisedSurfaceY > w.surfaceY) water = w;
            var pad = Object.FindAnyObjectByType<Floater>();
            Put(Sprout, 0f, 0f, 20f);
            Put(Stone, -4.5f, -3f, 25f);
            yield return new WaitForSeconds(0.6f);
            yield return Act(Stone);
            yield return new WaitForSeconds(4.5f);
            Assert.Greater(water.SurfaceY, -0.4f, "water should have risen");
            Assert.Greater(pad.transform.position.y + 0.15f, -0.4f, "lily pads should float up with it");
        }

        // ---------------- Level 3: Stone and Stem ----------------

        [UnityTest]
        public IEnumerator L3_StonePushesBlockIntoRiver_SproutCannotPush()
        {
            yield return Load(L3);
            var block = Object.FindAnyObjectByType<PushBlock>();
            Vector3 start = block.transform.position;
            Put(Sprout, 0.75f, 0f, 0.2f);
            Put(Stone, -3f, 0f, -3f);
            yield return new WaitForSeconds(0.3f);
            yield return Run(Sprout, Vector2.up, 1.2f);
            Assert.Less(Vector3.Distance(start, block.transform.position), 0.01f, "Sprout must not push blocks");

            Put(Sprout, 3f, 0f, -2f);
            Put(Stone, 0.75f, 0f, 0.1f);
            yield return new WaitForSeconds(0.3f);
            yield return Run(Stone, Vector2.up, 4.5f);
            yield return new WaitForSeconds(0.8f);
            var p = block.transform.position;
            Assert.Greater(p.z, 5.2f, "block should have been pushed off the bank");
            Assert.AreEqual(0f, p.y + 0.75f, 0.05f, "block should rest on the riverbed, top level with the banks");
        }

        [UnityTest]
        public IEnumerator L3_HeavyPlateOnlyRespondsToStone()
        {
            yield return Load(L3);
            var gate = Find<PoweredMover>("Gate");
            Put(Sprout, -4f, 0f, 16f);
            Put(Stone, 2f, 0f, 14f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(gate.IsActive, "Sprout is too light for the heavy plate");
            Put(Sprout, 2f, 0f, 18f);
            Put(Stone, -4f, 0f, 16f);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(gate.IsActive);
            Assert.Less(gate.transform.position.y, 0f, "gate should have sunk");
        }

        [UnityTest]
        public IEnumerator L3_VineOverWallLetsStoneThrough()
        {
            yield return Load(L3);
            Put(Sprout, 4.5f, 0f, 23.2f);
            Put(Stone, 4.5f, 0f, 19.8f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Sprout);
            yield return new WaitForSeconds(1.6f);
            yield return Run(Stone, Vector2.up, 3.5f);
            Assert.Greater(Stone.transform.position.z, 22f, "Stone should climb over the wall");
        }

        [UnityTest]
        public IEnumerator L3_FinalShelfAndGoal()
        {
            yield return Load(L3);
            Put(Sprout, -3.5f, 0.02f, 33f);
            Put(Stone, 0.5f, 0f, 30.5f);
            yield return new WaitForSeconds(0.4f);
            yield return Act(Stone);
            yield return new WaitForSeconds(2.6f);
            Assert.Greater(Feet(Sprout), 3.3f, "pillar should lift Sprout to the shelf");
            yield return Run(Sprout, new Vector2(0.4f, 1f).normalized, 0.8f);
            Put(Sprout, 4.5f, 3.5f, 35.3f);
            yield return Act(Sprout);
            Put(Sprout, 0f, 3.5f, 37.5f); // step aside so Stone can climb out
            yield return new WaitForSeconds(1.6f);
            Put(Stone, 4.5f, 0f, 32.8f);
            yield return Run(Stone, Vector2.up, 2.2f); // long enough to climb, short of the shelf's back edge
            Assert.Greater(Feet(Stone), 3.3f, "Stone should climb the shelf vine");
            Put(Stone, -1f, 3.5f, 38f);
            Put(Sprout, 1f, 3.5f, 38f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(LevelManager.Instance.IsComplete);
        }
    }
}
