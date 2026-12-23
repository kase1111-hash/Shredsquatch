using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The pictures of the falling flakes, worked out here rather than painted: 256 pixels square, sixteen
    /// cells of 64, RGBA, rows from the bottom up. Red says how much of the light a spot gets, from the
    /// shade's colour to the lit one's: every shape has a cool rim or underside, or white flakes would be
    /// lost against white snow. Alpha is the shape. Four sizes of it are made, down to eight pixels a
    /// cell, the small ones a little stronger so that a star's thin arms last. Engine-free.
    /// </summary>
    public static class FlakeAtlas
    {
        public const int Size = 256;
        public const int CellSize = 64;
        public const int CellsAcross = Size / CellSize;

        /// <summary>Clear pixels round the inside of a cell; what is drawn is the square within them.</summary>
        public const int Gutter = 4;

        /// <summary>The picture and its smaller copies.</summary>
        public const int Levels = 4;

        private const int Classics = 6;
        private const int Clumps = 3;
        private const int Pellets = 2;

        private static readonly float[] Boost = { 1f, 1.15f, 1.35f, 1.6f };

        /// <summary>The first of a kind's cells and how many it has.</summary>
        public static int First(SnowKind kind) => kind == SnowKind.Classic ? 0 : kind == SnowKind.Clump ? Classics : Classics + Clumps;

        public static int Count(SnowKind kind) => kind == SnowKind.Classic ? Classics : kind == SnowKind.Clump ? Clumps : Pellets;

        /// <summary>One of the Levels, four bytes a pixel, Size shifted right by level across.</summary>
        public static byte[] Build(int level)
        {
            if (level < 0 || level >= Levels) throw new ArgumentOutOfRangeException(nameof(level));
            return Shrink(Paint(), level);
        }

        /// <summary>All the Levels, the largest first.</summary>
        public static byte[][] BuildAll()
        {
            float[] painted = Paint();
            var all = new byte[Levels][];
            for (int i = 0; i < Levels; i++) all[i] = Shrink(painted, i);
            return all;
        }

        // Light and shape of every pixel, two numbers each
        private static float[] Paint()
        {
            var pixels = new float[Size * Size * 2];
            for (int i = 0; i < Classics; i++)
            {
                int which = i;
                Cell(pixels, First(SnowKind.Classic) + i, 4, (float x, float y, out float light) => Star(x, y, Stars[which], out light));
            }
            for (int i = 0; i < Clumps; i++) Clump(pixels, i);
            Cell(pixels, First(SnowKind.Pellet), 2, (float x, float y, out float light) => Pellet(x, y, 0f, out light));
            Cell(pixels, First(SnowKind.Pellet) + 1, 2, (float x, float y, out float light) => Pellet(x, y, 0.10f, out light));
            return pixels;
        }

        private static byte[] Shrink(float[] pixels, int level)
        {
            int step = 1 << level, size = Size >> level;
            var rgba = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float light = 0f, alpha = 0f, plain = 0f;
                    for (int sy = 0; sy < step; sy++)
                    {
                        for (int sx = 0; sx < step; sx++)
                        {
                            int at = ((y * step + sy) * Size + x * step + sx) * 2;
                            light += pixels[at] * pixels[at + 1];
                            plain += pixels[at];
                            alpha += pixels[at + 1];
                        }
                    }
                    byte lit = Byte(alpha > 1e-4f ? light / alpha : plain / (step * step));
                    int to = (y * size + x) * 4;
                    rgba[to] = rgba[to + 1] = rgba[to + 2] = lit;
                    rgba[to + 3] = Byte(alpha / (step * step) * Boost[level]);
                }
            }
            return rgba;
        }

        // Alpha at a spot of a cell, -1 to 1 each way within its gutter, and the light there
        private delegate float Shape(float x, float y, out float light);

        private static void Cell(float[] pixels, int cell, int samples, Shape shape)
        {
            int left = cell % CellsAcross * CellSize, bottom = cell / CellsAcross * CellSize;
            float half = CellSize * 0.5f - Gutter;
            for (int py = 0; py < CellSize; py++)
            {
                for (int px = 0; px < CellSize; px++)
                {
                    float light = 0f, alpha = 0f, plain = 0f;
                    for (int s = 0; s < samples * samples; s++)
                    {
                        float x = (px + (s % samples + 0.5f) / samples - CellSize * 0.5f) / half;
                        float y = (py + (s / samples + 0.5f) / samples - CellSize * 0.5f) / half;
                        float a = MathF.Max(MathF.Abs(x), MathF.Abs(y)) < 1f ? shape(x, y, out float l) : Outside(out l);
                        light += l * a;
                        plain += l;
                        alpha += a;
                    }
                    int at = ((bottom + py) * Size + left + px) * 2;
                    pixels[at] = alpha > 1e-4f ? light / alpha : plain / (samples * samples);
                    pixels[at + 1] = alpha / (samples * samples);
                }
            }
        }

        private static float Outside(out float light)
        {
            light = 0f;
            return 0f;
        }

        #region Stars

        // An arm and its pairs of side branches, in half cells: where on the arm they grow and how long they are
        private readonly struct StarPlan
        {
            public readonly float Arm, Heart;
            public readonly float At0, Long0, At1, Long1, At2, Long2;

            public StarPlan(float arm, float heart, float at0, float long0, float at1, float long1, float at2, float long2)
            {
                Arm = arm;
                Heart = heart;
                At0 = at0;
                Long0 = long0;
                At1 = at1;
                Long1 = long1;
                At2 = at2;
                Long2 = long2;
            }
        }

        private static readonly StarPlan[] Stars =
        {
            new StarPlan(0.090f, 0.21f, 0.40f, 0.26f, 0.66f, 0.20f, 0f, 0f),       // the one everybody draws
            new StarPlan(0.085f, 0.17f, 0.30f, 0.20f, 0.50f, 0.26f, 0.70f, 0.18f),  // a fern
            new StarPlan(0.105f, 0.30f, 0.62f, 0.26f, 0f, 0f, 0f, 0f),              // a snow plate with forked tips
            new StarPlan(0.095f, 0.25f, 0.46f, 0.32f, 0f, 0f, 0.78f, 0.13f),        // wide middle branches
            new StarPlan(0.090f, 0.15f, 0.34f, 0.15f, 0.72f, 0.24f, 0f, 0f),        // open, heavy at the tips
            new StarPlan(0.110f, 0.36f, 0.72f, 0.18f, 0f, 0f, 0f, 0f)               // stout, nearly a plate
        };

        private const float Reach = 0.95f;          // of the half cell, to the very tip
        private const float BranchWide = 0.065f;
        private const float Rim = 0.055f;           // how wide the cool edge is

        private static float Star(float x, float y, in StarPlan plan, out float light)
        {
            // Fold the circle so that all twelve halves of the arms fall on one, along u, with v to its side
            float r = MathF.Sqrt(x * x + y * y);
            const float Sixth = MathF.PI / 3f;
            float angle = MathF.Atan2(x, y);
            angle -= Sixth * MathF.Round(angle / Sixth);
            float u = r * MathF.Cos(angle), v = MathF.Abs(r * MathF.Sin(angle));

            // How far inside the shape the spot is
            float inside = plan.Arm - Segment(u, v, 0f, 0f, Reach - plan.Arm, 0f);
            inside = MathF.Max(inside, Branch(u, v, plan.At0, plan.Long0));
            inside = MathF.Max(inside, Branch(u, v, plan.At1, plan.Long1));
            inside = MathF.Max(inside, Branch(u, v, plan.At2, plan.Long2));

            // A six-sided heart, its flats between the arms
            inside = MathF.Max(inside, plan.Heart - (u * MathF.Cos(Sixth * 0.5f) + v * MathF.Sin(Sixth * 0.5f)));

            light = Smooth(inside / Rim);

            // A ring cut into the heart, as if it had grown in two goes
            if (plan.Heart > 0.18f) light *= 0.55f + 0.45f * Smooth(MathF.Abs(r - plan.Heart * 0.62f) / 0.05f);
            return inside > 0f ? 1f : 0f;
        }

        // A side branch leaves the arm at 60 degrees, as ice does
        private static float Branch(float u, float v, float at, float length)
        {
            if (length <= 0f) return -1f;
            return BranchWide - Segment(u, v, at, 0f, at + length * 0.5f, length * 0.8660254f);
        }

        private static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Clamp01(((x - ax) * dx + (y - ay) * dy) / MathF.Max(dx * dx + dy * dy, 1e-6f));
            float ex = x - ax - dx * t, ey = y - ay - dy * t;
            return MathF.Sqrt(ex * ex + ey * ey);
        }

        #endregion

        // Soft balls stuck together, each thick in its middle: thin edges, a lumpy outline, shade underneath
        private static void Clump(float[] pixels, int which)
        {
            var random = new ArtRandom(311 + which * 37);
            int balls = 8 + which;
            var bx = new float[balls];
            var by = new float[balls];
            var br = new float[balls];
            for (int i = 0; i < balls; i++)
            {
                // Round and round in ever wider steps, so no two sit side by side like petals
                float angle = i * 2.4f + random.Range(-0.5f, 0.5f);
                float away = i == 0 ? 0f : random.Range(0.18f, 0.60f);
                bx[i] = MathF.Cos(angle) * away * 1.05f;
                by[i] = MathF.Sin(angle) * away * 0.85f;
                br[i] = i == 0 ? 0.62f : random.Range(0.62f, 0.88f) * (1f - away);
            }

            Cell(pixels, First(SnowKind.Clump) + which, 2, (float x, float y, out float light) =>
            {
                float clear = 1f, lit = 0f, weight = 1e-4f;
                for (int i = 0; i < balls; i++)
                {
                    float dx = (x - bx[i]) / br[i], dy = (y - by[i]) / br[i];
                    float d = dx * dx + dy * dy;
                    if (d >= 1f) continue;
                    float w = 1f - d;
                    clear *= 1f - 0.62f * Smooth(w * 1.15f);
                    lit += w * dy;
                    weight += w;
                }
                light = Smooth(0.60f + 0.45f * y + 0.40f * lit / weight);
                return 1f - clear;
            });
        }

        // A little ball of rime, lit from above; the second is not quite round
        private static float Pellet(float x, float y, float squash, out float light)
        {
            float r = MathF.Sqrt(x * x * (1f + squash) + y * y * (1f + 3f * squash) + squash * x * y);
            light = Smooth(0.62f + 0.75f * y - 0.35f * r * r + 0.15f);
            return Smooth((0.96f - r) / 0.30f);
        }

        private static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Clamp01(float t) => t > 0f ? (t < 1f ? t : 1f) : 0f;

        private static byte Byte(float value) => (byte)(Clamp01(value) * 255f + 0.5f);
    }
}
