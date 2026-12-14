using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>
    /// TongLin's leash audit (PLAYTEST #11, #15): rooms whose solution puts the artists more than the
    /// 17 m leash apart get a longer one (Room.leash), used only while both artists are in that room.
    /// </summary>
    public class LeashTests
    {
        [TearDown] public void TearDown() => Release();

        static readonly (string scene, string room, float leash)[] Rooms =
        {
            ("2_Rigging", "Tail", 28f),          // Rick at the tail control, Polly on the landing's pin
            ("2_Rigging", "Pounce", 24f),        // Rick at the whip control, Polly on the den's pin
            ("3_Animation", "Relay", 30f),       // one artist on each deck, 18 m of void between
            ("4_Lighting", "ThreePoint", 24f),   // Polly on the key rail, Rick on the rim ledge
            ("4_Lighting", "GoldenHour", 26f),   // Polly sends the sun ahead, Rick aims it from the terrace
            ("5_Rendering", "ClipRange", 22f),   // Polly at the slider, Rick at the far dial
            ("5_Rendering", "Frustum", 28f),     // the camera's operator vs. the walker on the stage
            ("5_Rendering", "Turntable", 24f),   // Polly at the slider, Rick at the far dial
        };

        [UnityTest]
        public IEnumerator RoomsThatSplitTheArtists_HaveALongerLeash()
        {
            foreach (var (scene, room, leash) in Rooms)
            {
                yield return Load(scene);
                var r = Find<Room>("Room_" + room);
                Assert.AreEqual(leash, r.leash, 0.01f, $"{scene} ▸ {room}");
            }
        }

        [UnityTest]
        public IEnumerator EveryOtherRoom_KeepsTheDefaultLeash()
        {
            foreach (var scene in new[] { "0_GettingStarted", "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" })
            {
                yield return Load(scene);
                foreach (var r in Object.FindObjectsByType<Room>(FindObjectsSortMode.None))
                {
                    bool listed = false;
                    foreach (var (s, room, _) in Rooms) listed |= s == scene && "Room_" + room == r.name;
                    if (!listed) Assert.AreEqual(0f, r.leash, $"{scene} ▸ {r.name} uses the default 17 m");
                }
            }
        }
    }
}
