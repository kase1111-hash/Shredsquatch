using System;

namespace Shredsquatch.Art
{
    // The four cloths
    public static partial class ArtTextureArt
    {
        // Stitches a side of the knit's tile, and how thick a strand of yarn is against a stitch's width
        private const int KnitStitches = 4;
        private const float YarnRadius = 0.225f;

        // Stocking stitch: every stitch is a V of two strands, and its foot sits in the V below. Drawn as
        // round yarn lit from above, with the gaps between the strands as the darkest part.
        private static void Knit(float[] shade)
        {
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float x = (px + 0.5f) / Size * KnitStitches, y = (py + 0.5f) / Size * KnitStitches;
                    float across = x - MathF.Floor(x);
                    float side = MathF.Abs(across - 0.5f);      // both strands of a V are one, folded at its middle

                    float best = 0f;
                    int row = (int)MathF.Floor(y);
                    for (int r = row - 1; r <= row + 1; r++)
                    {
                        // A strand runs up and out from the stitch's foot; its two halves lean apart
                        float height = Strand(side, y - r, 0.07f, -0.16f, 0.37f, 1.1f);
                        if (height > best) best = height;
                    }
                    shade[py * Size + px] = 0.7f + 0.3f * best;
                }
            }
        }

        // How high round yarn from (ax, ay) to (bx, by) stands at (x, y): 1 along its middle, 0 at its sides
        private static float Strand(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0f, 1f);
            float ox = x - (ax + dx * t), oy = y - (ay + dy * t);
            float off = (ox * ox + oy * oy) / (YarnRadius * YarnRadius);
            if (off >= 1f) return 0f;

            // It dives under the next stitch at both ends
            float end = MathF.Min(1f, MathF.Min(t, 1f - t) * 5f + 0.5f);
            return MathF.Sqrt(1f - off) * end;
        }

        // Round cords side by side, 25 mm apart, each with the faint steps of its stitches
        private static void Rib(float[] shade)
        {
            const int Cords = 4, Steps = 10;
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float across = (px + 0.5f) / Size * Cords;
                    float off = (across - MathF.Floor(across) - 0.5f) * 2f;
                    float round = MathF.Sqrt(MathF.Max(0f, 1f - off * off));
                    float step = MathF.Abs(MathF.Sin(MathF.PI * ((py + 0.5f) / Size * Steps + MathF.Abs(off) * 0.5f)));
                    shade[py * Size + px] = 0.7f + 0.3f * round * (0.82f + 0.18f * step);
                }
            }
        }

        // Soft tufts of two sizes
        private static void Fleece(float[] shade)
        {
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size;
                    float tuft = 0.6f * Noise(u, v, 9, 9, 11) + 0.4f * Noise(u, v, 21, 21, 12);
                    shade[py * Size + px] = 0.76f + 0.24f * Math.Clamp(tuft * 1.5f - 0.15f, 0f, 1f);
                }
            }
        }

        // Threads over and under each other
        private static void Weave(float[] shade)
        {
            const int Threads = 16;
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float x = (px + 0.5f) / Size * Threads, y = (py + 0.5f) / Size * Threads;
                    int cx = (int)x, cy = (int)y;
                    float fx = (x - cx - 0.5f) * 2f, fy = (y - cy - 0.5f) * 2f;
                    bool over = ((cx + cy) & 1) == 0;
                    float thread = over ? 1f - 0.7f * fy * fy - 0.2f * fx * fx : 0.8f - 0.7f * fx * fx - 0.2f * fy * fy;
                    shade[py * Size + px] = 0.8f + 0.2f * thread;
                }
            }
        }
    }
}
