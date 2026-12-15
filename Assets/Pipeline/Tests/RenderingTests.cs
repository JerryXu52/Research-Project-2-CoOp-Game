using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>Department 5, Rendering: clip range, framed geometry, composing and rendering the final frame.</summary>
    public class RenderingTests
    {
        const string Scene = "5_Rendering";

        [TearDown] public void TearDown() => Release();

        static IEnumerator Steps(int n = 2) { for (int i = 0; i < n; i++) yield return new WaitForFixedUpdate(); }

        static string Framed(string prefix, int count) =>
            string.Concat(Enumerable.Range(0, count).Select(i => Find<FramedSurface>($"{prefix}{i}").Rendered ? "1" : "0"));

        [UnityTest]
        public IEnumerator ClipWindow_SliderAndDialEachWalkAnArtistAcross()
        {
            yield return Load(Scene);
            yield return Steps();
            Assert.AreEqual("11000", Framed("ClipTile", 5), "only the first clip range is rendered");

            // Polly operates the slider: the window moves forward.
            Put(Polly, -6f, 0f, 3.2f);
            Put(Rick, 0f, 0f, 3f);
            yield return new WaitForSeconds(0.2f);
            yield return Operate(Polly, Vector2.right, 1.0f);
            yield return Steps();
            Assert.AreEqual("01100", Framed("ClipTile", 5), "the slider moved the clip range");

            // Rick walks across while Polly keeps the window under him.
            var clip = Find<ClipWindow>("ClipWindow");
            var slider = Find<Grabbable>("ClipSlider");
            slider.ForcePosition(new Vector3(-6, 0.4f, 2));
            yield return Steps();
            yield return Go(Rick, Vector3.forward, 6f, until: () =>
            {
                float start = Mathf.Clamp(Rick.transform.position.z - 2f, 3f, 12f);
                slider.ForcePosition(new Vector3(start - 9f, 0.4f, 2));
                return Rick.transform.position.z > 17f;
            });
            Assert.Greater(Rick.transform.position.z, 16.5f, "Rick crossed inside the moving clip range");

            // Now Rick's dial walks Polly across.
            var dial = Find<Rotatable>("ClipDial");
            Put(Polly, 0f, 0f, 3f);
            dial.Set(0f);
            yield return Steps(3);
            Assert.AreEqual(3f, clip.ClipStart, 0.01f, "the dial took over the clip range");
            yield return Go(Polly, Vector3.forward, 8f, until: () =>
            {
                float start = Mathf.Clamp(Polly.transform.position.z - 2f, 3f, 12f);
                dial.Set((start - 3f) / 9f * 180f);
                return Polly.transform.position.z > 17f;
            });
            Assert.Greater(Polly.transform.position.z, 16.5f, "Polly crossed inside the moving clip range");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Find<ReachZone>("Checkpoint_Clip test").Done);
        }

        [UnityTest]
        public IEnumerator Frustum_NoSingleSetupFramesThePath_TwoSetupsDo()
        {
            yield return Load(Scene);
            var dolly = Find<Grabbable>("DollyCam");
            var pan = Find<Rotatable>("DollyCam");
            var log = new System.Text.StringBuilder();
            bool anyAll = false;
            var pairSetup = new string[5];
            for (float x = -6f; x <= 6f; x += 1.5f)
            for (float a = -60f; a <= 60f; a += 10f)
            {
                dolly.ForcePosition(new Vector3(x, 4, 20));
                pan.Set(a);
                yield return Steps();
                string f = Framed("FrameTile", 6);
                if (f == "111111") anyAll = true;
                for (int i = 0; i < 5; i++)
                    if (pairSetup[i] == null && f[i] == '1' && f[i + 1] == '1') pairSetup[i] = $"dolly {x}, pan {a}";
                if (Mathf.Approximately(a, 0f)) log.Append($"x{x}:{f} ");
            }
            Debug.Log("frustum map (pan 0): " + log + " | pairs: " + string.Join("; ", pairSetup));
            Assert.IsFalse(anyAll, "no single camera setup should frame the whole diagonal");
            for (int i = 0; i < 5; i++)
                Assert.IsNotNull(pairSetup[i], $"some setup must frame tiles {i} and {i + 1} together, or the path is impossible");
        }

        [UnityTest]
        public IEnumerator FinalFrame_RefusesBadShots_RendersTheComposedOne()
        {
            yield return Load(Scene);
            var shot = Object.FindAnyObjectByType<RenderShot>();
            Assert.IsNotNull(shot.Problem(), "the camera starts pointed away from the subjects");

            // Compose: bowl and can next to the cat, camera panned onto the group.
            Find<Grabbable>("Bowl").ForcePosition(new Vector3(-1.2f, 0.15f, 58.2f));
            Find<Grabbable>("Can").ForcePosition(new Vector3(-0.2f, 0.36f, 59.2f));
            var film = GameObject.Find("FilmCam");
            var rot = film.GetComponent<Rotatable>();
            rot.Set(0f);
            yield return Steps();
            var m = film.GetComponent<Motion>();
            rot.Set(StageLamp.YawTo(m.Rotation * Vector3.forward, m.Position, new Vector3(-1.3f, 0.4f, 58.8f)));
            yield return Steps(3);

            // Polly standing in the shot ruins it.
            Put(Polly, -1f, 0f, 55f);
            Put(Rick, -6.3f, 0f, 44.5f);
            yield return Steps(3);
            StringAssert.Contains("Polly is in the shot", shot.Problem());

            // Polly steps behind the camera; Rick hits Render; it must hold for 4 s.
            Put(Polly, -5f, 0f, 44f);
            yield return Steps(3);
            Assert.IsNull(shot.Problem(), shot.Problem());
            yield return Act(Rick);
            Assert.IsTrue(shot.Rendering, "render started");
            yield return new WaitForSeconds(1f);
            Put(Polly, -1f, 0f, 55f); // walks into the shot mid-render
            yield return Steps(3);
            Assert.IsFalse(shot.Rendering, "the render fails when Polly walks in");
            Assert.IsFalse(shot.Done);

            Put(Polly, -5f, 0f, 44f);
            yield return Steps(3);
            yield return Act(Rick);
            yield return new WaitForSeconds(4.4f);
            Assert.IsTrue(shot.Done, "final frame rendered");
        }

        // ---------------- Room 4, "Turntable" (review) ----------------

        static float TileCenter(int i) => 77.5f + i * 2f;
        static FramedSurface Tile(int i) => Find<FramedSurface>("TurnTile" + i);

        static bool Frames(RenderCam rc, params int[] tiles)
        {
            foreach (int i in tiles)
            {
                var b = Tile(i).GetComponent<Collider>().bounds;
                if (!rc.InFrame(new Vector3(b.center.x, b.max.y, b.center.z))) return false;
            }
            return true;
        }

        /// <summary>After a jump-cut change to the clip or camera, give the tiles a few physics steps to follow.</summary>
        static IEnumerator SettleTiles(int k)
        {
            yield return null; // the clip window and camera update during the frame
            for (int j = 0; j < 8 && !(Tile(k).Rendered && (k == 0 || Tile(k - 1).Rendered)); j++)
                yield return new WaitForFixedUpdate();
        }

        /// <summary>Clip window start that covers tiles k-1 and k (or just 0 and 1 for the first step).</summary>
        static float ClipStartFor(int k) => TileCenter(Mathf.Max(0, k - 1)) - 1f;

        [UnityTest]
        public IEnumerator Turntable_EveryStepNeedsClipAndFrame_RickThenPolly()
        {
            yield return Load(Scene);
            var clip = Find<ClipWindow>("TurntableClip");
            var camGo = GameObject.Find("TurnCam");
            var rc = camGo.GetComponent<RenderCam>();
            var dolly = camGo.GetComponent<Grabbable>();
            var pan = camGo.GetComponent<Rotatable>();
            float camY = dolly.Position.y, camX = dolly.Position.x;

            // The camera is remote: Polly can dolly it and Rick can pan it from the far deck.
            Assert.IsTrue(dolly.InReach(new Vector3(5f, 0.9f, 75f)), "Polly dollies from the near side");
            Assert.IsTrue(pan.InReach(new Vector3(3f, 0.9f, 95f)), "Rick pans from the far deck");
            // ...from the height they really stand at, whichever way the camera is turned and parked.
            for (float z = 74f; z <= 92f; z += 6f)
                for (float yaw = -120f; yaw <= 120f; yaw += 40f)
                {
                    dolly.Restore(new Vector3(camX, camY, z)); pan.Restore(yaw);
                    yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
                    foreach (var spot in new[] { new Vector3(-6f, 0f, 75.5f), new Vector3(5f, 0f, 75.5f), new Vector3(-6f, 0f, 90f), new Vector3(5f, 0f, 95f) })
                    {
                        Assert.IsTrue(dolly.InReach(spot + Vector3.up * 0.7f), $"Polly dollies from {spot} (camera z {z}, yaw {yaw})");
                        Assert.IsTrue(pan.InReach(spot + Vector3.up * 0.6f), $"Rick pans from {spot} (camera z {z}, yaw {yaw})");
                    }
                }
            dolly.Restore(new Vector3(camX, camY, 76f)); pan.Restore(0f);
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            // The clip window never covers more than two tiles: no setting makes the whole bridge.
            for (float st = clip.minStart; st <= clip.maxStart; st += 0.25f)
            {
                int n = 0;
                for (int i = 0; i < 6; i++) if (TileCenter(i) >= st && TileCenter(i) <= st + clip.depth) n++;
                Assert.LessOrEqual(n, 2, $"clip start {st}");
            }

            // ---- Rick crosses: Polly works the slider (clip) and the dolly (frame), step by step. ----
            Put(Polly, 5f, 0f, 75f);
            Put(Rick, 0f, 0f, 75.6f);
            yield return new WaitForSeconds(0.2f);
            for (int k = 0; k <= 5; k++)
            {
                float x = Mathf.Lerp(clip.sliderMin, clip.sliderMax, Mathf.InverseLerp(clip.minStart, clip.maxStart, ClipStartFor(k)));
                clip.slider.TryMoveTo(new Vector3(x, clip.slider.Position.y, clip.slider.Position.z));
                float best = float.NaN;
                for (float z = 74f; z <= 90f; z += 0.5f)
                {
                    dolly.Restore(new Vector3(camX, camY, z));
                    if (k == 0 ? Frames(rc, 0) : Frames(rc, k - 1, k)) { best = z; break; }
                }
                Assert.IsFalse(float.IsNaN(best), $"some dolly position frames tiles {k - 1} and {k}");
                dolly.Restore(new Vector3(camX, camY, best));
                yield return SettleTiles(k);
                Assert.IsTrue(Tile(k).Rendered, $"tile {k} exists for Rick");
                if (k > 0) Assert.IsTrue(Tile(k - 1).Rendered, $"tile {k - 1} under Rick still exists");
                float target = TileCenter(k);
                yield return Go(Rick, Vector3.forward, 2f, until: () => Rick.transform.position.z >= target);
                Assert.AreEqual(0f, Feet(Rick), 0.2f, $"Rick stands on tile {k}");
            }
            yield return Go(Rick, Vector3.forward, 2f, jumpAt: 0.05f, until: () => Rick.transform.position.z > 90f);
            yield return Land(Rick);
            Assert.AreEqual(0f, Feet(Rick), 0.2f);
            Assert.Greater(Rick.transform.position.z, 89f, "Rick reaches the packshot deck");

            // ---- Polly crosses: Polly parks the camera mid-rail; Rick works the dial and the pan. ----
            pan.Restore(0f);
            float park = float.NaN;
            for (float z = 76f; z <= 90f && float.IsNaN(park); z += 0.5f)
            {
                dolly.Restore(new Vector3(camX, camY, z));
                bool all = true;
                for (int k = 1; k <= 5 && all; k++)
                {
                    bool any = false;
                    for (float yaw = -90f; yaw <= 90f && !any; yaw += 5f) { pan.Restore(yaw); any = Frames(rc, k - 1, k); }
                    all &= any;
                }
                if (all) park = z;
            }
            Assert.IsFalse(float.IsNaN(park), "a parking spot exists from which panning frames every step");
            dolly.Restore(new Vector3(camX, camY, park));
            // Rick takes over the clip: the last control moved wins, so turn the dial a little first.
            clip.dial.Set(5f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Put(Polly, 0f, 0f, 75.6f);
            yield return new WaitForSeconds(0.2f);
            for (int k = 0; k <= 5; k++)
            {
                clip.dial.Set(Mathf.Lerp(clip.dialMin, clip.dialMax, Mathf.InverseLerp(clip.minStart, clip.maxStart, ClipStartFor(k))));
                float yawOk = float.NaN;
                for (float yaw = -90f; yaw <= 90f && float.IsNaN(yawOk); yaw += 5f)
                {
                    pan.Restore(yaw);
                    if (k == 0 ? Frames(rc, 0) : Frames(rc, k - 1, k)) yawOk = yaw;
                }
                Assert.IsFalse(float.IsNaN(yawOk), $"a pan frames tiles {k - 1} and {k}");
                yield return SettleTiles(k);
                Assert.IsTrue(Tile(k).Rendered, $"tile {k} exists for Polly");
                if (k > 0) Assert.IsTrue(Tile(k - 1).Rendered, $"tile {k - 1} under Polly still exists");
                float target = TileCenter(k);
                yield return Go(Polly, Vector3.forward, 2f, until: () => Polly.transform.position.z >= target);
                Assert.AreEqual(0f, Feet(Polly), 0.2f, $"Polly stands on tile {k}");
            }
            yield return Go(Polly, Vector3.forward, 2f, jumpAt: 0.05f, until: () => Polly.transform.position.z > 90f);
            yield return Land(Polly);
            Assert.AreEqual(0f, Feet(Polly), 0.2f);
            Assert.Greater(Polly.transform.position.z, 89f, "Polly reaches the packshot deck");
        }
    }
}
