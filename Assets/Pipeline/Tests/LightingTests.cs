using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>Department 4, Lighting: lit-only geometry, sliding/aiming lamps, shadows, three-point.</summary>
    public class LightingTests
    {
        const string Scene = "4_Lighting";

        [TearDown] public void TearDown() => Release();

        static void Aim(string lamp, Vector3 target)
        {
            var go = GameObject.Find(lamp);
            var rot = go.GetComponent<Rotatable>();
            rot.Set(0f);
            Physics.SyncTransforms();
            var m = go.GetComponent<Motion>();
            rot.Set(StageLamp.YawTo(m.Rotation * Vector3.forward, m.Position, target));
        }

        [UnityTest]
        public IEnumerator UnlitTilesAreGhosts_SlideAndAimMakesTheBridge()
        {
            yield return Load(Scene);
            var tile = Find<LitSurface>("Tile2");
            Assert.IsFalse(tile.Lit, "unlit geometry isn't real");
            Assert.IsFalse(tile.solidCollider.enabled);

            Put(Polly, -6f, 0f, 3.3f);
            Put(Rick, 3f, 0f, -2f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.right, 6f / 3.5f + 0.1f);
            Assert.AreEqual(0f, Find<Grabbable>("KeyLamp").Position.x, 0.01f, "Polly slid the lamp to the end of its rail");

            Put(Polly, -4f, 0f, -2f);
            Put(Rick, 1.2f, 0f, 3.4f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Rick, Vector2.right, 1.25f);
            Assert.AreEqual(0f, Find<Rotatable>("KeyLamp").Angle, 0.01f, "Rick aimed it down the bridge");
            yield return new WaitForSeconds(0.1f);
            for (int i = 0; i < 5; i++) Assert.IsTrue(Find<LitSurface>($"Tile{i}").Lit, $"tile {i} lit");
            Assert.AreEqual(1, Level.DoneCount, "the key test is approved");

            Put(Polly, 0f, 0f, 3f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 4f, until: () => Polly.transform.position.z > 16.6f);
            Assert.Greater(Polly.transform.position.z, 16.5f, "Polly walks across the lit bridge");
            Assert.Greater(Feet(Polly), -0.2f);
        }

        [UnityTest]
        public IEnumerator LampAtRailStart_CannotLightTheWholeBridge()
        {
            yield return Load(Scene);
            var rot = Find<Rotatable>("KeyLamp");
            for (float yaw = -90f; yaw <= 90f; yaw += 7.5f)
            {
                rot.Set(yaw);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                bool all = true;
                for (int i = 0; i < 5; i++) all &= Find<LitSurface>($"Tile{i}").Lit;
                Assert.IsFalse(all, $"from the rail start, yaw {yaw} must not light the whole bridge");
            }
        }

        [UnityTest]
        public IEnumerator OnlyPollysShadowOpensTheExposureDoor_RickTurnsTheLampOff()
        {
            yield return Load(Scene);
            var door = Find<Visibility>("Door");
            Assert.IsTrue(door.solid.activeSelf, "door closed while the sensor is exposed");

            Put(Rick, -4f, 0f, 25.5f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(door.solid.activeSelf, "Rick casts no shadow");

            Put(Polly, -4f, 0f, 25.5f);
            Put(Rick, 0f, 0f, 28f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(door.solid.activeSelf, "Polly's shadow covers the sensor");
            yield return Go(Rick, Vector3.forward, 2f, until: () => Rick.transform.position.z > 32.5f);
            Assert.Greater(Rick.transform.position.z, 32f, "Rick goes through the open door");

            Put(Polly, 3f, 0f, 22f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(door.solid.activeSelf, "the door closes when Polly steps out");

            Put(Rick, 2.5f, 0f, 32.7f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(door.solid.activeSelf, "with the lamp off the sensor stays dark");
        }

        [UnityTest]
        public IEnumerator FillLightsRicksStair_ThenThreePointApproves_PollyMustStayOutOfTheBeam()
        {
            yield return Load(Scene);
            var stair = Find<LitSurface>("StairTile");
            Assert.IsFalse(stair.Lit);
            Aim("Fill", new Vector3(-4.5f, 2.1f, 57.5f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(stair.Lit, "the fill can light Rick's stair");

            // Rick climbs floor -> stair -> rim ledge (Polly nearby: the artists can't split up).
            Put(Polly, -2f, 0f, 50f);
            Put(Rick, -4.5f, 0f, 55.6f);
            yield return new WaitForSeconds(0.15f);
            yield return Go(Rick, Vector3.forward, 1.2f, jumpAt: 0.02f, until: () => Rick.Grounded && Feet(Rick) > 1.8f);
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(2f, Feet(Rick), 0.2f, "Rick on the lit stair");
            yield return Leap(Rick, new Vector3(-4.5f, 2, 58.2f), Vector3.forward, 0.55f);
            Assert.AreEqual(4f, Feet(Rick), 0.2f, "Rick on the rim ledge");

            Vector3 subject = new Vector3(0, 1.3f, 52.2f);
            Put(Polly, 0f, 0f, 49f); // standing right in the key light's path
            Aim("Key", subject);
            Aim("Rim", subject);
            Aim("Fill", subject);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            var target = Find<LightTarget>("LightTarget_Three-point");
            Assert.IsFalse(target.Done, "Polly's shadow spoils the key light");
            Assert.AreEqual(2, target.LitBy);
            Assert.IsFalse(stair.Lit, "the stair goes dark when the fill turns to the cat");

            Put(Polly, -3f, 0f, 47f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(target.Done, "key + fill + rim on the cat");
        }

        [UnityTest]
        public IEnumerator LitShot_Publishes()
        {
            yield return Load(Scene);
            Find<Grabbable>("KeyLamp").ForcePosition(new Vector3(0, 2.6f, 2));
            Find<Rotatable>("KeyLamp").Set(0f);
            Vector3 subject = new Vector3(0, 1.3f, 52.2f);
            Aim("Key", subject); Aim("Rim", subject); Aim("Fill", subject);
            Find<Grabbable>("Sun").Restore(new Vector3(3.8f, 1.6f, 88f));
            Find<Rotatable>("Sun").Restore(-60f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, -1f, 0f, 101f);
            Put(Rick, 1f, 0f, 101f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Level.Published);
        }

        // ---------------- Room 4, "Golden Hour" (review) ----------------

        static GameObject SunGo => GameObject.Find("Sun");
        static bool HalfLit(string prefix, int n)
        {
            for (int i = 0; i < n; i++) if (!GameObject.Find(prefix + i).GetComponent<LitSurface>().Lit) return false;
            return true;
        }

        /// <summary>Rick turns the sun until its angle passes <paramref name="target"/>, then confirms (snaps to 7.5°).</summary>
        static IEnumerator AimSun(float target)
        {
            var rot = SunGo.GetComponent<Rotatable>();
            yield return Act(Rick);
            Assert.AreEqual(rot, Belt(Rick).Active, $"Rick should be aiming the sun, targets {Belt(Rick).Target}");
            float dir = Mathf.Sign(target - rot.Angle);
            Rick.ScriptMove = new Vector2(dir, 0);
            for (int i = 0; i < 600 && (dir > 0 ? rot.Angle < target - 1f : rot.Angle > target + 1f); i++) yield return new WaitForFixedUpdate();
            Rick.ScriptMove = Vector2.zero;
            yield return Act(Rick);
            Assert.AreEqual(target, rot.Angle, 0.01f, "aim snapped to the target");
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        /// <summary>Polly slides the sun along its rail to <paramref name="z"/> (snaps to 0.5 m).</summary>
        static IEnumerator SlideSun(float z)
        {
            var grab = SunGo.GetComponent<Grabbable>();
            yield return Act(Polly);
            Assert.AreEqual(grab, Belt(Polly).Active, $"Polly should be sliding the sun, targets {Belt(Polly).Target}");
            Vector3 dir = z > grab.Position.z ? Vector3.forward : Vector3.back;
            yield return DriveUntil(Polly, dir, () => dir.z > 0 ? grab.Position.z >= z - 0.2f : grab.Position.z <= z + 0.2f);
            yield return Act(Polly);
            Assert.AreEqual(z, grab.Position.z, 0.01f, "sun snapped to the rail stop");
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator GoldenHour_SendTheLightAheadAndTurnItBack()
        {
            yield return Load(Scene);
            // 1. At the start Rick aims the sun down the first half and crosses to the island alone.
            Put(Polly, -1f, 0f, 70.6f);
            Put(Rick, 2.6f, 0f, 70.2f, 90f);
            yield return new WaitForSeconds(0.3f);
            yield return AimSun(-45f);
            Assert.IsTrue(HalfLit("SunTileA", 3), "first half lit from the rail's start");
            Assert.IsFalse(HalfLit("SunTileB", 2));
            Put(Rick, 0f, 0f, 71f);
            yield return new WaitForSeconds(0.15f);
            yield return Go(Rick, Vector3.forward, 4f, until: () => Rick.transform.position.z > 79.2f);
            Assert.AreEqual(0f, Feet(Rick), 0.2f, "Rick walked the lit tiles to the island");

            // 2. Polly, still at the start, sends the sun past the island: the first half goes dark.
            Put(Polly, 2.6f, 0f, 71f, 90f);
            yield return new WaitForSeconds(0.3f);
            yield return SlideSun(82f);
            Assert.IsFalse(HalfLit("SunTileA", 3));

            // 3. Rick, on the island, turns it back over the first half; Polly crosses.
            Put(Rick, 1.5f, 0f, 80.6f, 60f);
            yield return new WaitForSeconds(0.3f);
            yield return AimSun(-150f);
            Assert.IsTrue(HalfLit("SunTileA", 3), "first half lit again, from behind");
            Put(Polly, 0f, 0f, 71f);
            yield return new WaitForSeconds(0.2f);
            yield return Go(Polly, Vector3.forward, 4f, until: () => Polly.transform.position.z > 79f);
            Assert.AreEqual(0f, Feet(Polly), 0.2f, "Polly walked the lit tiles to the island");

            // 4. Polly brings the sun back beside the island; Rick lights the second half and crosses.
            Put(Polly, 1.6f, 0f, 80.7f, 60f); // the island's corner nearest the sun
            yield return new WaitForSeconds(0.3f);
            yield return SlideSun(77f);
            Put(Rick, 1.5f, 0f, 78.4f, 120f);
            yield return new WaitForSeconds(0.3f);
            yield return AimSun(-30f);
            Assert.IsTrue(HalfLit("SunTileB", 2), "second half lit from beside the island");
            Put(Rick, 0.5f, 0f, 80.2f);
            yield return new WaitForSeconds(0.15f);
            yield return Go(Rick, Vector3.forward, 3f, until: () => Rick.transform.position.z > 86.5f);
            Assert.AreEqual(0f, Feet(Rick), 0.2f, "Rick crossed to the terrace");

            // 5. Again: Polly sends the sun onto the terrace; Rick turns it back over the second half.
            Put(Polly, 1.6f, 0f, 79.6f, 60f);
            yield return new WaitForSeconds(0.3f);
            yield return SlideSun(88f);
            Assert.IsFalse(HalfLit("SunTileB", 2));
            Put(Rick, 2.6f, 0f, 87f, 90f);
            yield return new WaitForSeconds(0.3f);
            yield return AimSun(-142.5f);
            Assert.IsTrue(HalfLit("SunTileB", 2), "second half lit again, from the terrace");
            Put(Polly, 0f, 0f, 80.2f);
            yield return new WaitForSeconds(0.15f);
            yield return Go(Polly, Vector3.forward, 3f, until: () => Polly.transform.position.z > 86.5f);
            Assert.AreEqual(0f, Feet(Polly), 0.2f, "Polly crossed to the terrace");

            // 6. Rick aims the sun at the hero cat (Polly well clear of the beam).
            Put(Polly, 6f, 0f, 87f);
            yield return new WaitForSeconds(0.2f);
            yield return AimSun(-60f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Find<LightTarget>("LightTarget_Golden hour").Done, "the hero cat is lit");
            var door = Find<Visibility>("StageDoor");
            Assert.IsTrue(door.On, "the sensor is lit, so the stage door is shut");

            // 7. Polly's shadow covers the sensor; Rick goes through and holds the door; Polly follows.
            Put(Polly, 1.6f, 0f, 89.6f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(door.On, "Polly's shadow opens the door");
            Put(Rick, 0f, 0f, 93.5f);
            yield return new WaitForSeconds(0.1f);
            yield return Go(Rick, Vector3.forward, 2f, until: () => Rick.transform.position.z > 96.8f);
            Assert.Greater(Rick.transform.position.z, 96.5f, "Rick is through the door");
            Put(Rick, 1.6f, 0f, 97.2f, 90f);
            yield return new WaitForSeconds(0.25f);
            yield return Act(Rick);
            Put(Polly, 0f, 0f, 93.5f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(door.On, "held open without Polly's shadow");
            yield return Go(Polly, Vector3.forward, 2f, until: () => Polly.transform.position.z > 97f);
            Assert.Greater(Polly.transform.position.z, 96.5f, "Polly follows through");
        }

        [UnityTest]
        public IEnumerator GoldenHour_NoSettingLightsTheWholeBridge_AndCrossingTogetherStrands()
        {
            yield return Load(Scene);
            var sun = SunGo.GetComponent<StageLamp>();
            var grab = SunGo.GetComponent<Grabbable>();
            var rot = SunGo.GetComponent<Rotatable>();
            var tiles = new System.Collections.Generic.List<Collider>();
            for (int i = 0; i < 3; i++) tiles.Add(GameObject.Find("SunTileA" + i).GetComponent<Collider>());
            for (int i = 0; i < 2; i++) tiles.Add(GameObject.Find("SunTileB" + i).GetComponent<Collider>());
            int litFromStart = 0;
            for (float z = 70f; z <= 86.01f; z += 0.5f)
                for (float yaw = -180f; yaw < 180f; yaw += 2.5f)
                {
                    grab.Restore(new Vector3(3.8f, 1.6f, z));
                    rot.Restore(yaw);
                    bool all = true;
                    foreach (var c in tiles)
                        all &= sun.Illuminates(new Vector3(c.bounds.center.x, c.bounds.max.y + 0.1f, c.bounds.center.z), c, false);
                    Assert.IsFalse(all, $"the sun at z {z}, yaw {yaw} lights the whole bridge");
                    if (z == 70f && sun.Illuminates(new Vector3(0, 0.1f, 73f), tiles[0], false)) litFromStart++;
                }
            Assert.Greater(litFromStart, 0, "sanity: the first half can be lit from the start");

            // Crossing together strands you: on the island with the sun still at the rail's start, or on
            // the terrace with it still beside the island, nobody can reach it.
            grab.Restore(new Vector3(3.8f, 1.6f, 70f));
            yield return new WaitForFixedUpdate();
            foreach (var p in new[] { new Vector3(1.6f, 0.9f, 78.3f), new Vector3(0f, 0.9f, 80.8f) })
            {
                Assert.IsFalse(grab.InReach(p), "Polly can't reach the sun from the island");
                Assert.IsFalse(rot.InReach(p), "Rick can't reach the sun from the island");
            }
            grab.Restore(new Vector3(3.8f, 1.6f, 77f));
            yield return new WaitForFixedUpdate();
            foreach (var p in new[] { new Vector3(3.8f, 0.9f, 85.6f), new Vector3(0f, 0.9f, 85.6f) })
            {
                Assert.IsFalse(grab.InReach(p), "Polly can't reach the sun from the terrace");
                Assert.IsFalse(rot.InReach(p), "Rick can't reach the sun from the terrace");
            }
        }
    }
}
