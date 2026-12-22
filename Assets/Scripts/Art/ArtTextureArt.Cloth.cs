using System;

namespace Shredsquatch.Art
{
    // The four cloths
    public static partial class ArtTextureArt
    {
        /// <summary>Stitches across the knit's tile and up it: whoever lays the knit by hand counts in these.</summary>
        public const int KnitStitches = 4;

        /// <summary>Cords across the rib's tile.</summary>
        public const int RibCords = 4;

        // How thick a strand of yarn is against a stitch's width
        private const float YarnRadius = 0.23f;

        // Stocking stitch: every stitch is a V of two strands, and its foot sits in the V below. Drawn as
        // round, twisted yarn with the gaps between the strands as the darkest part, no two stitches
        // quite as light as each other.
        private static void Knit(float[] shade)
        {
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float x = (px + 0.5f) / Size * KnitStitches, y = (py + 0.5f) / Size * KnitStitches;
                    shade[py * Size + px] = Darkest + (1f - Darkest) * Stitch(x, y, KnitStitches, KnitStitches, 1f, 31);
                }
            }
        }

        // How light a knit of columns by rows stitches is at (x, y), in stitches. A width under 1 leaves
        // that much of every column to its two strands and the rest to the gap beside it.
        private static float Stitch(float x, float y, int columns, int rows, float width, int seed)
        {
            int column = (int)MathF.Floor(x), row = (int)MathF.Floor(y);
            float side = MathF.Abs(x - column - 0.5f) / width;      // both strands of a V are one, folded at its middle

            float best = 0f;
            for (int r = row - 1; r <= row + 1; r++)
            {
                // A strand runs up and out from the stitch's foot; its two halves lean apart
                float height = Strand(side, y - r, 0.10f, -0.3f, 0.34f, 1.2f);
                if (height <= 0f) continue;
                height *= 0.88f + 0.12f * Hash(Wrap(column, columns), Wrap(r, rows), seed);
                if (height > best) best = height;
            }
            return best;
        }

        // How high round yarn from (ax, ay) to (bx, by) stands at (x, y): 1 along its middle, 0 at its
        // sides, with the shallow slanting grooves of its twist
        private static float Strand(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0f, 1f);
            float ox = x - (ax + dx * t), oy = y - (ay + dy * t);
            float off = (ox * ox + oy * oy) / (YarnRadius * YarnRadius);
            if (off >= 1f) return 0f;

            // It dives under the next stitch at both ends
            float end = MathF.Min(1f, MathF.Min(t, 1f - t) * 3.2f + 0.3f);
            float twist = 0.93f + 0.07f * MathF.Sin(2f * MathF.PI * (t * 4f + ox / YarnRadius * 0.45f));
            return MathF.Sqrt(1f - off) * end * twist;
        }

        // Ribbing: columns of stitches standing up as cords, with a deep furrow between them
        private static void Rib(float[] shade)
        {
            const int Rows = 5;
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float x = (px + 0.5f) / Size * RibCords, y = (py + 0.5f) / Size * Rows;
                    float off = MathF.Abs(x - MathF.Floor(x) - 0.5f) * 2f;
                    float round = MathF.Sqrt(MathF.Max(0f, 1f - off * off));
                    float stitch = Stitch(x, y, RibCords, Rows, 0.92f, 37);
                    shade[py * Size + px] = Darkest + (1f - Darkest) * MathF.Min(1f, round * (0.5f + 0.55f * stitch));
                }
            }
        }

        // Curled tufts lying against each other: a pom-pom's yarn ends, a warm lining, fur
        private static void Fleece(float[] shade)
        {
            float[] large = Tufts(8, 11), small = Tufts(19, 17);
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size;

                    // Each point is pushed aside a little, so that the tufts curl instead of lying as dots
                    float bentU = u + 0.05f * (Noise(u, v, 8, 8, 15) - 0.5f), bentV = v + 0.05f * (Noise(u, v, 8, 8, 16) - 0.5f);
                    float tuft = 0.75f * Tuft(bentU, bentV, 8, large) + 0.25f * Tuft(bentU, bentV, 19, small) + 0.1f * (Noise(u, v, 48, 48, 14) - 0.5f);
                    shade[py * Size + px] = 0.8f + 0.2f * Math.Clamp(tuft * 2.1f - 1.05f, 0f, 1f);
                }
            }
        }

        // Round tufts, count of them a side, one to a cell: where in its cell each stands and how high
        private static float[] Tufts(int count, int seed)
        {
            var tufts = new float[count * count * 3];
            for (int i = 0; i < count * count; i++)
            {
                int x = i % count, y = i / count;
                tufts[i * 3] = 0.1f + 0.8f * Hash(x, y, seed);
                tufts[i * 3 + 1] = 0.1f + 0.8f * Hash(x, y, seed + 1);
                tufts[i * 3 + 2] = 0.75f + 0.25f * Hash(x, y, seed + 2);
            }
            return tufts;
        }

        // How high the tufts stand at a point: 1 on the top of the highest, falling away to its foot
        private static float Tuft(float u, float v, int count, float[] tufts)
        {
            float x = u * count, y = v * count;
            int cx = (int)MathF.Floor(x), cy = (int)MathF.Floor(y);
            float highest = 0f;
            for (int j = cy - 1; j <= cy + 1; j++)
            {
                int row = Wrap(j, count) * count;
                for (int i = cx - 1; i <= cx + 1; i++)
                {
                    int at = (row + Wrap(i, count)) * 3;
                    float ox = i + tufts[at] - x, oy = j + tufts[at + 1] - y;
                    float height = (1f - (ox * ox + oy * oy) * 0.8f) * tufts[at + 2];
                    if (height > highest) highest = height;
                }
            }
            return highest;
        }

        // Twill: threads over and under each other, each row a step further on, so that slanting lines
        // run across the cloth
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
                    bool over = ((cx + cy) & 3) < 2;
                    float thread = over ? 1f - 0.45f * fx * fx : 0.55f - 0.4f * fy * fy;
                    shade[py * Size + px] = 0.78f + 0.22f * thread;
                }
            }
        }
    }
}
