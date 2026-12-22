using System;

namespace Shredsquatch.Art
{
    // The bases that are patterns: RACING, DOTS, WAVES and PLAID. A base is seen in the air and far away, so they are bold.
    public static partial class BoardGraphics
    {
        // ---- RACING ------------------------------------------------------------------------------------

        private static void RacingBase(Canvas c)
        {
            c.Fade((0f, 0x1D5BE0), (2.5f, 0x1546C4), (5f, 0x0F2F96));
            // Two white stripes the length of it, each with a red line beside it
            c.Box(0.27f, -0.1f, 0.44f, 5.1f);
            c.Box(0.56f, -0.1f, 0.73f, 5.1f);
            c.Ink(0xF7F7F2);
            c.Box(0.215f, -0.1f, 0.245f, 5.1f);
            c.Box(0.755f, -0.1f, 0.785f, 5.1f);
            c.Ink(0xE5262B);

            // Checks over both ends, cut off on a slant
            for (int end = 0; end < 2; end++)
            {
                float side = end == 0 ? 1f : -1f, from = end == 0 ? 0f : 5f;
                c.Poly(-0.1f, from - side * 0.1f, 1.1f, from - side * 0.1f, 1.1f, from + side * 0.98f, 0.5f, from + side * 1.24f, -0.1f, from + side * 0.98f);
                c.Ink(0xE5262B);
                c.Poly(-0.1f, from - side * 0.1f, 1.1f, from - side * 0.1f, 1.1f, from + side * 0.9f, 0.5f, from + side * 1.16f, -0.1f, from + side * 0.9f);
                c.Ink(0xF7F7F2);
                const float Check = 1f / 6f;
                for (int row = 0; row < 8; row++)
                {
                    for (int col = 0; col < 6; col++)
                    {
                        if (((row + col) & 1) == 0) c.Box(col * Check, from + side * row * Check, (col + 1) * Check, from + side * (row + 1) * Check);
                    }
                }
                c.Cutting = true;
                c.Poly(-0.1f, from + side * 0.9f, 0.5f, from + side * 1.16f, 1.1f, from + side * 0.9f, 1.1f, from + side * 1.6f, -0.1f, from + side * 1.6f);
                c.Cutting = false;
                c.Ink(0x14161C);
            }

            // The number, on a round plate
            c.Dot(0.5f, 2.5f, 0.405f);
            c.Ink(0x14161C);
            c.Dot(0.5f, 2.5f, 0.382f);
            c.Ink(0xF7F7F2);
            c.Arc(0.03f, 0.5f, 2.5f, 0.334f, 0.334f);
            c.Ink(0xE5262B);
            c.Poly(0.31f, 2.27f, 0.71f, 2.27f, 0.71f, 2.375f, 0.53f, 2.74f, 0.385f, 2.74f, 0.555f, 2.4f, 0.4f, 2.4f, 0.4f, 2.45f, 0.31f, 2.45f);
            c.Ink(0x14161C);

            // Speed marks between the plate and the checks
            for (int end = 0; end < 2; end++)
            {
                float side = end == 0 ? -1f : 1f;
                for (int i = 0; i < 3; i++)
                {
                    float y = 2.5f + side * (0.62f + i * 0.17f), t = side * 0.07f;
                    c.Poly(0.27f, y, 0.5f, y - side * 0.13f, 0.73f, y, 0.73f, y + t, 0.5f, y - side * 0.13f + t, 0.27f, y + t);
                }
            }
            c.Ink(0xE5262B);
        }

        // ---- DOTS --------------------------------------------------------------------------------------

        private static void DotsBase(Canvas c)
        {
            // A screen of dots that swell and shrink in waves, and big discs in which the two colours change places
            const float Pitch = 0.092f;
            float[] discs = { 0.7f, 0.78f, 0.36f, 0.26f, 1.72f, 0.27f, 0.56f, 2.62f, 0.4f, 0.2f, 3.5f, 0.24f, 0.72f, 4.2f, 0.36f };
            ArtColor sun = Hex(0xFFD23A), pink = Hex(0xF0306E), low = Hex(0x7A2BC4);
            float px = c.W;
            c.Ground((x, y) =>
            {
                // The screen stands at 45 degrees; each dot is as big as the wave is high at its middle
                float u = (x + y) * 0.70711f / Pitch, v = (y - x) * 0.70711f / Pitch;
                float cu = MathF.Floor(u) + 0.5f, cv = MathF.Floor(v) + 0.5f;
                float mx = (cu - cv) * 0.70711f * Pitch, my = (cu + cv) * 0.70711f * Pitch;
                float wave = 0.5f + 0.5f * MathF.Sin(my * 3.3f + 1.5f * MathF.Sin(mx * 3.6f + my * 0.9f));
                float radius = Pitch * (0.1f + 0.4f * wave), dx = x - mx, dy = y - my;
                float dot = Math.Clamp((radius - MathF.Sqrt(dx * dx + dy * dy)) * px + 0.5f, 0f, 1f);

                float inside = 0f;
                for (int i = 0; i < discs.Length; i += 3)
                {
                    float ex = x - discs[i], ey = y - discs[i + 1];
                    if (ex * ex + ey * ey > 0.2f) continue;
                    inside = MathF.Max(inside, Math.Clamp((discs[i + 2] - MathF.Sqrt(ex * ex + ey * ey)) * px + 0.5f, 0f, 1f));
                }
                ArtColor ink = Mix(pink, low, Ramp(1.6f, 4.8f, y));
                return Mix(sun, ink, dot + inside - 2f * dot * inside);
            });
        }

        // ---- WAVES -------------------------------------------------------------------------------------

        private static void WavesBase(Canvas c)
        {
            c.Fade((0f, 0xF7E9CB), (0.7f, 0xF3DDB4), (5f, 0xF3DDB4));
            c.Dot(0.33f, 0.36f, 0.15f);
            c.Ink(0xE8503A);

            uint[] sea = { 0x7CC6C0, 0x3FA3AE, 0x1E7C99, 0x17597F, 0x123F66 };
            const int Rows = 13;
            for (int row = 0; row < Rows; row++)
            {
                float t = row / (Rows - 1f), y = 0.62f + row * 0.37f, size = 0.72f + 0.12f * t, shift = (row & 1) == 0 ? -0.34f : 0.06f;
                uint deep = sea[Math.Min(row, 2 + row % 3)];
                for (int i = 0; i < 3; i++) Roller(c, shift + i * size, y, size);
                c.Box(-0.1f, y + 0.62f * size, 1.1f, y + 1.1f);
                ArtColor body = Hex(deep);
                float top = y;
                c.Ink((float x, float py, ref ArtColor color) =>
                {
                    color = Mix(body, body.Scaled(0.62f), Ramp(top, top + 0.62f, py));
                    return 1f;
                });

                // Lines that follow the back of the wave, and the foam on its lip
                for (int i = 0; i < 3; i++)
                {
                    c.Frame(shift + i * size, y, size);
                    c.Brush(0.004f, 0.022f, 0.01f, 0.02f, 0.46f, 0.26f, 0.32f, 0.44f, 0.18f, 0.6f, 0.13f);
                    c.Brush(0.004f, 0.02f, 0.006f, 0.12f, 0.5f, 0.34f, 0.38f, 0.48f, 0.26f, 0.57f, 0.23f);
                    c.Brush(0.004f, 0.018f, 0.004f, 0.24f, 0.53f, 0.42f, 0.43f, 0.52f, 0.35f, 0.555f, 0.33f);
                }
                c.Ink(0xBFE6DD, 0.75f);
                for (int i = 0; i < 3; i++)
                {
                    c.Frame(shift + i * size, y, size);
                    c.Brush(0.01f, 0.05f, 0.05f, 0.2f, 0.27f, 0.42f, 0.11f, 0.64f, 0.045f, 0.8f, 0.09f, 0.86f, 0.19f);
                    float[] fingers = { 0.88f, 0.22f, 0.034f, 0.835f, 0.225f, 0.03f, 0.79f, 0.205f, 0.03f, 0.755f, 0.165f, 0.026f, 0.72f, 0.13f, 0.024f, 0.9f, 0.165f, 0.022f, 0.93f, 0.26f, 0.014f, 0.86f, 0.285f, 0.012f, 0.95f, 0.18f, 0.01f };
                    for (int k = 0; k < fingers.Length; k += 3) c.Dot(fingers[k], fingers[k + 1], fingers[k + 2]);
                }
                c.Frame();
                c.Ink(0xFBF7EA);
            }
        }

        /// <summary>One wave rolling to the right, 1 long: a long back, a lip that hangs over, a hollow under it.</summary>
        private static void Roller(Canvas c, float x, float y, float size)
        {
            c.Frame(x, y, size);
            c.Outline(
                new[] { -0.02f, 0.4f, 0.2f, 0.27f, 0.42f, 0.11f, 0.64f, 0.045f, 0.8f, 0.09f, 0.87f, 0.21f },
                new[] { 0.87f, 0.21f, 0.78f, 0.17f, 0.69f, 0.18f, 0.635f, 0.26f, 0.68f, 0.35f, 0.82f, 0.41f, 1.02f, 0.39f },
                new[] { 1.02f, 0.39f, 1.02f, 0.9f },
                new[] { 1.02f, 0.9f, -0.02f, 0.9f },
                new[] { -0.02f, 0.9f, -0.02f, 0.4f });
            c.Frame();
        }

        // ---- PLAID -------------------------------------------------------------------------------------

        // The colours of the threads over one repeat: where a band ends, and its colour
        private static readonly (float y, uint color)[] Sett =
        {
            (0.05f, 0xB3242A), (0.066f, 0xF2E3C0), (0.13f, 0xB3242A), (0.27f, 0x17161B), (0.29f, 0xB3242A), (0.33f, 0x17161B), (0.35f, 0xB3242A),
            (0.49f, 0x17161B), (0.555f, 0xB3242A), (0.571f, 0xF2E3C0), (0.68f, 0xB3242A), (0.7f, 0xE7A83A), (0.8f, 0xB3242A)
        };

        private static ArtColor Thread(float at)
        {
            at -= MathF.Floor(at / 0.8f) * 0.8f;
            foreach ((float y, uint color) band in Sett)
            {
                if (at <= band.y) return Hex(band.color);
            }
            return Hex(Sett[0].color);
        }

        private static void PlaidBase(Canvas c)
        {
            // Worked out a thread at a time: a pixel is a thread across or a thread along, whichever is on top
            var along = new ArtColor[c.W];
            var across = new ArtColor[c.H];
            for (int i = 0; i < c.W; i++) along[i] = Soft(i, (i + 0.5f) / c.W + 0.21f, 1f / c.W);
            for (int j = 0; j < c.H; j++) across[j] = Soft(j, (j + 0.5f) * Canvas.Length / c.H + 0.09f, Canvas.Length / c.H);
            const float Fine = 128f;
            // The slant of the weave is left out where a pixel is too big for it
            float weave = 0.52f * Ramp(80f, 200f, c.W);
            c.Ground((x, y) =>
            {
                int i = Math.Min((int)(x * c.W), c.W - 1), j = Math.Min((int)(y * c.H / Canvas.Length), c.H - 1);
                float twill = (x + y) * Fine / 3f;
                twill -= MathF.Floor(twill);
                float over = Ramp(0.3f, 0.5f, twill) - Ramp(0.8f, 1f, twill) - 0.5f;
                ArtColor cloth = Mix(along[i], across[j], 0.5f + weave * over);
                float nap = 0.93f + 0.16f * Noise(x * 70f, y * 24f, 901) + 0.12f * weave * over;
                return cloth.Scaled(nap);
            });
        }

        // A thread's colour, mixed over its own width so that thin bands do not come and go with the size
        private static ArtColor Soft(int i, float at, float wide)
        {
            var sum = new ArtColor(0f, 0f, 0f);
            for (int k = 0; k < 4; k++) sum = Mix(sum, Thread(at + (k - 1.5f) * 0.25f * wide), 1f / (k + 1f));
            return sum.Scaled(0.95f + 0.1f * Speck(i, 7, 902));
        }
    }
}
