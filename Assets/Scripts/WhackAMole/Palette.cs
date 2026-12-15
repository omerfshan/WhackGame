using UnityEngine;

namespace WhackAMole
{
    // Art bible
    // Style: sunny backyard arcade. Flat-shaded rounded primitives, chunky shapes, nothing gray.
    // Palette: grass greens + warm soil browns, the mole in cocoa/cream, a red mallet; gold is the accent (points, golden moles).
    // Mood: late-morning sun from the upper left, warm key light; shadows bounce cool blue, never black.
    //
    // Every color in the game comes from here.
    public static class Palette
    {
        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        public static readonly Color Sky = Hex("#9FD9F2");
        public static readonly Color Sun = Hex("#FFF0D2");
        public static readonly Color Grass = Hex("#78B84A");
        public static readonly Color GrassLight = Hex("#8CCB58");
        public static readonly Color GrassDark = Hex("#5E9A3A");
        public static readonly Color Leaf = Hex("#4E8F3A");
        public static readonly Color Soil = Hex("#8A5A36");
        public static readonly Color SoilDark = Hex("#6B4428");
        public static readonly Color HoleDark = Hex("#2A1A10");
        public static readonly Color Bark = Hex("#76502F");
        public static readonly Color Wood = Hex("#C08A55");
        public static readonly Color Rock = Hex("#A3A9B4");
        public static readonly Color Flower = Hex("#FF8FB1");

        public static readonly Color MoleBody = Hex("#7B5236");
        public static readonly Color MoleBelly = Hex("#F0C9A0");
        public static readonly Color MoleNose = Hex("#E8738F");
        public static readonly Color Ink = Hex("#1E2430");

        public static readonly Color HammerHead = Hex("#D7383F");
        public static readonly Color HammerHandle = Hex("#E9B872");

        public static readonly Color Shadow = Hex("#46557A");
        public static readonly Color UiDark = Hex("#22303C");
        public static readonly Color UiLight = Hex("#FFF6E5");
        public static readonly Color Warn = Hex("#FF5A5F");
        public static readonly Color Accent = Hex("#FFC93C");

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
