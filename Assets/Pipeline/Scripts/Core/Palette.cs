using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Colours of the game, taken from Blender's default dark interface and the Blender brand
    /// orange/blue that identify Polly and Rick. Used by the HUD, the level factory and feedback.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Polly = Hex("E87D0D");
        public static readonly Color PollyBright = Hex("FFA028");
        public static readonly Color Rick = Hex("265787");
        public static readonly Color RickBright = Hex("5C9CE6");

        public static readonly Color Viewport = Hex("3D3D3D");
        public static readonly Color GridMinor = Hex("484848");
        public static readonly Color GridMajor = Hex("575757");
        public static readonly Color AxisX = Hex("FF3352");
        public static readonly Color AxisY = Hex("8BDC00");
        public static readonly Color AxisZ = Hex("2890FF");

        public static readonly Color Clay = Hex("8E8E8E");
        public static readonly Color ClayDark = Hex("666666");
        public static readonly Color ClayLight = Hex("E4E4E4");
        public static readonly Color Ghost = Hex("FFFFFF", 0.3f);
        public static readonly Color GhostDone = Hex("8BDC00", 0.35f);
        public static readonly Color Wire = Hex("161616");

        public static readonly Color Panel = Hex("303030");
        public static readonly Color PanelDark = Hex("1F1F1F");
        public static readonly Color Tab = Hex("4A4A4A");
        public static readonly Color Text = Hex("E6E6E6");
        public static readonly Color TextDim = Hex("999999");
        public static readonly Color Warn = Hex("E5A03D");
        public static readonly Color Error = Hex("E5463D");

        public static readonly Color Bone = Hex("9FB7D6");
        public static readonly Color Keyframe = Hex("F2D64B");
        public static readonly Color Light = Hex("FFD9A0");
        public static readonly Color Frame = Hex("FFFFFF");

        public static readonly Color CatFur = Hex("3A3B40");
        public static readonly Color CatEye = Hex("E8B830");
        public static readonly Color Coral = Hex("FF8A6B");
        public static readonly Color Plum = Hex("3B2A4D");
        public static readonly Color Cream = Hex("FFF4E6");

        public static Color Hex(string rgb, float a = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + rgb, out var c);
            c.a = a;
            return c;
        }

        public static string Tag(string text, Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{text}</color>";
    }
}
