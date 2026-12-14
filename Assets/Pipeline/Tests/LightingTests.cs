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
            Find<Grabbable>("Crate").ForcePosition(new Vector3(-3.5f, 1, 109.5f));   // the tower's floors
            Find<Rotatable>("RampBone").Set(-30f);
            SlotNamed("Crate").Check(); SlotNamed("Ramp").Check();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, -1f, 13f, 126f);                                             // publish from the roof
            Put(Rick, 1f, 13f, 126f);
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

        /// <summary>
        /// PLAYTEST #16 (TongLin): the sun starts out of range of the stage door's sensor, so the door opened
        /// (and its billboard was smashed) the moment the level loaded. Sensors now wait for their first light.
        /// </summary>
        [UnityTest]
        public IEnumerator Playtest16_DoorsStayShut_UntilTheirSensorIsFirstLit()
        {
            yield return Load(Scene);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Find<Visibility>("StageDoor").On, "the stage door is shut at the start");
            Assert.IsTrue(Find<Visibility>("Door").On, "Exposure's door is shut at the start");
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

        // ---------------- Room 5, "The Tower" (finale) ----------------

        static readonly Vector3 TowerAxis = new Vector3(0, 0, 116);
        const float TowerTop = 13f;
        static Transform Ledge(int n) => GameObject.Find("TowerLedge" + n).transform;
        static bool LedgeLit(int n) => Ledge(n).GetComponent<LitSurface>().Lit;

        /// <summary>A hop from ledge <paramref name="from"/> (0 = the gallery) to ledge <paramref name="to"/> (7 = out onto the rim).</summary>
        static IEnumerator Climb(Avatar a, int from, int to, float run)
        {
            Vector3 start = from == 0 ? new Vector3(-2.6f, 6f, 120.6f) : Ledge(from).position + Vector3.up * 0.2f;
            Vector3 dir;
            if (to == 7) dir = Vector3.ProjectOnPlane(start - TowerAxis, Vector3.up).normalized;   // straight out at the wall
            else dir = Vector3.ProjectOnPlane(Ledge(to).position - start, Vector3.up).normalized;
            if (from != 0) start += dir * (to == 7 ? -0.5f : 0.55f);   // a run-up toward the rim, a step toward the next ledge
            start.y = from == 0 ? 6f : 6f + from;
            yield return Leap(a, start, dir, run);
            yield return Land(a);
            float top = to == 7 ? TowerTop : 6f + to;
            Assert.AreEqual(top, Feet(a), 0.2f, $"{a.artist}: ledge {from} to {(to == 7 ? "the rim" : "ledge " + to)} (at {a.transform.position})");
        }

        static IEnumerator TurnPendant(float target)
        {
            var ring = Find<Rotatable>("PendantRing");
            Put(Rick, 3.5f, TowerTop, 123.3f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.AreEqual(ring, Belt(Rick).Active, $"Rick should be turning the pendant, targets {Belt(Rick).Target}");
            float dir = Mathf.Sign(target - ring.Angle);
            Rick.ScriptMove = new Vector2(dir, 0);
            for (int i = 0; i < 900 && (dir > 0 ? ring.Angle < target - 1f : ring.Angle > target + 1f); i++) yield return new WaitForFixedUpdate();
            Rick.ScriptMove = Vector2.zero;
            yield return Act(Rick);
            Assert.AreEqual(target, ring.Angle, 0.01f, "ring snapped to the target");
            Assert.AreEqual(target, Find<Rotatable>("Pendant").Angle, 0.01f, "the ring drives the pendant");
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        static IEnumerator SlideWorkLight(float x)
        {
            var grab = Find<Grabbable>("WorkLight");
            Put(Polly, grab.Position.x, 0f, 110.6f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Polly);
            Assert.AreEqual(grab, Belt(Polly).Active, $"Polly should be sliding the work light, targets {Belt(Polly).Target}");
            Vector3 dir = x > grab.Position.x ? Vector3.right : Vector3.left;
            yield return DriveUntil(Polly, dir, () => dir.x > 0 ? grab.Position.x >= x - 0.2f : grab.Position.x <= x + 0.2f);
            yield return Act(Polly);
            Assert.AreEqual(x, grab.Position.x, 0.01f, "work light snapped to the rail stop");
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        /// <summary>Polly's way back up the first two floors: the step, the crate, the mezzanine, the ramp.</summary>
        static IEnumerator UpToTheGallery(Avatar a, float run)
        {
            yield return Leap(a, new Vector3(-1.3f, 0f, 107.9f), Vector3.forward, run); yield return Land(a);
            Assert.AreEqual(1f, Feet(a), 0.2f, $"{a.artist} on the step");
            yield return Leap(a, new Vector3(-1.3f, 1f, 109.5f), Vector3.left, run); yield return Land(a);
            Assert.AreEqual(2f, Feet(a), 0.2f, $"{a.artist} on the crate");
            yield return Leap(a, new Vector3(-3.5f, 2f, 110.1f), Vector3.forward, run); yield return Land(a);
            Assert.AreEqual(3f, Feet(a), 0.2f, $"{a.artist} on the mezzanine");
            Put(a, -3.5f, 3f, 114f);
            yield return new WaitForSeconds(0.15f);
            yield return Go(a, Vector3.forward, 4f, until: () => a.transform.position.z > 120f);
            yield return Land(a);
            Assert.AreEqual(6f, Feet(a), 0.2f, $"{a.artist} walked the ramp to the gallery");
        }

        [UnityTest]
        public IEnumerator Tower_BuildRigAndLightTheWayToTheRoof()
        {
            yield return Load(Scene);
            // Modeling floor: Polly slides the crate into place.
            var crate = Find<Grabbable>("Crate");
            Put(Polly, 3.6f, 0f, 108f, 270f);
            Put(Rick, 0f, 0f, 105f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Polly);
            Assert.AreEqual(crate, Belt(Polly).Active, $"Polly should be moving the crate, targets {Belt(Polly).Target}");
            yield return DriveUntil(Polly, Vector3.left, () => crate.Position.x <= -3.3f);
            yield return DriveUntil(Polly, Vector3.forward, () => crate.Position.z >= 109.3f);
            yield return ConfirmIfActive(Polly);                         // it locks the moment it arrives
            Assert.IsTrue(SlotNamed("Crate").Done, $"crate in place (at {crate.Position})");

            // Rick climbs it and shows Polly the step.
            yield return Leap(Rick, new Vector3(-3.5f, 0f, 106.6f), Vector3.forward, 0.3f); yield return Land(Rick);
            Assert.AreEqual(2f, Feet(Rick), 0.2f, "Rick on the crate");
            yield return Leap(Rick, new Vector3(-3.5f, 2f, 110.1f), Vector3.forward, 0.2f); yield return Land(Rick);
            Assert.AreEqual(3f, Feet(Rick), 0.2f, "Rick on the mezzanine");
            Put(Rick, -1.7f, 3f, 110.9f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsTrue(Find<Visibility>("TowerStep").On, "the step is shown");

            // Polly climbs up, stands on the pin; Rick poses the ramp.
            yield return Leap(Polly, new Vector3(-1.3f, 0f, 107.9f), Vector3.forward, 0.3f); yield return Land(Polly);
            yield return Leap(Polly, new Vector3(-1.3f, 1f, 109.5f), Vector3.left, 0.3f); yield return Land(Polly);
            yield return Leap(Polly, new Vector3(-3.5f, 2f, 110.1f), Vector3.forward, 0.3f); yield return Land(Polly);
            Assert.AreEqual(3f, Feet(Polly), 0.2f, "Polly up step, crate and mezzanine");
            var ramp = Find<Rotatable>("RampBone");
            Put(Rick, -1.6f, 3f, 113.6f, 270f);
            yield return new WaitForSeconds(0.2f);
            yield return Act(Rick);
            Assert.IsNull(Belt(Rick).Active, "the ramp has no weights until Polly stands on the pin");
            Put(Polly, -5f, 3f, 111.5f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Rick);
            Assert.AreEqual(ramp, Belt(Rick).Active, $"Rick poses the ramp, targets {Belt(Rick).Target}");
            float before = ramp.Angle;
            Rick.ScriptMove = new Vector2(0, 1);
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
            float sign = ramp.Angle < before ? 1f : -1f;
            Rick.ScriptMove = new Vector2(0, sign);
            for (int i = 0; i < 600 && ramp.Angle > -29f; i++) yield return new WaitForFixedUpdate();
            Rick.ScriptMove = Vector2.zero;
            yield return ConfirmIfActive(Rick);
            Assert.IsTrue(SlotNamed("Ramp").Done, $"the ramp is posed (at {ramp.Angle}°)");

            // Rick walks up to the gallery. Polly, back on the floor, slides the work light under him.
            Put(Rick, -3.5f, 3f, 114f);
            yield return new WaitForSeconds(0.15f);
            yield return Go(Rick, Vector3.forward, 4f, until: () => Rick.transform.position.z > 120f);
            yield return Land(Rick);
            Assert.AreEqual(6f, Feet(Rick), 0.2f, "Rick on the gallery");
            Assert.IsFalse(LedgeLit(2), "the work light starts on the wrong ledges");
            yield return SlideWorkLight(1f);
            Assert.IsTrue(LedgeLit(2) && LedgeLit(3) && LedgeLit(4));
            yield return Climb(Rick, 0, 2, 0.3f);
            yield return Climb(Rick, 2, 3, 0.28f);
            yield return Climb(Rick, 3, 4, 0.28f);
            Assert.IsFalse(LedgeLit(5), "Rick can't go on until the light moves");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(10f, Feet(Rick), 0.2f, $"Rick settled on ledge 4 (at {Rick.transform.position})");
            yield return SlideWorkLight(3f);
            Assert.AreEqual(10f, Feet(Rick), 0.2f, $"Rick's ledge stayed lit while the light moved (at {Rick.transform.position}, lit {LedgeLit(4)})");
            yield return Climb(Rick, 4, 5, 0.28f);
            yield return Climb(Rick, 5, 7, 0.7f);

            // From the roof, Rick turns the pendant round the shaft for Polly.
            yield return UpToTheGallery(Polly, 0.3f);
            yield return TurnPendant(-22.5f);
            yield return Climb(Polly, 0, 1, 0.3f);
            yield return TurnPendant(0f);
            yield return Climb(Polly, 1, 2, 0.3f);
            yield return TurnPendant(15f);
            yield return Climb(Polly, 2, 3, 0.3f);
            yield return TurnPendant(37.5f);
            yield return Climb(Polly, 3, 4, 0.3f);
            yield return TurnPendant(60f);
            yield return Climb(Polly, 4, 5, 0.3f);
            yield return TurnPendant(90f);
            yield return Climb(Polly, 5, 6, 0.3f);
            yield return Climb(Polly, 6, 7, 0.6f);
        }

        [UnityTest]
        public IEnumerator Tower_NoLightSettingLetsAnyoneClimbAlone()
        {
            yield return Load(Scene);
            var pendant = Find<StageLamp>("Pendant");
            var work = Find<StageLamp>("WorkLight");
            var aim = pendant.GetComponent<Rotatable>();
            var slide = work.GetComponent<Grabbable>();
            var ring = Find<Rotatable>("PendantRing");
            const int N = 6;
            var pos = new Vector3[N + 1];
            var cols = new Collider[N + 1];
            pos[0] = new Vector3(-3.5f, 6f, 120.6f);                                    // the gallery
            for (int i = 1; i <= N; i++) { cols[i] = Ledge(i).GetComponent<Collider>(); pos[i] = new Vector3(Ledge(i).position.x, cols[i].bounds.max.y, Ledge(i).position.z); }

            // up: how high a jump goes; across: the gap it clears (ledges are 2 m long, so centres 1.9 m closer).
            bool Climbs(bool[] lit, float up, float across)
            {
                var reached = new bool[N + 1];
                var queue = new System.Collections.Generic.Queue<int>();
                reached[0] = true; queue.Enqueue(0);
                while (queue.Count > 0)
                {
                    int a = queue.Dequeue();
                    if (a > 0 && TowerTop - pos[a].y <= up) return true;   // every ledge sits against the rim
                    for (int b = 1; b <= N; b++)
                    {
                        if (reached[b] || !lit[b]) continue;
                        float gap = Mathf.Max(0f, Vector2.Distance(new Vector2(pos[a].x, pos[a].z), new Vector2(pos[b].x, pos[b].z)) - 1.9f);
                        if (pos[b].y - pos[a].y <= up && gap <= across) { reached[b] = true; queue.Enqueue(b); }
                    }
                }
                return false;
            }
            bool[] Lit()
            {
                Physics.SyncTransforms();
                var lit = new bool[N + 1];
                for (int i = 1; i <= N; i++)
                {
                    var p = pos[i] + Vector3.up * 0.1f;
                    lit[i] = pendant.Illuminates(p, cols[i], false) || work.Illuminates(p, cols[i], false);
                }
                return lit;
            }

            // Before anyone is on the roof the pendant can't move: Rick needs Polly to move the work light.
            float startYaw = aim.Angle;
            for (float x = 0f; x <= 3.01f; x += 0.5f)
            {
                slide.Restore(new Vector3(x, 2.5f, 112f));
                Assert.IsFalse(Climbs(Lit(), 2.4f, 4f), $"the work light at x {x} lights Rick's whole climb");
            }
            // Polly needs the pendant turned as she climbs: no single setting of both lights her way.
            int settings = 0;
            for (float x = 0f; x <= 3.01f; x += 0.5f)
                for (float yaw = -135f; yaw <= 135.01f; yaw += 2.5f)
                {
                    slide.Restore(new Vector3(x, 2.5f, 112f));
                    aim.Restore(yaw);
                    Assert.IsFalse(Climbs(Lit(), 1.25f, 2.5f), $"pendant {yaw}°, work light at x {x} lights Polly's whole climb");
                    settings++;
                }
            Assert.Greater(settings, 700);
            aim.Restore(startYaw);
            slide.Restore(new Vector3(3f, 2.5f, 112f));
            Physics.SyncTransforms();

            // Nobody steers a light from where they climb.
            for (int i = 0; i <= N; i++)
            {
                var p = pos[i] + Vector3.up * 0.9f;
                Assert.IsFalse(ring.InReach(p), $"the pendant's ring is in reach from {p}");
                Assert.IsFalse(aim.InReach(p), "the pendant itself is never in reach");
                for (float x = 0f; x <= 3.01f; x += 1f)
                {
                    slide.Restore(new Vector3(x, 2.5f, 112f));
                    Physics.SyncTransforms();
                    Assert.IsFalse(slide.InReach(p), $"the work light at x {x} is in reach from {p}");
                }
            }
        }
    }
}
