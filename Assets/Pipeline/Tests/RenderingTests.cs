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
            var clip = Object.FindAnyObjectByType<ClipWindow>();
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
    }
}
