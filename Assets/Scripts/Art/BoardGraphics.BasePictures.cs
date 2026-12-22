using System;

namespace Shredsquatch.Art
{
    // The bases that are pictures: FLAMES, PAWS, NIGHT, MELT and BOLT.
    public static partial class BoardGraphics
    {
        // ---- FLAMES ------------------------------------------------------------------------------------

        // One row of tongues: each a stroke that sways, broad at the nose and drawn out to nothing at its
        // tip. Up to solid there are no gaps between them.
        private static void Tongues(Canvas c, float[] tongues, float solid, float grow)
        {
            for (int i = 0; i < tongues.Length; i += 4)
            {
                float x = tongues[i], tip = tongues[i + 1], wide = tongues[i + 2], sway = tongues[i + 3];
                c.Brush(wide * 1.5f + grow, wide * 0.78f + grow, grow, x, -0.1f, x + sway * 0.25f, tip * 0.26f, x - sway * 0.5f, tip * 0.5f, x + sway * 0.55f, tip * 0.74f, x + sway * 0.15f, tip * 0.9f,
                    x - sway * 0.75f, tip);
            }
            c.Box(-0.1f, -0.1f, 1.1f, solid);
        }

        private static void FlamesBase(Canvas c)
        {
            c.Fade((0f, 0x1B1416), (5f, 0x0E0C10));
            // A glow on the black, going out towards the tail
            c.Wash(0x801A0A, (x, y) => 0.7f * (1f - Ramp(0.6f, 4.9f, y)) * (0.5f + 0.5f * Noise(x * 3f, y * 2f, 951)));

            // The far flames, dark red and long
            Tongues(c, new[] { 0.03f, 3.5f, 0.2f, 0.1f, 0.25f, 4.6f, 0.2f, -0.13f, 0.5f, 3.95f, 0.2f, 0.12f, 0.72f, 4.75f, 0.2f, 0.12f, 0.96f, 3.9f, 0.2f, -0.11f }, 0.9f, 0f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xC02A1C, 0x6A1017, Ramp(1.8f, 4.5f, y));
                return 1f;
            });

            // The near ones, yellow at the nose and red at the tips, with a pale line round them
            float[] near = { 0.02f, 2.3f, 0.19f, -0.1f, 0.2f, 3.05f, 0.2f, 0.13f, 0.43f, 3.95f, 0.21f, -0.14f, 0.66f, 2.85f, 0.19f, 0.12f, 0.84f, 3.5f, 0.2f, -0.12f, 1f, 2.5f, 0.17f, 0.09f };
            Tongues(c, near, 1.1f, 0.034f);
            c.Ink(0xFFEFC4);
            Tongues(c, near, 1.1f, 0f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                float at = y + 0.25f * (Noise(x * 4f, y * 1.2f, 955) - 0.5f);
                color = at < 0.7f ? Mix(0xFFF8D6, 0xFFDF45, Ramp(0.15f, 0.7f, at)) : at < 1.6f ? Mix(0xFFDF45, 0xFF9A1F, Ramp(0.7f, 1.6f, at)) : Mix(0xFF9A1F, 0xE02A17, Ramp(1.6f, 3.2f, at));
                return 1f;
            });

            // The heart of the fire, inside them
            Tongues(c, new[] { 0.06f, 1.2f, 0.17f, -0.06f, 0.24f, 1.75f, 0.17f, 0.08f, 0.46f, 2.4f, 0.17f, -0.09f, 0.68f, 1.6f, 0.17f, 0.08f, 0.86f, 2f, 0.17f, -0.08f, 1f, 1.2f, 0.14f, 0.05f }, 0f, 0f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFFBE0, 0xFFD93B, Ramp(0.1f, 1.7f, y));
                return 0.92f * Ramp(0.3f, 1f, y);
            });

            // Licks that have come off, and sparks
            c.Brush(0f, 0.075f, 0f, 0.27f, 3.3f, 0.33f, 3.5f, 0.27f, 3.68f, 0.31f, 3.9f);
            c.Brush(0f, 0.06f, 0f, 0.66f, 3.2f, 0.6f, 3.36f, 0.66f, 3.54f, 0.62f, 3.7f);
            c.Brush(0f, 0.05f, 0f, 0.53f, 4.15f, 0.49f, 4.28f, 0.53f, 4.4f, 0.5f, 4.52f);
            c.Ink(0xF7681F);
            var rnd = new ArtRandom(19);
            for (int i = 0; i < 60; i++) c.Dot(rnd.Next(), rnd.Range(2.4f, 4.95f), rnd.Range(0.003f, 0.012f));
            c.Ink(0xFFB53A);
        }

        // ---- PAWS --------------------------------------------------------------------------------------

        /// <summary>A bear's front paw, about 80 across, pointing up: a broad pad, five toes and the marks of the claws.</summary>
        private static void BearPaw(Canvas c)
        {
            c.Blob(-33, 8, -29, -8, -13, -15, 4, -18, 19, -13, 31, -5, 34, 11, 24, 23, 8, 18, -8, 20, -24, 24);
            float[] toes = { -36, -21, 8.5f, -20, -36, 9.5f, 1, -41, 10f, 22, -35, 9.5f, 37, -19, 8.5f };
            for (int i = 0; i < toes.Length; i += 3)
            {
                float x = toes[i], y = toes[i + 1], r = toes[i + 2], lean = x * 0.011f;
                c.Ellipse(x, y, r, r * 1.2f, x * 0.7f);
                c.Brush(4.5f, 4.5f, 1f, x + lean * 17, y - 17, x + lean * 22, y - 22, x + lean * 25, y - 28);
            }
        }

        private static void PawsBase(Canvas c)
        {
            // Snow in evening light, soft drifts across it
            c.Fade((0f, 0xF3F8FB), (2.5f, 0xDCEAF4), (5f, 0xC3DAEC));
            c.Wash(0xFFFFFF, (x, y) => Math.Min(0.65f, 2f * MathF.Max(0f, Clouds(x * 1.5f + 0.4f * y, y * 1.9f - 0.6f * x, 1001, 3) - 0.5f)));
            c.Wash(0x8CB8DE, (x, y) => Math.Min(0.65f, 2f * MathF.Max(0f, 0.5f - Clouds(x * 1.5f + 0.4f * y, y * 1.9f - 0.6f * x, 1001, 3))));

            // A hare went across first
            for (int i = 0; i < 6; i++)
            {
                float x = -0.02f + i * 0.21f, y = 3.42f - i * 0.36f;
                c.Frame(x, y, 0.0021f, 32f);
                c.Ellipse(-11, -22, 6.5f, 17f);
                c.Ellipse(11, -22, 6.5f, 17f);
                c.Ellipse(-3, 16, 5.5f, 8f);
                c.Ellipse(3, 36, 5.5f, 8f);
            }
            c.Frame();
            c.Ink(0x7FA6C6);

            // Then the bear, from the tail to the nose, in no hurry
            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = 0; i < 7; i++)
                {
                    float side = (i & 1) == 0 ? 1f : -1f, y = 4.52f - i * 0.67f, x = 0.5f + side * 0.18f + 0.03f * MathF.Sin(i * 1.3f);
                    float shift = pass == 0 ? 0.016f : 0f;
                    c.Frame(x - shift, y + shift * 1.6f, 0.0044f, side * 9f + 6f * MathF.Sin(i * 2.1f));
                    if (pass < 2)
                    {
                        BearPaw(c);
                        continue;
                    }
                    // Deeper in the middle of each pad
                    c.Blob(-23, 8, -19, -5, 2, -10, 21, -4, 25, 9, 8, 11, -8, 12);
                }
                c.Frame();
                // The far rim catches the light, the print itself is in shadow
                c.Ink(pass == 0 ? 0xFFFFFFu : pass == 1 ? 0x27507Fu : 0x173759u, pass == 2 ? 0.7f : 1f);
            }
        }

        // ---- NIGHT -------------------------------------------------------------------------------------

        // A star with five points, one of them up
        private static void Star(Canvas c, float x, float y, float r, float degrees)
        {
            c.Frame(x, y, r, degrees);
            var at = new float[20];
            for (int i = 0; i < 10; i++)
            {
                float a = (i * 36f - 90f) * MathF.PI / 180f, far = (i & 1) == 0 ? 1f : 0.46f;
                at[i * 2] = MathF.Cos(a) * far;
                at[i * 2 + 1] = MathF.Sin(a) * far;
            }
            c.Poly(at);
            c.Frame();
        }

        private static float FarStars(float x, float y)
        {
            float off = (x - 0.5f) * 0.8f - (y - 2.45f) * 0.42f;
            if (off > 0.9f || off < -0.9f) return 0f;
            off += 0.25f * (Clouds(x * 2f, y * 2f, 1101, 3) - 0.5f);
            return MathF.Exp(-off * off * 16f);
        }

        private static void NightBase(Canvas c)
        {
            var rnd = new ArtRandom(41);
            c.Fade((0f, 0x0A0F2E), (1.8f, 0x15205A), (3.4f, 0x2A2F7C), (5f, 0x4A3D93));
            // A band of far stars slants over the middle, blue with a paler heart
            c.Wash(0x5C6BDB, (x, y) => 0.8f * FarStars(x, y) * Ramp(0.25f, 0.65f, Clouds(x * 4f, y * 4f, 1111, 4)));
            c.Wash(0xDBB8F2, (x, y) => 0.75f * FarStars(x, y) * Ramp(0.48f, 0.8f, Clouds(x * 4f, y * 4f, 1111, 4)));
            Stars(c, 170, 0f, 4.3f, 0.008f, ref rnd);
            for (int i = 0; i < 70; i++)
            {
                float x = rnd.Next();
                c.Dot(x, 2.45f + (x - 0.5f) * 1.9f + rnd.Range(-0.4f, 0.4f), rnd.Range(0.002f, 0.007f));
            }
            c.Ink(0xF3F3FF, 0.9f);

            // The moon, a thin bright one with the rest of it just showing
            const float Mx = 0.5f, My = 0.93f, R = 0.37f;
            c.Dot(Mx, My, R * 1.24f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = new ArtColor(1f, 0.9f, 0.62f);
                float far = MathF.Sqrt((x - Mx) * (x - Mx) + (y - My) * (y - My)) / R;
                return 0.3f * (1f - Ramp(0.9f, 1.24f, far));
            });
            c.Dot(Mx, My, R);
            c.Ink(0x232C6A);
            c.Dot(Mx, My, R);
            c.Cutting = true;
            c.Dot(Mx + 0.17f, My - 0.075f, R * 0.88f);
            c.Cutting = false;
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFF4CF, 0xFFC95E, Ramp(0.6f, 1.35f, y));
                return 1f;
            });
            c.Dot(0.235f, 0.93f, 0.032f);
            c.Dot(0.29f, 1.1f, 0.04f);
            c.Dot(0.4f, 1.215f, 0.026f);
            c.Dot(0.225f, 0.8f, 0.018f);
            c.Ink(0xE8AE4C, 0.8f);

            // Stars cut out of paper, on threads
            float[] hung = { 0.66f, 1.03f, 0.115f, 8f, 0.2f, 1.98f, 0.085f, -12f, 0.83f, 1.78f, 0.075f, 10f, 0.47f, 2.42f, 0.13f, -6f, 0.8f, 2.95f, 0.09f, 14f, 0.19f, 3.12f, 0.1f, 6f };
            for (int i = 4; i < hung.Length; i += 4) c.Line(0.005f, hung[i], -0.1f, hung[i], hung[i + 1]);
            c.Line(0.005f, 0.66f, 0.62f, 0.66f, 1.03f);
            c.Ink(0xC9CDF2, 0.5f);
            for (int i = 0; i < hung.Length; i += 4) Star(c, hung[i], hung[i + 1], hung[i + 2], hung[i + 3]);
            c.Ink(0xFFD766);

            // One falls
            c.Brush(0.002f, 0.02f, 0.05f, 0.98f, 3.06f, 0.75f, 3.42f, 0.5f, 3.72f);
            c.Brush(0.002f, 0.008f, 0.01f, 0.9f, 3.05f, 0.68f, 3.38f, 0.47f, 3.64f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = new ArtColor(1f, 0.95f, 0.8f);
                return Ramp(1f, 0.5f, x);
            });
            Star(c, 0.47f, 3.74f, 0.085f, 20f);
            c.Ink(0xFFFBEA);

            // Clouds, cut out as well, one behind the other
            uint[] cut = { 0x6157B0, 0x8478C9, 0xB3A6E2, 0xE9E2F7 };
            for (int row = 0; row < cut.Length; row++)
            {
                float y = 4.12f + row * 0.21f;
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.05f + i * 0.23f + (row & 1) * 0.1f + rnd.Range(-0.02f, 0.02f), r = rnd.Range(0.11f, 0.18f);
                    c.Dot(x, y + rnd.Range(0f, 0.05f), r);
                }
                c.Box(-0.1f, y + 0.04f, 1.1f, 5.1f);
                float top = y;
                ArtColor paper = Hex(cut[row]);
                c.Ink((float x, float py, ref ArtColor color) =>
                {
                    color = Mix(paper, Mix(paper, new ArtColor(0.3f, 0.26f, 0.62f), 0.5f), Ramp(top - 0.02f, top + 0.4f, py));
                    return 1f;
                });
            }
        }

        // ---- MELT --------------------------------------------------------------------------------------

        private static void MeltBase(Canvas c)
        {
            // Coats of paint poured over the nose one after the other. The first ran furthest.
            uint[] coats = { 0x6A2BD1, 0x1F74F2, 0x16C2C2, 0x9BE02F, 0xFFD52B, 0xFF7A29, 0xFF2F78 };
            c.Fade((0f, 0x1D1140), (5f, 0x170C33));
            var rnd = new ArtRandom(66);
            for (int coat = 0; coat < coats.Length; coat++)
            {
                float edge = 3.55f - coat * 0.56f;
                const int Drips = 6;
                var x = new float[Drips];
                var y = new float[Drips];
                var r = new float[Drips];
                for (int i = 0; i < Drips; i++)
                {
                    x[i] = -0.04f + (i + 0.5f) * 1.08f / Drips + rnd.Range(-0.025f, 0.025f);
                    r[i] = rnd.Range(0.036f, 0.062f);
                    y[i] = edge + rnd.Range(0.14f, 0.36f) + ((i + coat) % 3 == 0 ? rnd.Range(0.3f, 0.75f) : 0f);
                }
                // Along the lower edge: down one side of a drip, round its end, up into the hollow before the next
                var at = new float[(Drips * 8 + 5) * 2];
                int n = 0;
                void Point(float px, float py)
                {
                    at[n++] = px;
                    at[n++] = py;
                }
                Point(-0.15f, edge);
                for (int i = 0; i < Drips; i++)
                {
                    float waist = r[i] * 0.8f, left = i == 0 ? -0.1f : (x[i - 1] + x[i]) * 0.5f;
                    Point(left, edge - 0.05f - 0.03f * (i % 2));
                    Point(x[i] - waist, edge + (y[i] - edge) * 0.34f);
                    Point(x[i] - r[i], y[i] - r[i] * 0.25f);
                    Point(x[i] - r[i] * 0.72f, y[i] + r[i] * 0.55f);
                    Point(x[i], y[i] + r[i] * 0.88f);
                    Point(x[i] + r[i] * 0.72f, y[i] + r[i] * 0.55f);
                    Point(x[i] + r[i], y[i] - r[i] * 0.25f);
                    Point(x[i] + waist, edge + (y[i] - edge) * 0.34f);
                }
                Point(1.1f, edge - 0.05f);
                Point(1.15f, edge);
                Array.Resize(ref at, n);

                // Its shadow on the coat below, then the coat
                for (int pass = 0; pass < 2; pass++)
                {
                    c.Frame(pass == 0 ? 0.022f : 0f, pass == 0 ? 0.045f : 0f, 1f);
                    c.Outline(at, new[] { 1.15f, edge, 1.15f, -0.2f }, new[] { 1.15f, -0.2f, -0.15f, -0.2f }, new[] { -0.15f, -0.2f, -0.15f, edge });
                    c.Frame();
                    if (pass == 0) c.Ink(0x12062E, 0.4f);
                    else c.Ink(coats[coat]);
                }

                // A drop on its way, and a wet shine down each drip
                for (int i = 0; i < Drips; i++)
                {
                    if ((i + coat) % 3 != 0) continue;
                    c.Ellipse(x[i], y[i] + r[i] + 0.1f, r[i] * 0.5f, r[i] * 0.72f);
                    c.Brush(0.001f, r[i] * 0.35f, r[i] * 0.8f, x[i], y[i] + r[i] + 0.02f, x[i], y[i] + r[i] + 0.06f, x[i], y[i] + r[i] + 0.1f);
                }
                c.Ink(coats[coat]);
                for (int i = 0; i < Drips; i++)
                {
                    c.Brush(0.004f, 0.017f, 0.012f, x[i] - r[i] * 0.42f, edge + (y[i] - edge) * 0.42f, x[i] - r[i] * 0.45f, y[i] - r[i] * 1.6f, x[i] - r[i] * 0.45f, y[i] - r[i] * 0.7f);
                    c.Dot(x[i] - r[i] * 0.35f, y[i] - r[i] * 0.1f, 0.009f);
                }
                c.Ink(0xFFFFFF, 0.6f);
            }
        }

        // ---- BOLT --------------------------------------------------------------------------------------

        private static void Zigzag(Canvas c)
        {
            c.Poly(0.62f, -0.1f, 0.98f, -0.1f, 0.71f, 1.02f, 0.95f, 0.98f, 0.62f, 2.14f, 0.9f, 2.09f, 0.56f, 3.22f, 0.82f, 3.18f, 0.3f, 5.2f, 0.42f, 3.62f, 0.15f, 3.68f, 0.38f, 2.55f, 0.1f, 2.61f, 0.4f, 1.42f, 0.12f, 1.48f);
        }

        private static void BoltBase(Canvas c)
        {
            float px = c.W;
            c.Ground((x, y) =>
            {
                // Violet, lit from the bolt, through a screen of dots
                float glow = 1f - Ramp(0f, 0.75f, MathF.Abs(x - 0.55f + 0.05f * y) + 0.12f);
                ArtColor ground = Mix(0x2A0A63, 0x5A1BC4, glow);
                const float Pitch = 0.075f;
                float u = (x + y) * 0.70711f / Pitch, v = (y - x) * 0.70711f / Pitch;
                float cu = MathF.Floor(u) + 0.5f, cv = MathF.Floor(v) + 0.5f, mx = (cu - cv) * 0.70711f * Pitch, my = (cu + cv) * 0.70711f * Pitch;
                float size = Pitch * 0.46f * Ramp(0.06f, 0.6f, MathF.Abs(mx - 0.55f + 0.05f * my));
                float dot = Math.Clamp((size - MathF.Sqrt((x - mx) * (x - mx) + (y - my) * (y - my))) * px + 0.5f, 0f, 1f);
                return Mix(ground, new ArtColor(0.1f, 0.03f, 0.27f), 0.85f * dot);
            });

            // Smaller streaks run off it
            float[][] forks =
            {
                new[] { 0.22f, 0.5f, 0.1f, 0.78f, 0.2f, 0.76f, 0.05f, 1.12f }, new[] { 0.8f, 1.5f, 0.93f, 1.74f, 0.85f, 1.74f, 0.99f, 2.06f },
                new[] { 0.17f, 2.86f, 0.05f, 3.1f, 0.14f, 3.1f, 0.02f, 3.42f }, new[] { 0.72f, 3.7f, 0.86f, 3.96f, 0.77f, 3.97f, 0.9f, 4.3f }, new[] { 0.3f, 0.1f, 0.42f, 0.32f, 0.33f, 0.32f, 0.44f, 0.6f }
            };
            foreach (float[] fork in forks) c.Line(0.034f, fork);
            c.Ink(0x1BE3F2);
            foreach (float[] fork in forks) c.Line(0.012f, fork);
            c.Ink(0xF2FFFF);

            // The bolt three times: a blue one knocked out of line, a black rim, and the yellow
            c.Frame(-0.055f, 0.05f, 1f);
            Zigzag(c);
            c.Ink(0x16D5EE);
            c.Frame();
            float[] rim = { 0.62f, -0.1f, 0.12f, 1.48f, 0.4f, 1.42f, 0.1f, 2.61f, 0.38f, 2.55f, 0.15f, 3.68f, 0.42f, 3.62f, 0.3f, 5.2f, 0.82f, 3.18f, 0.56f, 3.22f, 0.9f, 2.09f, 0.62f, 2.14f, 0.95f, 0.98f, 0.71f, 1.02f, 0.98f, -0.1f };
            Zigzag(c);
            c.Line(0.055f, rim);
            c.Ink(0x140625);
            Zigzag(c);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFF04A, 0xFFB31A, Ramp(1.2f, 4.8f, y));
                return 1f;
            });
            // Its bright side
            c.Poly(0.66f, -0.1f, 0.74f, -0.1f, 0.3f, 1.36f, 0.2f, 1.4f);
            c.Poly(0.47f, 1.46f, 0.53f, 1.45f, 0.27f, 2.49f, 0.18f, 2.53f);
            c.Poly(0.45f, 2.6f, 0.5f, 2.59f, 0.3f, 3.57f, 0.22f, 3.61f);
            c.Ink(0xFFFDE2);
        }
    }
}
