using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>
    /// "Bathroom tile" palette (UI direction A): flat fills, ink rules, white and pink.
    /// </summary>
    public static class UiPalette
    {
        /// <summary>Rules, text, price blocks.</summary>
        public static readonly Color Ink = Hex(0x3A, 0x22, 0x30);
        /// <summary>Secondary text: ink at 60 %.</summary>
        public static readonly Color InkSoft = new Color(Ink.r, Ink.g, Ink.b, 0.6f);
        /// <summary>Primary actions, the active cell, the goal stripe.</summary>
        public static readonly Color Pink = Hex(0xE0, 0x45, 0x7B);
        public static readonly Color PinkLight = Hex(0xF0, 0x7C, 0xA2);
        /// <summary>Sheet and row backgrounds.</summary>
        public static readonly Color Tile = Hex(0xFB, 0xEF, 0xF3);
        public static readonly Color White = Color.white;
        /// <summary>Glass, water, the foam meter.</summary>
        public static readonly Color Aqua = Hex(0x7F, 0xC4, 0xD8);
        /// <summary>Full-screen dim behind sheets.</summary>
        public static readonly Color Dim = new Color(Ink.r, Ink.g, Ink.b, 0.55f);

        static Color Hex(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }
    }
}
