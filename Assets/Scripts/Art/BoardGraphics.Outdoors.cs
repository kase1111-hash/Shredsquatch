using System;

namespace Shredsquatch.Art
{
    // The tops with a mountain in them: SUNRISE, PINES, BIGFOOT and AURORA, and the trees and ridges they share.
    public static partial class BoardGraphics
    {
        // ---- trees and ridges --------------------------------------------------------------------------

        /// <summary>A pine as a shadow: its foot at (x, foot), its boughs hanging a little, no two alike.</summary>
        private static void Pine(Canvas c, float x, float foot, float tall, ref ArtRandom rnd)
        {
            int tiers = Math.Clamp((int)(tall * 14f), 5, 11);
            float wide = tall * rnd.Range(0.2f, 0.25f), top = foot - tall, skirt = foot - tall * 0.07f;
            var at = new float[(tiers * 2 + 1) * 4 + 2];
            int n = 0;
            at[n++] = x;
            at[n++] = top;
            for (int side = 1; side >= -1; side -= 2)
            {
                for (int k = 0; k < tiers; k++)
                {
                    // Down the right side, up the left
                    int i = side > 0 ? k : tiers - 1 - k;
                    float t = (i + 1f) / tiers, reach = wide * (0.12f + 0.88f * t) * rnd.Range(0.78f, 1.15f), y = top + (skirt - top) * t;
                    float inner = reach * 0.42f, tuck = y - (skirt - top) * 0.45f / tiers;
                    if (side > 0)
                    {
                        at[n++] = x + reach;
                        at[n++] = y + tall * 0.012f;
                        at[n++] = x + inner;
                        at[n++] = i == tiers - 1 ? skirt : tuck + (skirt - top) * 0.3f / tiers;
                    }
                    else
                    {
                        at[n++] = x - inner;
                        at[n++] = i == tiers - 1 ? skirt : tuck + (skirt - top) * 0.3f / tiers;
                        at[n++] = x - reach;
                        at[n++] = y + tall * 0.012f;
                    }
                }
            }
            Array.Resize(ref at, n);
            c.Poly(at);
            c.Box(x - tall * 0.018f, skirt - 0.01f, x + tall * 0.018f, foot + 0.02f);
        }

        // How high a ridge stands at x, 0 to 1: sharp tops, broken flanks
        private static float RidgeAt(float x, int seed)
        {
            float a = 1f - MathF.Abs(2f * Noise(x * 2.1f, 0.5f, seed) - 1f), b = 1f - MathF.Abs(2f * Noise(x * 5.3f, 0.5f, seed + 1) - 1f);
            return 0.62f * a + 0.26f * b + 0.12f * Noise(x * 19f, 0.5f, seed + 2);
        }

        /// <summary>Everything under a ridge that stands tall widths over the line at y, down to a second line.</summary>
        private static void Ridge(Canvas c, float y, float tall, float down, int seed)
        {
            const int Steps = 72;
            var at = new float[(Steps + 3) * 2];
            for (int i = 0; i <= Steps; i++)
            {
                float x = -0.05f + 1.1f * i / Steps;
                at[i * 2] = x;
                at[i * 2 + 1] = y - tall * RidgeAt(x, seed);
            }
            at[Steps * 2 + 2] = 1.05f;
            at[Steps * 2 + 3] = down;
            at[Steps * 2 + 4] = -0.05f;
            at[Steps * 2 + 5] = down;
            c.Poly(at);
        }

        private static void Stars(Canvas c, int count, float from, float to, float size, ref ArtRandom rnd)
        {
            for (int i = 0; i < count; i++)
            {
                float big = rnd.Next();
                c.Dot(rnd.Range(0f, 1f), rnd.Range(from, to), size * (0.35f + 0.65f * big * big * big));
            }
        }

        private static void Bird(Canvas c, float x, float y, float size)
        {
            c.Brush(0.1f * size, 0.2f * size, 0.08f * size, x - size, y - 0.25f * size, x - 0.5f * size, y - 0.42f * size, x, y);
            c.Brush(0.08f * size, 0.2f * size, 0.1f * size, x, y, x + 0.45f * size, y - 0.5f * size, x + size, y - 0.38f * size);
        }

        // ---- SUNRISE -----------------------------------------------------------------------------------

        private static void SunriseTop(Canvas c)
        {
            const float Sx = 0.5f, Sy = 2.42f;
            var rnd = new ArtRandom(12);
            c.Fade((0f, 0x17183F), (0.7f, 0x35246B), (1.25f, 0x7B2F7E), (1.75f, 0xCF4A6F), (2.2f, 0xF5794E), (2.6f, 0xFFB454), (3f, 0xFFDE8F), (5f, 0xFFDE8F));
            Stars(c, 60, 0.05f, 1.25f, 0.009f, ref rnd);
            c.Ink(0xFFE9D8, 0.85f);

            // Light in broad rays
            for (int i = 0; i < 22; i++)
            {
                float a = (i + 0.5f) * 2f * MathF.PI / 22f, w = 0.075f;
                c.Poly(Sx, Sy, Sx + MathF.Cos(a - w) * 2.4f, Sy + MathF.Sin(a - w) * 2.4f, Sx + MathF.Cos(a + w) * 2.4f, Sy + MathF.Sin(a + w) * 2.4f);
            }
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = new ArtColor(1f, 0.86f, 0.55f);
                float far = (x - Sx) * (x - Sx) + (y - Sy) * (y - Sy);
                if (far > 1.9f * 1.9f) return 0f;
                far = MathF.Sqrt(far);
                return 0.42f * (1f - Ramp(0.3f, 1.9f, far));
            });
            c.Dot(Sx, Sy, 0.46f);
            c.Ink(0xFFD27A, 0.35f);
            c.Dot(Sx, Sy, 0.35f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFF6CF, 0xFFB03E, (y - Sy + 0.35f) / 0.7f);
                return 1f;
            });

            // Long thin clouds, some over the sun
            float[] clouds =
            {
                0.1f, 1.18f, 0.42f, 0.03f, 0.78f, 1.36f, 0.36f, 0.035f, 0.25f, 1.66f, 0.5f, 0.045f, 0.86f, 1.82f, 0.4f, 0.04f, 0.12f, 2.02f, 0.36f, 0.035f,
                0.74f, 2.2f, 0.5f, 0.035f, 0.24f, 2.4f, 0.42f, 0.03f, 0.82f, 2.54f, 0.44f, 0.028f
            };
            for (int i = 0; i < clouds.Length; i += 4)
            {
                float x = clouds[i], y = clouds[i + 1], half = clouds[i + 2] * 0.5f, thick = clouds[i + 3];
                c.Brush(0f, thick, 0f, x - half, y, x, y - 0.012f, x + half, y);
                c.Brush(0f, thick * 0.8f, 0f, x - half * 0.3f, y + thick * 0.8f, x + half * 0.4f, y + thick * 0.75f, x + half * 1.25f, y + thick * 0.8f);
            }
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xB8487F, 0xFF9A5E, Ramp(1.2f, 2.4f, y));
                return 0.85f;
            });
            Bird(c, 0.3f, 1.98f, 0.05f);
            Bird(c, 0.42f, 1.9f, 0.036f);
            Bird(c, 0.2f, 1.9f, 0.03f);
            c.Ink(0x3A1D4E);

            // Ridge behind ridge, each one darker, with mist in the valleys
            Ridge(c, 3.02f, 0.3f, 3.5f, 210);
            InkRidge(c, 0xF08A63, 0xFFC98A, 2.72f, 3.1f);
            Ridge(c, 3.24f, 0.36f, 3.9f, 223);
            InkRidge(c, 0xC9567A, 0xF6A07C, 2.9f, 3.35f);

            // The big one, with the sun on its left side
            c.Outline(new[] { -0.05f, 3.72f, 0.12f, 3.5f, 0.24f, 3.42f, 0.36f, 3.2f, 0.44f, 3.14f, 0.55f, 2.92f }, new[] { 0.55f, 2.92f, 0.64f, 3.06f, 0.7f, 3.1f, 0.82f, 3.3f, 0.9f, 3.34f, 1.05f, 3.5f }, new[] { 1.05f, 3.5f, 1.05f, 4.3f }, new[] { 1.05f, 4.3f, -0.05f, 4.3f });
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0x7A3C86, 0xD9688A, Ramp(3.4f, 3.95f, y));
                return 1f;
            });
            c.Poly(0.55f, 2.92f, 0.6f, 3.02f, 0.57f, 3.12f, 0.63f, 3.25f, 0.58f, 3.42f, 0.66f, 3.62f, 0.6f, 3.9f, 0.9f, 4f, 1.05f, 3.9f, 1.05f, 3.5f, 0.9f, 3.35f, 0.82f, 3.3f, 0.7f, 3.1f, 0.64f, 3.06f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0x4A2A72, 0x9A4B86, Ramp(3.4f, 3.9f, y));
                return 0.95f;
            });
            c.Poly(0.55f, 2.92f, 0.44f, 3.14f, 0.36f, 3.21f, 0.27f, 3.38f, 0.32f, 3.36f, 0.36f, 3.42f, 0.41f, 3.28f, 0.44f, 3.38f, 0.49f, 3.22f, 0.52f, 3.34f, 0.57f, 3.12f, 0.6f, 3.02f);
            c.Ink(0xFFE6CC);
            c.Poly(0.55f, 2.92f, 0.6f, 3.02f, 0.57f, 3.12f, 0.61f, 3.24f, 0.65f, 3.14f, 0.7f, 3.26f, 0.72f, 3.18f, 0.79f, 3.3f, 0.78f, 3.24f, 0.7f, 3.1f, 0.64f, 3.06f);
            c.Ink(0xB98BC4);

            Ridge(c, 3.92f, 0.34f, 4.4f, 251);
            InkRidge(c, 0x53307C, 0xA24F8B, 3.6f, 4.15f);
            Ridge(c, 4.22f, 0.3f, 4.7f, 268);
            InkRidge(c, 0x31245F, 0x6A3A80, 3.95f, 4.5f);
            for (int i = 0; i < 16; i++) Pine(c, -0.02f + i * 0.07f + rnd.Range(-0.02f, 0.02f), 4.58f + rnd.Range(-0.04f, 0.04f), rnd.Range(0.2f, 0.36f), ref rnd);
            Ridge(c, 4.55f, 0.07f, 5f, 271);
            c.Ink(0x1F1A4A);
            for (int i = 0; i < 9; i++) Pine(c, 0.02f + i * 0.125f + rnd.Range(-0.03f, 0.03f), 4.95f + rnd.Range(-0.05f, 0.05f), rnd.Range(0.34f, 0.5f), ref rnd);
            Ridge(c, 4.93f, 0.08f, 5f, 277);
            c.Ink(0x100F2E);
        }

        private static void InkRidge(Canvas c, uint top, uint mist, float from, float to)
        {
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(top, mist, Ramp(from, to, y));
                return 1f;
            });
        }

        // ---- PINES -------------------------------------------------------------------------------------

        private static void PinesTop(Canvas c)
        {
            var rnd = new ArtRandom(5);
            c.Fade((0f, 0xF3E9D2), (0.6f, 0xF1E3C4), (1.3f, 0xDCE5D2), (5f, 0xC6DBCB));
            c.Dot(0.64f, 0.62f, 0.2f);
            c.Ink(0xF08A4B);
            c.Brush(0f, 0.03f, 0f, 0.3f, 0.66f, 0.6f, 0.65f, 0.92f, 0.67f);
            c.Brush(0f, 0.022f, 0f, 0.42f, 0.74f, 0.66f, 0.735f, 0.86f, 0.74f);
            c.Ink(0xF3E6CB);
            Bird(c, 0.27f, 0.5f, 0.045f);
            Bird(c, 0.38f, 0.43f, 0.034f);
            Bird(c, 0.2f, 0.4f, 0.028f);
            c.Ink(0x4C6B62);

            // Hills with a little forest on them, then row after row of trees, taller and darker as they come
            Ridge(c, 1.16f, 0.26f, 1.6f, 310);
            InkRidge(c, 0xB7D0C2, 0xDDE8DA, 0.95f, 1.35f);
            const int Rows = 9;
            for (int row = 0; row < Rows; row++)
            {
                float t = row / (Rows - 1f), foot = 1.36f + 3.95f * MathF.Pow(t, 1.12f), tall = 0.26f + 0.92f * t, step = 0.085f + 0.15f * t;
                for (float x = -0.05f + rnd.Range(0f, step * 0.6f); x < 1.08f; x += step * rnd.Range(0.75f, 1.25f))
                {
                    Pine(c, x, foot + rnd.Range(-0.05f, 0.05f), tall * rnd.Range(0.72f, 1.12f), ref rnd);
                }
                Ridge(c, foot - 0.06f * tall, 0.05f + 0.06f * t, foot + 0.5f, 320 + row * 3);
                ArtColor near = t < 0.5f ? Mix(0x9DC0AE, 0x3F7F6B, t * 2f) : Mix(0x3F7F6B, 0x0B2B28, t * 2f - 1f), mist = Mix(0xDCE8DB, 0x5E9A85, t);
                float deep = tall;
                c.Ink((float x, float y, ref ArtColor color) =>
                {
                    float up = (foot - y) / deep;
                    color = Mix(mist, near, Ramp(-0.05f, 0.75f, up));
                    return 1f;
                });

                // Somebody is standing in there
                if (row == 4)
                {
                    c.Frame(0.63f, foot + 0.17f, 0.0021f);
                    Walker(c);
                    c.Frame();
                    c.Ink(0x2B5A4C);
                }
            }
        }

        // ---- BIGFOOT -----------------------------------------------------------------------------------

        /// <summary>The big one in mid-stride, from the side, walking left: 100 tall from (0, -100) to his soles at (0, 0).</summary>
        private static void Walker(Canvas c)
        {
            c.Rough = 1.5f;
            c.RoughEvery = 3.5f;
            c.Ellipse(-4, -89, 9.5f, 11.5f, 8f);
            c.Brush(15f, 22f, 26f, 0, -82, 4, -72, 5, -62);
            c.Brush(27f, 31f, 25f, 5, -70, 6, -56, 3, -42);
            c.Brush(15f, 12f, 8.5f, -3, -74, -17, -58, -21, -42, -29, -35);
            c.Brush(15f, 12f, 8.5f, 13, -73, 23, -58, 25, -43, 21, -32);
            c.Brush(19f, 16f, 10f, -1, -42, -13, -26, -11, -5);
            c.Brush(9f, 9f, 6f, -10, -4, -17, -3, -23, -3);
            c.Brush(19f, 16f, 9f, 9, -42, 13, -26, 28, -13);
            c.Brush(9f, 8f, 5f, 28, -13, 28, -7, 25, -1);
            c.Rough = 0f;
        }

        /// <summary>A bare foot, 100 from heel to toe, pointing up; side 1 is a right foot, -1 a left one.</summary>
        private static void BigFoot(Canvas c, float side)
        {
            c.Blob(side * -4, 50, side * -20, 40, side * -21, 22, side * -14, 4, side * -21, -14, side * -28, -30, side * -14, -39, side * 8, -36, side * 25, -26,
                side * 27, -10, side * 20, 8, side * 17, 26, side * 13, 43);
            c.Ellipse(side * -22, -49, 11.5f, 13f);
            c.Ellipse(side * -1, -52, 8.5f, 10.5f);
            c.Ellipse(side * 14, -46, 7.5f, 9f);
            c.Ellipse(side * 26, -38, 6.5f, 8f);
            c.Ellipse(side * 35, -27, 5.5f, 7f);
        }

        private static void BigfootTop(Canvas c)
        {
            const float Mx = 0.5f, My = 2.42f;
            var rnd = new ArtRandom(23);
            c.Fade((0f, 0xF0B04A), (0.9f, 0xEB9A3C), (1.9f, 0xDC6A2C), (2.9f, 0xC04A26), (5f, 0xC04A26));
            c.Wash(0x8C2914, (x, y) => 0.22f * Ramp(0.5f, 0.8f, Clouds(x * 3f, y * 3f, 401, 3)));

            // The moon, in rings of light
            for (int i = 0; i < 4; i++)
            {
                c.Dot(Mx, My, 0.78f - i * 0.1f);
                c.Ink(0xFFC866, 0.13f + i * 0.03f);
            }
            c.Dot(Mx, My, 0.4f);
            c.Ink(0xFBEFD0);
            c.Ellipse(0.36f, 2.26f, 0.08f, 0.07f);
            c.Ellipse(0.69f, 2.52f, 0.06f, 0.05f);
            c.Ellipse(0.64f, 2.17f, 0.045f, 0.04f);
            c.Ink(0xEBD9AC, 0.8f);

            // Two steps over the nose
            c.Frame(0.31f, 1.24f, 0.0052f, -9f);
            BigFoot(c, -1f);
            c.Frame(0.68f, 0.66f, 0.0052f, 7f);
            BigFoot(c, 1f);
            c.Frame();
            c.Ink(0x3A1A12);

            // The hill he walks over, and the trees he walks between
            for (int i = 0; i < 7; i++)
            {
                float x = i < 3 ? -0.03f + i * 0.09f : 0.8f + (i - 3) * 0.085f;
                Pine(c, x + rnd.Range(-0.02f, 0.02f), 3.08f, rnd.Range(0.5f, 0.86f) * (i == 2 || i == 3 ? 0.55f : 1f), ref rnd);
            }
            c.Ink(0x7A2A1A);
            c.Outline(new[] { -0.1f, 3f, 0.15f, 2.96f, 0.4f, 2.93f, 0.7f, 2.95f, 1.1f, 3.04f }, new[] { 1.1f, 3.04f, 1.1f, 5f }, new[] { 1.1f, 5f, -0.1f, 5f });
            c.Frame(0.5f, 2.955f, 0.0092f);
            Walker(c);
            c.Frame();
            for (int i = 0; i < 9; i++)
            {
                float x = i < 5 ? -0.03f + i * 0.055f : 0.83f + (i - 5) * 0.06f;
                Pine(c, x, 3.12f, rnd.Range(0.3f, 0.62f) * (i == 3 || i == 4 || i == 5 ? 0.6f : 1f), ref rnd);
            }
            c.Ink(0x34170F);
            c.Frame(0.5f, 2.955f, 0.0092f);
            c.Ellipse(-9.5f, -91, 1.7f, 1.5f);
            c.Frame();
            c.Ink(0xFFC24A);

            // And he has been here before
            c.Frame(0.69f, 3.5f, 0.0048f, 12f);
            BigFoot(c, 1f);
            c.Frame(0.32f, 3.98f, 0.0048f, -6f);
            BigFoot(c, -1f);
            c.Frame(0.63f, 4.5f, 0.0048f, 4f);
            BigFoot(c, 1f);
            c.Frame();
            c.Ink(0xEF9A3E);
        }

        // ---- AURORA ------------------------------------------------------------------------------------

        private static void AuroraTop(Canvas c)
        {
            var rnd = new ArtRandom(8);
            c.Fade((0f, 0x070B22), (1.4f, 0x0A1636), (3f, 0x0B2742), (3.9f, 0x12405A), (5f, 0x12405A));
            Stars(c, 150, 0f, 3.9f, 0.0085f, ref rnd);
            c.Ink(0xE6F1FF, 0.85f);

            // Curtains of light: each hangs up from a folded hem, in rays that belong to the hem
            const int Sheets = 3, Columns = 400;
            var hem = new float[Sheets][];
            var ray = new float[Sheets][];
            float[] at = { 1.72f, 2.72f, 3.66f }, swing = { 0.34f, 0.42f, 0.3f }, reach = { 1.35f, 1.5f, 1.25f };
            for (int s = 0; s < Sheets; s++)
            {
                hem[s] = new float[Columns];
                ray[s] = new float[Columns];
                for (int i = 0; i < Columns; i++)
                {
                    float x = i / (Columns - 1f) * 1.4f - 0.2f;
                    float lean = s == 1 ? 0.35f * (x - 0.5f) : -0.3f * (x - 0.5f);
                    hem[s][i] = at[s] + lean + swing[s] * (Noise(x * 2.1f + s * 9f, 0.5f, 501) - 0.5f) * 1.6f + 0.05f * MathF.Sin(x * 17f + s * 2f);
                    float fold = 0.5f + 0.5f * MathF.Sin(x * 13f + 5f * Noise(x * 3f, s, 502) + s);
                    ray[s][i] = (0.45f + 0.55f * fold) * (0.55f + 0.45f * Noise(x * 34f, s * 3f, 503)) * (0.7f + 0.3f * Noise(x * 90f, s, 504));
                }
            }
            c.All();
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                float r = 0f, g = 0f, b = 0f;
                for (int s = 0; s < Sheets; s++)
                {
                    float up = (at[s] + 0.6f - y) / reach[s];
                    if (up < 0f || up > 1.7f) continue;
                    float sway = x + 0.05f * MathF.Sin(y * 2.3f + s * 2f), f = Math.Clamp((sway + 0.2f) / 1.4f, 0f, 1f) * (Columns - 1.001f);
                    int i = (int)f;
                    f -= i;
                    up = (hem[s][i] + (hem[s][i + 1] - hem[s][i]) * f - y) / reach[s];
                    if (up < -0.06f || up > 1.2f) continue;

                    float light = ray[s][i] + (ray[s][i + 1] - ray[s][i]) * f;
                    float glow = light * Ramp(-0.035f, 0.05f, up) * MathF.Exp(-3.1f * MathF.Max(0f, up));
                    float hot = up > 0.22f ? 0f : light * Ramp(-0.035f, 0.02f, up) * MathF.Exp(-26f * MathF.Max(0f, up));
                    float violet = Ramp(0.2f, 0.75f, up);
                    r += glow * (0.1f + 0.95f * violet) + hot * 0.45f;
                    g += glow * (1.15f - 0.9f * violet) + hot * 0.5f;
                    b += glow * (0.62f + 0.5f * violet) + hot * 0.35f;
                }
                float most = MathF.Max(r, MathF.Max(g, b));
                if (most < 0.004f) return 0f;
                float over = 1f / MathF.Max(most, 1f);
                color = new ArtColor(r / most, g / most, b / most);
                // Where the light is strongest it goes towards white
                float white = Math.Clamp(most - 0.9f, 0f, 0.55f);
                color = Mix(color, new ArtColor(0.93f, 1f, 0.95f), white * over);
                return Math.Min(1f, most);
            });

            // The far mountains catch it, the near ones do not
            Ridge(c, 4.24f, 0.5f, 4.6f, 520);
            InkRidge(c, 0x1E5F6E, 0x0F3350, 3.75f, 4.4f);
            Ridge(c, 4.44f, 0.36f, 4.9f, 533);
            InkRidge(c, 0x0F3148, 0x0A2036, 4.1f, 4.6f);
            for (int i = 0; i < 17; i++) Pine(c, -0.02f + i * 0.066f + rnd.Range(-0.02f, 0.02f), 4.76f + rnd.Range(-0.03f, 0.05f), rnd.Range(0.2f, 0.44f), ref rnd);
            Ridge(c, 4.74f, 0.05f, 5f, 541);
            c.Ink(0x050B19);

            // One window with a lamp in it
            c.Poly(0.585f, 4.66f, 0.66f, 4.59f, 0.735f, 4.66f, 0.735f, 4.68f, 0.72f, 4.68f, 0.72f, 4.78f, 0.6f, 4.78f, 0.6f, 4.68f, 0.585f, 4.68f);
            c.Ink(0x0B1526);
            c.Box(0.64f, 4.69f, 0.682f, 4.735f);
            c.Ink(0xFFC65A);
        }
    }
}
