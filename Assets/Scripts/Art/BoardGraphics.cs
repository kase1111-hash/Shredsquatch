using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Paints the pictures on the board: ten for the top, ten for the base. A picture is w x h pixels of
    /// R, G, B, A (255) as the screen shows them, the bottom row first; the nose is at its top (see
    /// BoardArt for how it lies on the board). The same design and size always give the same bytes.
    /// For now each design is one flat colour with an F in the nose's left corner, which shows which way
    /// round and which way up a face is.
    /// </summary>
    public static partial class BoardGraphics
    {
        /// <summary>The picture of a top. Picture is the player's own and not painted here: it gives ALIBI.</summary>
        public static byte[] PaintTop(BoardTop design, int w, int h)
        {
            design = design == BoardTop.Picture ? BoardTop.Alibi : Gear.Resolve(design);
            return PaintStub((int)design, 0.32f, w, h);
        }

        /// <summary>The picture of a base (see PaintTop).</summary>
        public static byte[] PaintBase(BoardBase design, int w, int h)
        {
            design = design == BoardBase.Picture ? BoardBase.Alibi : Gear.Resolve(design);
            return PaintStub((int)design, 0.62f, w, h);
        }

        private static byte[] PaintStub(int design, float bright, int w, int h)
        {
            // A hue a design, a tenth of the way round from the last
            float hue = design * 0.1f * 6f;
            var field = new ArtColor(Wheel(hue, bright), Wheel(hue + 4f, bright), Wheel(hue + 2f, bright));
            var letter = new ArtColor(0.93f, 0.91f, 0.84f);

            var pixels = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // In board widths from the picture's top left corner, so the letter keeps its shape
                    float right = (x + 0.5f) / w, down = (h - y - 0.5f) * 5f / h;
                    ArtColor c = InF((right - 0.2f) / 0.3f, (down - 0.45f) / 0.45f) ? letter : field;
                    int i = (y * w + x) * 4;
                    pixels[i] = ToByte(c.R);
                    pixels[i + 1] = ToByte(c.G);
                    pixels[i + 2] = ToByte(c.B);
                    pixels[i + 3] = 255;
                }
            }
            return pixels;
        }

        // A capital F from (0, 0) at its top left to (1, 1)
        private static bool InF(float x, float y)
        {
            if (x < 0f || x > 1f || y < 0f || y > 1f) return false;
            return x < 0.26f || y < 0.18f || (y > 0.42f && y < 0.6f && x < 0.78f);
        }

        private static float Wheel(float sixths, float bright)
        {
            float t = sixths % 6f;
            float level = Math.Clamp(MathF.Abs(t - 3f) - 1f, 0f, 1f);
            return bright * (0.35f + 0.65f * level);
        }

        private static byte ToByte(float v) => (byte)(Math.Clamp(v, 0f, 1f) * 255f + 0.5f);
    }
}
