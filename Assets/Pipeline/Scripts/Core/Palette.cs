using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Colours of the game: Blender's interface wearing a MEOW-MUNCH theme. The values come from the
    /// commercial's poster backdrop (plum stripes, lavender paws, coral fishbones, cream sparkles), so
    /// the set, the props and the interface read as one flat, outlined illustration. Polly and Rick
    /// keep the Blender brand orange and blue. Names stay Blender-flavoured (Clay, Axis…) because they
    /// say what a colour is for; the values say how it looks.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Polly = Hex("E87D0D");
        public static readonly Color PollyBright = Hex("FFA028");
        public static readonly Color Rick = Hex("265787");
        public static readonly Color RickBright = Hex("5C9CE6");

        // ---- poster colours (sampled from the backdrop) ----
        public static readonly Color Ink = Hex("21162E");        // outlines, deepest plum
        public static readonly Color Plum = Hex("4A3560");
        public static readonly Color PlumDeep = Hex("2A1D3A");   // the poster's sky
        public static readonly Color Lavender = Hex("A58ED0");
        public static readonly Color LavenderSoft = Hex("B9A6DC");
        public static readonly Color Cream = Hex("FFF0DC");
        public static readonly Color Coral = Hex("FF7A85");
        public static readonly Color Mint = Hex("7EE0B5");       // success / done
        public static readonly Color Butter = Hex("FFD36E");     // keyframes, warnings
        public static readonly Color Periwinkle = Hex("8FB8FF"); // cool accents

        // ---- viewport ----
        public static readonly Color Viewport = PlumDeep;
        public static readonly Color GridMinor = Hex("33254A");
        public static readonly Color GridMajor = Hex("3D2D55");
        public static readonly Color AxisX = Coral;
        public static readonly Color AxisY = Mint;
        public static readonly Color AxisZ = Periwinkle;

        // ---- set ----
        public static readonly Color Clay = Lavender;            // walls and slabs (tops are dressed cream)
        public static readonly Color ClayDark = Plum;            // posts, rails, frames, lamp heads
        public static readonly Color ClayLight = Coral;          // things you can operate, lit tiles
        public static readonly Color Ghost = Hex("FFF0DC", 0.32f);
        public static readonly Color GhostDone = Hex("7EE0B5", 0.45f);
        public static readonly Color Wire = PlumDeep;

        // ---- interface ----
        public static readonly Color Panel = PlumDeep;
        public static readonly Color PanelDark = Ink;
        public static readonly Color Tab = Coral;
        public static readonly Color Text = Cream;
        public static readonly Color TextDim = LavenderSoft;
        public static readonly Color Warn = Butter;
        public static readonly Color Error = Hex("FF5A6A");

        // ---- departments ----
        public static readonly Color Bone = Hex("B7C8EE");
        public static readonly Color Keyframe = Butter;
        public static readonly Color Light = Hex("FFE2B0");
        public static readonly Color Frame = Cream;
        public static readonly Color OnionFirst = Coral;
        public static readonly Color OnionLast = Periwinkle;

        public static readonly Color CatFur = Hex("3A3B40");
        public static readonly Color CatEye = Hex("E8B830");

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        public static Color Hex(string rgb, float a = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + rgb, out var c);
            c.a = a;
            return c;
        }

        /// <summary>Rich-text colour for interface labels (corrected like <see cref="UiSkin.Ui"/>).</summary>
        public static string Tag(string text, Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(UiSkin.Ui(c))}>{text}</color>";
    }
}
