using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Drawing helpers for the MEOW-MUNCH-themed interface: rounded cards and pills (9-sliced from one
    /// generated texture, so corners stay crisp at any size), "sticker" pills with a coloured rim, and
    /// a paw-print icon drawn in code. Everything is flat colour, like the poster backdrop.
    /// </summary>
    public static class UiSkin
    {
        const int TexSize = 64, Radius = 22;
        static Texture2D _round, _paw;
        static GUIStyle _roundStyle;

        /// <summary>
        /// The colour to hand IMGUI so the screen shows <paramref name="c"/>. In a linear-colour-space
        /// project IMGUI gamma-encodes what it's given, which washed the interface out (plum #21162E
        /// came out as #6C5B7B); converting to linear first cancels that.
        /// </summary>
        public static Color Ui(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? new Color(c.linear.r, c.linear.g, c.linear.b, c.a) : c;

        public static Texture2D Paw => _paw != null ? _paw : (_paw = MakePaw());

        static GUIStyle RoundStyle
        {
            get
            {
                if (_roundStyle != null && _round != null) return _roundStyle;
                _round = MakeRound();
                _roundStyle = new GUIStyle { normal = { background = _round }, border = new RectOffset(Radius, Radius, Radius, Radius) };
                return _roundStyle;
            }
        }

        /// <summary>A filled rounded rectangle. <paramref name="radius"/> is in screen pixels.</summary>
        public static void Round(Rect r, Color c, float radius)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0f || r.height <= 0f) return;
            radius = Mathf.Min(radius, r.height * 0.5f, r.width * 0.5f);
            // The 9-slice border is fixed in texture pixels; scale the drawing so the corner matches radius.
            float k = Mathf.Max(0.01f, radius / Radius);
            var old = GUI.color;
            var m = GUI.matrix;
            GUI.color = Ui(c);
            GUIUtility.ScaleAroundPivot(new Vector2(k, k), r.position);
            RoundStyle.Draw(new Rect(r.x, r.y, r.width / k, r.height / k), false, false, false, false);
            GUI.matrix = m;
            GUI.color = old;
        }

        /// <summary>A pill (fully rounded ends).</summary>
        public static void Pill(Rect r, Color c) => Round(r, c, r.height * 0.5f);

        /// <summary>A sticker: a pill with a coloured rim, like a die-cut label on the poster.</summary>
        public static void Sticker(Rect r, Color fill, Color rim, float rimWidth)
        {
            Pill(new Rect(r.x - rimWidth, r.y - rimWidth, r.width + 2 * rimWidth, r.height + 2 * rimWidth), rim);
            Pill(r, fill);
        }

        public static void Icon(Rect r, Texture2D tex, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = Ui(c);
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        public static void Fill(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = Ui(c);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        // ---------- generated textures ----------

        static Texture2D MakeRound()
        {
            var t = NewTex(TexSize);
            var px = new Color[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            for (int x = 0; x < TexSize; x++)
            {
                // distance outside the rounded rect inset by Radius
                float cx = Mathf.Clamp(x + 0.5f, Radius, TexSize - Radius), cy = Mathf.Clamp(y + 0.5f, Radius, TexSize - Radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                px[y * TexSize + x] = new Color(1, 1, 1, Mathf.Clamp01(Radius - d + 0.5f));
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>A paw print: one big pad and four toes, anti-aliased.</summary>
        static Texture2D MakePaw()
        {
            const int n = 64;
            var t = NewTex(n);
            var px = new Color[n * n];
            var blobs = new (Vector2 c, Vector2 r)[]
            {
                (new Vector2(32, 22), new Vector2(15, 12.5f)),  // pad
                (new Vector2(13, 38), new Vector2(6.5f, 8)),    // toes
                (new Vector2(24, 49), new Vector2(6.5f, 8.5f)),
                (new Vector2(40, 49), new Vector2(6.5f, 8.5f)),
                (new Vector2(51, 38), new Vector2(6.5f, 8)),
            };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float a = 0f;
                var p = new Vector2(x + 0.5f, y + 0.5f);
                foreach (var (c, r) in blobs)
                {
                    Vector2 q = new Vector2((p.x - c.x) / r.x, (p.y - c.y) / r.y);
                    float edge = (1f - q.magnitude) * Mathf.Min(r.x, r.y); // ~pixels inside the ellipse
                    a = Mathf.Max(a, Mathf.Clamp01(edge + 0.5f));
                }
                px[y * n + x] = new Color(1, 1, 1, a);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static Texture2D NewTex(int n) => new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
        };
    }
}
