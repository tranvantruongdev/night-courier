using System.Collections.Generic;
using UnityEngine;

namespace NightCourier.Art
{
    /// <summary>Neon Ward at night. Every colour the code sets comes from here.</summary>
    public static class Palette
    {
        public static readonly Color Night = Hex(0x0B1026);
        public static readonly Color Bike = Hex(0x3EF2FF);
        public static readonly Color Bonus = Hex(0xFFD23E);
        public static readonly Color Scout = Hex(0xFF5A4E);
        public static readonly Color Hauler = Hex(0xA97BFF);
        public static readonly Color Hurt = Hex(0xFF2D55);
        public static readonly Color Parcel = Hex(0x7CFFB2);
        public static readonly Color Elite = Hex(0xFFF1C2);
        public static readonly Color Splitter = Hex(0xFF9A3C);
        public static readonly Color Zapper = Hex(0x9BFF4E);
        public static readonly Color Boss = Hex(0xFF5A1F);
        public static readonly Color Freight = Hex(0xFFB000);

        // UI: navy panels, paper receipts.
        public static readonly Color Ink = Hex(0xEAF6FF);
        public static readonly Color Muted = Hex(0xA9BEE0);
        public static readonly Color Steel = Hex(0x8FB0E8);
        public static readonly Color PaperEdge = Hex(0xB9AE95);
        public static readonly Color PaperInk = Hex(0x14182B);
        public static readonly Color PaperMuted = Hex(0x4A4E66);
        public static readonly Color GoldInk = Hex(0x221903);
        public static readonly Color StampRed = Hex(0xB52F0A);
        public static readonly Color Shade = Hex(0x060918);
        public static readonly Color Underlay = Hex(0x03050F, 0.85f);
        public static readonly Color WeaponChip = Hex(0x06202A);
        public static readonly Color PassiveChip = Hex(0x0D1A3A);

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
    }

    /// <summary>
    /// The one shape still drawn in code: the headlight's beam, whose angle changes with the weapon's level.
    /// Everything else is a sprite from <see cref="GameArt"/>.
    /// </summary>
    public static class NeonArt
    {
        private static readonly Dictionary<int, Sprite> Beams = new Dictionary<int, Sprite>();

        /// <summary>Light beam pointing right from the pivot, 1 unit long, fading with distance: scale x to the range.</summary>
        public static Sprite Beam(float halfAngleDegrees)
        {
            int key = Mathf.RoundToInt(halfAngleDegrees);
            if (Beams.TryGetValue(key, out var beam))
            {
                return beam;
            }

            const int size = 256; // stretched over much of the screen: fewer pixels show as steps
            float tan = Mathf.Tan(key * Mathf.Deg2Rad);
            var pixels = new Color32[size * size];
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float x = (px + 0.5f) / size, y = ((py + 0.5f) / size - 0.5f) * 2f; // x 0..1 along, y -1..1 across
                    float edge = x * tan;
                    float inside = Mathf.Clamp01((edge - Mathf.Abs(y)) * size * 0.5f);
                    pixels[py * size + px] = new Color32(255, 255, 255, (byte)(inside * (1f - x) * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            // 1 × 1 unit with the edges at ±x·tan of the half-height: scale x by the range and y by twice the range.
            beam = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0f, 0.5f), size, 0, SpriteMeshType.FullRect);
            Beams[key] = beam;
            return beam;
        }
    }
}
