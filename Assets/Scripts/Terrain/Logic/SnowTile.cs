using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The two patterns the snow is drawn with (SnowGround.shader), as RGBA pixels, row by row from the
    /// bottom. Both repeat without a seam and are laid on the snow by world x and z, so they stay put as
    /// the rider goes by. Data, not colours: the textures are made linear, and 128 is "no change".
    ///
    /// Grain is the snow up close: R how light it is, G and B which way the surface leans (x and z), A a
    /// few single crystals to glint. Wind is the snow further off: R broad, soft patches, G and B the lean
    /// of wind ripples a couple of metres apart, A the pale cracks of the glacier's ice (snow does not look
    /// at it). Each one's R, G and B average 128, in every mipmap too,
    /// so the pattern fades out by itself with the distance and never changes the snow's colour as a
    /// whole: the ski tracks, drawn with a plain material in the snow's own colours, still match it.
    /// </summary>
    public static class SnowTile
    {
        /// <summary>The grain: pixels a side, and metres.</summary>
        public const int GrainSize = 256;
        public const float GrainMetres = 2f;

        /// <summary>The wind's pattern: pixels a side.</summary>
        public const int WindSize = 128;

        /// <summary>
        /// The wind's pattern is laid at an angle to the slope, so its repeats do not line up down the
        /// hill: its u is (2x + z) and its v (2z - x), over this many metres. The tile is then
        /// WindSpan / sqrt(5) = 14.3 m wide.
        /// </summary>
        public const float WindSpan = 32f;

        private const int Seed = 5081;

        // The grain's soft lumps, in cells across the tile (25 cm down to 3 cm), and their shares
        private static readonly int[] GrainCells = { 8, 16, 32, 64 };
        private static readonly double[] GrainShares = { 0.26, 0.26, 0.30, 0.26 };
        private const double GrainWhite = 0.16;      // and pixel by pixel, on top
        private const double GrainContrast = 150;    // in 255ths, for a height of 1
        private const double GrainLean = 190;

        // One pixel in this many is a crystal
        private const int CrystalOdds = 210;

        // Ripples across the wind's tile. Whole numbers, or it would not repeat.
        private const int RippleU = 2;
        private const int RippleV = 7;
        private const double WindContrast = 165;
        private const double WindLean = 210;

        // Plates of ice across the wind's tile, and how far from an edge its crack fades out, in plates
        private const int CrackCells = 5;
        private const double CrackWidth = 0.1;

        /// <summary>The snow up close (GrainSize a side).</summary>
        public static byte[] Grain()
        {
            const int n = GrainSize;
            var height = new double[n * n];
            for (int o = 0; o < GrainCells.Length; o++) AddNoise(height, n, GrainCells[o], GrainShares[o], Seed + o);

            // The lean comes from the soft lumps alone: pixel by pixel it would only glitter
            var pixels = new byte[4 * n * n];
            WriteLean(height, n, GrainLean, pixels);

            for (int i = 0; i < height.Length; i++) height[i] += GrainWhite * Unit(i, 0, Seed + 20);
            WriteLevel(height, GrainContrast, 0, pixels);

            for (int i = 0; i < height.Length; i++)
            {
                uint h = Hash(i, 1, Seed + 30);
                pixels[4 * i + 3] = h % CrystalOdds == 0 ? (byte)(160 + (h >> 16) % 96) : (byte)0;
            }
            return pixels;
        }

        /// <summary>The snow further off (WindSize a side).</summary>
        public static byte[] Wind()
        {
            const int n = WindSize;
            var bend = new double[n * n];
            AddNoise(bend, n, 3, 1.0, Seed + 40);
            AddNoise(bend, n, 7, 0.45, Seed + 41);
            var strength = new double[n * n];
            AddNoise(strength, n, 4, 1.0, Seed + 42);

            var ripples = new double[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int i = y * n + x;
                    double phase = 2 * Math.PI * (RippleU * x + RippleV * y) / n + 2.6 * bend[i];

                    // Steeper on the side away from the wind, and only in patches
                    double wave = Math.Sin(phase) + 0.28 * Math.Sin(2 * phase + 0.7);
                    double share = Math.Min(1, Math.Max(0, 0.55 + 1.1 * strength[i]));
                    ripples[i] = 0.5 * wave * share;
                }
            }

            var pixels = new byte[4 * n * n];
            WriteLean(ripples, n, WindLean, pixels);

            var patches = new double[n * n];
            AddNoise(patches, n, 3, 0.55, Seed + 50);
            AddNoise(patches, n, 6, 0.45, Seed + 51);
            AddNoise(patches, n, 13, 0.3, Seed + 52);
            AddNoise(patches, n, 32, 0.2, Seed + 53);
            for (int i = 0; i < patches.Length; i++) patches[i] += 0.22 * ripples[i];
            WriteLevel(patches, WindContrast, 0, pixels);

            WriteCracks(n, pixels);
            return pixels;
        }

        // The edges between plates of ice some three metres across: 255 along an edge, 0 a pixel or two away.
        // A plate is all that lies nearest its own point, one point to a cell, round from edge to edge.
        private static void WriteCracks(int size, byte[] pixels)
        {
            var wander = new double[size * size];
            AddNoise(wander, size, 9, 0.7, Seed + 60);
            AddNoise(wander, size, 21, 0.3, Seed + 61);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    double u = (double)x * CrackCells / size + wander[i];
                    double v = (double)y * CrackCells / size + wander[(i + size * size / 2) % (size * size)];
                    int cu = (int)Math.Floor(u), cv = (int)Math.Floor(v);
                    double near = double.MaxValue, next = double.MaxValue;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int kx = (cu + dx + CrackCells) % CrackCells, ky = (cv + dy + CrackCells) % CrackCells;
                            double ex = cu + dx + 0.5 + 0.8 * Unit(kx, ky, Seed + 62) - u;
                            double ey = cv + dy + 0.5 + 0.8 * Unit(kx, ky, Seed + 63) - v;
                            double away = Math.Sqrt(ex * ex + ey * ey);
                            if (away < near) { next = near; near = away; }
                            else if (away < next) next = away;
                        }
                    }
                    pixels[4 * i + 3] = (byte)(255 * Math.Max(0, 1 - (next - near) / CrackWidth));
                }
            }
        }

        // Value noise of this many cells across the tile, -share/2 to share/2, round from edge to edge
        private static void AddNoise(double[] into, int size, int cells, double share, int seed)
        {
            var knots = new double[cells * cells];
            for (int j = 0; j < cells; j++)
            {
                for (int i = 0; i < cells; i++) knots[j * cells + i] = share * Unit(i, j, seed);
            }

            // Where each pixel falls between the knots is the same along both sides
            var at = new int[size];
            var next = new int[size];
            var part = new double[size];
            for (int x = 0; x < size; x++)
            {
                double c = (double)x * cells / size;
                at[x] = (int)c;
                next[x] = (at[x] + 1) % cells;
                double t = c - at[x];
                part[x] = t * t * (3 - 2 * t);
            }

            for (int y = 0; y < size; y++)
            {
                int low = at[y] * cells, high = next[y] * cells;
                double v = part[y];
                for (int x = 0; x < size; x++)
                {
                    double a = knots[low + at[x]], b = knots[low + next[x]];
                    double c = knots[high + at[x]], d = knots[high + next[x]];
                    double u = part[x];
                    double bottom = a + (b - a) * u;
                    into[y * size + x] += bottom + (c + (d - c) * u - bottom) * v;
                }
            }
        }

        // Heights as levels about 128, their mean taken out first
        private static void WriteLevel(double[] height, double contrast, int channel, byte[] pixels)
        {
            double mean = 0;
            for (int i = 0; i < height.Length; i++) mean += height[i];
            mean /= height.Length;

            double carried = 0;
            for (int i = 0; i < height.Length; i++) pixels[4 * i + channel] = Level((height[i] - mean) * contrast, ref carried);
        }

        // Which way the surface leans: down the height's slope, from the pixels either side
        private static void WriteLean(double[] height, int size, double contrast, byte[] pixels)
        {
            double carriedX = 0, carriedZ = 0;
            for (int y = 0; y < size; y++)
            {
                int below = (y + size - 1) % size * size, above = (y + 1) % size * size;
                for (int x = 0; x < size; x++)
                {
                    int left = (x + size - 1) % size, right = (x + 1) % size;
                    int i = 4 * (y * size + x);
                    pixels[i + 1] = Level((height[y * size + left] - height[y * size + right]) * contrast, ref carriedX);
                    pixels[i + 2] = Level((height[below + x] - height[above + x]) * contrast, ref carriedZ);
                }
            }
        }

        // The rounding, and whatever does not fit, go on to the next pixel: the mean stays 128 exactly
        private static byte Level(double value, ref double carried)
        {
            double wanted = 128 + value + carried;
            double level = Math.Min(255, Math.Max(0, Math.Round(wanted)));
            carried = Math.Min(4, Math.Max(-4, wanted - level));
            return (byte)level;
        }

        // -0.5 to 0.5
        private static double Unit(int x, int y, int seed) => Hash(x, y, seed) / 4294967295.0 - 0.5;

        private static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 374761393u + (uint)x * 668265263u + (uint)y * 2147483647u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 16)) * 2246822519u;
                return h ^ (h >> 13);
            }
        }
    }
}
