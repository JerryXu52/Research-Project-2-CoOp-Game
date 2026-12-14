using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pipeline
{
    /// <summary>
    /// MEOW-MUNCH treats: one hidden in every room of every department (and one in the practice file),
    /// off the main path: over a void, at the top of a Rick-only jump, on a part mid-pose, behind a
    /// light-only tile. Either artist picks one up by touching it.
    /// - A treat tossed to the kitten keeps it busy: a visiting kitten runs off to eat it, and the next
    ///   visit waits <see cref="KittenBreak"/> seconds longer. So a detour buys peace later.
    /// - Collected treats are saved per department and counted on the chapter list and the end card.
    /// - Treats already found in an earlier run show as faded outlines and can't be picked up again.
    /// Treats are placed at runtime from the table below, so rebuilding the scenes keeps them.
    /// </summary>
    public class Treat : MonoBehaviour
    {
        public const float KittenBreak = 35f;
        public const float PickRadius = 0.95f;

        public int index;
        public string scene;
        public bool Collected { get; private set; }

        static readonly List<Treat> _all = new List<Treat>();
        public static IReadOnlyList<Treat> All => _all;

        /// <summary>Where the treats are, per scene, one per room (room order). Heights are the pickup centre.</summary>
        public static readonly Dictionary<string, Vector3[]> Spots = new Dictionary<string, Vector3[]>
        {
            // Practice: on the high ledge that only Rick can reach.
            ["0_GettingStarted"] = new[] { new Vector3(6.2f, 3.8f, 9.6f) },
            ["1_Modeling"] = new[]
            {
                new Vector3(4.6f, 0.9f, 7f),     // Head: over the void at the far end of the head block's track (ride it)
                new Vector3(-6f, 4.8f, 23f),     // Body: far end of the wall top
                new Vector3(0f, 5.6f, 40f),      // Tail: high over the tail column (extrude it to the top, then jump)
                new Vector3(6f, 3.8f, 63.5f),    // Turnaround: far corner of the rack
            },
            ["2_Rigging"] = new[]
            {
                new Vector3(0f, 3.0f, 7.4f),     // Spine: halfway up the spine while it's half posed
                new Vector3(-3f, 3.3f, 32.8f),   // Leg: over the shin, once the leg is a ramp
                new Vector3(-5f, 3.9f, 53f),     // Tail: on the second island (Polly holds the pin, Rick jumps)
                new Vector3(-6.2f, 3.8f, 98.8f), // Pounce: behind the den's cat
            },
            ["3_Animation"] = new[]
            {
                new Vector3(0f, 1.8f, 9f),       // Two Keys: over the void on the carrier's path (jump while riding)
                new Vector3(4f, 7.5f, 26f),      // Lift and Paw: above the lift at the top of its key (jump off it)
                new Vector3(-2.5f, 7.0f, 48.5f), // Relay: above paw A's track
                new Vector3(4f, 12.4f, 76.5f),   // Cycle: above the hoist at the top of its key
            },
            ["4_Lighting"] = new[]
            {
                new Vector3(0f, 1.7f, 10f),      // Key Light: over the light-only bridge (jump)
                new Vector3(-5.6f, 0.9f, 27.5f), // Exposure: in the corner by the lamp's sensor
                new Vector3(-5.3f, 4.8f, 63f),   // Three-Point: on the rim ledge (light the stair first)
                new Vector3(-6.4f, 0.9f, 88.5f), // Golden Hour: behind the hero cat on the terrace
                new Vector3(-6.75f, 13.9f, 116f), // The Tower: out on the rim, over the shaft
            },
            ["5_Rendering"] = new[]
            {
                new Vector3(0f, 1.7f, 10f),      // Clip Range: over the clipped bridge (jump)
                new Vector3(3f, 1.7f, 37.1f),    // Frustum: over the fifth framed tile (jump)
                new Vector3(-2.5f, 0.9f, 61.2f), // Final Frame: by the star's paws
                new Vector3(0f, 1.7f, 83.5f),    // Turntable: over the fourth tile (jump)
            },
        };

        /// <summary>Spawn treats at all (puzzle tests turn them off so pickups can't change their messages).</summary>
        public static bool Enabled = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _all.Clear(); Enabled = true; }

        static string Key(string scene, int i) => $"{Progress.Prefix}Treat.{scene}.{i}";
        public static bool IsFound(string scene, int i) => PlayerPrefs.GetInt(Key(scene, i), 0) == 1;
        public static int Total(string scene) => Spots.TryGetValue(scene, out var s) ? s.Length : 0;

        public static int Found(string scene)
        {
            int n = 0;
            for (int i = 0; i < Total(scene); i++) if (IsFound(scene, i)) n++;
            return n;
        }

        public static int TotalAll() { int n = 0; foreach (var kv in Spots) n += kv.Value.Length; return n; }
        public static int FoundAll() { int n = 0; foreach (var kv in Spots) n += Found(kv.Key); return n; }

        public static void ResetAll()
        {
            foreach (var kv in Spots)
                for (int i = 0; i < kv.Value.Length; i++) PlayerPrefs.DeleteKey(Key(kv.Key, i));
            PlayerPrefs.Save();
        }

        /// <summary>Places this scene's treats (called by the Stage).</summary>
        public static void SpawnFor(string scene)
        {
            if (!Spots.TryGetValue(scene, out var spots)) return;
            var root = new GameObject("Treats").transform;
            for (int i = 0; i < spots.Length; i++)
            {
                var go = new GameObject($"Treat_{i}");
                go.transform.SetParent(root, false);
                go.transform.position = spots[i];
                var t = go.AddComponent<Treat>();
                t.index = i;
                t.scene = scene;
            }
        }

        // ---------------------------------------------------------------- the treat itself

        Transform _model;
        Vector3 _home;
        float _seed;
        static Material _fish, _fin, _faded;

        void OnEnable() => _all.Add(this);
        void OnDisable() => _all.Remove(this);

        void Start()
        {
            _home = transform.position;
            _seed = index * 1.7f;
            bool found = IsFound(scene, index);
            _model = (BuildToken(transform, found) ?? BuildFish(transform, found)).transform;
            Collected = found;
            if (found) _model.localScale *= 0.8f;
        }

        void Update()
        {
            float t = Time.time + _seed;
            transform.position = _home + Vector3.up * (Collected ? 0f : Mathf.Sin(t * 2.2f) * 0.12f);
            _model.localRotation = Quaternion.Euler(0f, t * (Collected ? 25f : 90f), Mathf.Sin(t * 3f) * 12f);
            if (Collected) return;
            var s = Stage.Current;
            if (s == null) return;
            foreach (var a in s.Avatars)
            {
                // The capsule: anywhere between feet and head counts.
                Vector3 p = a.transform.position;
                float half = a.HalfHeight;
                Vector3 nearest = new Vector3(p.x, Mathf.Clamp(_home.y, p.y - half, p.y + half), p.z);
                if ((nearest - _home).sqrMagnitude <= PickRadius * PickRadius) { Pick(a); return; }
            }
        }

        public void Pick(Avatar by)
        {
            if (Collected) return;
            Collected = true;
            PlayerPrefs.SetInt(Key(scene, index), 1);
            PlayerPrefs.Save();
            Fx.Snap(transform.position);
            Sfx.Play(Sfx.Cue.Unlock, 0.9f);
            int found = Found(scene), total = Total(scene);
            var k = Kitten.Current;
            bool kittenHere = k != null && k.isActiveAndEnabled && Kitten.Enabled;
            if (kittenHere) k.Treat(KittenBreak);
            Stage.Current?.Report($"{by.artist} found a MEOW-MUNCH treat ({found}/{total} here)" +
                                  (kittenHere ? " · tossed to the kitten: it'll leave you alone for a while" : ""));
            Banter.Say(by.artist, by.artist == Artist.Polly ? "Treat! Into the pocket." : "Treat! Ha, mine!", 2.2f);
            Destroy(gameObject, 0.05f);
        }

        /// <summary>The treat model is authored in Blender (Blender/make_treat.py, v0.29).</summary>
        public static GameObject TokenPrefab => _token != null ? _token : (_token = Resources.Load<GameObject>("TreatToken"));
        static GameObject _token;
        static Material _paw, _ink;

        /// <summary>
        /// The Blender token: a golden coin stamped with the MEOW-MUNCH paw on both faces, with an ink
        /// hull like the rest of the set. Null if the model is missing (then the primitive fish stands in).
        /// </summary>
        static GameObject BuildToken(Transform parent, bool faded)
        {
            var prefab = TokenPrefab;
            if (prefab == null) return null;
            Mats();
            var root = Instantiate(prefab, parent, false);
            root.name = "Token";
            root.transform.localScale = Vector3.one * 1.25f;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    bool paw = mats[i] != null && mats[i].name.StartsWith("Paw");
                    mats[i] = faded ? _faded : paw ? _paw : _fish;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (faded) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null) continue;
                var hull = new GameObject("Ink");
                hull.transform.SetParent(r.transform, false);
                hull.transform.localScale = Vector3.one * 1.09f;
                hull.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var hr = hull.AddComponent<MeshRenderer>();
                hr.sharedMaterial = _ink;
                hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        // Fallback: a golden fish-shaped kibble with a coral fin and ink eyes. Gold, not coral: coral means
    // "you can operate this", and the backdrop already has coral fish prints.
        static GameObject BuildFish(Transform parent, bool faded)
        {
            Mats();
            var root = new GameObject("Fish");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * 1.35f;
            Part(PrimitiveType.Sphere, root.transform, Vector3.zero, new Vector3(0.62f, 0.38f, 0.28f), Quaternion.identity, faded ? _faded : _fish);
            Part(PrimitiveType.Cube, root.transform, new Vector3(-0.38f, 0f, 0f), new Vector3(0.22f, 0.22f, 0.06f), Quaternion.Euler(0, 0, 45), faded ? _faded : _fin);
            if (!faded)
            {
                Part(PrimitiveType.Sphere, root.transform, new Vector3(0.18f, 0.06f, 0.13f), Vector3.one * 0.07f, Quaternion.identity, null, Palette.Ink);
                Part(PrimitiveType.Sphere, root.transform, new Vector3(0.18f, 0.06f, -0.13f), Vector3.one * 0.07f, Quaternion.identity, null, Palette.Ink);
            }
            return root;
        }

        static void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, Color? tint = null)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.name = "TreatPart";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sharedMaterial = mat != null ? mat : Make(tint ?? Palette.Ink, 0f);
        }

        static void Mats()
        {
            if (_fish != null) return;
            _fish = Make(Palette.Butter, 0.9f);
            _fin = Make(Palette.Coral, 0.6f);
            _paw = Make(Palette.Plum, 0.15f);
            _ink = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")) { name = "TreatInk" };
            _ink.SetColor("_BaseColor", Palette.Ink);
            _ink.color = Palette.Ink;
            _ink.SetFloat("_Cull", 1f);   // inside-out hull
            _faded = Make(Palette.WithAlpha(Palette.Lavender, 1f), 0f);
        }

        static Material Make(Color c, float glow)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader);
            m.SetColor("_BaseColor", c);
            m.color = c;
            if (glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * glow);
            }
            return m;
        }
    }
}
