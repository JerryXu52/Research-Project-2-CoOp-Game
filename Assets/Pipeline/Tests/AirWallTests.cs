using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>
    /// Air walls: nobody can walk off a platform into the void, or jump off the side of the level,
    /// in any department. For every room this finds floor spots next to an edge that drops into the
    /// void, runs an artist straight at the edge (and, on outer edges, jumps at it), and checks that
    /// nobody fell. Jumps across real gaps are covered by every department's puzzle tests.
    /// </summary>
    public class AirWallTests
    {
        [TearDown] public void TearDown() { Time.timeScale = 1f; Release(); }

        const float Grid = 1.5f;
        const int MaxWalksPerScene = 36, MaxJumpsPerScene = 12;

        [UnityTest] public IEnumerator GettingStarted_NoWayOffTheEdge() => Sweep("0_GettingStarted");
        [UnityTest] public IEnumerator Modeling_NoWayOffTheEdge() => Sweep("1_Modeling");
        [UnityTest] public IEnumerator Rigging_NoWayOffTheEdge() => Sweep("2_Rigging");
        [UnityTest] public IEnumerator Animation_NoWayOffTheEdge() => Sweep("3_Animation");
        [UnityTest] public IEnumerator Lighting_NoWayOffTheEdge() => Sweep("4_Lighting");
        [UnityTest] public IEnumerator Rendering_NoWayOffTheEdge() => Sweep("5_Rendering");

        struct Edge { public Vector3 floor; public Vector3 outward; public bool outer; public Room room; }

        static IEnumerator Sweep(string scene)
        {
            yield return Load(scene);
            var edges = FindEdges();
            Assert.Greater(edges.Count, 4, $"{scene}: found too few edges to test");
            var walks = Spread(edges, MaxWalksPerScene);
            var jumps = Spread(edges.Where(e => e.outer).ToList(), MaxJumpsPerScene);
            Time.timeScale = 2f; // same physics steps, half the wall-clock time

            var failures = new List<string>();
            int i = 0;
            foreach (var e in walks.Select(e => (e, jump: false)).Concat(jumps.Select(e => (e, jump: true))))
            {
                var a = i++ % 2 == 0 ? Polly : Rick;
                var other = a.partner;
                int falls = Falls();
                Vector3 start = e.e.floor - e.e.outward * 1.0f;
                a.Revert(start + Vector3.up * (a.HalfHeight + 0.05f));
                // The partner waits at the room's start, out of the way (no leash for the test).
                other.Revert(e.e.room.SpawnFor(other) + Vector3.up * (other.HalfHeight + 0.05f));
                a.maxSeparation = other.maxSeparation = 999f;
                yield return new WaitForSeconds(0.25f);
                if (!a.Grounded) continue; // not a spot an artist can stand on (a slope, a post…)
                float y0 = Feet(a);
                yield return Go(a, e.e.outward, e.jump ? 1.0f : 0.8f, jumpAt: e.jump ? 0.15f : -1f);
                yield return new WaitForSeconds(0.6f);
                if (Falls() != falls || Feet(a) < y0 - 0.5f)
                    failures.Add($"{a.artist} {(e.jump ? "jumped" : "walked")} off {e.e.room.name} at ({e.e.floor.x:0.0},{e.e.floor.y:0.0},{e.e.floor.z:0.0}) toward ({e.e.outward.x:0},{e.e.outward.z:0})");
            }
            Time.timeScale = 1f;
            Debug.Log($"[AirWallTests] {scene}: {edges.Count} edges, {walks.Count} walks, {jumps.Count} jumps, {failures.Count} fall(s)");
            Assert.IsEmpty(failures, $"{scene}: {failures.Count} way(s) off the edge:\n" + string.Join("\n", failures.Take(12)));
        }

        static int Falls() => Sfx.Played.TryGetValue(Sfx.Cue.Fall, out int n) ? n : 0;

        static List<Edge> Spread(List<Edge> all, int max)
        {
            if (all.Count <= max) return all;
            var list = new List<Edge>();
            for (int k = 0; k < max; k++) list.Add(all[k * all.Count / max]);
            return list;
        }

        static readonly Vector3[] Dirs = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

        /// <summary>Static floor tops with no floor at all (any depth) one step further out.</summary>
        static List<Edge> FindEdges()
        {
            var list = new List<Edge>();
            foreach (var room in Room.All.OrderBy(r => r.order))
            {
                var b = room.Bounds;
                for (float x = b.min.x + Grid * 0.5f; x < b.max.x; x += Grid)
                for (float z = b.min.z + Grid * 0.5f; z < b.max.z; z += Grid)
                {
                    if (!Top(new Vector3(x, b.max.y + 5f, z), b.size.y + 5f, out var hit)) continue;
                    if (hit.point.y < b.min.y + 0.5f || Room.At(hit.point + Vector3.up * 0.5f) != room) continue;
                    if (hit.collider.GetComponentInParent<Motion>() != null) continue; // moving parts move
                    foreach (var d in Dirs)
                    {
                        Vector3 beyond = hit.point + d * Grid;
                        if (Top(beyond + Vector3.up * 4f, 70f, out _)) continue;
                        // Outer edge: nothing a jump could aim for (same rule as the air walls: within
                        // 6.5 m ahead, up to 3 m above, the width of a body).
                        bool outer = true;
                        for (float s = 0.5f; s <= 7f && outer; s += 0.5f)
                            if (Physics.SphereCast(hit.point + d * s + Vector3.up * 4f, 0.35f, Vector3.down, out _, 75f, ~0, QueryTriggerInteraction.Ignore)) outer = false;
                        list.Add(new Edge { floor = hit.point, outward = d, outer = outer, room = room });
                    }
                }
            }
            return list;
        }

        static bool Top(Vector3 from, float length, out RaycastHit hit)
        {
            foreach (var h in Physics.RaycastAll(from, Vector3.down, length, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                if (h.rigidbody != null && h.rigidbody.GetComponent<Avatar>() != null) continue;
                if (h.normal.y < 0.7f) continue;
                hit = h;
                return true;
            }
            hit = default;
            return false;
        }
    }
}
