using System.Reflection;
using Pipeline;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// New look for the title screen (Elle). Jerry's TitleScreen keeps all of its menu logic — Continue,
/// New game, Chapters, Settings, Quit, Shift+U — it is only switched off and driven from here, so
/// Pipeline code is untouched. On top: a small 3D set (a floating tile island with Polly and Rick
/// idling, cat beds, toys and the departments' props drifting behind, the poster as the sky), the
/// MEOW-MUNCH logo whose letters drop in and hop, and Jerry's menu card moved to the right.
/// K switches back to Jerry's original screen.
/// </summary>
public class LevelTitle : MonoBehaviour
{
    // ------------------------------------------------------------------ hook
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
#if UNITY_EDITOR
        string flag = System.IO.Path.Combine(Application.dataPath, "..", "UserSettings", "ClaudeBridge", "title_preview");
        if (System.IO.File.Exists(flag))
        {
            bool before = System.IO.File.ReadAllText(flag).Contains("before");
            System.IO.File.Delete(flag);
            new GameObject("TitleCapture").AddComponent<Capture>().before = before;
        }
#endif
    }

#if UNITY_EDITOR
    class Capture : MonoBehaviour
    {
        public bool before;   // shoot Jerry's original screen instead
        System.Collections.IEnumerator Start()
        {
            if (before) { yield return null; var lt = Object.FindFirstObjectByType<LevelTitle>(); if (lt != null) lt.Switch(false); }
            UnityEditor.EditorApplication.ExecuteMenuItem("Window/General/Game");
            string dir = System.IO.Path.Combine(Application.dataPath, "..", "UserSettings", "ClaudeBridge", "outbox");
            float[] at = { 0.6f, 1.2f, 3.5f, 6f };
            yield return new WaitForSecondsRealtime(0.5f);
            float t0 = Time.realtimeSinceStartup;
            for (int k = 0; k < at.Length; k++)
            {
                while (Time.realtimeSinceStartup - t0 < at[k]) yield return null;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"title_{k}.png"));
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.5f);
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
#endif

    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        var ts = Object.FindFirstObjectByType<TitleScreen>();
        if (ts == null || ts.GetComponent<LevelTitle>() != null) return;
        ts.gameObject.AddComponent<LevelTitle>();
    }

    static readonly BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    TitleScreen _jerry;
    MenuUi _menu;
    MethodInfo _jerryUpdate;
    bool _started, _on = true;
    float _t;

    GameObject _set;
    Transform _polly, _rick;
    Camera _cam;
    Vector3 _camPos, _camLook;
    CameraClearFlags _oldClear; Color _oldBg; float _oldFov;
    bool _cheered;

    MethodInfo _jerryStart;
    bool _hooked;

    // Jerry's TitleScreen has no public API for this, so its private _menu field and its Start / Update
    // methods are reached by name. If he renames any of them, this must not break the title quietly:
    // check all three up front, say clearly what is missing, and fall back to his original screen.
    void Awake()
    {
        _jerry = GetComponent<TitleScreen>();
        var menuField = typeof(TitleScreen).GetField("_menu", Any);
        _jerryStart = typeof(TitleScreen).GetMethod("Start", Any, null, System.Type.EmptyTypes, null);
        _jerryUpdate = typeof(TitleScreen).GetMethod("Update", Any, null, System.Type.EmptyTypes, null);
        _menu = menuField?.GetValue(_jerry) as MenuUi;
        if (_menu == null || _jerryStart == null || _jerryUpdate == null)
        {
            Debug.LogError("LevelTitle: TitleScreen no longer has " +
                (_menu == null ? "a MenuUi field '_menu' " : "") + (_jerryStart == null ? "a Start() " : "") + (_jerryUpdate == null ? "an Update() " : "") +
                "- showing Jerry's original title screen instead. Update the names in LevelTitle.Awake.");
            _jerry.enabled = true;   // his own Start / Update / OnGUI run as normal
            Destroy(this);
            return;
        }
        _hooked = true;
        _jerry.enabled = false;   // its Start/Update are called from here; its OnGUI stays off while ours is on
        LoadLogo();
    }

    void Start()
    {
        if (!_hooked) return;
        _jerryStart.Invoke(_jerry, null);
        _started = true;
        BuildSet();
        Switch(_on);
    }

    void Update()
    {
        if (!_hooked) return;
        _t += Time.unscaledDeltaTime;
        if (_on) _jerryUpdate?.Invoke(_jerry, null);
        var kb = Keyboard.current;
        if (kb != null && kb.kKey.wasPressedThisFrame && !Transition.Busy) Switch(!_on);

        if (_on && _cam != null)
        {
            // slow drift so the set feels alive
            var p = _camPos + new Vector3(Mathf.Sin(_t * 0.23f) * 0.3f, Mathf.Sin(_t * 0.31f) * 0.1f, 0f);
            _cam.transform.position = p;
            _cam.transform.rotation = Quaternion.LookRotation(_camLook - p);
        }
        foreach (var f in _floaters) f.Tick(_t);
        // Polly and Rick cheer when a level is picked
        if (_on && !_cheered && Transition.Busy && _polly != null && _rick != null)
        {
            _cheered = true;
            _polly.GetComponent<PollyAnimator>()?.Celebrate(1.2f, _rick);
            _rick.GetComponent<RickAnimator>()?.Celebrate(1.2f, _polly);
        }
    }

    void Switch(bool on)
    {
        _on = on;
        _jerry.enabled = !on;
        if (_set != null) _set.SetActive(on);
        if (_cam != null)
        {
            if (on) { _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = Sky; _cam.fieldOfView = 30f; }
            else { _cam.clearFlags = _oldClear; _cam.backgroundColor = _oldBg; _cam.fieldOfView = _oldFov; }
        }
    }

    // ------------------------------------------------------------------ 3D set
    static readonly Color Sky = new Color32(0x4A, 0x35, 0x60, 255);
    Material _ink;
    readonly System.Collections.Generic.List<Floater> _floaters = new System.Collections.Generic.List<Floater>();

    class Floater
    {
        public Transform t; public Vector3 basePos; public float bob, spin, phase, tilt;
        public void Tick(float time)
        {
            if (t == null) return;
            t.position = basePos + Vector3.up * Mathf.Sin(time * 1.1f + phase) * bob;
            t.rotation = Quaternion.Euler(Mathf.Sin(time * 0.7f + phase) * tilt, time * spin + phase * 57f, Mathf.Cos(time * 0.6f + phase) * tilt);
        }
    }

    Material KitMat(string dept)
    {
        var tex = Resources.Load<Texture2D>("Textures/Kit_" + dept);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Title_" + dept };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.1f);
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", tex);
        m.SetColor("_EmissionColor", Color.white * 0.14f);
        return m;
    }

    // a kit piece placed by the centre of its base
    GameObject Put(string res, Material mat, Vector3 pos, float yaw, float scale, Transform parent)
    {
        var src = Resources.Load<GameObject>(res);
        var mf = src != null ? src.GetComponentInChildren<MeshFilter>() : null;
        if (mf == null) { Debug.LogWarning("LevelTitle: missing " + res); return null; }
        var mesh = mf.sharedMesh;
        var holder = new GameObject(res).transform;
        holder.SetParent(parent, false);
        holder.position = pos;
        holder.rotation = Quaternion.Euler(0, yaw, 0);
        var go = new GameObject("Mesh");
        go.transform.SetParent(holder, false);
        var b = mesh.bounds;
        go.transform.localScale = Vector3.one * scale;
        go.transform.localPosition = -new Vector3(b.center.x, b.min.y, b.center.z) * scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        Ink(go, mesh, scale);
        return holder.gameObject;
    }

    void Ink(GameObject go, Mesh mesh, float scale)
    {
        var hull = new GameObject("Ink");
        hull.transform.SetParent(go.transform, false);
        hull.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = hull.AddComponent<MeshRenderer>();
        r.sharedMaterial = _ink;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        Vector3 ws = mesh.bounds.size * scale;
        Vector3 s = new Vector3(Grow(ws.x), Grow(ws.y), Grow(ws.z));
        hull.transform.localScale = s;
        Vector3 c = mesh.bounds.center;
        hull.transform.localPosition = c - Vector3.Scale(s, c);
    }

    static float Grow(float size) => Mathf.Abs(size) < 0.25f ? 1f : 1f + 2f * 0.035f / Mathf.Abs(size);

    void Float(GameObject go, float bob, float spin, float tilt)
    {
        if (go == null) return;
        _floaters.Add(new Floater { t = go.transform, basePos = go.transform.position, bob = bob, spin = spin, tilt = tilt, phase = Random.Range(0f, 6.28f) });
    }

    void BuildSet()
    {
        Random.InitState(7);
        _set = new GameObject("TitleSet");
        var root = _set.transform;
        _ink = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "TitleInk" };
        _ink.SetColor("_BaseColor", new Color32(0x21, 0x16, 0x2E, 255));
        _ink.SetFloat("_Cull", 1f);
        var home = KitMat("GettingStarted");

        // island: 3 x 2 floor tiles on a slab
        const float S = 0.6f;
        var tile = Resources.Load<GameObject>("Kit_Floor_2x2");
        float th = 0.1f;
        if (tile != null) th = tile.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size.y * S;
        for (int x = -1; x <= 1; x++)
            for (int z = 0; z <= 1; z++)
                Put("Kit_Floor_2x2", home, new Vector3(x * 2f * S, -th, (z * 2f - 1f) * S), 0, 0.97f * S, root);
        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(slab.GetComponent<Collider>());
        slab.name = "Slab";
        slab.transform.SetParent(root, false);
        Vector3 ss = new Vector3(6.1f * S, 0.75f, 4.1f * S);
        slab.transform.localScale = ss;
        slab.transform.position = new Vector3(0, -th - ss.y * 0.5f + 0.01f, 0);
        var side = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "TitleSlab" };
        side.SetColor("_BaseColor", new Color32(0x9A, 0x86, 0xC4, 255));
        side.SetFloat("_Smoothness", 0.1f);
        slab.GetComponent<Renderer>().sharedMaterial = side;
        Ink(slab, slab.GetComponent<MeshFilter>().sharedMesh, 1f);
        var hullOf = slab.transform.Find("Ink");
        if (hullOf != null) hullOf.localScale = new Vector3(1f + 0.05f / ss.x, 1f + 0.05f / ss.y, 1f + 0.05f / ss.z);

        // toys on the island
        Put("Deco_ScratchPost", home, new Vector3(-1.5f, 0, 0.75f), 20, 0.85f, root);
        Put("Deco_Yarn", home, new Vector3(1.2f, 0, -0.55f), 0, 0.8f, root);
        Put("Deco_FishToy", home, new Vector3(-1.3f, 0, -0.8f), 35, 0.8f, root);
        Put("Deco_Cushion", home, new Vector3(1.4f, 0, 0.75f), -15, 0.8f, root);
        Put("Deco_PawRug", home, new Vector3(0, 0, 0.05f), 0, 1f, root);
        Put("Deco_Mouse", home, new Vector3(0.85f, 0, -0.85f), -140, 0.8f, root);
        Put("Kit_FoodBag", home, new Vector3(-1.6f, 0, -0.15f), 25, 0.4f, root);

        // cat beds drifting around and behind the island
        Float(Put("Kit_CatBed_Donut", KitMat("Animation"), new Vector3(-5.2f, -1.4f, 3f), 0, 1.1f, root), 0.14f, 8f, 4f);
        Float(Put("Deco_Yarn", KitMat("Rigging"), new Vector3(-4.3f, 0.2f, 2.2f), 0, 0.9f, root), 0.2f, 20f, 15f);
        Float(Put("Kit_CatBed_Pillow", KitMat("Lighting"), new Vector3(7.4f, -0.2f, 3.5f), 0, 1.1f, root), 0.16f, -6f, 6f);
        Float(Put("Deco_FishToy", KitMat("Modeling"), new Vector3(7.0f, -2.2f, 2.5f), 0, 1.1f, root), 0.22f, 25f, 20f);
        Float(Put("Kit_FoodBag", KitMat("Animation"), new Vector3(7.9f, 1.9f, 4f), 0, 0.55f, root), 0.18f, 18f, 14f);
        Float(Put("Kit_CatBed_Basket", KitMat("Modeling"), new Vector3(4.6f, 1.6f, 6.5f), 0, 0.95f, root), 0.16f, -6f, 5f);
        Float(Put("Kit_CatBed_Basket", KitMat("Rigging"), new Vector3(-6.2f, 2.0f, 7.5f), 0, 1f, root), 0.15f, 5f, 6f);
        Float(Put("Kit_CatBed_Box", KitMat("Lighting"), new Vector3(2.9f, -0.6f, 3f), 0, 0.85f, root), 0.12f, -4f, 3f);
        Float(Put("Kit_CatBed", KitMat("Rendering"), new Vector3(-1.2f, -1.6f, 4f), 0, 1f, root), 0.15f, 7f, 5f);

        // the departments' props drifting far behind
        var props = new (string res, string dept, Vector3 at)[]
        {
            ("Prop_Gizmo", "Modeling", new Vector3(-8.5f, 2.2f, 14f)),
            ("Prop_Bone", "Rigging", new Vector3(-5.5f, 5.2f, 16f)),
            ("Prop_Keyframe", "Animation", new Vector3(6.5f, 6.2f, 16f)),
            ("Prop_PointLamp", "Lighting", new Vector3(11f, 1.5f, 15f)),
            ("Prop_FilmReel", "Rendering", new Vector3(-9f, -2.8f, 13f)),
            ("Prop_Cursor3D", "GettingStarted", new Vector3(8.5f, -3f, 13f)),
            ("Prop_ControlRing", "Rigging", new Vector3(1.5f, 7.5f, 18f)),
            ("Prop_CameraFrustum", "Rendering", new Vector3(13f, 7f, 19f)),
        };
        foreach (var p in props) Float(Put(p.res, KitMat(p.dept), p.at, 0, 1.2f, root), 0.25f, 14f, 12f);

        // the poster as a far-away sky
        var poster = Resources.Load<Texture2D>("LevelBackdrop");
        if (poster != null)
        {
            var sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(sky.GetComponent<Collider>());
            sky.name = "PosterSky";
            sky.transform.SetParent(root, false);
            sky.transform.position = new Vector3(1.5f, 2f, 40f);
            sky.transform.localScale = new Vector3(110f, 62f, 1f);
            var sm = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "PosterSky" };
            sm.SetTexture("_BaseMap", poster);
            sm.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.62f));
            sm.SetTextureScale("_BaseMap", new Vector2(5.5f, 3.1f));
            var sr = sky.GetComponent<Renderer>();
            sr.sharedMaterial = sm; sr.shadowCastingMode = ShadowCastingMode.Off; sr.receiveShadows = false;
            sky.AddComponent<Scroll>().mat = sm;
        }

        // Polly and Rick, idling, turned a little towards each other
        _polly = Character("PollyModel", typeof(PollyAnimator), new Vector3(-0.68f, 0, 0f), 165f, 0.9f, root);
        _rick = Character("RickModel", typeof(RickAnimator), new Vector3(0.68f, 0, 0f), 195f, 0.96f, root);

        // sun, ambient and a soft post-process
        var sun = new GameObject("TitleSun").AddComponent<Light>();
        sun.transform.SetParent(root, false);
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
        sun.color = new Color32(0xFF, 0xF6, 0xEC, 255);
        sun.intensity = 1.05f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.75f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.5f, 0.66f);

        var vol = new GameObject("TitleVolume").AddComponent<Volume>();
        vol.transform.SetParent(root, false);
        vol.isGlobal = true; vol.priority = 50;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.32f); vig.color.Override(new Color32(0x21, 0x16, 0x2E, 255)); vig.smoothness.Override(0.5f);
        var bloom = prof.Add<Bloom>(true); bloom.threshold.Override(1.2f); bloom.intensity.Override(0.35f);
        var ca = prof.Add<ColorAdjustments>(true); ca.saturation.Override(8f); ca.contrast.Override(6f);
        vol.sharedProfile = prof;

        _cam = Camera.main;
        if (_cam != null)
        {
            _oldClear = _cam.clearFlags; _oldBg = _cam.backgroundColor; _oldFov = _cam.fieldOfView;
            _cam.orthographic = false;
            _cam.nearClipPlane = 0.1f; _cam.farClipPlane = 120f;
            var data = _cam.GetComponent<UniversalAdditionalCameraData>();
            if (data != null) data.renderPostProcessing = true;
            _camLook = new Vector3(1.2f, 0.85f, 0.3f);
            _camPos = new Vector3(1.2f, 2.6f, -9.4f);
        }
    }

    Transform Character(string res, System.Type motion, Vector3 at, float yaw, float scale, Transform parent)
    {
        var prefab = Resources.Load<GameObject>(res);
        if (prefab == null) return null;
        var holder = new GameObject(res + "Spot").transform;
        holder.SetParent(parent, false);
        holder.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        var model = Instantiate(prefab, holder);
        model.name = res;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * scale;
        model.AddComponent(motion);
        return model.transform;
    }

    class Scroll : MonoBehaviour
    {
        public Material mat;
        void Update() { if (mat != null) mat.SetTextureOffset("_BaseMap", new Vector2(Time.unscaledTime * 0.01f, -Time.unscaledTime * 0.006f)); }
    }

    void OnDestroy()
    {
        if (_cam != null) { _cam.clearFlags = _oldClear; _cam.backgroundColor = _oldBg; _cam.fieldOfView = _oldFov; }
    }

    // ------------------------------------------------------------------ logo
    [System.Serializable] public class PieceData { public string name, kind; public int ax, ay, aw, ah, lx, ly, lw, lh; }
    [System.Serializable] public class AtlasData { public int logoW, logoH, atlasW, atlasH; public PieceData[] pieces; }
    Texture2D _atlas; AtlasData _logo;
    GUIStyle _tag, _foot;
    float _logoX;

    void LoadLogo()
    {
        _atlas = Resources.Load<Texture2D>("Billboard/LogoAtlas");
        var json = Resources.Load<TextAsset>("Billboard/LogoPieces");
        if (json != null) _logo = JsonUtility.FromJson<AtlasData>(json.text);
    }

    void Piece(PieceData p, Rect r)
    {
        var uv = new Rect(p.ax / (float)_logo.atlasW, 1f - (p.ay + p.ah) / (float)_logo.atlasH, p.aw / (float)_logo.atlasW, p.ah / (float)_logo.atlasH);
        GUI.DrawTextureWithTexCoords(r, _atlas, uv);
    }

    void DrawLogo(Rect area)
    {
        if (_atlas == null || _logo == null) return;
        float k = Mathf.Min(area.width / _logo.logoW, area.height / _logo.logoH);
        float ox = area.center.x - _logo.logoW * k * 0.5f, oy = area.center.y - _logo.logoH * k * 0.5f;
        var oldColor = GUI.color;
        int letter = 0;
        var order = new System.Collections.Generic.List<PieceData>();
        foreach (var q in _logo.pieces) if (q.kind == "board") order.Add(q);
        foreach (var q in _logo.pieces) if (q.kind != "board") order.Add(q);
        foreach (var p in order)
        {
            var r = new Rect(ox + p.lx * k, oy + p.ly * k, p.lw * k, p.lh * k);
            float a = 1f, s = 1f, dy = 0f, rot = 0f;
            if (p.kind == "board")
            {
                float u = Mathf.Clamp01(_t / 0.45f);
                s = OutBack(u); a = Mathf.Clamp01(u * 3f);
            }
            else if (p.kind == "letter" || p.kind == "paw" || p.kind == "dash")
            {
                int i = letter++;
                float start = 0.35f + i * 0.07f;
                float u = Mathf.Clamp01((_t - start) / 0.4f);
                dy = -(1f - OutBounce(u)) * Screen.height * 0.35f;
                a = Mathf.Clamp01(u * 4f);
                if (_t > start + 0.5f)                                // idle: a wave of small hops
                {
                    float w = Mathf.Repeat(_t * 0.9f - i * 0.09f, 3f);
                    if (w < 0.35f) dy -= Mathf.Sin(w / 0.35f * Mathf.PI) * r.height * 0.14f;
                    rot = w < 0.35f ? Mathf.Sin(w / 0.35f * Mathf.PI * 2f) * 5f : 0f;
                }
                if (p.kind == "paw") s = 1f + Mathf.Sin(_t * 3f) * 0.04f;
            }
            else if (p.kind == "toe")
            {
                float start = 1.4f + (p.name[3] - '1') * 0.1f;
                float u = Mathf.Clamp01((_t - start) / 0.3f);
                s = OutBack(u) * (1f + Mathf.Max(0f, Mathf.Sin(_t * 2.4f - (p.name[3] - '1') * 0.6f)) * 0.08f);
                a = Mathf.Clamp01(u * 3f);
            }
            else if (p.kind == "tag")
            {
                a = Mathf.Clamp01((_t - 1.6f) / 0.4f);
            }
            if (a <= 0f || s <= 0.001f) continue;
            r.y += dy;
            var m = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(s, s), r.center);
            if (rot != 0f) GUIUtility.RotateAroundPivot(rot, r.center);
            GUI.color = new Color(1, 1, 1, a);
            Piece(p, r);
            GUI.matrix = m;
        }
        GUI.color = oldColor;
    }

    // ------------------------------------------------------------------ screen
    void OnGUI()
    {
        if (!_on || !_started) return;
        float u = Screen.height / 720f;
        float menuX = Screen.width * 0.76f;

        // logo over the island, left of the menu
        float lw = Mathf.Min(Screen.width * 0.52f, Screen.height * 0.98f);
        // centre the logo over the island (its centre line as the camera sees it)
        float cx = Screen.width * 0.38f;
        if (_cam != null)
        {
            Vector3 sp = _cam.WorldToScreenPoint(new Vector3(0f, 0.8f, 0f));
            if (sp.z > 0f) cx = sp.x;
        }
        float menuLeft = menuX - 180f * u;
        cx = Mathf.Clamp(cx, lw * 0.5f + 10f * u, menuLeft - lw * 0.5f - 10f * u);
        _logoX = cx;
        DrawLogo(new Rect(cx - lw * 0.5f, Screen.height * 0.035f, lw, lw * 0.3f));

        // Jerry's menu card, moved to the right (IMGUI maps the mouse through the matrix too)
        var m = GUI.matrix;
        GUI.matrix = Matrix4x4.Translate(new Vector3(menuX - Screen.width * 0.5f, 0, 0)) * m;
        _menu.Draw(0.56f, 360f);
        GUI.matrix = m;

        _foot ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        _foot.fontSize = Mathf.RoundToInt(14 * u);
        float strip = 30 * u;
        UiSkin.Fill(new Rect(0, Screen.height - strip, Screen.width, strip), Palette.WithAlpha(Palette.Ink, 0.75f));
        _foot.normal.textColor = UiSkin.Ui(Palette.WithAlpha(Palette.LavenderSoft, 0.95f));
        GUI.Label(new Rect(0, Screen.height - strip, Screen.width, strip),
            "Jerry Xu & TongLin · a two-player co-op puzzle game · Polly: WASD, Space, E · Rick: arrows, Right Shift, Enter", _foot);

        // the story line under the logo
        _tag ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        _tag.fontSize = Mathf.RoundToInt(15 * u);
        float ta = Mathf.Clamp01((_t - 1.8f) / 0.5f);
        if (ta > 0f)
        {
            string line = "Polly and Rick are stuck inside the file. Finish the commercial before the 08:59 deadline.";
            float tw = Mathf.Min(lw * 0.95f, 560 * u);
            float thh = _tag.CalcHeight(new GUIContent(line), tw - 30 * u) + 12 * u;
            var tr = new Rect(_logoX - tw * 0.5f, Screen.height - strip - thh - 12 * u, tw, thh);
            UiSkin.Round(tr, Palette.WithAlpha(Palette.PlumDeep, 0.8f * ta), 14 * u);
            _tag.normal.textColor = UiSkin.Ui(Palette.WithAlpha(Palette.Cream, ta));
            GUI.Label(new Rect(tr.x + 15 * u, tr.y, tr.width - 30 * u, tr.height), line, _tag);
        }
    }

    static float OutBack(float x) { const float c1 = 1.70158f, c3 = c1 + 1f; return x <= 0f ? 0f : 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f); }
    static float OutBounce(float x)
    {
        const float n1 = 7.5625f, d1 = 2.75f;
        if (x < 1f / d1) return n1 * x * x;
        if (x < 2f / d1) { x -= 1.5f / d1; return n1 * x * x + 0.75f; }
        if (x < 2.5f / d1) { x -= 2.25f / d1; return n1 * x * x + 0.9375f; }
        x -= 2.625f / d1; return n1 * x * x + 0.984375f;
    }
}
