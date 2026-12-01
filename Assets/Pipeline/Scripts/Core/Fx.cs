using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Small particle bursts for feedback, in the poster's flat style: soft round dots that pop and
    /// fade. One shared particle system is re-used for every burst (Emit with per-burst settings), so
    /// effects cost nothing when idle.
    /// - <see cref="Snap"/>: a part matched its ghost (mint and cream sparkle ring).
    /// - <see cref="Dust"/>: an artist landed (a few cream puffs).
    /// - <see cref="Poof"/>: an artist fell or was put back (lavender puff).
    /// - <see cref="Confetti"/>: a department was published (coral, cream and mint).
    /// </summary>
    public static class Fx
    {
        static ParticleSystem _ps;
        static Material _mat;
        public static int Bursts { get; private set; }

        static ParticleSystem System()
        {
            if (_ps != null) return _ps;
            var go = new GameObject("Fx") { hideFlags = HideFlags.DontSave };
            Object.DontDestroyOnLoad(go);
            _ps = go.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            var emission = _ps.emission; emission.enabled = false;
            var shape = _ps.shape; shape.enabled = false;
            var col = _ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = _ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(0.2f, 1f), new Keyframe(1, 0.2f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Material();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _ps.Play();
            return _ps;
        }

        static Material Material()
        {
            if (_mat != null) return _mat;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            _mat = new Material(shader) { name = "Fx (Dots)", hideFlags = HideFlags.DontSave };
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16, 16));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(14.5f - d)));
            }
            tex.Apply();
            _mat.mainTexture = tex;
            if (_mat.HasProperty("_BaseMap")) _mat.SetTexture("_BaseMap", tex);
            // transparent, alpha-blended
            if (_mat.HasProperty("_Surface")) _mat.SetFloat("_Surface", 1f);
            _mat.SetOverrideTag("RenderType", "Transparent");
            _mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _mat.SetFloat("_ZWrite", 0f);
            _mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _mat.renderQueue = 3100;
            return _mat;
        }

        static void Emit(Vector3 at, int count, Color[] colors, float speed, float size, float life, float up = 0f, float gravity = 0f, float ring = 0f)
        {
            if (!Application.isPlaying) return;
            Bursts++;
            var ps = System();
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                if (ring > 0f) { float a = i * Mathf.PI * 2f / count; dir = new Vector3(Mathf.Cos(a), 0.25f, Mathf.Sin(a)); }
                dir.y = Mathf.Abs(dir.y) + up;
                var p = new ParticleSystem.EmitParams
                {
                    position = at + (ring > 0f ? new Vector3(dir.x, 0, dir.z) * ring : Vector3.zero),
                    velocity = dir.normalized * speed * Random.Range(0.7f, 1.2f),
                    startColor = colors[Random.Range(0, colors.Length)],
                    startSize = size * Random.Range(0.7f, 1.25f),
                    startLifetime = life * Random.Range(0.75f, 1.2f),
                };
                ps.Emit(p, 1);
            }
        }

        public static void Snap(Vector3 at) =>
            Emit(at, 26, new[] { Palette.Mint, Palette.Cream, Palette.Mint, Palette.Butter }, 3.2f, 0.28f, 0.7f, up: 0.3f, ring: 0.6f);

        public static void Dust(Vector3 feet) =>
            Emit(feet + Vector3.up * 0.1f, 7, new[] { Palette.Cream, Palette.WithAlpha(Palette.Cream, 0.7f) }, 1.4f, 0.32f, 0.4f, ring: 0.25f);

        public static void Poof(Vector3 at) =>
            Emit(at, 18, new[] { Palette.Lavender, Palette.LavenderSoft, Palette.Cream }, 2.2f, 0.4f, 0.6f, up: 0.2f);

        public static void Confetti(Vector3 at) =>
            Emit(at + Vector3.up * 1.5f, 60, new[] { Palette.Coral, Palette.Cream, Palette.Mint, Palette.Butter, Palette.Polly, Palette.RickBright }, 5f, 0.3f, 1.6f, up: 0.8f, gravity: 0.6f);
    }
}
