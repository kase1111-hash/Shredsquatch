using System;

namespace Shredsquatch.Art
{
    // Wood, stone and what else the world is built of
    public static partial class ArtTextureArt
    {
        // Four boards one above the other, their grain and their joints along u
        private static void Wood(float[] shade)
        {
            const int Boards = 4;
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size * Boards;
                    int board = (int)v;
                    float up = v - board;

                    // The grain: long streaks that wander, each board with its own and a shade of its own
                    float wander = up + 0.10f * Noise(u, board / (float)Boards, 3, Boards, 21);
                    float streak = 0.6f * Noise(u, wander, 2, 9, 30 + board) + 0.4f * Noise(u, wander, 5, 22, 40 + board);
                    float tone = 0.86f + 0.10f * Hash(board, 0, 24) + 0.16f * (streak - 0.5f);

                    // The dark line between two boards, its lower edge soft
                    float gap = MathF.Min(up, 1f - up) * Size / Boards;
                    tone -= 0.16f * Math.Clamp(1.6f - gap, 0f, 1f);

                    // One butt joint a board, each somewhere else along it
                    float joint = MathF.Abs(u - (0.13f + 0.74f * Hash(board, 1, 25))) * Size;
                    tone -= 0.12f * Math.Clamp(1.3f - joint, 0f, 1f);

                    shade[py * Size + px] = tone;
                }
            }
        }

        // Furrows that run up the trunk
        private static void Bark(float[] shade)
        {
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size;
                    float bent = u + 0.05f * (Noise(u, v, 3, 4, 51) - 0.5f);
                    float furrow = MathF.Abs(Noise(bent, v, 11, 3, 52) - 0.5f) * 2f;
                    float fine = Noise(bent, v, 30, 9, 53);
                    shade[py * Size + px] = 0.76f + 0.18f * MathF.Sqrt(furrow) + 0.08f * (fine - 0.3f);
                }
            }
        }

        // Faint beds of stone, wavy and uneven, with a grain over them: the facets still make the look
        private static void Rock(float[] shade)
        {
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size;
                    float bend = v + 0.16f * (Noise(u, v, 2, 3, 61) - 0.5f) + 0.07f * (Noise(u, v, 7, 6, 62) - 0.5f);
                    float beds = 0.5f * Noise(u, bend, 2, 7, 63) + 0.5f * Noise(u, bend, 3, 17, 64);
                    float patches = Noise(u, v, 4, 4, 65);
                    float grain = Noise(u, v, 48, 48, 66);

                    float tone = 0.93f + 0.19f * (beds - 0.5f) + 0.06f * (patches - 0.5f) + 0.05f * (grain - 0.5f);

                    // A dark fleck here and there
                    if (Hash(px, py, 67) > 0.985f) tone -= 0.05f;
                    shade[py * Size + px] = Math.Clamp(tone, 0.85f, 1f);
                }
            }
        }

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
                    float tone = 0.88f + 0.10f * Hash(Wrap(brick, Bricks), course, 71) + 0.04f * (Hash(px, py, 72) - 0.5f);
                    shade[py * Size + px] = edge < 1f ? 0.74f : tone;
                }
            }
        }

        // Eight rows of shingles, each row's lower edge in the shade of its own thickness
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
                    float tone = 0.86f + 0.10f * Hash(Wrap(one, Across), row, 81) + 0.05f * (1f - up);
                    if (up > 0.86f) tone -= 0.12f;
                    if (side < 1f) tone -= 0.10f;
                    shade[py * Size + px] = tone;
                }
            }
        }

        // Fine stones in tar, a little worn in patches
        private static void Asphalt(float[] shade)
        {
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float u = (px + 0.5f) / Size, v = (py + 0.5f) / Size;
                    shade[py * Size + px] = 0.84f + 0.12f * Hash(px, py, 91) + 0.08f * (Noise(u, v, 4, 4, 92) - 0.5f);
                }
            }
        }
    }
}
