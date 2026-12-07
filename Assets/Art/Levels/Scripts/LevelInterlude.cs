using System.Text.RegularExpressions;
using Pipeline;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Department-clear interlude (Elle): after the publish celebration, a short anime-style cut-in plays
/// over Jerry's scene fade — stripe wipe, Polly close-up, Rick close-up, a duo shot with the
/// "cleared / next department" banner and a paw stamp, then a stripe wipe out into the next level.
/// It only draws on top (GUI.depth below Transition's -100); Pipeline code is untouched. The next
/// level is held still (timeScale 0) until the wipe out starts; any key skips once it has loaded.
/// Portraits are renders of the in-game models: Resources/Interlude/polly.png and rick.png.
/// </summary>
public class LevelInterlude : MonoBehaviour
{
    // ------------------------------------------------------------------ hook
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
#if UNITY_EDITOR
        // ClaudeBridge preview: a flag file asks for a captured run of the interlude, then stops Play
        string flag = System.IO.Path.Combine(Application.dataPath, "..", "UserSettings", "ClaudeBridge", "interlude_preview");
        if (System.IO.File.Exists(flag))
        {
            System.IO.File.Delete(flag);
            new GameObject("InterludeCapture").AddComponent<Capture>();
        }
#endif
    }

#if UNITY_EDITOR
    class Capture : MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            UnityEditor.EditorApplication.ExecuteMenuItem("Window/General/Game");
            yield return new WaitForSecondsRealtime(2.5f);
            int i = SceneManager.GetActiveScene().buildIndex;
            var il = Play(Nice(SceneName(i)), Stage.IsDepartment(i + 1) ? Nice(SceneName(i + 1)) : "Title", !Stage.IsDepartment(i + 1));
            il.Preview();
            string dir = System.IO.Path.Combine(Application.dataPath, "..", "UserSettings", "ClaudeBridge", "outbox");
            float[] at = { 0.3f, 0.75f, 1.0f, 1.75f, 2.1f, 2.8f, 3.3f, 3.75f, 4.0f };
            for (int k = 0; k < at.Length; k++)
            {
                while (il != null && il._t < at[k]) yield return null;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"interlude_{k}.png"));
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1f);
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
#endif

    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        var stage = Object.FindFirstObjectByType<Stage>();
        if (stage != null && stage.GetComponent<Watch>() == null) stage.gameObject.AddComponent<Watch>();
    }

    class Watch : MonoBehaviour
    {
        Stage _stage; bool _fired; float _since = -1f;
        void Awake() => _stage = GetComponent<Stage>();
        void Update()
        {
#if UNITY_EDITOR
            // preview in the editor: F9 plays the interlude without changing scene
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame && Object.FindFirstObjectByType<LevelInterlude>() == null)
            {
                int i = SceneManager.GetActiveScene().buildIndex;
                Play(Nice(SceneName(i)), Stage.IsDepartment(i + 1) ? Nice(SceneName(i + 1)) : "Title", !Stage.IsDepartment(i + 1)).Preview();
            }
#endif
            if (_fired || _stage == null || !_stage.Published) return;
            if (_since < 0f) _since = 0f;
            _since += Time.unscaledDeltaTime;
            int here = SceneManager.GetActiveScene().buildIndex;
            bool last = !Stage.IsDepartment(here + 1);
            // Stage loads the next scene 3 s after publishing (7 s after the last one); start just before.
            if (_since < (last ? 6.45f : 2.45f)) return;
            _fired = true;
            if (!KitSkin.Enabled) return;
            Play(Nice(SceneName(here)), last ? "Title" : Nice(SceneName(here + 1)), last);
        }
    }

    public static LevelInterlude Play(string cleared, string next, bool finale)
    {
        var go = new GameObject("LevelInterlude");
        DontDestroyOnLoad(go);
        var il = go.AddComponent<LevelInterlude>();
        il._cleared = cleared; il._next = next; il._finale = finale;
        return il;
    }

    bool _preview;
    void Preview() { _preview = true; _loaded = true; }

    // ------------------------------------------------------------------ timeline
    const float TIn = 0.45f, TPolly = 1.0f, TRick = 1.0f, TDuo = 1.05f, TOut = 0.7f;
    float _t; bool _loaded, _stamped, _exiting; float _exitAt = -1f;
    string _cleared, _next; bool _finale;
    Texture2D _polly, _rick;
    GUIStyle _big, _mid, _emote;
    int _sceneAtStart;

    void Awake()
    {
        _polly = Resources.Load<Texture2D>("Interlude/polly");
        _rick = Resources.Load<Texture2D>("Interlude/rick");
        _sceneAtStart = SceneManager.GetActiveScene().buildIndex;
        SceneManager.sceneLoaded += Loaded;
    }

    void Loaded(Scene s, LoadSceneMode m) { _loaded = true; }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= Loaded;
        if (!_preview) Time.timeScale = 1f;
    }

    void Update()
    {
        _t += Time.unscaledDeltaTime;
        float duoEnd = TIn + TPolly + TRick + TDuo;
        // hold the freshly loaded level still behind the overlay
        if (_loaded && !_exiting && !_preview) Time.timeScale = 0f;
        if (_loaded && !_exiting && _t > TIn + 0.6f && AnyPress()) _t = Mathf.Max(_t, duoEnd);
        if (!_exiting && _t >= duoEnd && _loaded && !Transition.Busy) { _exiting = true; _exitAt = _t; Time.timeScale = 1f; }
        if (!_exiting && _t >= duoEnd) _t = duoEnd - 0.0001f + 0f;  // wait on the duo shot until the load is done
        if (_exiting && _t - _exitAt > TOut) Destroy(gameObject);
        // safety: never keep a level frozen for long
        if (_t > 20f) Destroy(gameObject);
    }

    // ------------------------------------------------------------------ drawing
    float W => Screen.width;
    float H => Screen.height;

    void OnGUI()
    {
        GUI.depth = -200; // above Jerry's Transition (-100)
        if (Event.current.type != EventType.Repaint) return;
        Styles();
        float t = _t;
        float a = TIn, b = a + TPolly, c = b + TRick;
        Color accent = Accent(_cleared), nextAccent = _finale ? Palette.Coral : Accent(_next);

        if (_exiting)
        {
            float u = (_t - _exitAt) / TOut;
            if (u < 0.35f) { Duo(1f, nextAccent); Stripes(u / 0.35f, 0f, accent, nextAccent); }
            else Stripes(1f, (u - 0.35f) / 0.65f, accent, nextAccent);
            return;
        }
        if (t < a) { Stripes(t / a, 0f, accent, nextAccent); return; }
        if (t < b) { Solo((t - a) / TPolly, true); Slash((t - a) / 0.22f, accent); return; }
        if (t < c) { Solo((t - b) / TRick, false); Slash((t - b) / 0.22f, accent); return; }
        Duo((t - c) / TDuo, nextAccent);
        Slash((t - c) / 0.22f, nextAccent);
    }

    void Styles()
    {
        if (_big != null) return;
        _big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        _mid = new GUIStyle(_big);
        _emote = new GUIStyle(_big);
    }

    // diagonal stripes in the department colours with paw prints; cover 0→1 sweeps in from the left,
    // reveal 0→1 sweeps them away to the right
    void Stripes(float cover, float reveal, Color c1, Color c2)
    {
        var m = GUI.matrix;
        GUIUtility.RotateAroundPivot(22f, new Vector2(W * 0.5f, H * 0.5f));
        float sw = H * 0.16f;
        int n = Mathf.CeilToInt(W * 1.9f / sw) + 1;
        float x0 = -W * 0.45f;
        for (int i = 0; i < n; i++)
        {
            float k = (float)i / n;
            float pin = OutCubic(Mathf.Clamp01(cover * 1.6f - (1f - k) * 0.6f));
            float pout = InCubic(Mathf.Clamp01(reveal * 1.6f - (1f - k) * 0.6f));
            float shift = -(1f - pin) * W * 2.2f + pout * W * 2.2f;
            var col = (i % 3 == 0) ? c2 : (i % 3 == 1) ? c1 : Palette.PlumDeep;
            var r = new Rect(x0 + i * sw + shift, -H * 0.6f, sw + 1.5f, H * 2.2f);
            UiSkin.Fill(r, col);
            if (i % 3 != 2) continue;
            float ps = sw * 0.42f;
            for (int j = 0; j < 4; j++)
                UiSkin.Icon(new Rect(r.center.x - ps * 0.5f, j * H * 0.38f + (i % 2) * H * 0.19f - ps * 0.5f, ps, ps), UiSkin.Paw, WithA(Palette.Cream, 0.35f));
        }
        GUI.matrix = m;
    }

    // a quick slanted band that sweeps across at each cut
    void Slash(float u, Color col)
    {
        if (u >= 1f) return;
        var m = GUI.matrix;
        GUIUtility.RotateAroundPivot(-18f, new Vector2(W * 0.5f, H * 0.5f));
        float x = Mathf.Lerp(-W * 0.9f, W * 1.4f, InOutCubic(u));
        UiSkin.Fill(new Rect(x, -H, W * 0.55f, H * 3f), col);
        UiSkin.Fill(new Rect(x - W * 0.05f, -H, W * 0.025f, H * 3f), Palette.Cream);
        GUI.matrix = m;
    }

    void Solo(float u, bool polly)
    {
        Color main = polly ? Palette.Polly : Palette.Rick, bright = polly ? Palette.PollyBright : Palette.RickBright;
        float dir = polly ? 1f : -1f;
        // backdrop: soft colour with a scrolling pattern
        UiSkin.Fill(new Rect(0, 0, W, H), Color.Lerp(Palette.Cream, bright, 0.45f));
        Pattern(u, polly ? Palette.Polly : Palette.Rick, polly);

        // slanted band the character stands on
        var m = GUI.matrix;
        GUIUtility.RotateAroundPivot(-8f * dir, new Vector2(W * 0.5f, H * 0.5f));
        float bandIn = OutBack(Mathf.Clamp01(u / 0.3f));
        float bx = (1f - bandIn) * -W * 1.3f * dir;
        UiSkin.Fill(new Rect(-W * 0.3f + bx, H * 0.22f, W * 1.6f, H * 0.56f), main);
        UiSkin.Fill(new Rect(-W * 0.3f + bx, H * 0.22f - H * 0.02f, W * 1.6f, H * 0.012f), Palette.Cream);
        UiSkin.Fill(new Rect(-W * 0.3f + bx, H * 0.78f + H * 0.008f, W * 1.6f, H * 0.012f), Palette.Cream);
        // speed lines
        for (int i = 0; i < 16; i++)
        {
            float seed = Hash(i * 7.31f + (polly ? 0 : 3.3f));
            float y = H * (0.25f + 0.5f * seed);
            float len = W * (0.12f + 0.22f * Hash(i * 3.17f));
            float speed = W * (2.2f + 2f * Hash(i * 1.91f));
            float x = Mathf.Repeat(Hash(i * 5.5f) * W * 1.6f + u * speed, W * 1.6f) - W * 0.3f;
            if (!polly) x = W - x - len;
            UiSkin.Fill(new Rect(x, y, len, Mathf.Max(2f, H * 0.006f)), WithA(Palette.Cream, 0.55f));
        }
        GUI.matrix = m;

        // the character slides in fast, then drifts
        var tex = polly ? _polly : _rick;
        float slide = OutBack(Mathf.Clamp01((u - 0.05f) / 0.32f));
        float drift = u * W * 0.03f;
        float size = H * 1.02f;
        float cx = polly ? W * 0.36f + drift : W * 0.64f - drift;
        cx += (1f - slide) * -W * 0.9f * dir;
        float bob = Mathf.Sin(u * 14f) * H * 0.006f;
        if (tex != null) GUI.DrawTexture(new Rect(cx - size * 0.5f, H * 0.03f + bob, size, size), tex, ScaleMode.ScaleToFit);

        // name tag
        float tagIn = OutBack(Mathf.Clamp01((u - 0.2f) / 0.25f));
        if (tagIn > 0f)
        {
            float tw = H * 0.42f, th = H * 0.11f;
            float tx = polly ? W * 0.64f : W * 0.36f - tw;
            tx += (1f - tagIn) * W * 0.6f * dir;
            UiSkin.Sticker(new Rect(tx, H * 0.6f, tw, th), Palette.Cream, main, H * 0.012f);
            Text(new Rect(tx, H * 0.6f, tw, th), polly ? "POLLY" : "RICK", main, th * 0.62f, _big);
        }

        // emote bubble near the head
        float pop = OutBack(Mathf.Clamp01((u - 0.32f) / 0.18f));
        if (pop > 0f)
        {
            float r = H * 0.085f * pop;
            var c = new Vector2(polly ? W * 0.30f : W * 0.86f, H * 0.2f + Mathf.Sin(u * 18f) * H * 0.008f);
            UiSkin.Round(new Rect(c.x - r - H * 0.008f, c.y - r - H * 0.008f, 2 * r + H * 0.016f, 2 * r + H * 0.016f), main, r);
            UiSkin.Round(new Rect(c.x - r, c.y - r, 2 * r, 2 * r), Color.white, r);
            Text(new Rect(c.x - r, c.y - r, 2 * r, 2 * r), polly ? "!" : "♪", main, r * 1.2f, _emote);
        }
    }

    void Duo(float u, Color accent)
    {
        // backdrop: big stripes in the next department's colour
        UiSkin.Fill(new Rect(0, 0, W, H), Color.Lerp(Palette.Cream, accent, 0.35f));
        var m = GUI.matrix;
        GUIUtility.RotateAroundPivot(-22f, new Vector2(W * 0.5f, H * 0.5f));
        float sw = H * 0.12f, off = Mathf.Repeat(u * sw * 3f, sw * 2f);
        for (float x = -W * 0.5f - sw * 2f + off; x < W * 1.5f; x += sw * 2f)
            UiSkin.Fill(new Rect(x, -H, sw, H * 3f), WithA(accent, 0.55f));
        GUI.matrix = m;
        Pattern(u * 0.6f, Palette.Plum, true, 0.12f);

        // both characters pop up from below
        float s = H * 0.86f;
        float pu = OutBack(Mathf.Clamp01(u / 0.28f)), ru = OutBack(Mathf.Clamp01((u - 0.08f) / 0.28f));
        if (_polly != null) GUI.DrawTexture(new Rect(W * 0.33f - s * 0.5f, H * 0.2f + (1f - pu) * H, s, s), _polly, ScaleMode.ScaleToFit);
        if (_rick != null) GUI.DrawTexture(new Rect(W * 0.67f - s * 0.5f, H * 0.2f + (1f - ru) * H, s, s), _rick, ScaleMode.ScaleToFit);

        // banner
        float bu = OutBack(Mathf.Clamp01((u - 0.12f) / 0.3f));
        float bannerW = Mathf.Min(W * 0.78f, H * 1.25f);
        var stampAt = new Vector2(W * 0.5f + bannerW * 0.5f + H * 0.115f, H * 0.06f + H * 0.075f);
        if (bu > 0f)
        {
            float bw = bannerW * bu, bh = H * 0.15f;
            var br = new Rect(W * 0.5f - bw * 0.5f, H * 0.06f, bw, bh);
            UiSkin.Sticker(br, Palette.PlumDeep, Palette.Cream, H * 0.014f);
            string head = _finale ? "PIPELINE COMPLETE!" : $"{_cleared.ToUpper()} CLEAR!";
            Text(br, head, Palette.Butter, bh * 0.52f * bu, _big);
            float sw2 = Mathf.Min(W * 0.5f, H * 0.8f) * bu, sh = H * 0.075f;
            var sr = new Rect(W * 0.5f - sw2 * 0.5f, br.yMax + H * 0.02f, sw2, sh);
            UiSkin.Pill(sr, accent);
            Text(sr, _finale ? "BACK TO THE TITLE  ▶" : $"NEXT  ▶  {_next.ToUpper()}", Palette.Ink, sh * 0.55f, _mid);
        }

        // paw stamp slams in
        float st = Mathf.Clamp01((u - 0.42f) / 0.16f);
        if (st > 0f)
        {
            if (!_stamped && st >= 1f) { _stamped = true; Sfx.Play(Sfx.Cue.Snap); }
            float k = Mathf.Lerp(3.2f, 1f, OutCubic(st));
            float ps = H * 0.15f * k;
            var c = stampAt;
            var m2 = GUI.matrix;
            GUIUtility.RotateAroundPivot(-14f, c);
            UiSkin.Round(new Rect(c.x - ps * 0.62f, c.y - ps * 0.62f, ps * 1.24f, ps * 1.24f), WithA(Palette.Cream, st), ps * 0.62f);
            UiSkin.Icon(new Rect(c.x - ps * 0.5f, c.y - ps * 0.5f, ps, ps), UiSkin.Paw, WithA(Palette.Coral, st));
            GUI.matrix = m2;
        }
    }

    // tiled paw / fishbone pattern drifting diagonally
    void Pattern(float u, Color col, bool paws, float alpha = 0.16f)
    {
        float cell = H * 0.14f;
        float ox = Mathf.Repeat(u * cell * 2.2f, cell), oy = Mathf.Repeat(u * cell * 1.2f, cell);
        int row = 0;
        for (float y = -cell + oy; y < H + cell; y += cell, row++)
            for (float x = -cell + ox + (row % 2) * cell * 0.5f; x < W + cell; x += cell)
            {
                if (paws) UiSkin.Icon(new Rect(x, y, cell * 0.42f, cell * 0.42f), UiSkin.Paw, WithA(col, alpha));
                else Fishbone(new Rect(x, y, cell * 0.55f, cell * 0.3f), WithA(col, alpha));
            }
    }

    static void Fishbone(Rect r, Color c)
    {
        float h = r.height;
        UiSkin.Fill(new Rect(r.x, r.center.y - h * 0.06f, r.width * 0.8f, h * 0.12f), c);
        for (int i = 1; i < 4; i++) UiSkin.Fill(new Rect(r.x + r.width * 0.18f * i, r.y + h * 0.15f, h * 0.1f, h * 0.7f), c);
        UiSkin.Round(new Rect(r.x + r.width * 0.72f, r.y, h, h), c, h * 0.5f);
        UiSkin.Fill(new Rect(r.x - h * 0.25f, r.y + h * 0.2f, h * 0.3f, h * 0.6f), c);
    }

    void Text(Rect r, string s, Color c, float size, GUIStyle st)
    {
        st.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
        st.normal.textColor = UiSkin.Ui(WithA(Palette.Ink, c.a * 0.6f));
        float o = Mathf.Max(1f, size * 0.05f);
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), s, st);
        st.normal.textColor = UiSkin.Ui(c);
        GUI.Label(r, s, st);
    }

    // ------------------------------------------------------------------ helpers
    static string SceneName(int buildIndex)
    {
        string p = SceneUtility.GetScenePathByBuildIndex(buildIndex);
        return System.IO.Path.GetFileNameWithoutExtension(p ?? "");
    }

    // "2_GettingStarted" -> "Getting Started"
    static string Nice(string scene)
    {
        string s = Regex.Replace(scene, @"^\d+_", "");
        return Regex.Replace(s, "(?<=[a-z])(?=[A-Z])", " ");
    }

    static Color Accent(string dept)
    {
        string d = dept.Replace(" ", "");
        string hex = d.Contains("Getting") ? "A58ED0" : d.Contains("Model") ? "A8D672" : d.Contains("Rig") ? "B7C8EE"
                   : d.Contains("Anim") ? "FFD36E" : d.Contains("Light") ? "FFE2B0" : d.Contains("Render") ? "7EE0B5" : "FF7A85";
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }

    static bool AnyPress()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        foreach (var g in Gamepad.all)
            if (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame) return true;
        return false;
    }

    static Color WithA(Color c, float a) { c.a = a; return c; }
    static float Hash(float x) => Mathf.Repeat(Mathf.Sin(x * 12.9898f) * 43758.5453f, 1f);
    static float OutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    static float InCubic(float x) => x * x * x;
    static float InOutCubic(float x) => x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) * 0.5f;
    static float OutBack(float x) { const float c1 = 1.70158f, c3 = c1 + 1f; return x <= 0f ? 0f : 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f); }
}
