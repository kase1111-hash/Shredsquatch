using System;

namespace Shredsquatch.Art
{
    // Wood, stone and what else the world is built of
    public static partial class ArtTextureArt
    {
        /// <summary>
        /// The darkest shade of a kind. Rock, shingles and asphalt cover whole hillsides and streets, so they
        /// keep closest to one shade; the joints of bricks and boards may go a little deeper.
        /// </summary>
        internal static float Floor(ArtTexture kind)
        {
            switch (kind)
            {
                case ArtTexture.Rock:
                case ArtTexture.Shingle:
                case ArtTexture.Asphalt: return 0.85f;
                case ArtTexture.Wood:
                case ArtTexture.Bark:
                case ArtTexture.Brick: return 0.78f;
                default: return Darkest;
            }
        }

        // Four boards one above the other, their grain and their joints along u. The even ones have a butt
        // joint each; the odd ones have none, so that a post or a rail (ArtGrain) can be one of them
        private static void Wood(float[] shade)
        {
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size * Boards;
                    int board = (int)v;
                    float up = v - board;

                    // The grain: long streaks that wander, each board with its own and a shade of its own
                    float wander = up + 0.10f * Noise(u, board / (float)Boards, 3, Boards, 21);
                    float streak = 0.65f * Noise(u, wander, 2, 8, 30 + board) + 0.35f * Noise(u, wander, 5, 20, 40 + board);
                    float tone = 0.93f + 0.035f * (Hash(board, 0, 24) - 0.5f) + 0.17f * (streak - 0.5f);

                    // The dark line between two boards, its lower edge soft
                    float gap = MathF.Min(up, 1f - up) * Size / Boards;
                    tone -= 0.11f * Math.Clamp(1.6f - gap, 0f, 1f);

                    if ((board & 1) == 0)
                    {
                        float joint = MathF.Abs(u - (0.2f + 0.3f * board)) * Size;
                        tone -= 0.08f * Math.Clamp(1.3f - joint, 0f, 1f);
                    }

                    shade[py * Size + px] = tone;
                }
            }
        }

        // Tall plates of bark that taper into each other, furrows between them, up the trunk
        private static void Bark(float[] shade)
        {
            float[] plates = Middles(9, 3, 52);
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size;
                    float bent = u + 0.045f * (Noise(u, v, 4, 5, 51) - 0.5f);
                    Cells(bent, v, 9, 3, plates, out float edge, out int plate, out _, out _);
                    float ridge = Smooth(Math.Clamp(edge * 2.6f, 0f, 1f));
                    float fine = Noise(bent, v, 34, 7, 53);
                    shade[py * Size + px] = 0.80f + 0.12f * ridge + 0.05f * Hash(plate, 1, 54) + 0.07f * (fine - 0.4f);
                }
            }
        }

        // Broken stone: flat chips, each turned a little its own way like the faces of the rock itself, on
        // uneven beds with a crack along the foot of some of them. Low contrast: the real faces make the look
        private static void Rock(float[] shade)
        {
            const int Beds = 7;
            float[] larger = Middles(4, 7, 62), smaller = Middles(9, 15, 63);
            float[] largerTurned = Turned(4 * 7, 62), smallerTurned = Turned(9 * 15, 63);
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size;

                    // Chips of two sizes, wider than they are tall
                    float bent = 0.02f * (Noise(u, v, 9, 9, 60) - 0.5f), bu = u + bent, bv = v - bent;
                    float large = Chip(bu, bv, 4, 7, larger, largerTurned), small = Chip(bu, bv, 9, 15, smaller, smallerTurned);

                    // The beds rise and fall, and are not of one thickness
                    float bed = (v + 0.09f * (Noise(u, v, 2, 2, 64) - 0.5f) + 0.035f * (Noise(u, v, 6, 5, 65) - 0.5f)) * Beds;
                    int row = (int)MathF.Floor(bed);
                    float up = bed - row - 0.35f * Hash(Wrap(row, Beds), 0, 66);
                    if (up < 0f) up += 1f - 0.35f * (Hash(Wrap(row, Beds), 0, 66) - Hash(Wrap(row - 1, Beds), 0, 66));
                    float broken = Smooth(Math.Clamp(Noise(u, v, 5, 4, 67) * 2.4f - 0.9f, 0f, 1f));
                    float crack = Math.Clamp(1f - up * Size / Beds * 0.55f, 0f, 1f) * broken;

                    float grain = Noise(u, v, 48, 48, 68) - 0.5f;
                    float tone = 0.945f + 0.075f * large + 0.05f * small - 0.075f * crack + 0.035f * grain;
                    if (Hash(px, py, 69) > 0.988f) tone -= 0.03f;
                    shade[py * Size + px] = tone;
                }
            }
        }

        // The light on the chip at (u, v): from -1 to 1 by which way it is turned, a little across it as well
        private static float Chip(float u, float v, int acrossU, int acrossV, float[] middles, float[] turned)
        {
            Cells(u, v, acrossU, acrossV, middles, out _, out int cell, out float dx, out float dy);
            return turned[cell * 3] + dx * turned[cell * 3 + 1] + dy * turned[cell * 3 + 2];
        }

        // How each chip is turned: its own shade, and how much lighter it gets one cell to the right and one up
        private static float[] Turned(int chips, int seed)
        {
            var turned = new float[chips * 3];
            for (int i = 0; i < chips; i++)
            {
                float a = Hash(i, 3, seed) * MathF.PI * 2f;
                turned[i * 3] = 0.6f * (Hash(i, 2, seed) * 2f - 1f);
                turned[i * 3 + 1] = 0.55f * MathF.Cos(a);
                turned[i * 3 + 2] = 0.55f * MathF.Sin(a);
            }
            return turned;
        }

        // Where the middle of each of a tile's uneven cells lies in its square: across, up, across, up...
        private static float[] Middles(int acrossU, int acrossV, int seed)
        {
            var middles = new float[acrossU * acrossV * 2];
            for (int i = 0; i < middles.Length; i++) middles[i] = 0.15f + 0.7f * Hash(i / 2, i & 1, seed);
            return middles;
        }

        /// <summary>
        /// The tile cut into acrossU by acrossV uneven cells: which one (u, v) is in, where it lies from
        /// the cell's middle (in cells), and how far it is from the nearest edge (0 on it, about 0.5 inside).
        /// </summary>
        private static void Cells(float u, float v, int acrossU, int acrossV, float[] middles, out float edge, out int cell, out float dx, out float dy)
        {
            float x = u * acrossU, y = v * acrossV;
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
            float best = float.MaxValue, second = float.MaxValue;
            cell = 0;
            dx = dy = 0f;
            for (int cy = y0 - 1; cy <= y0 + 1; cy++)
            {
                int first = Wrap(cy, acrossV) * acrossU, column = Wrap(x0 - 1, acrossU);
                for (int cx = x0 - 1; cx <= x0 + 1; cx++)
                {
                    int id = first + column;
                    if (++column == acrossU) column = 0;
                    float ox = x - (cx + middles[id * 2]), oy = y - (cy + middles[id * 2 + 1]);
                    float d = ox * ox + oy * oy;
                    if (d < best)
                    {
                        second = best;
                        best = d;
                        cell = id;
                        dx = ox;
                        dy = oy;
                    }
                    else if (d < second)
                    {
                        second = d;
                    }
                }
            }
            edge = MathF.Sqrt(second) - MathF.Sqrt(best);
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        // Eight courses of four bricks, every other one half a brick on
        private static void Brick(float[] shade)
        {
            const int Courses = 8, Bricks = 4;
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float y = (py + 0.5f) / Size * Courses;
                    int course = (int)y;
                    float x = (px + 0.5f) / Size * Bricks + ((course & 1) == 0 ? 0f : 0.5f);
                    int brick = (int)MathF.Floor(x);
                    float edge = MathF.Min(MathF.Min(x - brick, brick + 1 - x) * Size / Bricks, MathF.Min(y - course, course + 1 - y) * Size / Courses);
                    float tone = 0.90f + 0.08f * Hash(Wrap(brick, Bricks), course, 71) + 0.03f * (Hash(px, py, 72) - 0.5f);
                    shade[py * Size + px] = edge < 1f ? 0.79f : tone;
                }
            }
        }

        // Eight rows of shingles, each a little lighter toward its lower edge, which lies in the shade of its
        // own thickness on the row below
        private static void Shingle(float[] shade)
        {
            const int Rows = 8, Across = 8;
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float y = (py + 0.5f) / Size * Rows;
                    int row = (int)y;
                    float x = (px + 0.5f) / Size * Across + ((row & 1) == 0 ? 0f : 0.5f);
                    int one = (int)MathF.Floor(x);
                    float up = y - row, side = MathF.Min(x - one, one + 1 - x) * Size / Across;
                    float tone = 0.91f + 0.06f * Hash(Wrap(one, Across), row, 81) + 0.03f * (1f - up);
                    if (up > 0.86f) tone -= 0.085f;
                    if (side < 1f) tone -= 0.05f;
                    shade[py * Size + px] = tone;
                }
            }
        }

        // Fine stones in tar or cement, a little worn in patches
        private static void Asphalt(float[] shade)
        {
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size;
                    float worn = 0.6f * Noise(u, v, 5, 4, 92) + 0.4f * Noise(u, v, 11, 13, 93);
                    shade[py * Size + px] = 0.87f + 0.09f * Hash(px, py, 91) + 0.07f * (worn - 0.3f);
                }
            }
        }
    }
}
