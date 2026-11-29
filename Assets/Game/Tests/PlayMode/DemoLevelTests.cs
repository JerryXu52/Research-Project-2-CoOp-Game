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
        const string L1 = "Level01_Blockout";
        const string L2 = "Level02_NodePools";
        const string L3 = "Level03_MeshAndArmature";

        static PlayerController Polly => LevelManager.Instance.Players[0];
        static PlayerController Rick => LevelManager.Instance.Players[1];
        static T Find<T>(string name) where T : Component => GameObject.Find(name).GetComponent<T>();
        static float Feet(PlayerController p) => p.transform.position.y - p.HalfHeight;

        static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.IsNotNull(LevelManager.Instance, $"{scene} has no LevelManager");
            Assert.AreEqual(PlayerController.Character.Polly, Polly.character);
            Assert.AreEqual(PlayerController.Character.Rick, Rick.character);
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

        // ---------------- Level 1: The Blockout ----------------

        [UnityTest]
        public IEnumerator L1_RickJumpsTheLedge_PollyCannot()
        {
            yield return Load(L1);
            Put(Rick, -3f, 0f, 6.2f);
            Put(Polly, -5.5f, 0f, 6.2f);
            yield return new WaitForSeconds(0.3f);
            Rick.ScriptedMove = Vector2.up; Rick.ScriptedJump = true;
            yield return Run(Polly, Vector2.up, 1.2f, jumpAt: 0.05f);
            Rick.ScriptedMove = Vector2.zero; Rick.ScriptedJump = false;
            Assert.Greater(Feet(Rick), 1.4f, "Rick should jump up the 1.6 ledge");
            Assert.Less(Feet(Polly), 0.5f, "Polly should not be able to jump the 1.6 ledge");
        }

        [UnityTest]
        public IEnumerator L1_SeedGrowsVineThatPollyClimbs()
        {
            yield return Load(L1);
            VineGrowth vine = null;
            foreach (var v in Object.FindObjectsByType<VineGrowth>(FindObjectsSortMode.None))
                if (vine == null || Vector3.Distance(v.transform.position, new Vector3(3, 0, 8)) <
                    Vector3.Distance(vine.transform.position, new Vector3(3, 0, 8))) vine = v;
            Put(Rick, -1f, 0f, 6.8f);
            Put(Polly, 3f, 0f, 5.5f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Polly); // wrong character: nothing happens
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(vine.IsActive, "Polly must not be able to use a seed glyph");
            Put(Rick, 2.2f, 0f, 6.8f);
            yield return Act(Rick);
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(vine.IsActive);
            yield return Run(Polly, Vector2.up, 2.5f);
            Assert.Greater(Feet(Polly), 1.4f, "Polly should climb the vine onto the terrace");
            Assert.Greater(Polly.transform.position.z, 8f);
        }

        [UnityTest]
        public IEnumerator L1_PollyRaisesPillarUnderRick()
        {
            yield return Load(L1);
            Put(Rick, -3.5f, 1.62f, 26f);
            Put(Polly, 0.5f, 1.6f, 23.5f);
            yield return new WaitForSeconds(0.4f);
            yield return Act(Polly);
            yield return new WaitForSeconds(2.4f);
            Assert.Greater(Feet(Rick), 4.4f, "pillar should lift Rick to the shelf height");
            yield return Run(Rick, Vector2.up, 0.6f);
            Assert.Greater(Rick.transform.position.z, 27.2f, "Rick should step onto the shelf");
            Assert.Greater(Feet(Rick), 4.4f);
        }

        [UnityTest]
        public IEnumerator L1_GoalNeedsBoth()
        {
            yield return Load(L1);
            Put(Polly, -1f, 4.6f, 31f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(LevelManager.Instance.IsComplete);
            Put(Rick, 1f, 4.6f, 31f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(LevelManager.Instance.IsComplete);
        }

        // ---------------- Level 2: Node Pools ----------------

        [UnityTest]
        public IEnumerator L2_PollySinks_RickRespawnsFromWater()
        {
            yield return Load(L2);
            Put(Polly, -4f, 0.3f, 7.5f);
            Put(Rick, 2f, 0.3f, 7.5f);
            yield return new WaitForSeconds(1.2f);
            Assert.Less(Feet(Polly), -1.8f, "Polly should sink to the riverbed");
            Assert.IsTrue(Polly.IsSubmerged);
            Assert.Less(Rick.transform.position.z, 4f, "Rick should be sent back to the room spawn");
            Assert.Greater(Feet(Rick), -0.1f);
        }

        [UnityTest]
        public IEnumerator L2_UnderwaterValveRaisesLogBridge()
        {
            yield return Load(L2);
            var log = Find<PoweredMover>("LogBridge");
            Put(Polly, -5f, -2f, 6.5f);
            Put(Rick, -2f, 0f, 3f);
            yield return new WaitForSeconds(0.6f);
            yield return Act(Polly);
            yield return new WaitForSeconds(1.8f);
            Assert.IsTrue(log.IsActive);
            Assert.Greater(log.transform.position.y + 0.2f, -0.05f, "log top should be level with the banks");
            yield return Run(Rick, Vector2.up, 2f);
            Assert.Greater(Rick.transform.position.z, 11.2f, "Rick should cross on the log");
            Assert.Greater(Feet(Rick), -0.1f);
        }

        [UnityTest]
        public IEnumerator L2_PollyClimbsStepsOutOfRiver()
        {
            yield return Load(L2);
            Put(Polly, 5.5f, -2f, 5.5f);
            Put(Rick, 3f, 0f, 3f);
            yield return new WaitForSeconds(0.5f);
            yield return Run(Polly, Vector2.up, 4f, jumpEvery: 0.6f);
            Assert.Greater(Polly.transform.position.z, 11f, "Polly should reach the far bank");
            Assert.Greater(Feet(Polly), -0.2f);
        }

        [UnityTest]
        public IEnumerator L2_SluiceRaisesWaterAndLilyPads()
        {
            yield return Load(L2);
            var water = GameObject.Find("Water").GetComponent<WaterVolume>();
            foreach (var w in Object.FindObjectsByType<WaterVolume>(FindObjectsSortMode.None))
                if (w.raisedSurfaceY > w.surfaceY) water = w;
            var pad = Object.FindAnyObjectByType<Floater>();
            Put(Rick, 0f, 0f, 20f);
            Put(Polly, -4.5f, -3f, 25f);
            yield return new WaitForSeconds(0.6f);
            yield return Act(Polly);
            yield return new WaitForSeconds(4.5f);
            Assert.Greater(water.SurfaceY, -0.4f, "water should have risen");
            Assert.Greater(pad.transform.position.y + 0.15f, -0.4f, "lily pads should float up with it");
        }

        // ---------------- Level 3: Mesh and Armature ----------------

        [UnityTest]
        public IEnumerator L3_PollyPushesBlockIntoRiver_RickCannotPush()
        {
            yield return Load(L3);
            var block = Object.FindAnyObjectByType<PushBlock>();
            Vector3 start = block.transform.position;
            Put(Rick, 0.75f, 0f, 0.2f);
            Put(Polly, -3f, 0f, -3f);
            yield return new WaitForSeconds(0.3f);
            yield return Run(Rick, Vector2.up, 1.2f);
            Assert.Less(Vector3.Distance(start, block.transform.position), 0.01f, "Rick must not push blocks");

            Put(Rick, 3f, 0f, -2f);
            Put(Polly, 0.75f, 0f, 0.1f);
            yield return new WaitForSeconds(0.3f);
            yield return Run(Polly, Vector2.up, 4.5f);
            yield return new WaitForSeconds(0.8f);
            var p = block.transform.position;
            Assert.Greater(p.z, 5.2f, "block should have been pushed off the bank");
            Assert.AreEqual(0f, p.y + 0.75f, 0.05f, "block should rest on the riverbed, top level with the banks");
        }

        [UnityTest]
        public IEnumerator L3_HeavyPlateOnlyRespondsToPolly()
        {
            yield return Load(L3);
            var gate = Find<PoweredMover>("Gate");
            Put(Rick, -4f, 0f, 16f);
            Put(Polly, 2f, 0f, 14f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(gate.IsActive, "Rick is too light for the heavy plate");
            Put(Rick, 2f, 0f, 18f);
            Put(Polly, -4f, 0f, 16f);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(gate.IsActive);
            Assert.Less(gate.transform.position.y, 0f, "gate should have sunk");
        }

        [UnityTest]
        public IEnumerator L3_VineOverWallLetsPollyThrough()
        {
            yield return Load(L3);
            Put(Rick, 4.5f, 0f, 23.2f);
            Put(Polly, 4.5f, 0f, 19.8f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Rick);
            yield return new WaitForSeconds(1.6f);
            yield return Run(Polly, Vector2.up, 3.5f);
            Assert.Greater(Polly.transform.position.z, 22f, "Polly should climb over the wall");
        }

        [UnityTest]
        public IEnumerator L3_FinalShelfAndGoal()
        {
            yield return Load(L3);
            Put(Rick, -3.5f, 0.02f, 33f);
            Put(Polly, 0.5f, 0f, 30.5f);
            yield return new WaitForSeconds(0.4f);
            yield return Act(Polly);
            yield return new WaitForSeconds(2.6f);
            Assert.Greater(Feet(Rick), 3.3f, "pillar should lift Rick to the shelf");
            yield return Run(Rick, new Vector2(0.4f, 1f).normalized, 0.8f);
            Put(Rick, 4.5f, 3.5f, 35.3f);
            yield return Act(Rick);
            Put(Rick, 0f, 3.5f, 37.5f); // step aside so Polly can climb out
            yield return new WaitForSeconds(1.6f);
            Put(Polly, 4.5f, 0f, 32.8f);
            yield return Run(Polly, Vector2.up, 2.2f); // long enough to climb, short of the shelf's back edge
            Assert.Greater(Feet(Polly), 3.3f, "Polly should climb the shelf vine");
            Put(Polly, -1f, 3.5f, 38f);
            Put(Rick, 1f, 3.5f, 38f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(LevelManager.Instance.IsComplete);
        }
    }
}
