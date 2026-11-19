using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>Shared UI color palette (Tailwind-style tokens) used by the restyled HUD, shop and start screen.</summary>
    public static class UiPalette
    {
        public static readonly Color Sky200 = Hex(0xBA, 0xE6, 0xFD);
        public static readonly Color Sky400 = Hex(0x38, 0xBD, 0xF8);
        public static readonly Color Sky600 = Hex(0x02, 0x84, 0xC7);
        public static readonly Color Sky700 = Hex(0x03, 0x69, 0xA1);
        public static readonly Color Amber300 = Hex(0xFD, 0xE0, 0x47);
        public static readonly Color Amber500 = Hex(0xF5, 0x9E, 0x0B);
        public static readonly Color Amber700 = Hex(0xB4, 0x53, 0x09);
        public static readonly Color Amber950 = Hex(0x45, 0x1A, 0x03);
        public static readonly Color Slate800 = Hex(0x1E, 0x29, 0x3B);
        public static readonly Color Slate500 = Hex(0x64, 0x74, 0x8B);
        public static readonly Color Slate100 = Hex(0xF1, 0xF5, 0xF9);
        public static readonly Color Rose500 = Hex(0xF4, 0x3F, 0x5E);
        public static readonly Color Cyan400 = Hex(0x22, 0xD3, 0xEE);
        public static readonly Color Emerald400 = Hex(0x34, 0xD3, 0x99);
        public static readonly Color White = Color.white;

        static Color Hex(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }
    }
}
