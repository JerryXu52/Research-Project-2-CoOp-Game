using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// The MEOW-MUNCH logo as a billboard on the doors the artists can hide (Getting Started's DoorWall,
// Lighting's Door, Rendering's StageDoor; narrow doors take the walls beside them too).
// Idle: the letters hop in a wave, the paw breathes, the little paw prints pop one after another.
// When the door is hidden (Blender's H), a giant cat paw (the cat model's own forearm, cut out by the
// BuildPawMesh editor job into Resources/CatPaw) slams the board: it shatters into falling shards
// and the letters burst off, spreading out over the whole view as they fly at the camera. Unhide the door and the logo pops back.
// Runtime only, follows KitSkin's K toggle. Pieces were cut from the logo by Blender/make_logo_atlas.py.
public static class LevelBillboard
{
    static readonly Dictionary<string, string[]> Doors = new Dictionary<string, string[]>
    {
        { "DoorWall", new string[0] },
        { "Door", new[] { "WallL", "WallR" } },
        { "StageDoor", new[] { "StageWallL", "StageWallR" } },
    };

    [System.Serializable] public class PieceData { public string name, kind; public int ax, ay, aw, ah, lx, ly, lw, lh; }
    [System.Serializable] public class AtlasData { public int logoW, logoH, atlasW, atlasH; public PieceData[] pieces; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Apply();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Apply();

    static void Apply()
    {
        if (Object.FindFirstObjectByType<Pipeline.Stage>() == null) return;
        var tex = Resources.Load<Texture2D>("Billboard/LogoAtlas");
        var json = Resources.Load<TextAsset>("Billboard/LogoPieces");
        if (tex == null || json == null) { Debug.LogWarning("LevelBillboard: logo atlas missing"); return; }
        var data = JsonUtility.FromJson<AtlasData>(json.text);
        bool dark = SceneManager.GetActiveScene().name.Contains("Lighting");
        var mat = new Material(Shader.Find("Sprites/Default")) { name = "LogoBillboard", mainTexture = tex };
        int made = 0;
        foreach (var v in Object.FindObjectsByType<Pipeline.Visibility>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!Doors.TryGetValue(v.name, out var sides) || v.solid == null) continue;
            var r = v.solid.GetComponent<Renderer>();
            if (r == null) continue;
            Bounds b = r.bounds;
            foreach (var n in sides)
            {
                var w = GameObject.Find(n);
                if (w != null && w.TryGetComponent<Renderer>(out var wr)) b.Encapsulate(wr.bounds);
            }
            Build(v, b, data, mat, dark);
            made++;
        }
        if (made > 0) Debug.Log($"LevelBillboard: {made} billboard(s)");
    }

    static void Build(Pipeline.Visibility door, Bounds b, AtlasData data, Material mat, bool dark)
    {
        var cam = Camera.main;
        // the face that looks at the camera: the door's thin axis, on the camera's side
        bool thinZ = b.size.z <= b.size.x;
        Vector3 camFwd = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 normal = thinZ ? new Vector3(0, 0, -Mathf.Sign(camFwd.z)) : new Vector3(-Mathf.Sign(camFwd.x), 0, 0);
        float faceW = thinZ ? b.size.x : b.size.z, faceH = b.size.y;
        float aspect = data.logoW / (float)data.logoH;
        float bw = Mathf.Min(faceW * 0.92f, faceH * 0.8f * aspect), bh = bw / aspect;
        Vector3 center = b.center + Vector3.Scale(normal, b.extents) + normal * 0.04f;

        var root = new GameObject("Billboard_" + door.name);
        root.transform.SetPositionAndRotation(center, Quaternion.LookRotation(-normal, Vector3.up));
        var anim = root.AddComponent<Billboard>();
        anim.door = door;
        anim.boardW = bw;
        anim.tint = dark ? new Color(0.5f, 0.47f, 0.55f) : Color.white;

        PieceData pawData = null;
        foreach (var p in data.pieces)
        {
            if (p.kind == "paw") pawData = p;
            if (p.kind == "board")
            {
                // the board is cut into shards so the paw can smash it
                const int Cols = 7, Rows = 2;
                for (int i = 0; i < Cols; i++)
                for (int j = 0; j < Rows; j++)
                {
                    var sg = new GameObject($"Board_{i}_{j}");
                    sg.transform.SetParent(root.transform, false);
                    sg.AddComponent<MeshFilter>().sharedMesh = Quad(p, data, i / (float)Cols, (i + 1) / (float)Cols, j / (float)Rows, (j + 1) / (float)Rows);
                    var smr = sg.AddComponent<MeshRenderer>();
                    smr.sharedMaterial = mat;
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    Vector3 sl = new Vector3(((i + 0.5f) / Cols - 0.5f) * bw, ((j + 0.5f) / Rows - 0.5f) * bh, 0f);
                    sg.transform.localPosition = sl;
                    sg.transform.localScale = new Vector3(bw / Cols, bh / Rows, 1f);
                    anim.Add(sg.transform, smr, "board", sl);
                }
                continue;
            }
            var go = new GameObject(p.name);
            go.transform.SetParent(root.transform, false);
            var mesh = Quad(p, data);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.sortingOrder = p.kind == "board" ? 0 : 1;
            float cx = (p.lx + p.lw * 0.5f) / data.logoW - 0.5f, cy = 0.5f - (p.ly + p.lh * 0.5f) / data.logoH;
            Vector3 local = new Vector3(cx * bw, cy * bh, p.kind == "board" ? 0f : -0.02f);
            go.transform.localPosition = local;
            go.transform.localScale = new Vector3(p.lw / (float)data.logoW * bw, p.lh / (float)data.logoH * bh, 1f);
            anim.Add(go.transform, mr, p.kind, local);
        }

        var paw3D = Resources.Load<GameObject>("CatPaw/CatPawSlam");
        if (paw3D != null)                                      // the cat model's own forearm + paw (BuildPawMesh)
        {
            var pg = Object.Instantiate(paw3D, root.transform, false);
            pg.name = "SlamPaw3D";
            float len = 0.47f;                                  // the cut-out front leg is ~0.47 m long at cat scale
            var bodyMf = pg.transform.Find("Body")?.GetComponent<MeshFilter>();
            if (bodyMf != null) len = bodyMf.sharedMesh.bounds.size.y;
            float target = bh * 1.8f;                           // a giant's leg: nearly two boards long
            anim.pawSize = target / len;
            anim.pawLen = target;
            anim.pawMeshLen = len;
            pg.transform.localScale = Vector3.one * anim.pawSize;
            LevelDressing.Brighten(pg);                         // same self-light as the cat in the levels
            pg.SetActive(false);
            anim.paw = pg.transform; anim.paw3D = true;
        }
        else if (pawData != null)                               // fallback: the flat paw from the logo
        {
            var pg = new GameObject("SlamPaw");
            pg.transform.SetParent(root.transform, false);
            pg.AddComponent<MeshFilter>().sharedMesh = Quad(pawData, data);
            var pmr = pg.AddComponent<MeshRenderer>();
            pmr.sharedMaterial = mat;
            pmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pmr.sortingOrder = 3;
            pmr.enabled = false;
            float ph = bh * 1.1f;
            pg.transform.localScale = new Vector3(ph * pawData.lw / (float)pawData.lh, ph, 1f);
            anim.paw = pg.transform; anim.pawR = pmr; anim.pawScale = pg.transform.localScale;
        }
        // Join the camera's see-through list (Jerry's Decor), like every other set piece: when the board
        // stands between the camera and Polly or Rick, ShotCamera hides it until they are clear, and the
        // camera tests check it. Only while the board is up (see Billboard.Update): the flying letters must stay visible.
        // The paw is inactive here, so it is not in the list.
        anim.seeThrough = root.AddComponent<Pipeline.Decor>();
    }

    static Mesh Quad(PieceData p, AtlasData d, float s0 = 0f, float s1 = 1f, float t0 = 0f, float t1 = 1f)
    {
        float u0 = (p.ax + p.aw * s0) / d.atlasW, u1 = (p.ax + p.aw * s1) / d.atlasW;
        float vTop = 1f - p.ay / (float)d.atlasH, vBot = 1f - (p.ay + p.ah) / (float)d.atlasH;   // image rows run top-down
        float v0 = Mathf.Lerp(vBot, vTop, t0), v1 = Mathf.Lerp(vBot, vTop, t1);
        var m = new Mesh { name = "Logo_" + p.name };
        m.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
        m.uv = new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.RecalculateBounds();
        return m;
    }

    class Piece
    {
        public Transform t; public MeshRenderer r; public string kind; public Vector3 home, scale;
        public Vector3 from, to, vel; public float spin, delay; public int index;
    }

    class Billboard : MonoBehaviour
    {
        public Pipeline.Visibility door;
        public Color tint = Color.white;
        public Transform paw; public MeshRenderer pawR; public Vector3 pawScale;
        public bool paw3D; public float pawSize, pawLen, pawMeshLen;
        public float boardW;
        public Pipeline.Decor seeThrough;   // registers the board with the camera's fade list while it is up

        // --- camera pull-back while the smash plays (the game camera is only moved for rendering) ---
        Camera _cam; Vector3 _camPos, _savedPos; Quaternion _camRot, _savedRot;
        float _pullT = -1f; bool _moved;

        void OnEnable() { RenderPipelineManager.beginCameraRendering += BeginCam; RenderPipelineManager.endCameraRendering += EndCam; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= BeginCam; RenderPipelineManager.endCameraRendering -= EndCam; }

        float PullWeight()
        {
            if (_pullT < 0f) return 0f;
            if (_pullT < 0.35f) return Mathf.SmoothStep(0, 1, _pullT / 0.35f);          // pull out
            if (_pullT < 1.65f) return 1f;                                                // hold while it plays
            return 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((_pullT - 1.65f) / 0.7f)); // ease back
        }

        void BeginCam(ScriptableRenderContext ctx, Camera c)
        {
            float w = PullWeight();
            if (c != _cam || w <= 0f) return;
            _savedPos = c.transform.position; _savedRot = c.transform.rotation; _moved = true;
            c.transform.SetPositionAndRotation(Vector3.Lerp(_savedPos, _camPos, w), Quaternion.Slerp(_savedRot, _camRot, w));
        }

        void EndCam(ScriptableRenderContext ctx, Camera c)
        {
            if (c != _cam || !_moved) return;
            c.transform.SetPositionAndRotation(_savedPos, _savedRot);
            _moved = false;
        }

        // where the camera should sit to see the whole board with room around it: same angle, backed off
        void PlanPull(Camera cam)
        {
            _cam = cam;
            Vector3 fwd = cam.transform.forward;
            float hfov = Camera.VerticalToHorizontalFieldOfView(cam.fieldOfView, cam.aspect) * Mathf.Deg2Rad;
            float need = boardW * 1.7f * 0.5f / Mathf.Tan(hfov * 0.5f);
            float cur = Vector3.Dot(transform.position - cam.transform.position, fwd);
            float dist = Mathf.Max(cur, need);
            _camRot = cam.transform.rotation;
            _camPos = transform.position - fwd * dist + cam.transform.up * boardW * 0.08f;
            _pullT = 0f;
        }
        Vector3 _shoulder, _dirHit, _dirRaised;           // board-local: the shoulder stays above the frame
        const float Impact = 0.3f;                        // seconds from "hide" to the paw hitting the wall
        readonly List<Piece> _pieces = new List<Piece>();
        MaterialPropertyBlock _mpb;
        enum State { Up, Flying, Gone, Returning }
        State _state = State.Up;
        float _since;
        bool _wasVisible = true, _hitPlayed;
        float _clear = 1f;    // 1 = board shown, 0 = faded out because it hides Polly or Rick

        public void Add(Transform t, MeshRenderer r, string kind, Vector3 home)
        {
            _pieces.Add(new Piece { t = t, r = r, kind = kind, home = home, scale = t.localScale, index = _pieces.Count });
        }

        void Start()
        {
            _mpb = new MaterialPropertyBlock();
            _wasVisible = DoorVisible();
            if (!_wasVisible) { _state = State.Gone; Show(false); }
        }

        bool DoorVisible() => door != null && door.solid != null && door.solid.activeSelf;

        void Show(bool on) { foreach (var p in _pieces) p.r.enabled = on; }

        void SetAlpha(Piece p, float a) => SetAlpha(p.r, a);

        void SetAlpha(Renderer r, float a)
        {
            r.GetPropertyBlock(_mpb);
            var c = tint; c.a = a;
            _mpb.SetColor("_Color", c);
            r.SetPropertyBlock(_mpb);
        }

        void Update()
        {
            if (!KitSkin.Enabled) { Show(false); if (seeThrough != null) seeThrough.enabled = false; return; }
            bool visible = DoorVisible();
            if (visible != _wasVisible)
            {
                _wasVisible = visible;
                if (!visible) StartFlying(); else StartReturn();
            }
            _since += Time.deltaTime;
            if (seeThrough != null) seeThrough.enabled = _state == State.Up;
            // ShotCamera hides just the pieces in the line of sight (shadows-only), which cut a hole in the
            // board. If any piece is hidden, fade the whole board out quickly, and back in once the players are clear.
            bool blocking = false;
            if (_state == State.Up) foreach (var p in _pieces) if (p.r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) { blocking = true; break; }
            _clear = Mathf.MoveTowards(_clear, blocking ? 0f : 1f, Time.deltaTime * 6f);
            if (_pullT >= 0f) { _pullT += Time.deltaTime; if (_pullT > 2.4f) _pullT = -1f; }
            switch (_state)
            {
                case State.Up: Idle(); break;
                case State.Flying: Fly(); break;
                case State.Gone: Show(false); break;
                case State.Returning: Return(); break;
            }
        }

        void Idle()
        {
            float t = Time.time;
            int letter = 0, toe = 0;
            foreach (var p in _pieces)
            {
                p.r.enabled = true;
                SetAlpha(p, _clear);
                Vector3 pos = p.home, s = p.scale;
                switch (p.kind)
                {
                    case "letter":
                    {
                        float hop = Mathf.Max(0f, Mathf.Sin(t * 3.2f - letter * 0.55f));           // a wave of little hops
                        hop *= hop;
                        pos += Vector3.up * hop * p.scale.y * 0.12f;
                        s = Vector3.Scale(s, new Vector3(1f + hop * 0.05f, 1f - hop * 0.04f, 1f));
                        letter++;
                        break;
                    }
                    case "paw":
                        s *= 1f + 0.06f * Mathf.Sin(t * 2.2f);                                        // breathes
                        break;
                    case "dash":
                        pos += Vector3.right * Mathf.Sin(t * 2.6f) * p.scale.x * 0.12f;
                        break;
                    case "toe":
                    {
                        float k = Mathf.Repeat(t - toe * 0.35f, 3.2f);                                // pop, one after another
                        float pop = k < 0.3f ? Mathf.Sin(k / 0.3f * Mathf.PI) : 0f;
                        s *= 1f + pop * 0.35f;
                        pos += Vector3.up * pop * p.scale.y * 0.3f;
                        toe++;
                        break;
                    }
                }
                p.t.localPosition = pos;
                p.t.localScale = s;
                p.t.localRotation = Quaternion.identity;
            }
        }

        void StartFlying()
        {
            _state = State.Flying; _since = 0f; _hitPlayed = false;
            var cam = Camera.main;
            Vector3 keepPos = Vector3.zero; Quaternion keepRot = Quaternion.identity;
            if (cam != null)
            {
                // plan the pull-back, then aim paw and letters as seen from the pulled-back camera
                PlanPull(cam);
                keepPos = cam.transform.position; keepRot = cam.transform.rotation;
                cam.transform.SetPositionAndRotation(_camPos, _camRot);
            }
            if (paw3D && paw != null && cam != null) AimPaw(cam);
            // letters keep their left-to-right order but spread over the whole view (some leave the frame)
            var letters = _pieces.FindAll(p => p.kind == "letter" || p.kind == "paw");
            int order = 0;
            foreach (var p in _pieces)
            {
                p.from = p.t.position;
                p.spin = Random.Range(-600f, 600f);
                if (p.kind == "board")
                {
                    // shards burst out from the hit point, then fall
                    Vector3 away = p.t.position - transform.position;
                    p.vel = -transform.forward * Random.Range(1.5f, 4f) + away.normalized * Random.Range(1f, 3.5f) + Vector3.up * Random.Range(1f, 3f);
                    continue;
                }
                if (cam == null) continue;
                float vx, vy;
                int li = letters.IndexOf(p);
                if (li >= 0) { vx = Mathf.Lerp(-0.2f, 1.2f, li / (float)Mathf.Max(1, letters.Count - 1)) + Random.Range(-0.08f, 0.08f); vy = Random.Range(0.05f, 1.05f); }
                else { vx = Random.Range(-0.15f, 1.15f); vy = Random.Range(0.1f, 1.1f); }
                p.to = cam.ViewportToWorldPoint(new Vector3(vx, vy, Random.Range(4f, 8f)));
                p.delay = Impact + order++ * 0.025f + Random.Range(0f, 0.05f);
            }
            if (cam != null) cam.transform.SetPositionAndRotation(keepPos, keepRot);
        }

        void Fly()
        {
            bool done = true;
            float t = _since;

            // the paw: rushes from the camera side to the wall, squashes on impact, springs back
            if (paw != null && paw3D)
            {
                // fixed shoulder outside the frame: raise (wind-up), swat across, hold, pull back out
                const float Hold = 0.3f, Out = 0.5f;
                bool shown = t < Impact + Hold + Out;
                paw.gameObject.SetActive(shown);
                if (t < Impact)
                {
                    float k = t / Impact;
                    float swing = k < 0.35f ? 0f : (k - 0.35f) / 0.65f; swing *= swing;     // brief wind-up, then whack
                    paw.localPosition = _shoulder + _dirHit * pawSize * pawMeshLen * Mathf.Lerp(-0.35f, 0f, Mathf.Min(1f, k * 2.5f));
                    paw.localRotation = Quaternion.FromToRotation(Vector3.down, Vector3.Slerp(_dirRaised, _dirHit, swing));
                    paw.localScale = Vector3.one * pawSize;
                }
                else
                {
                    float h = t - Impact;
                    float squash = Mathf.Exp(-h * 14f) * Mathf.Cos(h * 40f);                       // squashes on the board, wobbles
                    float back = Mathf.SmoothStep(0, 1, Mathf.Clamp01((h - Hold) / Out));
                    paw.localRotation = Quaternion.FromToRotation(Vector3.down, Vector3.Slerp(_dirHit, _dirRaised, back * 0.4f));
                    paw.localPosition = _shoulder - _dirHit * pawSize * pawMeshLen * 1.05f * back; // slides back out of frame
                    paw.localScale = new Vector3(1f + 0.12f * squash, 1f - 0.08f * squash, 1f + 0.12f * squash) * pawSize;
                }
                if (shown) done = false;
            }
            else if (paw != null)
            {
                Vector3 start = new Vector3(0.6f, 1.6f, -5f), hit = new Vector3(0f, 0f, -0.12f);
                pawR.enabled = t < 0.75f;
                if (t < Impact)
                {
                    float k = t / Impact; k *= k;
                    paw.localPosition = Vector3.Lerp(start, hit, k);
                    paw.localScale = pawScale * Mathf.Lerp(1.5f, 1f, k);
                    paw.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-35f, -10f, k));
                    SetAlpha(pawR, 1f);
                }
                else
                {
                    float k = Mathf.Clamp01((t - Impact) / 0.5f);
                    float squash = Mathf.Exp(-k * 9f) * Mathf.Cos(k * 22f);
                    paw.localPosition = Vector3.Lerp(hit, start * 0.6f, Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.25f) / 0.75f)));
                    paw.localScale = Vector3.Scale(pawScale, new Vector3(1f + 0.25f * squash, 1f - 0.25f * squash, 1f));
                    paw.localRotation = Quaternion.Euler(0, 0, -10f);
                    SetAlpha(pawR, 1f - Mathf.Clamp01((k - 0.4f) / 0.6f));
                }
                if (t < 0.75f) done = false;
            }
            if (!_hitPlayed && t >= Impact) { _hitPlayed = true; try { Pipeline.Sfx.Play(Pipeline.Sfx.Cue.Snap, 0.9f); } catch { } }

            foreach (var p in _pieces)
            {
                if (p.kind == "board")
                {
                    if (t < Impact)                                                                   // shudders as the paw comes in
                    {
                        p.t.localPosition = p.home + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * 0.02f * (t / Impact);
                        SetAlpha(p, 1f);
                        done = false;
                        continue;
                    }
                    float st = t - Impact;
                    if (st < 1.1f) done = false;
                    p.t.position = p.from + p.vel * st + Vector3.down * 9f * st * st;                // burst, then gravity
                    p.t.rotation = transform.rotation * Quaternion.Euler(p.spin * st * 0.3f, p.spin * st * 0.2f, p.spin * st);
                    SetAlpha(p, 1f - Mathf.Clamp01((st - 0.5f) / 0.6f));
                    p.r.enabled = st < 1.1f;
                    continue;
                }
                if (t < p.delay)                                                                     // waits for the hit, trembling
                {
                    p.t.localPosition = p.home + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * 0.03f;
                    done = false;
                    continue;
                }
                float f = Mathf.Clamp01((t - p.delay) / 0.8f);
                if (f < 1f) done = false;
                float e = 1f - (1f - f) * (1f - f);                                                  // fast off the wall, easing at the lens
                p.t.position = Vector3.LerpUnclamped(p.from, p.to, e) + Vector3.up * Mathf.Sin(f * Mathf.PI) * 0.6f;
                p.t.rotation = transform.rotation * Quaternion.Euler(0, 0, p.spin * e);
                p.t.localScale = p.scale * Mathf.Lerp(1f, 1.25f, e);
                SetAlpha(p, f < 0.5f ? 1f : 1f - (f - 0.5f) / 0.5f);
                p.r.enabled = f < 1f;
            }
            if (done) { _state = State.Gone; Show(false); HidePaw(); }
        }

        // A sideways swat: the shoulder sits just outside the left or right edge of the frame (the side away
        // from the board), so the whole forearm and paw sweep across the view. The arm grows until that
        // shoulder is out of view, whatever the camera distance.
        void AimPaw(Camera cam)
        {
            Vector3 tip = transform.TransformPoint(new Vector3(0f, 0.1f, -0.05f));
            var tipVp = cam.WorldToViewportPoint(tip);
            float side = tipVp.x < 0.5f ? 1f : -1f;                                  // come in from the far side
            Vector3 dir = (cam.transform.right * side + cam.transform.up * 0.35f - cam.transform.forward * 0.25f).normalized;
            float len = pawLen * 0.5f;
            for (int i = 0; i < 40; i++)
            {
                var vp = cam.WorldToViewportPoint(tip + dir * len);
                if (vp.z < 0.5f || vp.x < -0.05f || vp.x > 1.05f || vp.y > 1.05f) break;
                len *= 1.1f;
            }
            pawSize = len / pawMeshLen;
            _shoulder = transform.InverseTransformPoint(tip + dir * len);
            _dirHit = transform.InverseTransformDirection(-dir);
            // wound up: the paw raised towards the top of the frame before it comes down
            _dirRaised = transform.InverseTransformDirection((-dir + cam.transform.up * 1.1f).normalized);
        }

        void StartReturn() { _state = State.Returning; _since = 0f; HidePaw(); }

        void HidePaw()
        {
            if (paw3D && paw != null) paw.gameObject.SetActive(false);
            else if (pawR != null) pawR.enabled = false;
        }

        void Return()
        {
            bool done = true;
            foreach (var p in _pieces)
            {
                p.r.enabled = true;
                float f = Mathf.Clamp01((_since - (p.kind == "board" ? 0f : 0.15f + p.index * 0.035f)) / 0.35f);
                if (f < 1f) done = false;
                float pop = f < 1f ? Mathf.Sin(f * Mathf.PI * 0.5f) * (1f + 0.25f * Mathf.Sin(f * Mathf.PI)) : 1f;  // overshoot
                p.t.localPosition = p.home;
                p.t.localRotation = Quaternion.identity;
                p.t.localScale = p.scale * pop;
                SetAlpha(p, Mathf.Clamp01(f * 2f));
            }
            if (done) _state = State.Up;
        }
    }
}
