using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Turns the dark Blender grid under the levels into a flat MEOW-MUNCH poster: a tiled plum pattern
// (stripes, halftone, paw prints, fish bones, sparkles), a plum sky, trails of paw prints that walk
// across now and then, and the cat herself strolling through the background. The cat follows the
// production: the further into the pipeline, the more finished she is and the more often she shows up
//   Getting Started: only paw prints      Modeling: a grey clay blockout, slid across like the Move tool
//   Rigging: see-through with blue bones, posed in jerky holds      Animation: in colour, blocked on 8 fps
//   Lighting: in the dark, only her eyes glow      Rendering: the finished cat, smooth, often, looking at you
// Runtime only: Jerry's scenes and Pipeline code are untouched.
public static class LevelBackdrop
{
    public static bool Enabled = true;

    static Material _poster;
    static (Color baseColor, Color emission) _loud, _calm;
    static bool _calmOn = true;

    /// <summary>Quiet the poster (darker, less glow) so it sits behind the level. Called by LevelMood.</summary>
    public static void SetCalm(bool on)
    {
        _calmOn = on;
        if (_poster == null) return;
        var v = on ? _calm : _loud;
        _poster.SetColor("_BaseColor", v.baseColor);
        _poster.SetColor("_EmissionColor", v.emission);
    }
    public static readonly Color Sky = new Color32(0x2A, 0x1D, 0x3A, 0xFF);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Apply();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Apply();

    public static void Apply()
    {
        var stage = Object.FindFirstObjectByType<Pipeline.Stage>();
        if (!Enabled || stage == null) return;
        bool dark = stage.department == "Lighting";

        var grid = GameObject.Find("ViewportGrid");
        var tex = Resources.Load<Texture2D>("LevelBackdrop");
        if (grid != null && tex != null)
        {
            var r = grid.GetComponent<Renderer>();
            var m = new Material(r.sharedMaterial) { name = "LevelBackdrop (Poster)", hideFlags = HideFlags.DontSave };
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", new Vector2(25, 25));   // the plane is 500 m: one tile every 20 m
            m.SetColor("_BaseColor", dark ? new Color(0.35f, 0.35f, 0.4f) : Color.white);
            // flat print: light it from itself so it reads like a poster, not a lit floor
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", dark ? new Color(0.06f, 0.06f, 0.07f) : new Color(0.55f, 0.55f, 0.55f));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            r.sharedMaterial = m;
            _poster = m;
            _loud = (m.GetColor("_BaseColor"), m.GetColor("_EmissionColor"));
            // calmer print for the new look (LevelMood turns it on with the kit, K switches back):
            // darker and lower glow, so the lit platforms stand in front of it instead of competing
            _calm = dark ? _loud : (new Color(0.62f, 0.58f, 0.68f), new Color(0.26f, 0.24f, 0.3f));
            SetCalm(_calmOn);
        }
        // Blender's red/green axis lines don't belong on a poster
        foreach (var n in new[] { "AxisX", "AxisY" })
        {
            var a = GameObject.Find(n);
            if (a != null && a.transform.position.y < -5f) { var ar = a.GetComponent<Renderer>(); if (ar != null) ar.enabled = false; }
        }
        var cam = Camera.main;
        if (cam != null) cam.backgroundColor = dark ? new Color(0.08f, 0.06f, 0.1f) : Sky;

        if (GameObject.Find("Backdrop FX") != null) return;
        var fx = new GameObject("Backdrop FX");
        var tier = TierFor(stage.department);
        if (tier.pawEvery.y > 0) fx.AddComponent<PawTrails>().every = tier.pawEvery;
        if (tier.look != CatLook.None) fx.AddComponent<BackdropCatSpawner>().tier = tier;
    }

    public enum CatLook { None, Clay, Rig, Blocked, Dark, Final }

    public class Tier
    {
        public CatLook look;
        public Vector2 catEvery;      // seconds between visits (min, max)
        public Vector2 pawEvery;      // seconds between paw trails; y = 0 turns them off
        public float stepFps;         // 0 = smooth; otherwise the pose only updates this many times a second
        public bool legs = true;      // false: she is slid across without walking (Modeling)
        public int stops = 1;         // how many times she stops on the way
        public bool looks = true;     // turns to look at the players when she stops
        public float first = 8f;      // seconds before her first visit
    }

    public static Tier TierFor(string department)
    {
        switch (department)
        {
            case "Modeling":  return new Tier { look = CatLook.Clay,    catEvery = new Vector2(45, 60), pawEvery = new Vector2(7, 11), legs = false, stops = 2, looks = false, first = 12 };
            case "Rigging":   return new Tier { look = CatLook.Rig,     catEvery = new Vector2(35, 45), pawEvery = new Vector2(6, 9),  stepFps = 2.5f, stops = 1, looks = false, first = 10 };
            case "Animation": return new Tier { look = CatLook.Blocked, catEvery = new Vector2(25, 35), pawEvery = new Vector2(5, 8),  stepFps = 8f, stops = 1, first = 9 };
            case "Lighting":  return new Tier { look = CatLook.Dark,    catEvery = new Vector2(30, 40), pawEvery = Vector2.zero,      stops = 1, first = 10 };
            case "Rendering": return new Tier { look = CatLook.Final,   catEvery = new Vector2(12, 20), pawEvery = new Vector2(3, 6),  stops = 2, first = 5 };
            default:          return new Tier { look = CatLook.None,    pawEvery = new Vector2(8, 12) };
        }
    }

    public const float GroundY = -10f;

    // a point on the poster that the camera can see at viewport (u, v), not hidden behind the level
    public static bool VisiblePoint(Camera cam, float u, float v, out Vector3 p)
    {
        p = Vector3.zero;
        var ray = cam.ViewportPointToRay(new Vector3(u, v, 0));
        if (Mathf.Abs(ray.direction.y) < 1e-3f) return false;
        float t = (GroundY - ray.origin.y) / ray.direction.y;
        if (t <= 0) return false;
        p = ray.origin + ray.direction * t;
        return !Physics.Raycast(ray, t - 0.5f, ~0, QueryTriggerInteraction.Ignore);
    }
}

// Trails of paw prints that pop up one step at a time and fade away.
public class PawTrails : MonoBehaviour
{
    class Print { public Transform t; public Renderer r; public float born; }
    readonly List<Print> _prints = new List<Print>();
    readonly Stack<Transform> _pool = new Stack<Transform>();
    Material _mat;
    MaterialPropertyBlock _mpb;
    float _next = 2f;
    public Vector2 every = new Vector2(4, 8);

    static readonly Color[] Colors = { new Color32(0xFF, 0x7A, 0x85, 0xFF), new Color32(0xFF, 0xF0, 0xDC, 0xFF), new Color32(0xB9, 0x9B, 0xE8, 0xFF) };

    void Start()
    {
        _mat = Resources.Load<Material>("PawPrintMat");
        _mpb = new MaterialPropertyBlock();
        if (_mat == null) enabled = false;
    }

    void Update()
    {
        _next -= Time.deltaTime;
        if (_next <= 0)
        {
            _next = Random.Range(every.x, every.y);
            StartCoroutine(Walk());
        }
        for (int i = _prints.Count - 1; i >= 0; i--)
        {
            var p = _prints[i];
            float age = Time.time - p.born;
            float a = age < 0.15f ? age / 0.15f : age < 2.6f ? 1f : 1f - (age - 2.6f) / 1.2f;
            float pop = age < 0.15f ? Mathf.Lerp(0.6f, 1.08f, age / 0.15f) : age < 0.3f ? Mathf.Lerp(1.08f, 1f, (age - 0.15f) / 0.15f) : 1f;
            if (a <= 0) { p.t.gameObject.SetActive(false); _pool.Push(p.t); _prints.RemoveAt(i); continue; }
            p.r.GetPropertyBlock(_mpb);
            var c = _mpb.GetColor("_BaseColor"); c.a = a * 0.9f;
            _mpb.SetColor("_BaseColor", c);
            p.r.SetPropertyBlock(_mpb);
            p.t.localScale = Vector3.one * 1.1f * pop;
        }
    }

    System.Collections.IEnumerator Walk()
    {
        var cam = Camera.main;
        if (cam == null) yield break;
        Vector3 start = Vector3.zero; bool ok = false;
        for (int tries = 0; tries < 12 && !ok; tries++)
            ok = LevelBackdrop.VisiblePoint(cam, Random.Range(0.08f, 0.92f), Random.Range(0.1f, 0.85f), out start);
        if (!ok) yield break;
        float heading = Random.Range(0f, 360f);
        Color col = Colors[Random.Range(0, Colors.Length)];
        int steps = Random.Range(10, 16);
        Vector3 pos = start;
        for (int i = 0; i < steps; i++)
        {
            heading += Random.Range(-10f, 10f);
            var fwd = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            var side = Vector3.Cross(Vector3.up, fwd);
            pos += fwd * 1.1f;
            Spawn(pos + side * (i % 2 == 0 ? 0.42f : -0.42f), heading, col);
            yield return new WaitForSeconds(0.32f);
        }
    }

    void Spawn(Vector3 at, float heading, Color col)
    {
        Transform t;
        if (_pool.Count > 0) t = _pool.Pop();
        else
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "PawPrint";
            q.transform.SetParent(transform, false);
            var qr = q.GetComponent<MeshRenderer>();
            qr.sharedMaterial = _mat;
            qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            qr.receiveShadows = false;
            t = q.transform;
        }
        t.gameObject.SetActive(true);
        t.position = at + Vector3.up * 0.03f;
        // quad faces -Z; lay it flat facing up, toes pointing along the heading
        t.rotation = Quaternion.Euler(90, heading, 0);
        var r = t.GetComponent<Renderer>();
        col.a = 0;
        r.GetPropertyBlock(_mpb); _mpb.SetColor("_BaseColor", col); r.SetPropertyBlock(_mpb);
        _prints.Add(new Print { t = t, r = r, born = Time.time });
    }
}

// Every so often the cat strolls through the background, looking as finished as the department allows.
public class BackdropCatSpawner : MonoBehaviour
{
    public LevelBackdrop.Tier tier;
    float _next = -1f;
    GameObject _cat;

    void Update()
    {
        if (_cat != null || tier == null) return;
        if (_next < 0) _next = tier.first;
        _next -= Time.deltaTime;
        if (_next > 0) return;
        _next = Random.Range(tier.catEvery.x, tier.catEvery.y);
        var cam = Camera.main;
        var prefab = Resources.Load<GameObject>("CatModel");
        if (cam == null || prefab == null) return;
        // walk up or down the screen along the strip of poster that the level doesn't hide
        float bestU = -1; int bestN = -1;
        for (float u = 0.1f; u <= 0.9f; u += 0.04f)
        {
            int n = 0;
            for (float v = 0.1f; v <= 0.9f; v += 0.1f) if (LevelBackdrop.VisiblePoint(cam, u, v, out _)) n++;
            if (n > bestN || (n == bestN && Random.value < 0.4f)) { bestN = n; bestU = u; }
        }
        if (bestN < 4) { _next = 4f; return; }
        Vector3 a = OnGround(cam.ViewportPointToRay(new Vector3(bestU, -0.25f, 0)));
        Vector3 b = OnGround(cam.ViewportPointToRay(new Vector3(bestU, 1.2f, 0)));
        Vector3 mid = OnGround(cam.ViewportPointToRay(new Vector3(bestU, 0.5f, 0)));
        if (Random.value < 0.5f) { var t = a; a = b; b = t; }
        _cat = Instantiate(prefab, a, Quaternion.LookRotation(b - a, Vector3.up));
        _cat.name = "Backdrop Cat";
        _cat.transform.localScale = Vector3.one * 5.5f;
        Dress(_cat, tier.look);
        var w = _cat.AddComponent<CatStroll>();
        w.from = a; w.to = b; w.tier = tier;
        w.firstStop = Vector3.Distance(a, mid) / Mathf.Max(1f, Vector3.Distance(a, b));
    }

    static void Dress(GameObject cat, LevelBackdrop.CatLook look)
    {
        switch (look)
        {
            case LevelBackdrop.CatLook.Clay:
                CatSkin.MakeClay(cat);
                LevelDressing.Brighten(cat);
                break;
            case LevelBackdrop.CatLook.Rig:
                CatSkin.MakeClay(cat);
                SeeThrough(cat);
                cat.AddComponent<BoneOverlay>();
                break;
            case LevelBackdrop.CatLook.Dark:
                // a dark shape in the dark set; only the eyes catch the light
                foreach (var r in cat.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "Iris")
                    {
                        var mpb = new MaterialPropertyBlock();
                        r.GetPropertyBlock(mpb);
                        mpb.SetColor("_EmissionColor", new Color(1f, 0.62f, 0.12f) * 2.2f);
                        r.SetPropertyBlock(mpb);
                    }
                break;
            default:
                LevelDressing.Brighten(cat);
                break;
        }
    }

    // rigging: a see-through body so the skeleton inside shows
    static Material _glass;
    static void SeeThrough(GameObject cat)
    {
        if (_glass == null)
        {
            var src = Resources.Load<Material>("PawPrintMat");
            if (src == null) return;
            _glass = new Material(src) { name = "CatGlass", hideFlags = HideFlags.DontSave };
            _glass.SetTexture("_BaseMap", null);
            _glass.SetColor("_BaseColor", new Color(0.78f, 0.84f, 0.95f, 0.28f));
        }
        foreach (var r in cat.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name == "Outline") { r.enabled = false; continue; }
            if (!r.enabled) continue;
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) ms[i] = _glass;
            r.sharedMaterials = ms;
        }
    }

    static Vector3 OnGround(Ray r)
    {
        float t = Mathf.Abs(r.direction.y) < 1e-3f ? 60f : Mathf.Min(120f, (LevelBackdrop.GroundY - r.origin.y) / r.direction.y);
        if (t < 0) t = 60f;
        var p = r.origin + r.direction * t; p.y = LevelBackdrop.GroundY; return p;
    }
}

// Blue bones and joint balls drawn over the cat's skeleton (the Rigging look).
public class BoneOverlay : MonoBehaviour
{
    static readonly string[][] Chains =
    {
        new[] { "Hips", "Spine", "Chest", "Neck", "Head" },
        new[] { "Chest", "ShoulderL", "ElbowL", "WristL" }, new[] { "Chest", "ShoulderR", "ElbowR", "WristR" },
        new[] { "Hips", "ThighL", "KneeL", "HockL", "FootL" }, new[] { "Hips", "ThighR", "KneeR", "HockR", "FootR" },
        new[] { "Hips", "Tail1", "Tail2", "Tail3", "Tail4", "Tail5", "Tail6" },
        new[] { "Head", "EarL" }, new[] { "Head", "EarR" },
    };
    readonly List<(LineRenderer line, Transform[] pts)> _lines = new List<(LineRenderer, Transform[])>();
    readonly List<(Transform ball, Transform joint)> _balls = new List<(Transform, Transform)>();

    void Start()
    {
        var bones = new Dictionary<string, Transform>();
        foreach (var t in GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
        var lineMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { hideFlags = HideFlags.DontSave };
        lineMat.SetColor("_BaseColor", new Color32(0x9F, 0xB7, 0xD6, 0xFF));
        var ballMat = new Material(lineMat) { hideFlags = HideFlags.DontSave };
        ballMat.SetColor("_BaseColor", new Color32(0x5C, 0x9C, 0xE6, 0xFF));
        float s = transform.localScale.x;
        var seen = new HashSet<Transform>();
        foreach (var chain in Chains)
        {
            var pts = new List<Transform>();
            foreach (var n in chain) if (bones.TryGetValue(n, out var t)) pts.Add(t);
            if (pts.Count < 2) continue;
            var go = new GameObject("Bones");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = lineMat; lr.positionCount = pts.Count;
            lr.startWidth = 0.022f * s; lr.endWidth = 0.014f * s;
            lr.numCapVertices = 3; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _lines.Add((lr, pts.ToArray()));
            foreach (var p in pts)
            {
                if (!seen.Add(p)) continue;
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(ball.GetComponent<Collider>());
                ball.name = "Joint";
                ball.transform.SetParent(transform, false);
                ball.transform.localScale = Vector3.one * 0.035f;
                var br = ball.GetComponent<Renderer>(); br.sharedMaterial = ballMat; br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _balls.Add((ball.transform, p));
            }
        }
    }

    void LateUpdate()
    {
        foreach (var (line, pts) in _lines) for (int i = 0; i < pts.Length; i++) line.SetPosition(i, pts[i].position);
        foreach (var (ball, joint) in _balls) ball.position = joint.position;
    }
}

// A procedural walk on the cat's skeleton: diagonal legs move together, the body bobs, the tail sways.
// The tier decides how finished it looks: slid without walking, posed in jerky holds, blocked on a
// low frame rate, or fully smooth.
public class CatStroll : MonoBehaviour
{
    public Vector3 from, to;
    public LevelBackdrop.Tier tier;
    public float firstStop = 0.5f;
    public float speed = 1.6f;          // m/s at scale 5.5
    public float strideLocal = 0.34f;   // model units per gait cycle

    readonly Dictionary<string, Transform> _b = new Dictionary<string, Transform>();
    readonly Dictionary<Transform, Quaternion> _rest = new Dictionary<Transform, Quaternion>();
    readonly List<float> _stops = new List<float>();
    Vector3 _hipsRest;
    float _phase, _travel, _pause, _walkW = 1f, _look, _hold, _t;
    bool _paused;

    void Start()
    {
        foreach (var t in GetComponentsInChildren<Transform>(true)) { _b[t.name] = t; _rest[t] = t.localRotation; }
        if (_b.TryGetValue("Hips", out var h)) _hipsRest = h.localPosition;
        int n = tier != null ? tier.stops : 1;
        if (n >= 1) _stops.Add(Mathf.Clamp(firstStop, 0.25f, 0.75f));
        for (int i = 1; i < n; i++) _stops.Add(Mathf.Clamp01(_stops[0] + (i % 2 == 1 ? -0.2f : 0.2f) * ((i + 1) / 2)));
        _stops.Sort();
        if (tier != null && !tier.legs) speed = 3.2f;
    }

    Transform B(string n) => _b.TryGetValue(n, out var t) ? t : null;
    void Rot(string n, Vector3 e) { var t = B(n); if (t != null) t.localRotation = _rest[t] * Quaternion.Euler(e); }

    void Update()
    {
        float dt = Time.deltaTime, len = Vector3.Distance(from, to);
        if (!_paused && _stops.Count > 0 && _travel / len >= _stops[0]) { _stops.RemoveAt(0); _paused = true; _pause = Random.Range(2.5f, 4f); }
        if (_paused) { _pause -= dt; if (_pause <= 0) _paused = false; }

        bool legs = tier == null || tier.legs;
        bool looks = tier == null || tier.looks;
        // the Modeling blockout is "dragged": it eases in and out between stops like a Move operation
        _walkW = Mathf.MoveTowards(_walkW, _paused ? 0f : 1f, dt * (legs ? 2.5f : 1.2f));
        _look = Mathf.MoveTowards(_look, _paused && looks ? 1f : 0f, dt * 1.5f);
        float v = speed * (legs ? _walkW : Mathf.SmoothStep(0, 1, _walkW));
        _travel += v * dt;
        _phase += v * dt / (strideLocal * transform.localScale.x) * Mathf.PI * 2f;
        _t += dt;
        if (_travel >= len) { Destroy(gameObject); return; }

        // stepped tiers only update the pose (and position) a few times a second
        if (tier != null && tier.stepFps > 0)
        {
            _hold -= dt;
            if (_hold > 0) return;
            _hold = 1f / tier.stepFps;
        }
        transform.position = Vector3.Lerp(from, to, Mathf.Clamp01(_travel / len));
        if (legs) Pose(_walkW);
        else Rot("Tail1", new Vector3(0, 0, 0));

        // when she stops she lifts her head and turns to look at the players
        var cam = Camera.main;
        float yaw = 0;
        if (cam != null)
        {
            var toCam = transform.InverseTransformDirection(cam.transform.position - transform.position);
            yaw = Mathf.Clamp(Mathf.Atan2(toCam.x, toCam.z) * Mathf.Rad2Deg, -55f, 55f);
        }
        float w = legs ? _walkW : 0f;
        Rot("Neck", new Vector3(-14f * _look + 2f * Mathf.Sin(_phase * 2f) * w, yaw * 0.4f * _look, 0));
        Rot("Head", new Vector3(-12f * _look, yaw * 0.5f * _look, 6f * _look * Mathf.Sin(_t * 0.8f)));
        Rot("EarL", new Vector3(_look * 8f * Mathf.Max(0, Mathf.Sin(_t * 3.1f)), 0, 0));
        Rot("EarR", new Vector3(_look * 8f * Mathf.Max(0, Mathf.Sin(_t * 2.7f + 1f)), 0, 0));
        if (legs)
            for (int i = 1; i <= 6; i++)
            {
                float sway = (_paused ? 14f : 7f) * Mathf.Sin(_t * (_paused ? 2.2f : 1.6f) - i * 0.55f);
                Rot("Tail" + i, new Vector3(0, 0, sway));
            }
    }

    void Pose(float w)
    {
        foreach (var side in new[] { "L", "R" })
        {
            float off = side == "L" ? 0f : Mathf.PI;
            float pf = _phase + off, ph = _phase + off + Mathf.PI;      // diagonal pairs
            float liftF = Mathf.Max(0, Mathf.Cos(pf)), liftH = Mathf.Max(0, Mathf.Cos(ph));
            Rot("Shoulder" + side, new Vector3(-24f * Mathf.Sin(pf) * w, 0, 0));
            Rot("Elbow" + side, new Vector3(40f * liftF * w, 0, 0));
            Rot("Wrist" + side, new Vector3(-28f * liftF * w, 0, 0));
            Rot("Thigh" + side, new Vector3(-22f * Mathf.Sin(ph) * w, 0, 0));
            Rot("Knee" + side, new Vector3(-18f * liftH * w, 0, 0));
            Rot("Hock" + side, new Vector3(30f * liftH * w, 0, 0));
            Rot("Foot" + side, new Vector3(-12f * liftH * w, 0, 0));
        }
        var hips = B("Hips");
        if (hips != null) hips.localPosition = _hipsRest + Vector3.up * (0.006f * Mathf.Cos(_phase * 2f) * w);
        Rot("Spine", new Vector3(0, 3f * Mathf.Sin(_phase) * w, 0));
        Rot("Chest", new Vector3(0, -2f * Mathf.Sin(_phase) * w, 0));
    }
}
