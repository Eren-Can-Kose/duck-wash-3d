using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>
    /// Soft Ceramic / Nintendo Pastel palette: warm berry-plum ink, rose ceramic grout borders,
    /// juicy berry-pink &amp; spa-aqua accents, creamy blush tiles, and darker 3D button lips.
    /// </summary>
    public static class UiPalette
    {
        /// <summary>Primary text &amp; deep berry buttons.</summary>
        public static readonly Color Ink = Hex(0x3B, 0x23, 0x36);
        /// <summary>Tactile 3D bottom lip under Ink buttons.</summary>
        public static readonly Color InkDark = Hex(0x24, 0x13, 0x21);
        /// <summary>Secondary text: berry ink at 62 %.</summary>
        public static readonly Color InkSoft = new Color(Ink.r, Ink.g, Ink.b, 0.62f);

        /// <summary>Soft rose-ceramic grout line for cards, cells and dividers.</summary>
        public static readonly Color Border = Hex(0xE8, 0xCC, 0xD8);
        /// <summary>Stronger rose-berry edge &amp; 3D bottom lip for white/tile ceramic buttons.</summary>
        public static readonly Color BorderDark = Hex(0xCC, 0xA2, 0xB5);

        /// <summary>Primary actions, active nav pill, progress stripes.</summary>
        public static readonly Color Pink = Hex(0xEA, 0x4C, 0x84);
        /// <summary>Tactile 3D bottom lip under Pink buttons.</summary>
        public static readonly Color PinkDark = Hex(0xB8, 0x2E, 0x61);
        public static readonly Color PinkLight = Hex(0xF7, 0x8D, 0xB4);

        /// <summary>Creamy blush ceramic surface.</summary>
        public static readonly Color Tile = Hex(0xFD, 0xF2, 0xF6);
        public static readonly Color White = Color.white;

        /// <summary>Glass, water, the foam meter, rare badges.</summary>
        public static readonly Color Aqua = Hex(0x5E, 0xC2, 0xD8);
        /// <summary>Tactile 3D bottom lip under Aqua buttons.</summary>
        public static readonly Color AquaDark = Hex(0x3B, 0x9B, 0xB3);

        /// <summary>Warm coin gold accent.</summary>
        public static readonly Color Gold = Hex(0xF5, 0xAE, 0x27);

        /// <summary>Full-screen dim behind bottom sheets.</summary>
        public static readonly Color Dim = new Color(Ink.r, Ink.g, Ink.b, 0.48f);

        static Color Hex(byte r, byte g, byte b) => new Color32(r, g, b, 255);
    }
}
