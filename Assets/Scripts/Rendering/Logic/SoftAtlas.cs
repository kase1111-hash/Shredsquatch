using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The one picture the snow dust and the board trails are drawn with, worked out here rather than
    /// painted: RGBA, rows from the bottom up. Its alpha is each thing's shape. Its colour is what
    /// the vertex colours are multiplied by (linear light): the lumps' own shade on a puff, the
    /// yellow heart and red rim of a flame, white on everything else. The lower half is a strip of
    /// flames that repeats along u; the upper half is eight cells.
    /// </summary>
    public static class SoftAtlas
    {
        public const int Size = 256;

        /// <summary>Pixels across one of the eight cells.</summary>
        public const int CellSize = 64;

        /// <summary>How far up the picture the strip of flames reaches (v).</summary>
        public const float FlameTop = 0.5f;

        /// <summary>Flames side by side before the strip repeats.</summary>
        public const int FlameTongues = 6;

        // Pixels of a cell's edge that are left empty, so no neighbour shows when it is drawn small
        private const int Guard = 3;

        /// <summary>u on the Streak cell of a soft glow, strongest along its middle, and of a line that is solid nearly to its edges.</summary>
        public const float StreakU = (64f + 16f) / Size;
        public const float SolidU = (64f + 48f) / Size;

        /// <summary>v along the bottom and the top of the Streak cell.</summary>
        public const float StreakV0 = (192f + 1f) / Size;
        public const float StreakV1 = (256f - 1f) / Size;

        /// <summary>The middle of the solid line: plain colour, no shape.</summary>
        public const float SolidV = (StreakV0 + StreakV1) * 0.5f;

        /// <summary>The corner of a cell nearest (0, 0) and the one across from it.</summary>
        public static void Cell(SoftCell cell, out float u0, out float v0, out float u1, out float v1)
        {
            int x = (int)cell % 4 * CellSize, y = Size / 2 + (int)cell / 4 * CellSize;
            u0 = (x + 1f) / Size;
            v0 = (y + 1f) / Size;
            u1 = (x + CellSize - 1f) / Size;
            v1 = (y + CellSize - 1f) / Size;
        }

        /// <summary>The whole picture, four bytes a pixel.</summary>
        public static byte[] Build()
        {
            var rgba = new byte[Size * Size * 4];
            Flames(rgba);
            for (int puff = 0; puff < 4; puff++) Puff(rgba, puff);
            Shape(rgba, SoftCell.Dot, (x, y) => Smooth(1f - MathF.Sqrt(x * x + y * y)));
            Shape(rgba, SoftCell.Glint, Glint);
            Streak(rgba);
            Tongue(rgba);
            return rgba;
        }

        private static float Glint(float x, float y)
        {
            float ax = MathF.Abs(x), ay = MathF.Abs(y);
            float reach = MathF.Max(0f, 1f - MathF.Max(ax, ay));

            // Two crossed needles, thin at the points, and a small round heart
            float across = 0.10f * reach + 0.012f;
            float needles = MathF.Max(MathF.Exp(-ay * ay / (across * across)), MathF.Exp(-ax * ax / (across * across))) * reach;
            float heart = MathF.Exp(-(x * x + y * y) / 0.03f);
            return Clamp01(needles + heart) * Smooth(reach * 6f);
        }

        // x and y run from -1 to 1 across the inside of the cell
        private static void Shape(byte[] rgba, SoftCell cell, Func<float, float, float> alpha)
        {
            Fill(rgba, cell, (x, y) => new Texel(1f, 1f, 1f, alpha(x, y)));
        }

        private struct Texel
        {
            public float R, G, B, A;

            public Texel(float r, float g, float b, float a)
            {
                R = r;
                G = g;
                B = b;
                A = a;
            }
        }

        private static void Fill(byte[] rgba, SoftCell cell, Func<float, float, Texel> draw)
        {
            int left = (int)cell % 4 * CellSize, bottom = Size / 2 + (int)cell / 4 * CellSize;
            float half = CellSize * 0.5f - Guard;
            for (int py = 0; py < CellSize; py++)
            {
                for (int px = 0; px < CellSize; px++)
                {
                    float x = (px + 0.5f - CellSize * 0.5f) / half, y = (py + 0.5f - CellSize * 0.5f) / half;
                    Texel t = draw(Math.Clamp(x, -1f, 1f), Math.Clamp(y, -1f, 1f));
                    if (MathF.Abs(x) >= 1f || MathF.Abs(y) >= 1f) t.A = 0f;
                    Put(rgba, left + px, bottom + py, t);
                }
            }
        }

        #region Snow

        // A puff: a heap of soft balls, thick in the middle, each lit from above so the heap has lumps
        private static void Puff(byte[] rgba, int which)
        {
            const int balls = 11;
            var random = new ArtRandom(71 + which * 13);
            var bx = new float[balls];
            var by = new float[balls];
            var br = new float[balls];
            for (int i = 0; i < balls; i++)
            {
                float angle = (i + random.Next() * 0.7f) * 2.4f;
                float out01 = i == 0 ? 0f : 0.26f + 0.30f * random.Next();
                bx[i] = MathF.Cos(angle) * out01;
                by[i] = MathF.Sin(angle) * out01;
                br[i] = i == 0 ? 0.80f : random.Range(0.34f, 0.52f);
            }

            Fill(rgba, (SoftCell)which, (x, y) =>
            {
                float thick = 0f, lit = 0f, weight = 1e-4f;
                for (int i = 0; i < balls; i++)
                {
                    float dx = (x - bx[i]) / br[i], dy = (y - by[i]) / br[i];
                    float d2 = dx * dx + dy * dy;
                    if (d2 >= 1f) continue;
                    float w = (1f - d2) * (1f - d2);
                    thick += w * br[i];
                    lit += w * (0.5f + 0.5f * dy);
                    weight += w;
                }

                float grain = Noise(x * 5f + which * 17f, y * 5f, 9 + which) - 0.5f;
                float edge = Smooth((1f - MathF.Sqrt(x * x + y * y)) * 2.4f);
                float a = Clamp01(1f - MathF.Exp(-3.4f * MathF.Max(0f, thick + grain * 0.18f - 0.05f))) * edge;

                // White on top, the blue of snow in shade under each lump
                float light = Smooth(0.15f + 0.95f * lit / weight + grain * 0.5f);
                return new Texel(0.52f + 0.48f * light, 0.60f + 0.40f * light, 0.76f + 0.24f * light, a);
            });
        }

        #endregion

        #region Lines

        private static void Streak(byte[] rgba)
        {
            int left = (int)SoftCell.Streak % 4 * CellSize, bottom = Size / 2 + CellSize;
            for (int py = 0; py < CellSize; py++)
            {
                float y = MathF.Abs((py + 0.5f) / CellSize * 2f - 1f);
                float glow = MathF.Pow(Smooth(1f - y / 0.96f), 1.35f);
                float solid = Smooth((0.96f - y) / 0.34f);
                for (int px = 0; px < CellSize; px++)
                {
                    Put(rgba, left + px, bottom + py, new Texel(1f, 1f, 1f, px < CellSize / 2 ? glow : solid));
                }
            }
        }

        #endregion

        #region Fire

        // Hot in the middle, red at the rim
        private static Texel Flame(float inside, float height)
        {
            float a = Smooth(inside * 3.2f);
            float hot = Smooth((inside - 0.12f) * 2.1f) * (1f - 0.55f * height);
            return new Texel(1f, 0.30f + 0.70f * hot, 0.12f + 0.88f * hot * hot, a);
        }

        // One tongue: how far inside its outline a point is, 0 on it and outside. x across from its
        // middle and y up, both in its own widths and heights
        private static float InTongue(float x, float y)
        {
            if (y <= -0.2f || y >= 1f) return 0f;
            float up = MathF.Max(0f, y);

            // Narrow at the foot, widest a fifth of the way up, drawn out to a point
            float half = up < 0.2f ? 0.80f + up * 1.0f : MathF.Pow((1f - up) / 0.8f, 1.35f);
            return Clamp01(1f - MathF.Abs(x) / MathF.Max(half, 1e-3f)) * MathF.Min(1f, half * 1.6f);
        }

        private static void Flames(byte[] rgba)
        {
            const int height = Size / 2;
            var random = new ArtRandom(4177);
            var middle = new float[FlameTongues * 2];
            var tall = new float[FlameTongues * 2];
            var wide = new float[FlameTongues * 2];
            var lean = new float[FlameTongues * 2];
            for (int i = 0; i < middle.Length; i++)
            {
                bool front = i < FlameTongues;
                middle[i] = (i % FlameTongues + (front ? 0f : 0.5f) + random.Range(-0.16f, 0.16f)) / FlameTongues;
                tall[i] = front ? random.Range(0.70f, 0.97f) : random.Range(0.38f, 0.62f);
                wide[i] = random.Range(0.62f, 0.80f) / FlameTongues;
                lean[i] = random.Range(-0.05f, 0.05f);
            }

            for (int py = 0; py < height; py++)
            {
                float y = (py + 0.5f) / height;
                for (int px = 0; px < Size; px++)
                {
                    float x = (px + 0.5f) / Size;

                    // The tongues lick from side to side, more the higher they are
                    float sway = (MathF.Sin(y * 9f + 2f * MathF.PI * 2f * x) * 0.014f + MathF.Sin(y * 17f + 2f * MathF.PI * 5f * x) * 0.005f) * y;
                    float inside = 0f;
                    for (int i = 0; i < middle.Length; i++)
                    {
                        float dx = x + sway - middle[i] - lean[i] * y * y;
                        dx -= MathF.Round(dx);
                        inside = MathF.Max(inside, InTongue(dx / wide[i], y / tall[i]));
                    }

                    Texel t = Flame(inside, y);

                    // The feet run together into one glow along the snow, and the strip ends well under the cells
                    float foot = Smooth(1f - y / 0.17f);
                    t.A = MathF.Max(t.A, foot * 0.75f) * Smooth((0.985f - y) * 24f);
                    t.G = MathF.Max(t.G, 0.35f + 0.5f * foot);
                    Put(rgba, px, py, t);
                }
            }
        }

        private static void Tongue(byte[] rgba)
        {
            Fill(rgba, SoftCell.Tongue, (x, y) =>
            {
                float up = (y + 1f) * 0.5f;
                float bend = MathF.Sin(up * 4.4f) * 0.20f * up;
                float inside = InTongue((x + bend) / 0.62f, up / 0.99f);
                Texel t = Flame(inside, up);
                t.A *= Smooth(up * 7f);
                return t;
            });
        }

        #endregion

        private static float Noise(float x, float y, int seed)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = Smooth(x - ix), fy = Smooth(y - iy);
            float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed);
            float c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
            return (a + (b - a) * fx) * (1f - fy) + (c + (d - c) * fx) * fy;
        }

        private static float Hash(int x, int y, int seed)
        {
            uint h = unchecked((uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) >> 8) * (1f / 16777216f);
        }

        private static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Clamp01(float t) => t > 0f ? (t < 1f ? t : 1f) : 0f;

        private static void Put(byte[] rgba, int x, int y, Texel t)
        {
            int at = (y * Size + x) * 4;
            rgba[at] = Byte(t.R);
            rgba[at + 1] = Byte(t.G);
            rgba[at + 2] = Byte(t.B);
            rgba[at + 3] = Byte(t.A);
        }

        private static byte Byte(float value) => (byte)(Clamp01(value) * 255f + 0.5f);
    }
}
