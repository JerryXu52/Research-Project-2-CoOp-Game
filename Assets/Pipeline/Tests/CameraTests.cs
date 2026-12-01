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
    /// The shared viewport camera must always show Polly and Rick at the same time (PLAYTEST #1).
    /// For every department and every room, this samples walkable spots, pairs each with the farthest
    /// spots the leash allows (in 8 directions, including spots in other rooms), places the artists,
    /// snaps the camera and checks that both are fully on screen, clear of the HUD bars and not hidden
    /// behind un-faded geometry.
    /// </summary>
    public class CameraTests
    {
        [TearDown] public void TearDown() => Release();

        const float Grid = 2f;
        const float Leash = 16.9f;      // Avatar.maxSeparation is 17 m (horizontal)
        const float MinX = 0.02f, MaxX = 0.98f;
        const float MinY = 0.06f, MaxY = 0.94f; // keep clear of the top bar and status bar

        [UnityTest] public IEnumerator GettingStarted_BothArtistsAlwaysInView() => Sweep("0_GettingStarted");
        [UnityTest] public IEnumerator Modeling_BothArtistsAlwaysInView() => Sweep("1_Modeling");
        [UnityTest] public IEnumerator Rigging_BothArtistsAlwaysInView() => Sweep("2_Rigging");
        [UnityTest] public IEnumerator Animation_BothArtistsAlwaysInView() => Sweep("3_Animation");
        [UnityTest] public IEnumerator Lighting_BothArtistsAlwaysInView() => Sweep("4_Lighting");
        [UnityTest] public IEnumerator Rendering_BothArtistsAlwaysInView() => Sweep("5_Rendering");

        struct Spot { public Vector3 p; public Room room; }

        static IEnumerator Sweep(string scene)
        {
            yield return Load(scene);
            var cam = Camera.main;
            Assert.IsFalse(cam.orthographic, $"{scene}: camera must be perspective");
            var shot = cam.GetComponent<ShotCamera>();
            Assert.IsNotNull(shot, $"{scene}: no ShotCamera");

            // Freeze the artists so physics can't move them between placement and the check.
            foreach (var a in Level.Avatars) { a.Body.isKinematic = true; a.ScriptMove = Vector2.zero; }

            var spots = WalkableSpots();
            Assert.Greater(spots.Count, 10, $"{scene}: found too few walkable spots");
            var perRoom = Room.All.ToDictionary(r => r, r => 0);

            int pairs = 0;
            var failures = new List<string>();
            foreach (var a in spots)
            {
                foreach (var b in FarthestPartners(a, spots))
                {
                    for (int swap = 0; swap < 2; swap++)
                    {
                        var pp = swap == 0 ? a : b;
                        var rp = swap == 0 ? b : a;
                        Place(Polly, pp.p);
                        Place(Rick, rp.p);
                        shot.SnapNow();
                        pairs++;
                        string why = Problem(cam, shot, Polly) ?? Problem(cam, shot, Rick);
                        if (why != null && failures.Count < 12)
                            failures.Add($"Polly {Fmt(pp)} / Rick {Fmt(rp)}: {why}");
                        else if (why != null) failures.Add("…");
                    }
                }
                perRoom[a.room]++;
            }

            foreach (var kv in perRoom)
                Assert.Greater(kv.Value, 0, $"{scene}: room {kv.Key.name} has no sampled spots");
            Debug.Log($"[CameraTests] {scene}: {spots.Count} spots, {pairs} placements checked, {failures.Count(f => f != "…")} problem(s)");
            Assert.IsEmpty(failures, $"{scene}: artists not both visible in {failures.Count} placement(s):\n" + string.Join("\n", failures.Take(12)));
        }

        static string Fmt(Spot s) => $"{s.room.name}({s.p.x:0},{s.p.y:0.0},{s.p.z:0})";

        static void Place(Avatar a, Vector3 floor)
        {
            var p = floor + Vector3.up * (a.HalfHeight + 0.02f);
            a.Body.position = p;
            a.transform.position = p;
        }

        /// <summary>Tops of solid geometry inside each room, on a grid.</summary>
        static List<Spot> WalkableSpots()
        {
            var list = new List<Spot>();
            foreach (var room in Room.All)
            {
                var b = room.Bounds;
                for (float x = b.min.x + Grid * 0.5f; x < b.max.x; x += Grid)
                for (float z = b.min.z + Grid * 0.5f; z < b.max.z; z += Grid)
                {
                    var from = new Vector3(x, b.max.y + 5f, z);
                    if (!Physics.Raycast(from, Vector3.down, out var hit, b.size.y + 5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.7f || hit.point.y < b.min.y + 0.5f) continue;
                    if (hit.rigidbody != null && hit.rigidbody.GetComponent<Avatar>() != null) continue;
                    if (Room.At(hit.point + Vector3.up * 0.5f) != room) continue;
                    list.Add(new Spot { p = hit.point, room = room });
                }
            }
            return list;
        }

        /// <summary>For each of 8 compass directions, the farthest spot within the leash.</summary>
        static IEnumerable<Spot> FarthestPartners(Spot a, List<Spot> all)
        {
            var best = new Spot?[8];
            var bestD = new float[8];
            foreach (var s in all)
            {
                Vector3 d = s.p - a.p;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist < 0.5f || dist > Leash) continue;
                int dir = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg, 360f) / 45f) % 8;
                if (dist > bestD[dir]) { bestD[dir] = dist; best[dir] = s; }
            }
            foreach (var s in best) if (s.HasValue) yield return s.Value;
        }

        static string Problem(Camera cam, ShotCamera shot, Avatar a)
        {
            Vector3 c = a.transform.position;
            foreach (var p in new[] { c + Vector3.up * a.HalfHeight, c, c - Vector3.up * a.HalfHeight })
            {
                Vector3 v = cam.WorldToViewportPoint(p);
                if (v.z <= cam.nearClipPlane || v.x < MinX || v.x > MaxX || v.y < MinY || v.y > MaxY)
                    return $"{a.artist} off-screen (viewport {v.x:0.00},{v.y:0.00}, cam dist {Vector3.Distance(cam.transform.position, c):0})";
            }
            Vector3 from = cam.transform.position, dir = c - from;
            foreach (var h in Physics.RaycastAll(from, dir.normalized, dir.magnitude - 0.8f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.rigidbody != null && h.rigidbody.GetComponent<Avatar>() != null) continue;
                foreach (var r in h.collider.GetComponentsInChildren<Renderer>())
                    if (r.enabled && r.gameObject.activeInHierarchy && !shot.IsFaded(r))
                        return $"{a.artist} hidden behind {h.collider.name}";
            }
            // Set dressing has no colliders: check its bounds against the same line of sight.
            var ray = new Ray(from, dir.normalized);
            foreach (var r in Decor.Renderers)
            {
                if (r == null || !r.enabled) continue;
                if (r.bounds.IntersectRay(ray, out float t) && t < dir.magnitude - 0.8f && !shot.IsFaded(r))
                    return $"{a.artist} hidden behind decor {r.transform.parent?.name}";
            }
            return null;
        }
    }
}
