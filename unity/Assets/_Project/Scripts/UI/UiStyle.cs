using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Look of the interface in one place: chunky rounded shapes, night blue panels, gold for what matters.
    /// The shapes are drawn once, white, and tinted by each image.
    /// </summary>
    [NoAutoStaticsCleanup] // the sprites are only caches, rebuilt when they are gone
    public static class UiStyle
    {
        public static readonly Color Ink = new Color(0.07f, 0.08f, 0.15f);
        public static readonly Color Panel = new Color(0.12f, 0.15f, 0.27f, 0.97f);
        public static readonly Color Hud = new Color(0.07f, 0.09f, 0.17f, 0.72f);
        public static readonly Color Row = new Color(0.19f, 0.23f, 0.38f);
        public static readonly Color Dim = new Color(0.04f, 0.05f, 0.12f, 0.6f);
        public static readonly Color Gold = new Color(1f, 0.77f, 0.2f);
        public static readonly Color Slate = new Color(0.33f, 0.42f, 0.68f);
        public static readonly Color Muted = new Color(0.3f, 0.33f, 0.44f);
        public static readonly Color Cream = new Color(1f, 0.97f, 0.9f);
        public static readonly Color Soft = new Color(0.78f, 0.82f, 0.93f);
        public static readonly Color Blue = new Color(0.27f, 0.57f, 1f);
        public static readonly Color Orange = new Color(1f, 0.52f, 0.15f);
        public static readonly Color Green = new Color(0.4f, 0.85f, 0.4f);
        public static readonly Color Red = new Color(0.93f, 0.27f, 0.24f);

        private const int Scale = 2; // drawn twice as big as shown in 1080p: still sharp in 1440p and above
        private const int Size = 64;
        private const float Radius = 18f;
        private const float LipPx = 6f;
        private const float FramePx = 5f;

        private static Sprite _rounded, _button, _frame;

        /// <summary>Plain rounded rectangle.</summary>
        public static Sprite Rounded => _rounded != null ? _rounded : _rounded = Draw("UiRounded", 0f, 0f);

        /// <summary>Rounded rectangle with a darker lower edge, like a thick key.</summary>
        public static Sprite Button => _button != null ? _button : _button = Draw("UiButton", LipPx, 0f);

        /// <summary>Outline of a rounded rectangle.</summary>
        public static Sprite Frame => _frame != null ? _frame : _frame = Draw("UiFrame", 0f, FramePx);

        /// <summary>Text color to read on a button of this color.</summary>
        public static Color TextOn(Color back) => back.grayscale > 0.6f ? Ink : Cream;

        private static Sprite Draw(string name, float lip, float frame)
        {
            const int px = Size * Scale;
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[px * px];
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                var p = new Vector2((x + 0.5f) / Scale, (y + 0.5f) / Scale);
                float alpha = Inside(p, 0f);
                if (frame > 0f) alpha *= 1f - Inside(p, frame);
                // The face of the key stops above its lower edge, and is a little brighter at the top.
                float shade = lip > 0f ? Mathf.Lerp(0.62f, Mathf.Lerp(0.92f, 1f, p.y / Size), Coverage(p, 0f, lip, Size, Size, Radius)) : 1f;
                byte c = (byte)(255f * shade);
                pixels[y * px + x] = new Color32(c, c, c, (byte)(255f * alpha));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            const float border = (Radius + LipPx) * Scale;
            return Sprite.Create(tex, new Rect(0f, 0f, px, px), new Vector2(0.5f, 0.5f), 100f * Scale, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        private static float Inside(Vector2 p, float inset) =>
            Coverage(p, inset, inset, Size - inset, Size - inset, Radius - inset);

        // 1 inside a rounded rectangle, 0 outside, smooth over one pixel.
        private static float Coverage(Vector2 p, float left, float bottom, float right, float top, float radius)
        {
            float dx = Mathf.Abs(p.x - (left + right) * 0.5f) - (right - left) * 0.5f + radius;
            float dy = Mathf.Abs(p.y - (bottom + top) * 0.5f) - (top - bottom) * 0.5f + radius;
            float distance = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
            return Mathf.Clamp01(0.5f - distance * Scale);
        }
    }
}
