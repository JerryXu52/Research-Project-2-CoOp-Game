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
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(Level.DeliverableDone);
            Put(Polly, -1f, 0f, 67f);
            Put(Rick, 1f, 0f, 67f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Level.Published);
        }
    }
}
