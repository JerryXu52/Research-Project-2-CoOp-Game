using System.Collections.Generic;
using UnityEngine;

// Procedural animation for Elle's Rick model. Added at runtime by CharacterSkins.
// Walk: a bouncy hop on every step (squash on contact, stretch at the top), big arm swings that fling out
//       at the top of each hop, high leg swings, lots of body rock/twist/lean, a floppy beanie and pompom.
// Jump: big stretch and a full spin on take-off, arms waving overhead and legs tucking on the way up,
//       arms flailing and legs pedalling on the way down with the beanie lifting off his head,
//       a big squash and bounce on landing, and strong expressions (a mouth and pupils appear only then).
// Idle: Rick can't keep still: a constant little bounce and sway with arms swinging to the beat, frequent
//       (sometimes double) blinks, and now and then a fidget (a spin hop, or a big wave).
// Skill: while Rick operates a tool a big light bulb pops up over his head and flashes blue (rays, glow and a
//        real blue light), symbols float out of it, and he strikes a thinking pose with a pondering face.
// Rick is livelier than Polly, so every amplitude is bigger. All numbers are tweakable in the Inspector.
public class RickAnimator : MonoBehaviour
{
    [Header("Hop walk")]
    [Tooltip("Radians of cycle per metre walked. Each half cycle is one hop.")]
    public float stridePerMeter = 2.0f;
    public float hopHeight = 0.11f;
    public float armSwing = 55f;
    public float armFling = 22f;
    public float legSwing = 38f;
    public float bodyRoll = 8f;
    public float bodyTwist = 7f;
    public float lean = 8f;
    public float contactSquash = 0.12f;
    public float apexStretch = 0.07f;

    [Header("Jump")]
    public float jumpStretch = 0.18f;
    public float landSquash = 0.32f;
    public float squashStiffness = 150f;
    public float squashDamping = 7f;      // low damping = a springy bounce after landing
    public bool spinOnJump = true;
    public float spinTime = 0.45f;        // seconds for the full turn on the way up
    public float armsUp = 128f;           // degrees the arms lift (a V over the head)
    public float flailSpeed = 22f;
    public float legPedal = 45f;
    public float hatLift = 0.06f;         // metres the beanie lifts off while falling

    [Header("Beanie and pompom")]
    public float hatStiffness = 90f;
    public float hatDamping = 8f;
    public float hatMaxTilt = 6f;
    public float pomStiffness = 45f;
    public float pomDamping = 3.5f;
    public float pomFollow = 2.2f;
    public float pomMaxTilt = 28f;

    [Header("Skill (idea bulb)")]
    [Tooltip("Where the bulb floats, in the model's own space.")]
    public Vector3 bulbPoint = new Vector3(0f, 1.6f, 0f);
    public float bulbSize = 1f;
    public float flashSpeed = 7f;
    public float lightIntensity = 3f;
    public float symbolsPerSecond = 6f;
    public Color glowColor = new Color(0.35f, 0.7f, 1f, 1f);

    [Header("Idle")]
    public float idleBounce = 0.022f;
    public float idleBeat = 4f;           // bounces per second x pi
    public float idleSway = 5f;
    public float idleArms = 15f;
    public Vector2 blinkEvery = new Vector2(1.8f, 4f);
    public Vector2 fidgetEvery = new Vector2(5f, 8f);

    [Header("Face")]
    public float expressionSpeed = 18f;

    public enum Expression { Normal, Rise, Fall, Land, Think }

    Pipeline.Avatar _avatar;
    Rigidbody _rb;
    Transform _hop, _upper, _beanie, _pom, _spin;
    readonly List<(Transform pivot, float side)> _arms = new List<(Transform, float)>();
    readonly List<(Transform pivot, float side)> _legs = new List<(Transform, float)>();
    readonly List<(Transform eye, Transform brow, Transform pupil, float side, Vector3 browBase, Vector3 pupilBase)> _face = new List<(Transform, Transform, Transform, float, Vector3, Vector3)>();
    Transform _mouth, _bulb, _bulbGlass, _bulbNeck, _core, _halo, _rays;
    Light _light;
    ParticleSystem _symbols;
    MaterialPropertyBlock _mpb;
    LineRenderer[] _rayLines;
    float _op, _thinkT, _emitAcc, _bulbScale, _bulbVel;
    float _idleW, _idleT, _blinkTimer = 2f, _blinkT = 1f, _fidgetTimer = 6f, _fidgetT = 9f;
    int _fidget, _blinks;
    Expression _expr;
    Quaternion _beanieBase;
    Vector3 _upperBase, _beanieBasePos;
    float _phase, _blend, _prevHop, _air, _rise, _flap, _squash, _squashVel, _landTimer, _prevVy, _spinT = 1f;
    bool _wasGrounded = true, _built;
    Vector2 _hatAng, _hatVel, _pomAng, _pomVel;
    Vector3 _lastVel;
    // current face values
    float _eyeW = 1, _eyeH = 1, _browLift, _browTilt, _pupil, _mouthW, _mouthH, _pupilUp, _shake, _browAsym, _pupilSide;
    // celebration (after publishing): spin-hops facing the camera, arms up, a high five with the partner
    float _celT = -1f, _celDur, _celY, _celVy, _celWait;
    Vector3 _celBase;
    Transform _celPartner;
    public bool Celebrating => _celT >= 0f;

    public void Celebrate(float duration, Transform partner)
    {
        if (_celT >= 0f) return;
        _celT = 0f; _celDur = duration; _celPartner = partner;
        _celBase = transform.localPosition; _celY = 0f; _celVy = 0f; _celWait = 0.05f;
    }

    bool CelebrationHop(float dt, ref Vector3 v)
    {
        _celT += dt;
        if (_celT >= _celDur)
        {
            _celT = -1f;
            transform.localPosition = _celBase;
            transform.localRotation = Quaternion.identity;
            return true;
        }
        bool hi5 = _celT > PollyAnimator.HighFive.x - 0.25f && _celT < PollyAnimator.HighFive.y;
        if (_celY <= 0f && _celVy <= 0f)
        {
            _celWait -= dt;
            if (_celWait <= 0f && !hi5) { _celVy = 4.6f; _celWait = 0.1f; }    // Rick jumps higher and sooner
        }
        _celVy -= 15f * dt;
        _celY += _celVy * dt;
        if (_celY <= 0f) { _celY = 0f; if (_celVy < 0f) _celVy = 0f; }
        v = new Vector3(0f, _celVy, 0f);
        return _celY <= 0.0001f && _celVy <= 0f;
    }

    void ApplyCelebration(float dt)
    {
        transform.localPosition = _celBase + Vector3.up * _celY;
        var cam = Camera.main;
        if (cam != null)
        {
            var d = cam.transform.position - transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-8f * dt));
        }
        bool hi5 = _celT > PollyAnimator.HighFive.x - 0.25f && _celT < PollyAnimator.HighFive.y;
        float partnerSide = 1f;
        if (_celPartner != null) partnerSide = Mathf.Sign(transform.InverseTransformPoint(_celPartner.position).x + 1e-4f);
        foreach (var (pivot, side) in _arms)
        {
            Quaternion r;
            if (hi5) r = side == partnerSide ? Quaternion.Euler(-10f, 0, side * 150f) : Quaternion.Euler(0, 0, side * 15f);
            else r = Quaternion.Euler(0, 0, side * (armsUp + 25f + 25f * Mathf.Sin(_celT * 16f + side * 2f)));    // big V, waving fast
            pivot.localRotation = Quaternion.Slerp(pivot.localRotation, r, Mathf.Clamp01(_celT / 0.15f));
        }
    }

    void Awake()
    {
        _avatar = GetComponentInParent<Pipeline.Avatar>();
        _rb = _avatar != null ? _avatar.GetComponent<Rigidbody>() : null;
        Build();
    }

    public void Build()
    {
        if (_built) return;
        _built = true;
        var root = transform;
        var parts = new List<Transform>();
        foreach (Transform c in root) parts.Add(c);
        _hop = Pivot("HopPivot", root, Vector3.zero);
        _spin = Pivot("SpinPivot", _hop, Vector3.zero);
        foreach (var p in parts) p.SetParent(_spin, true);

        _upper = Pivot("UpperPivot", _spin, new Vector3(0, 0.34f, 0));
        _upperBase = _upper.localPosition;
        foreach (var n in new[] { "Body", "Lines", "Beanie" }) Move(_spin, n, _upper);
        foreach (var p in parts)
        {
            if (p.name.StartsWith("Arm"))
            {
                var sleeve = p.Find("Sleeve");
                float side = Mathf.Sign(_spin.InverseTransformPoint(sleeve != null ? sleeve.position : p.position).x);
                var pivot = Pivot("ArmPivot" + p.name.Substring(3), _upper, new Vector3(0.33f * side, 0.545f - 0.34f, 0));
                p.SetParent(pivot, true);
                _arms.Add((pivot, side));
            }
            else if (p.name.StartsWith("Leg"))
            {
                float side = Mathf.Sign(_spin.InverseTransformPoint(p.position).x);
                var pivot = Pivot("LegPivot" + p.name.Substring(3), _spin, new Vector3(0.134f * side, 0.36f, 0));
                p.SetParent(pivot, true);
                _legs.Add((pivot, side));
            }
        }
        _beanie = _upper.Find("Beanie");
        if (_beanie != null)
        {
            _beanieBase = _beanie.localRotation;
            _beanieBasePos = _beanie.localPosition;
            var pom = _beanie.Find("Pompom");
            if (pom != null)
            {
                _pom = Pivot("PompomPivot", _beanie, new Vector3(0, 0.05f, 0));
                pom.SetParent(_pom, true);
            }
        }
        BuildFace();
        BuildBulb();
    }

    // The idea bulb: translucent glass, a metal base, a glowing core and halo, flashing rays, a blue point light
    // and a particle system for the symbols. Materials come from Resources (made by the setup job).
    void BuildBulb()
    {
        var glassMat = Resources.Load<Material>("RickFX_Bulb");
        var baseMat = Resources.Load<Material>("RickFX_BulbBase");
        var glowMat = Resources.Load<Material>("PollyFX_Glow");
        var beamMat = Resources.Load<Material>("PollyFX_Beam");
        var symMat = Resources.Load<Material>("RickFX_Symbols");
        if (glassMat == null || baseMat == null || glowMat == null || beamMat == null || symMat == null) return;
        Material outline = null;
        foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name == "Outline") { outline = r.sharedMaterial; break; }
        _mpb = new MaterialPropertyBlock();

        _bulb = Pivot("IdeaBulb", transform, bulbPoint);
        _bulbGlass = Prim(PrimitiveType.Sphere, "Glass", _bulb, new Vector3(0, 0.05f, 0), new Vector3(0.34f, 0.34f, 0.34f), glassMat);
        _bulbNeck = Prim(PrimitiveType.Sphere, "Neck", _bulb, new Vector3(0, -0.08f, 0), new Vector3(0.2f, 0.18f, 0.2f), glassMat);
        var cap = Prim(PrimitiveType.Cylinder, "Base", _bulb, new Vector3(0, -0.17f, 0), new Vector3(0.13f, 0.045f, 0.13f), baseMat);
        if (outline != null)
        {
            var hull = Prim(PrimitiveType.Cylinder, "Outline", cap, Vector3.zero, new Vector3(1.15f, 1.25f, 1.15f), outline);
            hull.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Prim(PrimitiveType.Cylinder, "Thread1", _bulb, new Vector3(0, -0.15f, 0), new Vector3(0.136f, 0.005f, 0.136f), outline);
            Prim(PrimitiveType.Cylinder, "Thread2", _bulb, new Vector3(0, -0.19f, 0), new Vector3(0.136f, 0.005f, 0.136f), outline);
            Prim(PrimitiveType.Cylinder, "Tip", _bulb, new Vector3(0, -0.225f, 0), new Vector3(0.07f, 0.015f, 0.07f), outline);
        }
        _core = Prim(PrimitiveType.Quad, "Core", _bulb, new Vector3(0, 0.05f, 0), Vector3.one * 0.3f, glowMat);
        _halo = Prim(PrimitiveType.Quad, "Halo", _bulb, new Vector3(0, 0.05f, 0), Vector3.one, glowMat);

        _rays = Pivot("Rays", _bulb, new Vector3(0, 0.05f, 0));
        _rayLines = new LineRenderer[10];
        for (int i = 0; i < _rayLines.Length; i++)
        {
            float a = Mathf.PI * 2f * i / _rayLines.Length;
            var lr = new GameObject("Ray" + i).AddComponent<LineRenderer>();
            lr.transform.SetParent(_rays, false);
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            lr.SetPosition(0, dir * 0.24f);
            lr.SetPosition(1, dir * (i % 2 == 0 ? 0.42f : 0.35f));
            lr.sharedMaterial = beamMat;
            lr.numCapVertices = 3;
            lr.alignment = LineAlignment.TransformZ;
            lr.widthMultiplier = 0.045f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            _rayLines[i] = lr;
        }

        _light = new GameObject("BulbLight").AddComponent<Light>();
        _light.transform.SetParent(_bulb, false);
        _light.transform.localPosition = new Vector3(0, 0.05f, 0);
        _light.type = LightType.Point;
        _light.color = glowColor;
        _light.range = 3.5f;
        _light.intensity = 0f;
        _light.shadows = LightShadows.None;

        var go = new GameObject("IdeaSymbols");
        go.transform.SetParent(transform, false);
        _symbols = go.AddComponent<ParticleSystem>();
        _symbols.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = _symbols.main;
        main.playOnAwake = false; main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.26f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        main.maxParticles = 80;
        var em = _symbols.emission; em.enabled = false;
        var shape = _symbols.shape; shape.enabled = false;
        var vel = _symbols.velocityOverLifetime;
        vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
        vel.y = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
        var col = _symbols.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var size = _symbols.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(0.18f, 1.2f), new Keyframe(0.32f, 1f), new Keyframe(1, 0.8f)));
        var rot = _symbols.rotationOverLifetime; rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
        var sheet = _symbols.textureSheetAnimation; sheet.enabled = true;
        sheet.numTilesX = 4; sheet.numTilesY = 2;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f);
        sheet.cycleCount = 1;
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = symMat;
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;
        _bulb.gameObject.SetActive(false);
    }

    Transform Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        var col = g.GetComponent<Collider>();
        if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        var r = g.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return g.transform;
    }

    // Eye rings and brows get pivots so they can scale and tilt; pupils and a mouth are added, hidden until a jump.
    void BuildFace()
    {
        var lines = _upper.Find("Lines");
        if (lines == null) return;
        Material black = null;
        var kids = new List<Transform>();
        foreach (Transform c in lines) kids.Add(c);
        foreach (var c in kids)
        {
            if (!c.name.StartsWith("Eye")) continue;
            var r = c.GetComponent<Renderer>();
            if (r != null) black = r.sharedMaterial;
            float side = Mathf.Sign(lines.InverseTransformPoint(c.GetComponent<Renderer>().bounds.center).x);
            string suffix = c.name.Substring(3);
            float ex = 0.137f * side;
            var eyePivot = Pivot("EyePivot" + suffix, lines, new Vector3(ex, 0.664f, 0.29f));
            Transform brow = lines.Find("Brow" + suffix), browPivot = null;
            var pupil = Ball("Pupil" + suffix, eyePivot, Vector3.zero, black);
            c.SetParent(eyePivot, true);
            if (brow != null)
            {
                browPivot = Pivot("BrowPivot" + suffix, lines, new Vector3(0.125f * side, 0.82f, 0.255f));
                brow.SetParent(browPivot, true);
            }
            _face.Add((eyePivot, browPivot, pupil, side, browPivot != null ? browPivot.localPosition : Vector3.zero, Vector3.zero));
        }
        if (black != null) _mouth = Ball("Mouth", lines, new Vector3(0, 0.528f, 0.296f), black);
    }

    Transform Ball(string name, Transform parent, Vector3 pos, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = name;
        var col = g.GetComponent<Collider>();
        if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = Vector3.zero;
        var r = g.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return g.transform;
    }

    static Transform Pivot(string name, Transform parent, Vector3 localPos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        return t;
    }

    static void Move(Transform from, string child, Transform to)
    {
        var t = from.Find(child);
        if (t != null) t.SetParent(to, true);
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;
        Vector3 v = _rb != null ? _rb.linearVelocity : Vector3.zero;
        float speed = new Vector3(v.x, 0, v.z).magnitude;
        bool grounded = _avatar == null || _avatar.Grounded;
        float run = _avatar != null ? _avatar.runSpeed : 6f;
        if (_celT >= 0f) { grounded = CelebrationHop(dt, ref v); speed = 0f; }

        // take-off and landing
        if (_wasGrounded && !grounded && v.y > 0.5f)
        {
            _squashVel += 5f;
            _hatVel.x -= 120f;
            if (spinOnJump) _spinT = 0f;
        }
        if (!_wasGrounded && grounded)
        {
            float impact = Mathf.Clamp01(-_prevVy / 10f);
            _squashVel -= landSquash * 22f * impact + 1.5f;
            _hatVel.x += 160f * impact;
            _pomVel += new Vector2(250f, 120f) * impact;
            _landTimer = 0.22f + 0.25f * impact;
        }
        _wasGrounded = grounded;
        _prevVy = v.y;
        _landTimer = Mathf.Max(0, _landTimer - dt);

        float target = grounded ? Mathf.Clamp01(speed / run * 1.4f) : 0f;
        _blend = Mathf.MoveTowards(_blend, target, dt * 7f);
        if (grounded) _phase += speed * stridePerMeter * dt;
        _air = Mathf.MoveTowards(_air, grounded ? 0f : 1f, dt * 9f);
        _rise = Mathf.MoveTowards(_rise, v.y > 0 ? 1f : 0f, dt * 6f);
        _flap += dt * flailSpeed * _air;
        _spinT = Mathf.Min(1f, _spinT + dt / Mathf.Max(0.05f, spinTime));
        bool operating = _avatar != null && _avatar.Operating;
        _op = Mathf.MoveTowards(_op, operating ? 1f : 0f, dt * 5f);
        _thinkT += dt;
        _bulbVel += (((_op > 0.01f ? 1f : 0f) - _bulbScale) * 220f - _bulbVel * 11f) * dt;   // pops in with an overshoot
        _bulbScale += _bulbVel * dt;

        float sqTarget = grounded ? 0f : (v.y > 0 ? jumpStretch * Mathf.Clamp01(v.y / 7f) : jumpStretch * 0.35f);
        _squashVel += ((sqTarget - _squash) * squashStiffness - _squashVel * squashDamping) * dt;
        _squash = Mathf.Clamp(_squash + _squashVel * dt, -0.4f, 0.35f);

        Vector3 accel = transform.InverseTransformDirection((v - _lastVel) / dt);
        _lastVel = v;

        // idle: only while standing still on the ground
        _idleW = Mathf.MoveTowards(_idleW, grounded ? (1f - _blend) * (1f - _op) : 0f, dt * 3f);
        _idleT += dt;
        _fidgetT += dt;
        if (_idleW > 0.9f && (_fidgetTimer -= dt) <= 0f)
        {
            _fidget = Random.Range(0, 2); _fidgetT = 0f;
            _fidgetTimer = Random.Range(fidgetEvery.x, fidgetEvery.y);
            if (_fidget == 0 && spinOnJump) _spinT = 0f;   // spin hop reuses the jump turn
        }
        Vector2 sec = Pose(_phase, _blend, _air, _rise, _flap, SpinAngle(_spinT), _squash, out float hopY, _op, _thinkT);
        sec += Idle(_idleW, _idleT, _fidget, _fidgetT, ref hopY);
        float hopVel = (hopY - _prevHop) / dt;
        _prevHop = hopY;
        sec += new Vector2(Mathf.Clamp(-hopVel * 20f - accel.z * 1.5f, -25f, 25f), Mathf.Clamp(accel.x * 1.5f, -20f, 20f));
        Spring(ref _hatAng, ref _hatVel, sec, hatStiffness, hatDamping, dt);
        Spring(ref _pomAng, ref _pomVel, _hatAng * pomFollow + new Vector2(-35f * _air * (1 - _rise), 0), pomStiffness, pomDamping, dt);
        ApplySecondary(_hatAng, _pomAng, _air * (1f - _rise));

        ApplySkill(dt, Time.time);
        Expression e = _landTimer > 0 ? Expression.Land : !grounded ? (v.y > 0 ? Expression.Rise : Expression.Fall)
                     : _op > 0.5f ? Expression.Think : Expression.Normal;
        if (_celT >= 0f) e = _landTimer > 0 ? Expression.Land : Expression.Rise;     // thrilled the whole time
        Face(e, 1f - Mathf.Exp(-expressionSpeed * dt), Time.time);
        _expr = e;
        if ((_blinkTimer -= dt) <= 0f)
        {
            _blinkT = 0f;
            bool twice = _blinks++ % 3 == 2;                       // every third blink is a double blink
            _blinkTimer = twice ? 0.22f : Random.Range(blinkEvery.x, blinkEvery.y);
        }
        _blinkT += dt;
        Blink(_blinkT < 0.12f ? Mathf.Sin(Mathf.PI * _blinkT / 0.12f) : 0f);
        if (_celT >= 0f) ApplyCelebration(dt);
    }

    /// <summary>Adds the idle layer. fidget 0 = spin hop, 1 = wave. Returns extra beanie motion; raises hopY by the bounce.</summary>
    public Vector2 Idle(float w, float t, int fidget, float ft, ref float hopY)
    {
        if (w <= 0.001f) return Vector2.zero;
        float beat = Mathf.Abs(Mathf.Sin(t * idleBeat));
        float f = ft < 1.3f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(ft / 1.3f)) * w : 0f;
        float hop = idleBounce * beat * w + (fidget == 0 ? 0.14f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(ft / 0.5f)) * (ft < 0.5f ? w : 0f) : 0f);
        float sq = (beat - 0.6f) * 0.05f * w;
        _hop.localPosition += Vector3.up * hop;
        _hop.localScale = Vector3.Scale(_hop.localScale, new Vector3(1f - sq * 0.5f, 1f + sq, 1f - sq * 0.5f));
        hopY += hop;
        float sway = Mathf.Sin(t * idleBeat * 0.5f) * idleSway * w;
        _upper.localRotation = _upper.localRotation * Quaternion.Euler(0, 0, sway);
        foreach (var (pivot, side) in _arms)
        {
            var swing = Quaternion.Euler(side * Mathf.Sin(t * idleBeat * 0.5f) * idleArms * w, 0, side * 8f * w);
            var r = swing * pivot.localRotation;
            if (fidget == 1 && side > 0 && f > 0f)          // big wave with the +X arm
                r = Quaternion.Slerp(r, Quaternion.Euler(0, 0, side * (140f + Mathf.Sin(ft * 18f) * 25f)), f);
            pivot.localRotation = r;
        }
        return new Vector2(-beat * 4f * w, -sway * 1.6f);
    }

    /// <summary>Squashes the eye rings shut by an amount (0..1) on top of the expression.</summary>
    public void Blink(float amount)
    {
        if (amount <= 0f || _expr == Expression.Land) return;
        float k = 1f - 0.9f * amount;
        foreach (var f in _face) f.eye.localScale = Vector3.Scale(f.eye.localScale, new Vector3(1, k, 1));
    }

    static float SpinAngle(float t) => t >= 1f ? 0f : 360f * (t * t * (3f - 2f * t));

    static void Spring(ref Vector2 x, ref Vector2 vel, Vector2 target, float k, float d, float dt)
    {
        vel += ((target - x) * k - vel * d) * dt;
        x += vel * dt;
    }

    /// <summary>Poses walk + jump. blend = walk strength, air = 0..1 airborne, rise = 1 going up / 0 coming down,
    /// flap = flail phase, spin = degrees of the jump turn, squash = + tall / - flat. Returns the beanie's target angles.</summary>
    public Vector2 Pose(float phase, float blend, float air, float rise, float flap, float spin, float squash, out float hopY, float op = 0f, float thinkT = 0f)
    {
        float s = Mathf.Sin(phase), a = Mathf.Abs(s);
        hopY = a * hopHeight * blend;
        float contact = Mathf.Pow(1f - a, 4f) * blend;
        float apex = a * a * blend;
        float sq = -contact * contactSquash + apex * apexStretch + squash;
        float bounce = op * 0.025f * Mathf.Abs(Mathf.Sin(thinkT * 7f));   // little excited bounces while thinking
        _hop.localPosition = Vector3.up * (hopY + bounce);
        _hop.localScale = new Vector3(1f - sq * 0.5f, 1f + sq, 1f - sq * 0.5f);
        _spin.localRotation = Quaternion.Euler(0, spin, 0);

        float fall = air * (1f - rise), up = air * rise;
        foreach (var (pivot, side) in _arms)
        {
            float wave = Mathf.Sin(flap + side) * 25f;
            float flailZ = Mathf.Sin(flap * 1.3f + side * 2f) * 40f;
            float flailX = Mathf.Sin(flap * 0.9f + side) * 45f;
            float z = side * (armFling * apex + up * (armsUp + wave) + fall * (110f + flailZ));
            float x = side * s * armSwing * blend * (1f - air) + fall * flailX;
            var normal = Quaternion.Euler(x, 0, z);
            // thinking: the arm on the -X side comes up to the chin, the other rests on the hip
            // aim the arm from its rest direction (down and slightly out) towards the chin, or down by the hip
            var rest = new Vector3(0.3f * side, -0.95f, 0f);
            var aim = side < 0 ? new Vector3(-side * 0.6f, 0.2f + Mathf.Sin(thinkT * 3f) * 0.05f, 0.77f) : new Vector3(side * 0.5f, -0.82f, -0.28f);
            var think = Quaternion.FromToRotation(rest, aim);
            pivot.localRotation = Quaternion.Slerp(normal, think, op);
        }
        foreach (var (pivot, side) in _legs)
        {
            float walk = -side * s * legSwing * blend * (1f - air);
            float tuck = -40f * up;
            float pedal = fall * Mathf.Sin(flap + (side > 0 ? Mathf.PI : 0f)) * legPedal;
            pivot.localRotation = Quaternion.Euler(walk + tuck + pedal, 0, side * 14f * air);
        }

        float roll = s * bodyRoll * blend;
        _upper.localPosition = _upperBase;
        _upper.localRotation = Quaternion.Euler(lean * blend - 10f * fall - 4f * op, s * bodyTwist * blend, roll + op * Mathf.Sin(thinkT * 2f) * 7f);
        return new Vector2(0f, -roll * 1.6f);
    }

    /// <summary>Shows, flashes and wobbles the idea bulb, drives its light and emits symbols.</summary>
    public void ApplySkill(float dt, float time)
    {
        if (_bulb == null) return;
        bool show = _op > 0.001f || _bulbScale > 0.02f;
        if (_bulb.gameObject.activeSelf != show) _bulb.gameObject.SetActive(show);
        if (!show) return;
        float flash = 0.5f + 0.5f * Mathf.Pow(Mathf.Abs(Mathf.Sin(time * flashSpeed)), 2.5f);
        _bulb.localPosition = bulbPoint + Vector3.up * Mathf.Sin(time * 3f) * 0.03f;
        _bulb.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 2.3f) * 8f);
        _bulb.localScale = Vector3.one * bulbSize * Mathf.Max(0f, _bulbScale);

        var cam = Camera.main;
        Quaternion face = cam != null ? cam.transform.rotation : Quaternion.identity;
        _core.rotation = face; _halo.rotation = face; _rays.rotation = face;
        _core.localScale = Vector3.one * (0.26f + 0.16f * flash);
        _halo.localScale = Vector3.one * (0.85f + 0.55f * flash);
        _rays.localScale = Vector3.one * (0.85f + 0.3f * flash);

        _mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.72f, 0.86f, 1f, 0.42f), new Color(0.88f, 0.96f, 1f, 0.72f), flash));
        _bulbGlass.GetComponent<Renderer>().SetPropertyBlock(_mpb);
        _bulbNeck.GetComponent<Renderer>().SetPropertyBlock(_mpb);
        _mpb.SetColor("_BaseColor", new Color(0.85f, 0.95f, 1f, 0.95f * flash * _op));
        _core.GetComponent<Renderer>().SetPropertyBlock(_mpb);
        _mpb.SetColor("_BaseColor", new Color(glowColor.r, glowColor.g, glowColor.b, 0.6f * flash * _op));
        _halo.GetComponent<Renderer>().SetPropertyBlock(_mpb);
        var rc = new Color(glowColor.r * 0.8f, glowColor.g, glowColor.b, Mathf.Pow(flash, 3f) * _op);
        foreach (var lr in _rayLines) { lr.startColor = rc; lr.endColor = new Color(rc.r, rc.g, rc.b, rc.a * 0.4f); }

        _light.enabled = true;
        _light.color = glowColor;
        _light.intensity = lightIntensity * flash * _op;

        if (Application.isPlaying && _symbols != null)
        {
            _emitAcc += symbolsPerSecond * dt * _op;
            while (_emitAcc >= 1f) { _emitAcc -= 1f; EmitSymbol(); }
        }
    }

    void EmitSymbol()
    {
        var ep = new ParticleSystem.EmitParams
        {
            position = _bulb.TransformPoint(new Vector3(0, 0.05f, 0)) + Random.insideUnitSphere * 0.25f,
            applyShapeToPosition = false,
        };
        _symbols.Emit(ep, 1);
    }

    /// <summary>For editor previews: the thinking pose, bulb and symbols at a given moment.</summary>
    public void PreviewSkill(float time, int symbols)
    {
        _op = 1f; _bulbScale = 1f;
        Pose(0, 0, 0, 0, 0, 0, 0, out _, 1f, time);
        ApplySkill(0f, time);
        Face(Expression.Think, 1f, time);
        if (_symbols == null) return;
        _symbols.Play();
        for (int i = 0; i < symbols; i++) EmitSymbol();
        _symbols.Simulate(0.7f, true, false, true);
        _symbols.Pause();
    }

    /// <summary>Beanie tilt (and lift while falling) and the pompom's lagging swing.</summary>
    public void ApplySecondary(Vector2 hat, Vector2 pom, float fall)
    {
        if (_beanie != null)
        {
            _beanie.localRotation = _beanieBase * Quaternion.Euler(Mathf.Clamp(hat.x, -hatMaxTilt, hatMaxTilt), 0, Mathf.Clamp(hat.y, -hatMaxTilt, hatMaxTilt));
            _beanie.localPosition = _beanieBasePos + Vector3.up * hatLift * fall;
        }
        if (_pom != null)
            _pom.localRotation = Quaternion.Euler(Mathf.Clamp(pom.x, -pomMaxTilt * 1.6f, pomMaxTilt * 1.6f), 0, Mathf.Clamp(pom.y, -pomMaxTilt, pomMaxTilt));
    }

    /// <summary>Moves the face towards an expression; k = 1 snaps to it.</summary>
    public void Face(Expression e, float k, float time)
    {
        float eyeW = 1, eyeH = 1, browLift = 0, browTilt = 0, pupil = 0, pupilUp = 0, shake = 0, mouthW = 0, mouthH = 0, browAsym = 0, pupilSide = 0;
        switch (e)
        {
            case Expression.Rise: eyeW = 1.4f; eyeH = 1.45f; browLift = 0.012f; browTilt = 0f; pupil = 0.032f; pupilUp = 0.03f; mouthW = 0.24f; mouthH = 0.085f; break;          // thrilled: huge eyes, big grin
            case Expression.Fall: eyeW = 1.3f; eyeH = 1.6f; browLift = 0.018f; browTilt = 22f; pupil = 0.022f; pupilUp = -0.01f; shake = 1f; mouthW = 0.12f; mouthH = 0.12f; break; // panic: screaming O, trembling pupils
            case Expression.Think: eyeW = 1.12f; eyeH = 1.18f; browLift = 0.004f; browAsym = 0.016f; browTilt = 6f; pupil = 0.028f; pupilUp = 0.03f; pupilSide = 0.018f; mouthW = 0.05f; mouthH = 0.045f; break; // pondering: looking up, one brow raised, pursed mouth
            case Expression.Land: eyeW = 1.25f; eyeH = 0.1f; browLift = -0.02f; browTilt = -12f; mouthW = 0.13f; mouthH = 0.014f; break;                                      // squeezed shut
        }
        _eyeW = Mathf.Lerp(_eyeW, eyeW, k); _eyeH = Mathf.Lerp(_eyeH, eyeH, k);
        _browLift = Mathf.Lerp(_browLift, browLift, k); _browTilt = Mathf.Lerp(_browTilt, browTilt, k);
        _pupil = Mathf.Lerp(_pupil, pupil, k); _pupilUp = Mathf.Lerp(_pupilUp, pupilUp, k); _shake = Mathf.Lerp(_shake, shake, k);
        _mouthW = Mathf.Lerp(_mouthW, mouthW, k); _mouthH = Mathf.Lerp(_mouthH, mouthH, k);
        _browAsym = Mathf.Lerp(_browAsym, browAsym, k); _pupilSide = Mathf.Lerp(_pupilSide, pupilSide, k);
        foreach (var f in _face)
        {
            f.eye.localScale = new Vector3(_eyeW, _eyeH, 1f);
            if (f.brow != null)
            {
                f.brow.localPosition = f.browBase + Vector3.up * (_browLift + (f.side > 0 ? _browAsym : 0f));
                f.brow.localRotation = Quaternion.Euler(0, 0, -f.side * _browTilt);   // + raises the inner end (worried)
            }
            Vector3 jitter = new Vector3(Mathf.Sin(time * 47f + f.side), Mathf.Sin(time * 53f), 0) * 0.006f * _shake;
            f.pupil.localPosition = new Vector3(_pupilSide / Mathf.Max(0.2f, _eyeW), _pupilUp / Mathf.Max(0.2f, _eyeH), 0.012f) + jitter;
            float pw = _pupil / Mathf.Max(0.2f, _eyeW), ph = _pupil / Mathf.Max(0.2f, _eyeH);
            f.pupil.localScale = new Vector3(pw, ph, 0.012f);
        }
        if (_mouth != null) _mouth.localScale = new Vector3(_mouthW, _mouthH, 0.02f);
    }
}
