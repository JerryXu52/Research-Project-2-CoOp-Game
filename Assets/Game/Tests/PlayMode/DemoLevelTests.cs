using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Coop3D.Tests
{
    /// <summary>
    /// Play-mode regression tests for the demo levels. They load each scene and check that its
    /// mechanics still work: movement, jumping, plates, gates, lifts, planks, coloured gates,
    /// crates, the powered ferry and level completion. Players are driven through ScriptedMove/
    /// ScriptedJump, or teleported where only the mechanism is under test.
    /// </summary>
    public class DemoLevelTests
    {
        const string L1 = "Level01_FirstSteps";
        const string L2 = "Level02_HoldTheLine";
        const string L3 = "Level03_Balance";
        const string L4 = "Level04_YourColorMyColor";
        const string L5 = "Level05_TheMachine";
        const float FeetToCenter = 0.85f;

        static PlayerController P(int i) => LevelManager.Instance.Players[i];
        static T Find<T>(string name) where T : Component => GameObject.Find(name).GetComponent<T>();

        static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.IsNotNull(LevelManager.Instance, $"{scene} has no LevelManager");
            Assert.AreEqual(2, LevelManager.Instance.PlayerCount, $"{scene} should have two players");
        }

        static void Put(PlayerController p, float x, float top, float z) => p.Teleport(new Vector3(x, top + FeetToCenter, z));

        static IEnumerator Run(PlayerController p, Vector2 dir, float seconds, float jumpAt = -1f)
        {
            p.ScriptedMove = dir;
            float t = 0f;
            while (t < seconds)
            {
                p.ScriptedJump = jumpAt >= 0f && t >= jumpAt && t < jumpAt + 0.3f;
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
            }
            p.ScriptedMove = Vector2.zero;
            p.ScriptedJump = false;
        }

        [TearDown]
        public void TearDown()
        {
            if (LevelManager.Instance == null) return;
            foreach (var p in LevelManager.Instance.Players) { p.ScriptedMove = null; p.ScriptedJump = false; }
        }

        // ---------------- Level 1 ----------------

        [UnityTest]
        public IEnumerator L1_PlayersStartGroundedAndCanRun()
        {
            yield return Load(L1);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(P(0).IsGrounded && P(1).IsGrounded, "players should start on the ground");
            float z0 = P(0).transform.position.z;
            yield return Run(P(0), Vector2.up, 0.8f);
            Assert.Greater(P(0).transform.position.z - z0, 3f, "P1 should run forward (camera-relative +Z)");
        }

        [UnityTest]
        public IEnumerator L1_JumpClearsFirstGapAndStep()
        {
            yield return Load(L1);
            Put(P(0), -1.5f, 0f, 2.5f);
            Put(P(1), 1.5f, 0f, 2.5f);
            yield return Run(P(0), Vector2.up, 1.6f, jumpAt: 0.3f);
            var pos = P(0).transform.position;
            Assert.Greater(pos.z, 7.5f, "should land on the island past the 2.5 gap");
            Assert.Greater(pos.y, 0.5f, "should not have fallen");

            Put(P(0), -1.5f, 0f, 13f);
            Put(P(1), 1.5f, 0f, 12f);
            yield return Run(P(0), Vector2.up, 1.2f, jumpAt: 0.15f);
            Assert.Greater(P(0).transform.position.y, 1.2f + 0.6f, "should climb the 1.2 step");
        }

        [UnityTest]
        public IEnumerator L1_GateNeedsBothPlates()
        {
            yield return Load(L1);
            var gate = Find<PoweredMover>("Gate");
            Put(P(0), -2.5f, 1.2f, 20f);
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(gate.IsActive, "one plate must not open the gate");
            Put(P(1), 2.5f, 1.2f, 20f);
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(gate.IsActive, "both plates should open the gate");
            Assert.Less(gate.transform.position.y, 1.2f, "gate should have sunk into the floor");
        }

        [UnityTest]
        public IEnumerator L1_GoalCompletesWithBothPlayers()
        {
            yield return Load(L1);
            Put(P(0), -1f, 1.2f, 31.5f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(LevelManager.Instance.IsComplete, "one player alone must not finish");
            Put(P(1), 1f, 1.2f, 31.5f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(LevelManager.Instance.IsComplete);
        }

        // ---------------- Level 2 ----------------

        [UnityTest]
        public IEnumerator L2_HeldPlateRaisesBridgeToCross()
        {
            yield return Load(L2);
            Put(P(0), -3.5f, 0f, 3f);
            Put(P(1), 0f, 0f, 4.5f);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(Find<PoweredMover>("RisingBridge").IsActive);
            yield return Run(P(1), Vector2.up, 1.8f);
            Assert.Greater(P(1).transform.position.z, 14.5f, "P2 should walk across the raised bridge");
            Assert.Greater(P(1).transform.position.y, 0.5f);
        }

        [UnityTest]
        public IEnumerator L2_FerryCarriesPlayer()
        {
            yield return Load(L2);
            yield return new WaitUntil(() => GameObject.Find("Ferry").transform.position.z < 25.55f);
            Put(P(0), 0f, 0f, 25.5f);
            yield return new WaitForSeconds(4.6f); // pause 1 + travel 2.8 + margin
            Assert.Greater(P(0).transform.position.z, 31f, "ferry should carry the player across");
            Assert.Greater(P(0).transform.position.y, 0.5f);
        }

        [UnityTest]
        public IEnumerator L2_LiftRaisesPartnerToLedge()
        {
            yield return Load(L2);
            Put(P(1), -3.5f, 0f, 40.5f);
            Put(P(0), 3f, 0f, 36.5f);
            yield return new WaitForSeconds(2.2f);
            Assert.Greater(P(1).transform.position.y, 3.5f, "lift should raise P2");
            yield return Run(P(1), Vector2.up, 0.8f);
            Assert.Greater(P(1).transform.position.z, 42.3f, "P2 should step onto the ledge");
            Assert.Greater(P(1).transform.position.y, 3.5f);
        }

        // ---------------- Level 3 ----------------

        [UnityTest]
        public IEnumerator L3_PlankTipsAloneAndBalancesTogether()
        {
            yield return Load(L3);
            var hinge = Find<HingeJoint>("Plank1");
            Put(P(0), 2.8f, 0f, 9f);
            P(1).Teleport(new Vector3(0, 5, -3)); // keep P2 off the plank
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(Mathf.Abs(hinge.angle), 15f, "one player at the edge should tip the plank");

            yield return Load(L3);
            hinge = Find<HingeJoint>("Plank1");
            Put(P(0), -2.4f, 0f, 9f);
            Put(P(1), 2.4f, 0f, 9f);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(Mathf.Abs(hinge.angle), 8f, "two players on opposite sides should keep it level");
            Assert.Greater(P(0).transform.position.y, 0.3f);
            Assert.Greater(P(1).transform.position.y, 0.3f);
        }

        // ---------------- Level 4 ----------------

        [UnityTest]
        public IEnumerator L4_ColouredGatesOnlyLetMatchingPlayerThrough()
        {
            yield return Load(L4);
            Put(P(0), -5f, 0f, 3.5f);
            Put(P(1), -6.5f, 0f, 3.5f);
            yield return new WaitForSeconds(0.2f);
            P(0).ScriptedMove = Vector2.up;
            yield return Run(P(1), Vector2.up, 1f);
            P(0).ScriptedMove = Vector2.zero;
            Assert.Greater(P(0).transform.position.z, 6f, "P1 should pass the orange gate");
            Assert.Less(P(1).transform.position.z, 5.4f, "P2 should be blocked by the orange gate");
        }

        [UnityTest]
        public IEnumerator L4_ColouredPlateOnlyReactsToItsPlayer()
        {
            yield return Load(L4);
            var bridge = Find<PoweredToggle>("BridgeForP1");
            var col = bridge.GetComponent<Collider>();
            Assert.IsFalse(col.enabled, "bridge starts as a ghost");
            Put(P(0), 5f, 0f, 11f); // wrong player on the blue plate
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(col.enabled, "P1 must not trigger P2's plate");
            Put(P(0), 0f, 0f, -3f);
            Put(P(1), 5f, 0f, 11f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(col.enabled, "P2 on the blue plate should make P1's bridge solid");
        }

        // ---------------- Level 5 ----------------

        [UnityTest]
        public IEnumerator L5_CrateOnPlateTurnsBridge()
        {
            yield return Load(L5);
            var bridge = Find<PoweredMover>("TurningBridge");
            Assert.IsFalse(bridge.IsActive);
            var crate = Object.FindAnyObjectByType<Crate>();
            crate.GetComponent<Rigidbody>().position = new Vector3(-4f, 0.65f, 2.5f);
            yield return new WaitForSeconds(2.2f);
            Assert.IsTrue(bridge.IsActive, "a crate should hold the plate down");
            float yaw = Mathf.DeltaAngle(0f, bridge.transform.eulerAngles.y);
            Assert.Less(Mathf.Abs(yaw), 2f, "bridge should have turned to point along the path");
        }

        [UnityTest]
        public IEnumerator L5_FerryOnlyRunsWhilePowered()
        {
            yield return Load(L5);
            var ferry = GameObject.Find("PoweredFerry").transform;
            Vector3 start = ferry.position;
            yield return new WaitForSeconds(2f);
            Assert.Less(Vector3.Distance(start, ferry.position), 0.01f, "unpowered ferry must not move");
            Put(P(0), -4f, 0f, 38.5f);
            yield return new WaitForSeconds(2.5f);
            Assert.Greater(Vector3.Distance(start, ferry.position), 1f, "powered ferry should move");
        }

        [UnityTest]
        public IEnumerator AllLevels_FallingRespawnsAtCheckpoint()
        {
            foreach (var level in new[] { L1, L2, L3, L4, L5 })
            {
                yield return Load(level);
                P(0).Teleport(new Vector3(0f, -9f, 30f)); // into the kill zone
                yield return new WaitForSeconds(0.3f);
                Assert.Greater(P(0).transform.position.y, -1f, $"{level}: falling should respawn the player");
            }
        }
    }
}
