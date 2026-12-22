using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The mask over a picture being fitted: the board's outline, nose up, clear inside so that the
    /// picture shows through, dark outside, with a light line round it. No UnityEngine.
    /// </summary>
    public static class FitFrame
    {
        // The dark outside: the menus' navy, not quite solid, so that what is cut off can still be seen
        private const byte DarkR = 0x0B, DarkG = 0x14, DarkB = 0x20;
        private const float DarkAlpha = 0.74f;
        private const float LineWidth = 2f;

        /// <summary>The least of the box left free round the board, as a share of each side.</summary>
        private const float Margin = 0.03f;

        /// <summary>The length of the board in a box of this size: as long as it goes, in any units.</summary>
        public static float BoardLength(float boxWidth, float boxHeight)
        {
            return Math.Min(boxHeight * (1f - 2f * Margin), boxWidth * (1f - 2f * Margin) * BoardFit.FaceAspect);
        }

        /// <summary>
        /// The mask, width x height of R, G, B, A, bottom row first. halfWidth gives half the board's width
        /// at a point along it, from -1 at the tail to 1 at the nose, as a share of half its widest.
        /// </summary>
        public static byte[] Render(int width, int height, Func<float, float> halfWidth)
        {
            var pixels = new byte[width * height * 4];
            float half = BoardLength(width, height) * 0.5f;
            float side = half / BoardFit.FaceAspect;

            for (int y = 0; y < height; y++)
            {
                float along = (y + 0.5f - height * 0.5f) / half;
                float edge = Edge(halfWidth, along) * side;
                // How far the outline leans here, to measure the distance to it square on
                const float Near = 0.01f;
                float lean = (Edge(halfWidth, along + Near) - Edge(halfWidth, along - Near)) * side / (2f * Near * half);
                float square = 1f / (float)Math.Sqrt(1f + lean * lean);
                float past = (Math.Abs(along) - 1f) * half;

                for (int x = 0; x < width; x++)
                {
                    float inside = (edge - Math.Abs(x + 0.5f - width * 0.5f)) * square;
                    if (past > -0.5f) inside = Math.Min(inside, -past);

                    float dark = DarkAlpha * Clamp01(0.5f - inside);
                    float line = Clamp01(LineWidth * 0.5f + 0.5f - Math.Abs(inside + LineWidth * 0.5f));
                    float alpha = line + dark * (1f - line);
                    int at = (y * width + x) * 4;
                    float white = alpha > 0f ? line / alpha : 0f;
                    pixels[at] = Mix(DarkR, white);
                    pixels[at + 1] = Mix(DarkG, white);
                    pixels[at + 2] = Mix(DarkB, white);
                    pixels[at + 3] = (byte)(alpha * 255f + 0.5f);
                }
            }
            return pixels;
        }

        private static float Edge(Func<float, float> halfWidth, float along)
        {
            return along <= -1f || along >= 1f ? 0f : Clamp01(halfWidth(along));
        }

        private static byte Mix(byte dark, float white) => (byte)(dark + (255 - dark) * white + 0.5f);

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;
    }
}
