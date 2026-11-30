using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// The publish celebration. When both artists stand on the publish pad and the department is published,
// Polly and Rick turn to the camera and hop with their arms up, high-five each other (with a sparkle),
// and confetti in the MEOW-MUNCH colours, with a few paw prints mixed in, bursts over them.
// The last department (Rendering) gets a longer party with more confetti, since the commercial is done.
// Runtime only and timed to fit before the game loads the next department (3 s, or 7 s after the last).
public class Celebration : MonoBehaviour
{
    Pipeline.Stage _stage;
    bool _done;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Attach();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Attach();

    static void Attach()
    {
        var stage = Object.FindFirstObjectByType<Pipeline.Stage>();
        if (stage == null || stage.GetComponent<Celebration>() != null) return;
        stage.gameObject.AddComponent<Celebration>()._stage = stage;
    }

    void Update()
    {
        if (_done || _stage == null || !_stage.Published) return;
        _done = true;
        StartCoroutine(Party(_stage.department == "Rendering"));
    }

    public IEnumerator Party(bool finale)
    {
        float duration = finale ? 6.6f : 2.9f;
        var avatars = Object.FindObjectsByType<Pipeline.Avatar>(FindObjectsSortMode.None);
        Vector3 mid = Vector3.zero;
        foreach (var a in avatars) mid += a.transform.position;
        if (avatars.Length > 0) mid /= avatars.Length;

        foreach (var a in avatars)
        {
            Transform partner = null;
            foreach (var b in avatars) if (b != a) partner = b.transform;
            var polly = a.GetComponentInChildren<PollyAnimator>();
            if (polly != null) polly.Celebrate(duration, partner);
            var rick = a.GetComponentInChildren<RickAnimator>();
            if (rick != null) rick.Celebrate(duration, partner);
        }

        float t = 0f;
        Burst(mid + Vector3.up * 1.2f, finale ? 220 : 140);
        bool sparkled = false;
        float nextWave = 2.6f;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (!sparkled && t >= PollyAnimator.HighFive.x + 0.15f)
            {
                sparkled = true;
                Sparkle(mid + Vector3.up * 1.75f);
            }
            if (finale && t >= nextWave)
            {
                nextWave += 1.6f;
                var side = Random.insideUnitSphere; side.y = 0;
                Burst(mid + side.normalized * 2.5f + Vector3.up * 0.5f, 150);
            }
            yield return null;
        }
    }

    // ---------------------------------------------------------------- particles
    static Material _confettiMat, _pawMat, _sparkMat;

    static Material Mats(string which)
    {
        if (_confettiMat == null)
        {
            var src = Resources.Load<Material>("PollyFX_Symbols");      // URP Particles/Unlit, alpha blended
            if (src != null)
            {
                _confettiMat = new Material(src) { name = "Confetti", hideFlags = HideFlags.DontSave };
                _confettiMat.SetTexture("_BaseMap", Texture2D.whiteTexture);
                _pawMat = new Material(src) { name = "ConfettiPaw", hideFlags = HideFlags.DontSave };
                _pawMat.SetTexture("_BaseMap", Resources.Load<Texture2D>("PawPrint"));
            }
            _sparkMat = Resources.Load<Material>("PollyFX_Glow");
        }
        return which == "paw" ? _pawMat : which == "spark" ? _sparkMat : _confettiMat;
    }

    static Gradient Palette()
    {
        var g = new Gradient { mode = GradientMode.Fixed };
        var cols = new[] { "#FF7A85", "#FFF0DC", "#A58ED0", "#E87D0D", "#5C9CE6", "#F2D64B", "#FF8A6B" };
        var keys = new GradientColorKey[cols.Length];
        for (int i = 0; i < cols.Length; i++) { ColorUtility.TryParseHtmlString(cols[i], out var c); keys[i] = new GradientColorKey(c, (i + 1f) / cols.Length); }
        g.SetKeys(keys, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
        return g;
    }

    static ParticleSystem MakeSystem(string name, Vector3 at, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(-90f, 0, 0));   // the cone points up
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 600;
        var em = ps.emission; em.rateOverTime = 0;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go, 6f);
        return ps;
    }

    public static void Burst(Vector3 at, int count)
    {
        var mat = Mats("confetti");
        if (mat == null) return;
        // paper confetti: flat bits that tumble and flutter down
        var ps = MakeSystem("Confetti", at, mat);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 11f);
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.startSizeZ = 1f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.9f;
        main.startColor = new ParticleSystem.MinMaxGradient(Palette()) { mode = ParticleSystemGradientMode.RandomColor };
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 38f; shape.radius = 0.4f;
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
        var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 3.2f; lim.dampen = 0.08f;
        var noise = ps.noise; noise.enabled = true; noise.strength = 1.4f; noise.frequency = 0.7f; noise.scrollSpeed = 0.6f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) });
        col.color = fade;
        ps.Emit(count);

        // a handful of paw prints in the same colours
        var pm = Mats("paw");
        if (pm == null) return;
        var paws = MakeSystem("ConfettiPaws", at, pm);
        var pmain = paws.main;
        pmain.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.4f);
        pmain.startSpeed = new ParticleSystem.MinMaxCurve(5f, 9f);
        pmain.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.34f);
        pmain.startRotation = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        pmain.gravityModifier = 0.7f;
        pmain.startColor = new ParticleSystem.MinMaxGradient(Palette()) { mode = ParticleSystemGradientMode.RandomColor };
        var pshape = paws.shape; pshape.shapeType = ParticleSystemShapeType.Cone; pshape.angle = 30f; pshape.radius = 0.3f;
        var plim = paws.limitVelocityOverLifetime; plim.enabled = true; plim.limit = 2.6f; plim.dampen = 0.08f;
        var pcol = paws.colorOverLifetime; pcol.enabled = true; pcol.color = fade;
        paws.Emit(Mathf.Max(6, count / 12));
    }

    public static void Sparkle(Vector3 at)
    {
        var mat = Mats("spark");
        if (mat == null) return;
        var ps = MakeSystem("HighFive", at, mat);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.gravityModifier = 0f;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.5f), new Color(0.6f, 0.8f, 1f));
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.05f;
        var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0));
        ps.Emit(28);
        // one big flash in the middle
        var main2 = ps.main;
        main2.startSpeed = 0f; main2.startSize = 1.4f; main2.startLifetime = 0.35f;
        ps.Emit(1);
    }
}
