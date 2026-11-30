using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>The shared viewport camera (see also PLAYTEST #1 in RiggingTests).</summary>
    public class CameraTests
    {
        [TearDown] public void TearDown() => Release();

        static readonly string[] Scenes = { "0_GettingStarted", "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" };

        /// <summary>Zoom-to-fit only works in perspective; an orthographic camera froze the view (PLAYTEST #1).</summary>
        [UnityTest]
        public IEnumerator EveryDepartmentUsesAPerspectiveCameraThatFitsBothArtists()
        {
            foreach (var scene in Scenes)
            {
                yield return Load(scene);
                var cam = Camera.main;
                Assert.IsFalse(cam.orthographic, $"{scene}: camera must be perspective");
                Assert.IsNotNull(cam.GetComponent<ShotCamera>(), $"{scene}: no ShotCamera");
                yield return new WaitForSeconds(1f);
                foreach (var a in Level.Avatars)
                {
                    Vector3 v = cam.WorldToViewportPoint(a.transform.position);
                    Assert.IsTrue(v.z > 0 && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f,
                                  $"{scene}: {a.artist} starts off-screen (viewport {v})");
                }
            }
        }
    }
}
