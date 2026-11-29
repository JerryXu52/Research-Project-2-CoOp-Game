using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// The single source of the game's palette: Blender's default dark theme for the world and UI,
    /// plus the Blender brand orange/blue for the two characters (see docs/GAME_DESIGN.md 3.1 and
    /// docs/CHARACTERS.md). Colours only; the game never uses the Blender logo.
    /// </summary>
    public static class BlenderTheme
    {
        // ---- characters (Blender brand palette) ----
        public static readonly Color PollyOrange = Hex("E87D0D");
        public static readonly Color PollyOrangeLight = Hex("FFA028");
        public static readonly Color PollyOrangeDim = Hex("6B3A08");
        public static readonly Color RickBlue = Hex("265787");
        public static readonly Color RickBlueLight = Hex("4D8FD6");
        public static readonly Color RickBlueDim = Hex("16324F");

        // ---- viewport ----
        public static readonly Color ViewportBackground = Hex("3D3D3D");
        public static readonly Color GridLine = Hex("4E4E4E");
        public static readonly Color GridLineMajor = Hex("5C5C5C");
        public static readonly Color AxisX = Hex("FF3352");
        public static readonly Color AxisY = Hex("8BDC00");
        public static readonly Color AxisZ = Hex("2890FF");
        public static readonly Color SolidMesh = Hex("BDBDBD");   // objects in Solid shading
        public static readonly Color SolidMeshDark = Hex("8C8C8C");
        public static readonly Color Wire = Hex("1A1A1A");

        // ---- node editor ----
        public static readonly Color SocketGeometry = Hex("00D6A3");
        public static readonly Color SocketFloat = Hex("A1A1A1");
        public static readonly Color SocketVector = Hex("6363C7");
        public static readonly Color SocketColor = Hex("C7C729");
        public static readonly Color SocketShader = Hex("63C763");
        public static readonly Color NodeBody = Hex("303030");

        // ---- UI ----
        public static readonly Color Header = Hex("303030");
        public static readonly Color HeaderDark = Hex("1D1D1D");
        public static readonly Color TabActive = Hex("545454");
        public static readonly Color Text = Hex("E6E6E6");
        public static readonly Color TextMuted = Hex("9A9A9A");
        public static readonly Color Accent = Hex("4772B3");
        public static readonly Color Error = Hex("E53D3D");

        // ---- the commercial ----
        public static readonly Color CatFur = Hex("3A3B40");
        public static readonly Color CatEye = Hex("E8B830");
        public static readonly Color MeowMunchCoral = Hex("FF8A6B");
        public static readonly Color MeowMunchPlum = Hex("3B2A4D");
        public static readonly Color MeowMunchCream = Hex("FFF4E6");

        public static Color Hex(string rrggbb, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + rrggbb, out var c);
            c.a = alpha;
            return c;
        }

        public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }
    }
}
