using UnityEngine;

// Procedural animation for Elle's Polly model. Added at runtime by CharacterSkins.
// Walk: arm swing, leg steps, body rock/bob/lean, springy hair with a lagging pencil.
// Jump: stretch on take-off, flapping arms and tucked legs in the air, squash on landing,
//       hair squash and wobble, and facial expressions (excited going up, worried coming down, eyes shut on landing).
// Idle: breathing, a slight sway, blinking, and now and then a fidget (tapping her foot, or looking around).
// Skill: while Polly operates a tool she holds the pencil up and spins it; an orange beam runs from the pencil
//        to the object she is working on, symbols float out of the light, and she makes a thinking face.
// All numbers are tweakable in the Inspector while playing.
public class PollyAnimator : MonoBehaviour
{
    [Header("Walk cycle")]
    [Tooltip("Radians of cycle per metre walked (higher = quicker little steps).")]
    public float stridePerMeter = 2.2f;
    public float armSwing = 35f;
    public float legSwing = 26f;
    public float legLift = 0.05f;
    public float bodyRoll = 4f;
    public float bodyBob = 0.035f;
    public float lean = 5f;

    [Header("Jump")]
    public float armRaise = 55f;      // degrees the arms lift in the air
    public float armFlap = 30f;       // degrees of up/down flapping on top of that
    public float flapSpeed = 16f;     // radians per second
    public float legTuck = 18f;
    public float stretch = 0.09f;     // body stretch while rising
    public float landSquash = 0.22f;  // body squash on a hard landing
    public float squashStiffness = 180f;
    public float squashDamping = 11f;

    [Header("Hair and pencil")]
    public float hairStiffness = 70f;
    public float hairDamping = 7f;
    public float hairFollow = 1.4f;
    public float hairMaxTilt = 3f;
    public float pencilStiffness = 45f;
    public float pencilDamping = 4f;
    public float pencilSwing = 2.5f;
    public float pencilMaxSwing = 14f;

    [Header("Skill (thinking)")]
    public float armHold = 120f;      // degrees the right arm lifts towards the pencil
    [Tooltip("Where the spinning pencil floats, in the model's own space (above the raised right hand, clear of the hair).")]
    public Vector3 holdPoint = new Vector3(0.6f, 1.36f, 0.1f);
    public float heldPencilScale = 0.55f;
    public float spinSpeed = 720f;    // degrees per second
    public float symbolsPerSecond = 5f;
    public Color beamColor = new Color(1f, 0.55f, 0.1f, 0.9f);

    [Header("Idle")]
    public float breathe = 0.015f;
    public float idleSway = 1.5f;
    public Vector2 blinkEvery = new Vector2(2.5f, 5.5f);
    public Vector2 fidgetEvery = new Vector2(6f, 10f);

    [Header("Face")]
    public float expressionSpeed = 16f;

    public enum Expression { Normal, Rise, Fall, Land, Think }

    Pipeline.Avatar _avatar;
    Pipeline.ToolBelt _belt;
    Rigidbody _rb;
    Transform _pencilObj, _glow;
    Vector3 _pencilRestPos;
    Quaternion _pencilRestRot;
    LineRenderer _beam;
    ParticleSystem _symbols;
    MaterialPropertyBlock _mpb;
    float _op, _spin, _emitAcc;
    float _idleW, _idleT, _blinkTimer = 3f, _blinkT = 1f, _fidgetTimer = 7f, _fidgetT = 9f;
    int _fidget;
    Expression _expr;
    Vector3? _previewTarget;
    readonly Vector3[] _beamPts = new Vector3[24];
    Transform _upper, _hair, _pencil, _armL, _armR, _legL, _legR, _eyeL, _eyeR, _browL, _browR, _mouth;
    Quaternion _armLBase, _armRBase;
    Vector3 _upperBase, _legLBase, _legRBase, _browLBase, _browRBase, _baseScale;
    float _phase, _blend, _air, _flap;
    Vector2 _hairAng, _hairVel, _pencilAng, _pencilVel;
    float _squash, _squashVel, _hairSq, _hairSqVel, _landTimer, _prevVy;
    bool _wasGrounded = true, _built;
    Vector3 _lastVel;
    // current face values
    float _browLift, _browTilt = 1f, _eyeW = 1f, _eyeH = 1f, _mouthW, _mouthH;
    // celebration (after publishing): hops in place facing the camera, arms up, a high five with the partner
    float _celT = -1f, _celDur, _celY, _celVy, _celWait;
    Vector3 _celBase;
    Transform _celPartner;
    public bool Celebrating => _celT >= 0f;
    public static readonly Vector2 HighFive = new Vector2(1.25f, 2.0f);   // seconds into the celebration

    public void Celebrate(float duration, Transform partner)
    {
        if (_celT >= 0f) return;
        _celT = 0f; _celDur = duration; _celPartner = partner;
        _celBase = transform.localPosition; _celY = 0f; _celVy = 0f; _celWait = 0.2f;
    }

    // a virtual hop: returns the fake velocity and whether the feet are down, so the normal jump code reacts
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
        bool hi5 = _celT > HighFive.x - 0.25f && _celT < HighFive.y;
        if (_celY <= 0f && _celVy <= 0f)
        {
            _celWait -= dt;
            if (_celWait <= 0f && !hi5) { _celVy = 3.8f; _celWait = 0.16f; }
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
        bool hi5 = _celT > HighFive.x - 0.25f && _celT < HighFive.y;
        float partnerSide = 1f;
        if (_celPartner != null) partnerSide = Mathf.Sign(transform.InverseTransformPoint(_celPartner.position).x + 1e-4f);
        foreach (var (arm, b) in new[] { (_armL, _armLBase), (_armR, _armRBase) })
        {
            if (arm == null) continue;
            float side = Mathf.Sign(arm.localPosition.x + 1e-4f);
            Quaternion r;
            if (hi5) r = side == partnerSide ? Quaternion.Euler(-10f, 0, side * 150f) : Quaternion.Euler(0, 0, side * 12f);   // high five / hand on hip
            else r = Quaternion.Euler(0, 0, side * (145f + 18f * Mathf.Sin(_celT * 13f + side)));                       // arms up in a V, waving
            arm.localRotation = Quaternion.Slerp(arm.localRotation, r * b, Mathf.Clamp01(_celT / 0.2f));
        }
    }

    void Awake()
    {
        _avatar = GetComponentInParent<Pipeline.Avatar>();
        _rb = _avatar != null ? _avatar.GetComponent<Rigidbody>() : null;
        _belt = _avatar != null ? _avatar.GetComponent<Pipeline.ToolBelt>() : null;
        Build();
    }

    public void Build()
    {
        if (_built) return;
        _built = true;
        var root = transform;
        _baseScale = root.localScale;
        _upper = Pivot("UpperPivot", root, new Vector3(0, 0.168f, 0));
        _armL = root.Find("Arm_L"); _armR = root.Find("Arm_R");
        var face = root.Find("Face");
        foreach (var n in new[] { "Body", "Overalls", "Face", "Arm_L", "Arm_R" }) Move(root, n, _upper);
        _hair = Pivot("HairPivot", _upper, new Vector3(0, 1.086f - 0.168f, 0));
        Move(root, "Hair", _hair);
        _pencil = Pivot("PencilPivot", _hair, new Vector3(-0.0275f, 0.129f, -0.06f));
        Move(root, "Pencil", _pencil);
        _pencilObj = _pencil.Find("Pencil");
        if (_pencilObj != null) { _pencilRestPos = _pencilObj.localPosition; _pencilRestRot = _pencilObj.localRotation; }
        _legL = Pivot("LegPivot_L", root, new Vector3(-0.2f, 0.168f, 0));
        _legR = Pivot("LegPivot_R", root, new Vector3(0.2f, 0.168f, 0));
        Move(root, "Leg_L", _legL); Move(root, "Leg_R", _legR);
        _upperBase = _upper.localPosition; _legLBase = _legL.localPosition; _legRBase = _legR.localPosition;
        _armLBase = _armL != null ? _armL.localRotation : Quaternion.identity;
        _armRBase = _armR != null ? _armR.localRotation : Quaternion.identity;

        // face: eye pivots (eye + its shines scale together), brows, and a hidden mouth
        if (face != null)
        {
            _eyeL = Pivot("EyePivot_L", face, new Vector3(-0.17f, 0.741f, 0.312f));
            _eyeR = Pivot("EyePivot_R", face, new Vector3(0.17f, 0.741f, 0.312f));
            foreach (var n in new[] { "Eye_L", "EyeShine_L1", "EyeShine_L2" }) Move(face, n, _eyeL);
            foreach (var n in new[] { "Eye_R", "EyeShine_R1", "EyeShine_R2" }) Move(face, n, _eyeR);
            _browL = face.Find("Brow_L"); _browR = face.Find("Brow_R");
            if (_browL != null) _browLBase = _browL.localPosition;
            if (_browR != null) _browRBase = _browR.localPosition;
            var mouth = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mouth.name = "Mouth";
            var col = mouth.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            mouth.transform.SetParent(face, false);
            mouth.transform.localPosition = new Vector3(0, 0.585f, 0.312f);
            mouth.transform.localScale = Vector3.zero;
            var mr = mouth.GetComponent<MeshRenderer>();
            var eye = _eyeL.GetComponentInChildren<Renderer>();
            if (eye != null) mr.sharedMaterial = eye.sharedMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _mouth = mouth.transform;
        }
        BuildFX();
    }

    // Orange beam, glow and floating symbols. Materials live in Resources (made by the setup job).
    void BuildFX()
    {
        var glowMat = Resources.Load<Material>("PollyFX_Glow");
        var beamMat = Resources.Load<Material>("PollyFX_Beam");
        var symMat = Resources.Load<Material>("PollyFX_Symbols");
        if (glowMat == null || beamMat == null || symMat == null) return;
        _mpb = new MaterialPropertyBlock();

        _beam = new GameObject("ThinkBeam").AddComponent<LineRenderer>();
        _beam.transform.SetParent(transform, false);
        _beam.useWorldSpace = true;
        _beam.positionCount = _beamPts.Length;
        _beam.sharedMaterial = beamMat;
        _beam.textureMode = LineTextureMode.Stretch;
        _beam.alignment = LineAlignment.View;
        _beam.numCapVertices = 4;
        _beam.widthCurve = new AnimationCurve(new Keyframe(0, 0.07f), new Keyframe(0.2f, 0.16f), new Keyframe(1, 0.08f));
        _beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _beam.receiveShadows = false;
        _beam.enabled = false;

        var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        glow.name = "ThinkGlow";
        var gc = glow.GetComponent<Collider>();
        if (Application.isPlaying) Destroy(gc); else DestroyImmediate(gc);
        glow.transform.SetParent(transform, false);
        var gr = glow.GetComponent<MeshRenderer>();
        gr.sharedMaterial = glowMat;
        gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        gr.receiveShadows = false;
        glow.SetActive(false);
        _glow = glow.transform;

        var go = new GameObject("ThinkSymbols");
        go.transform.SetParent(transform, false);
        _symbols = go.AddComponent<ParticleSystem>();
        _symbols.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = _symbols.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.9f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.27f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
        main.maxParticles = 80;
        var em = _symbols.emission; em.enabled = false;
        var shape = _symbols.shape; shape.enabled = false;
        var vel = _symbols.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
        vel.y = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
        var col = _symbols.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var size = _symbols.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.2f, 1.1f), new Keyframe(0.35f, 1f), new Keyframe(1, 0.8f)));
        var rot = _symbols.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
        var sheet = _symbols.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = 4; sheet.numTilesY = 2;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f);   // a random symbol per particle, held for its life
        sheet.cycleCount = 1;
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = symMat;
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;
    }

    static Transform Pivot(string name, Transform parent, Vector3 localPos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        return t;
    }

    static void Move(Transform root, string child, Transform to)
    {
        var t = root.Find(child);
        if (t != null) t.SetParent(to, true);
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;
        Vector3 v = _rb != null ? _rb.linearVelocity : Vector3.zero;
        float speed = new Vector3(v.x, 0, v.z).magnitude;
        bool grounded = _avatar == null || _avatar.Grounded;
        float run = _avatar != null ? _avatar.runSpeed : 4.6f;
        if (_celT >= 0f) { grounded = CelebrationHop(dt, ref v); speed = 0f; }

        // take-off and landing events
        if (_wasGrounded && !grounded && v.y > 0.5f)
        {
            _squashVel += 3.5f;      // stretch up
            _hairSqVel += 4f;        // hair squashed by inertia
            _hairVel.x -= 60f;
        }
        if (!_wasGrounded && grounded)
        {
            float impact = Mathf.Clamp01(-_prevVy / 10f);
            _squashVel -= (landSquash * 18f) * impact + 1f;
            _hairSqVel += 6f * impact + 1f;
            _hairVel.x += 80f * impact;
            _landTimer = 0.18f + 0.22f * impact;
        }
        _wasGrounded = grounded;
        _prevVy = v.y;
        _landTimer = Mathf.Max(0, _landTimer - dt);

        // walk and air blends
        float target = grounded ? Mathf.Clamp01(speed / run * 1.3f) : 0.15f;
        _blend = Mathf.MoveTowards(_blend, target, dt * 6f);
        if (grounded) _phase += speed * stridePerMeter * dt;
        _air = Mathf.MoveTowards(_air, grounded ? 0f : 1f, dt * 8f);
        bool operating = _avatar != null && _avatar.Operating;
        _op = Mathf.MoveTowards(_op, operating ? 1f : 0f, dt * 5f);
        _spin += spinSpeed * dt * _op;
        _flap += dt * flapSpeed * _air;

        // body squash/stretch spring
        float sqTarget = grounded ? 0f : (v.y > 0 ? stretch * Mathf.Clamp01(v.y / 6f) : stretch * 0.3f);
        _squashVel += ((sqTarget - _squash) * squashStiffness - _squashVel * squashDamping) * dt;
        _squash = Mathf.Clamp(_squash + _squashVel * dt, -0.3f, 0.3f);
        _hairSqVel += ((0f - _hairSq) * 120f - _hairSqVel * 8f) * dt;
        _hairSq = Mathf.Clamp(_hairSq + _hairSqVel * dt, -0.3f, 0.4f);

        Vector3 accel = transform.InverseTransformDirection((v - _lastVel) / dt);
        _lastVel = v;

        Vector2 hairTarget = Pose(_phase, _blend, _air, _flap, _op);
        // idle: only while standing still on the ground
        _idleW = Mathf.MoveTowards(_idleW, grounded ? (1f - _blend) * (1f - _op) : 0f, dt * 3f);
        _idleT += dt;
        _fidgetT += dt;
        if (_idleW > 0.9f && (_fidgetTimer -= dt) <= 0f)
        {
            _fidget = Random.Range(0, 2); _fidgetT = 0f;
            _fidgetTimer = Random.Range(fidgetEvery.x, fidgetEvery.y);
        }
        hairTarget += Idle(_idleW, _idleT, _fidget, _fidgetT);
        hairTarget += new Vector2(Mathf.Clamp(-accel.z * 1.2f, -15f, 15f), Mathf.Clamp(accel.x * 1.2f, -15f, 15f));
        Spring(ref _hairAng, ref _hairVel, hairTarget, hairStiffness, hairDamping, dt);
        Spring(ref _pencilAng, ref _pencilVel, _hairAng, pencilStiffness, pencilDamping, dt);
        ApplySecondary(_hairAng, _pencilAng);
        ApplySquash(_squash, _hairSq);
        ApplySkill(dt);

        Expression e = _landTimer > 0 ? Expression.Land : !grounded ? (v.y > 0 ? Expression.Rise : Expression.Fall)
                     : _op > 0.5f ? Expression.Think : Expression.Normal;
        if (_celT >= 0f) e = _landTimer > 0 ? Expression.Land : Expression.Rise;     // all smiles
        Face(e, 1f - Mathf.Exp(-expressionSpeed * dt));
        _expr = e;
        if ((_blinkTimer -= dt) <= 0f) { _blinkT = 0f; _blinkTimer = Random.Range(blinkEvery.x, blinkEvery.y); }
        _blinkT += dt;
        Blink(_blinkT < 0.14f ? Mathf.Sin(Mathf.PI * _blinkT / 0.14f) : 0f);
        if (_celT >= 0f) ApplyCelebration(dt);
    }

    /// <summary>Adds the idle layer on top of the current pose. fidget 0 = tap foot, 1 = look around. Returns extra hair motion.</summary>
    public Vector2 Idle(float w, float t, int fidget, float ft)
    {
        if (w <= 0.001f) { _upper.localScale = Vector3.one; return Vector2.zero; }
        float b = Mathf.Sin(t * 2.2f);
        _upper.localScale = new Vector3(1f - breathe * 0.5f * b * w, 1f + breathe * b * w, 1f - breathe * 0.5f * b * w);
        float roll = Mathf.Sin(t * 0.9f) * idleSway * w, look = 0f;
        // fidgets last about 1.6 s and ease in and out
        float f = ft < 1.6f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(ft / 1.6f)) * w : 0f;
        if (fidget == 0)
        {
            float tap = Mathf.Max(0f, Mathf.Sin(ft * 14f)) * f;   // quick taps of the right foot
            _legR.localRotation = Quaternion.Euler(-14f * tap, 0, 0) * _legR.localRotation;
            _legR.localPosition += Vector3.up * 0.03f * tap;
        }
        else look = Mathf.Sin(ft * 3.9f) * 22f * f;                // turn to look left and right
        _upper.localRotation = _upper.localRotation * Quaternion.Euler(0, look, roll);
        if (_armL != null) _armL.localRotation = Quaternion.Euler(0, 0, -3f * b * w) * _armL.localRotation;
        if (_armR != null) _armR.localRotation = Quaternion.Euler(0, 0, 3f * b * w) * _armR.localRotation;
        return new Vector2(b * 1.5f * w, -roll * hairFollow + look * 0.15f);
    }

    /// <summary>Closes the eyes by an amount (0..1) on top of the expression, except when they are already shut.</summary>
    public void Blink(float amount)
    {
        if (_eyeL == null || _expr == Expression.Land || amount <= 0f) return;
        float k = 1f - 0.9f * amount;
        _eyeL.localScale = Vector3.Scale(_eyeL.localScale, new Vector3(1, k, 1));
        _eyeR.localScale = Vector3.Scale(_eyeR.localScale, new Vector3(1, k, 1));
    }

    static void Spring(ref Vector2 x, ref Vector2 vel, Vector2 target, float k, float d, float dt)
    {
        vel += ((target - x) * k - vel * d) * dt;
        x += vel * dt;
    }

    /// <summary>Poses arms, legs and body. blend = walk strength, air = 0..1 in the air, flap = flap phase. Returns the hair's target angles.</summary>
    public Vector2 Pose(float phase, float blend, float air, float flap, float op = 0f)
    {
        float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
        float raise = air * (armRaise + armFlap * Mathf.Sin(flap));
        // left leg forward while the left arm goes back; in the air both arms lift and flap;
        // using a skill, the right arm holds the pencil up high
        if (_armL != null) _armL.localRotation = Quaternion.Euler(s * armSwing * blend, 0, 0) * Quaternion.Euler(0, 0, -raise - 12f * op) * _armLBase;
        if (_armR != null) _armR.localRotation = Quaternion.Euler(-s * armSwing * blend * (1f - op), 0, 0) * Quaternion.Euler(0, 0, Mathf.Lerp(raise, armHold, op)) * _armRBase;
        _legL.localRotation = Quaternion.Euler(-s * legSwing * blend - legTuck * air, 0, 0);
        _legR.localRotation = Quaternion.Euler(s * legSwing * blend - legTuck * air, 0, 0);
        _legL.localPosition = _legLBase + Vector3.up * (Mathf.Max(0, c) * legLift * blend + 0.03f * air);
        _legR.localPosition = _legRBase + Vector3.up * (Mathf.Max(0, -c) * legLift * blend + 0.03f * air);
        float roll = s * bodyRoll * blend;
        _upper.localPosition = _upperBase + Vector3.up * (1f - Mathf.Abs(s)) * bodyBob * blend;
        _upper.localRotation = Quaternion.Euler(lean * blend, 0, roll);
        return new Vector2(c * 6f * blend + Mathf.Sin(flap) * 7f * air, -roll * hairFollow + Mathf.Cos(flap * 0.5f) * 3f * air);
    }

    /// <summary>Hair angles (x = front/back, y = side to side) and the pencil's lagging copy of them.</summary>
    public void ApplySecondary(Vector2 hair, Vector2 pencil)
    {
        _hair.localRotation = Quaternion.Euler(Mathf.Clamp(hair.x, -10f, 10f), 0, Mathf.Clamp(hair.y, -hairMaxTilt, hairMaxTilt));
        Vector2 lag = pencil - hair;
        float yaw = Mathf.Clamp((pencil.y + lag.y) * pencilSwing, -pencilMaxSwing, pencilMaxSwing);
        float wobble = Mathf.Clamp(lag.y * 0.6f, -2f, 2f);
        _pencil.localRotation = Quaternion.Euler(Mathf.Clamp(lag.x, -4f, 4f), yaw, wobble);
    }

    /// <summary>Holds and spins the pencil, and drives the beam, glow and symbols (op = 0..1).</summary>
    public void ApplySkill(float dt)
    {
        if (_pencilObj == null) return;
        _pencilObj.localPosition = _pencilRestPos;
        _pencilObj.localRotation = _pencilRestRot;
        _pencilObj.localScale = Vector3.one;
        bool fx = _beam != null;
        if (_op <= 0.001f)
        {
            if (fx) { _beam.enabled = false; _glow.gameObject.SetActive(false); }
            return;
        }
        float e = _op * _op * (3f - 2f * _op);
        Vector3 up = transform.up;
        float time = Application.isPlaying ? Time.time : 0.3f;
        // the pencil floats above the raised hand, shrinks a little and spins like a propeller
        Vector3 center = transform.TransformPoint(holdPoint) + up * Mathf.Sin(time * 3f) * 0.03f;
        Quaternion held = Quaternion.AngleAxis(_spin, up) * transform.rotation * Quaternion.Euler(0, 0, 90);
        _pencilObj.localScale = Vector3.one * Mathf.Lerp(1f, heldPencilScale, e);
        float half = 0.5315f * _pencilObj.lossyScale.y;
        Vector3 heldPos = center - held * Vector3.up * half;
        _pencilObj.position = Vector3.Lerp(_pencilObj.position, heldPos, e);
        _pencilObj.rotation = Quaternion.Slerp(_pencilObj.rotation, held, e);
        if (!fx) return;

        // beam: a glowing arc from the spinning pencil to what Polly is working on
        Vector3 target = _previewTarget ?? (_belt != null && _belt.Active != null ? _belt.Active.Anchor : center + up * 1.0f + transform.forward * 0.8f);
        float dist = Vector3.Distance(center, target);
        Vector3 ctrl = (center + target) * 0.5f + up * (0.3f + 0.12f * dist);
        Vector3 side = Vector3.Cross(target - center, up).normalized;
        for (int i = 0; i < _beamPts.Length; i++)
        {
            float t = i / (_beamPts.Length - 1f);
            _beamPts[i] = Bezier(center, ctrl, target, t) + side * Mathf.Sin(t * Mathf.PI * 3f + time * 9f) * 0.035f * Mathf.Sin(t * Mathf.PI);
        }
        _beam.enabled = true;
        _beam.SetPositions(_beamPts);
        _beam.widthMultiplier = e * (0.9f + 0.15f * Mathf.Sin(time * 23f));
        var bc = beamColor; bc.a *= e;
        _beam.startColor = bc; _beam.endColor = new Color(bc.r, bc.g * 1.2f, bc.b, bc.a * 0.75f);

        // glow around the pencil, always facing the camera
        _glow.gameObject.SetActive(true);
        _glow.position = center;
        var cam = Camera.main;
        if (cam != null) _glow.rotation = cam.transform.rotation;
        _glow.localScale = Vector3.one * (0.75f + 0.08f * Mathf.Sin(time * 8f)) * e / Mathf.Max(0.01f, transform.lossyScale.x);
        _mpb.SetColor("_BaseColor", new Color(1f, 0.6f, 0.15f, 0.85f * e));
        _glow.GetComponent<Renderer>().SetPropertyBlock(_mpb);

        // symbols drift out of the light
        if (Application.isPlaying && _symbols != null)
        {
            _emitAcc += symbolsPerSecond * dt * e;
            while (_emitAcc >= 1f) { _emitAcc -= 1f; EmitSymbol(center, ctrl, target); }
        }
    }

    static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t) => Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);

    void EmitSymbol(Vector3 a, Vector3 ctrl, Vector3 b)
    {
        float t = Random.value * Random.value;   // more symbols near the pencil
        var ep = new ParticleSystem.EmitParams
        {
            position = Bezier(a, ctrl, b, t) + Random.insideUnitSphere * 0.15f,
            applyShapeToPosition = false,
        };
        _symbols.Emit(ep, 1);
    }

    /// <summary>For editor previews: show the skill pose and effects at full strength, aimed at a point.</summary>
    public void PreviewSkill(Vector3 target, float spin, int symbols)
    {
        _op = 1f; _spin = spin; _previewTarget = target;
        Pose(0, 0, 0, 0, 1f);
        ApplySkill(0f);
        Face(Expression.Think, 1f);
        if (_symbols == null) return;
        Vector3 center = _glow.position;
        Vector3 ctrl = (center + target) * 0.5f + transform.up * (0.3f + 0.12f * Vector3.Distance(center, target));
        _symbols.Play();
        for (int i = 0; i < symbols; i++) EmitSymbol(center, ctrl, target);
        _symbols.Simulate(0.6f, true, false, true);
        _symbols.Pause();
    }

    /// <summary>body: + stretches tall, - squashes flat. hair: + squashes the hair down.</summary>
    public void ApplySquash(float body, float hair)
    {
        transform.localScale = Vector3.Scale(_baseScale, new Vector3(1f - body * 0.5f, 1f + body, 1f - body * 0.5f));
        _hair.localScale = new Vector3(1f + hair * 0.3f, 1f - hair, 1f + hair * 0.3f);
    }

    /// <summary>Moves the face towards an expression; k = 1 snaps to it.</summary>
    public void Face(Expression e, float k)
    {
        float browLift = 0, browTilt = 1, eyeW = 1, eyeH = 1, mouthW = 0, mouthH = 0;
        switch (e)
        {
            case Expression.Rise: browLift = 0.035f; browTilt = 0f; eyeW = 1.1f; eyeH = 1.12f; mouthW = 0.07f; mouthH = 0.06f; break;  // excited
            case Expression.Fall: browLift = 0.025f; browTilt = -0.8f; eyeW = 0.95f; eyeH = 1.22f; mouthW = 0.08f; mouthH = 0.095f; break; // worried
            case Expression.Land: browLift = -0.015f; browTilt = 1.4f; eyeW = 1.1f; eyeH = 0.14f; mouthW = 0.07f; mouthH = 0.014f; break;  // eyes squeezed shut
            case Expression.Think: browLift = -0.012f; browTilt = 1.5f; eyeW = 1.05f; eyeH = 0.5f; mouthW = 0.035f; mouthH = 0.012f; break; // narrowed eyes, focused
        }
        _browLift = Mathf.Lerp(_browLift, browLift, k); _browTilt = Mathf.Lerp(_browTilt, browTilt, k);
        _eyeW = Mathf.Lerp(_eyeW, eyeW, k); _eyeH = Mathf.Lerp(_eyeH, eyeH, k);
        _mouthW = Mathf.Lerp(_mouthW, mouthW, k); _mouthH = Mathf.Lerp(_mouthH, mouthH, k);
        if (_eyeL != null) { _eyeL.localScale = new Vector3(_eyeW, _eyeH, 1); _eyeR.localScale = new Vector3(_eyeW, _eyeH, 1); }
        // brows: base tilt is 26 degrees (angry); 0 = flat, negative = worried
        if (_browL != null) { _browL.localPosition = _browLBase + Vector3.up * _browLift; _browL.localRotation = Quaternion.Euler(0, 0, -26f * _browTilt); }
        if (_browR != null) { _browR.localPosition = _browRBase + Vector3.up * _browLift; _browR.localRotation = Quaternion.Euler(0, 0, 26f * _browTilt); }
        if (_mouth != null) _mouth.localScale = new Vector3(_mouthW, _mouthH, 0.02f);
    }
}
