using System;

namespace Shredsquatch.Art
{
    // The bases that go round: SWIRL, SUNBURST and DONUTS.
    public static partial class BoardGraphics
    {
        // ---- SWIRL -------------------------------------------------------------------------------------

        private static void SwirlBase(Canvas c)
        {
            // Three whirls that turn against each other, their arms running from one into the next: around each
            // one the stripes wind, and because all the turns add up the stripes never end between them
            const float Arms = 5f, Pull = 5.2f;
            float[] eyes = { 0.62f, 0.8f, 1f, 0.38f, 2.5f, -1f, 0.62f, 4.2f, 1f };
            float px = c.W;
            c.Ground((x, y) =>
            {
                float wave = 0f, gx = 0f, gy = 0f, near = 9f;
                for (int i = 0; i < eyes.Length; i += 3)
                {
                    float dx = x - eyes[i], dy = y - eyes[i + 1], far2 = dx * dx + dy * dy + 1e-6f, way = eyes[i + 2];
                    wave += way * (Arms * MathF.Atan2(dy, dx) + Pull * 0.5f * MathF.Log(far2));
                    gx += way * (-Arms * dy + Pull * dx) / far2;
                    gy += way * (Arms * dx + Pull * dy) / far2;
                    near = MathF.Min(near, far2);
                }
                // Smooth over a pixel, however tight the stripes are there
                float across = MathF.Sqrt(gx * gx + gy * gy) / px, s = MathF.Sin(wave), black = Math.Clamp(0.5f + s / MathF.Max(across, 1e-4f), 0f, 1f);
                black = Mix(black, 0.5f, Ramp(1.6f, 3.4f, across));
                ArtColor paper = Mix(0xFFF8E6, 0xFFE9BE, Ramp(0f, 5f, y));
                return Mix(paper, new ArtColor(0.075f, 0.07f, 0.1f), black);
            });

            // An eye in the middle of each
            uint[] iris = { 0xFF4B2B, 0x18B8C4, 0xFFB41E };
            for (int i = 0; i < 3; i++)
            {
                float x = eyes[i * 3], y = eyes[i * 3 + 1];
                c.Dot(x, y, 0.105f);
                c.Ink(0x13121A);
                c.Dot(x, y, 0.085f);
                c.Ink(iris[i]);
                c.Dot(x, y, 0.045f);
                c.Ink(0x13121A);
                c.Dot(x - 0.03f, y - 0.03f, 0.016f);
                c.Ink(0xFFFFFF);
            }
        }

        private static float Mix(float a, float b, float t) => a + (b - a) * t;

        // ---- SUNBURST ----------------------------------------------------------------------------------

        private static void SunburstBase(Canvas c)
        {
            const float X = 0.5f, Y = 2.36f;
            const int Rays = 16;
            const float Squeeze = 0.36f;
            uint[] colors = { 0x0F8F8C, 0xFFF0CE, 0xF2662B, 0xFFC23C };
            float px = c.W;
            c.Ground((x, y) =>
            {
                float dx = x - X, dy = y - Y, far = MathF.Sqrt(dx * dx + dy * dy);
                // The rays, with soft edges as wide as a pixel, and a step darker at every ring
                // They crowd towards nose and tail, or two of them would fill each end; left and right are alike
                float turn = MathF.Atan2(MathF.Abs(dx), -dy * Squeeze) / MathF.PI * Rays + 0.5f, ray = MathF.Floor(turn), into = turn - ray;
                int k = (int)ray % colors.Length;
                float flat = dx * dx + dy * dy * Squeeze * Squeeze, soft = Rays * Squeeze * far / (MathF.PI * MathF.Max(flat, 0.0004f) * px);
                ArtColor color = Mix(colors[k], colors[(k + 1) % colors.Length], Math.Clamp((into - 1f) / soft + 1f, 0f, 1f));
                float ring = far / 0.42f, step = MathF.Floor(ring), edge = Math.Clamp((ring - step) * 0.42f * px, 0f, 1f);
                float light = 1.03f - 0.022f * (step - 1f + edge);
                float print = 0.97f + 0.06f * Noise(x * 60f, y * 60f, 1901);
                return color.Scaled(light * print);
            });
            // Dots in the pale rays, larger as they fly
            for (int ray = 1; ray < Rays; ray += 4)
            {
                float a = ray * MathF.PI / Rays, sx = MathF.Sin(a) * Squeeze, sy = -MathF.Cos(a), length = MathF.Sqrt(sx * sx + sy * sy);
                for (int i = 0; i < 9; i++)
                {
                    float far = 0.62f + i * (0.2f + 0.012f * i), x = sx / length * far, y = Y + sy / length * far;
                    c.Dot(X - x, y, 0.012f + 0.0062f * i);
                    c.Dot(X + x, y, 0.012f + 0.0062f * i);
                }
            }
            c.Ink(0xF2662B);

            // The sun: short flames in turn long and round, and a face
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 0.028f : 0f;
                const int Flames = 14;
                for (int i = 0; i < Flames; i++)
                {
                    c.Frame(X, Y, 1f, i * 360f / Flames);
                    if ((i & 1) == 0) c.Outline(new[] { -0.075f - g, -0.29f, -0.05f - g, -0.4f, 0f, -0.485f - g * 1.4f }, new[] { 0f, -0.485f - g * 1.4f, 0.05f + g, -0.4f, 0.075f + g, -0.29f });
                    else c.Brush(0.06f + g * 2f, 0.05f + g * 2f, 0.012f + g * 2f, 0f, -0.3f, 0.02f, -0.37f, -0.015f, -0.44f);
                }
                c.Frame();
                c.Dot(X, Y, 0.33f + g);
                c.Ink(pass == 0 ? 0x4A1420u : 0xFF8A1Eu);
            }
            c.Dot(X, Y, 0.3f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFE96A, 0xFFBE2A, Ramp(Y - 0.25f, Y + 0.3f, y));
                return 1f;
            });
            c.Ellipse(X - 0.195f, Y + 0.09f, 0.05f, 0.036f);
            c.Ellipse(X + 0.195f, Y + 0.09f, 0.05f, 0.036f);
            c.Ink(0xFF7A3A, 0.8f);

            // His glasses
            c.Line(0.036f, X - 0.27f, Y - 0.1f, X + 0.27f, Y - 0.1f);
            c.Outline(new[] { X - 0.255f, Y - 0.11f, X - 0.03f, Y - 0.11f }, new[] { X - 0.03f, Y - 0.11f, X - 0.045f, Y + 0.01f, X - 0.13f, Y + 0.045f, X - 0.225f, Y + 0.005f, X - 0.255f, Y - 0.11f });
            c.Outline(new[] { X + 0.255f, Y - 0.11f, X + 0.03f, Y - 0.11f }, new[] { X + 0.03f, Y - 0.11f, X + 0.045f, Y + 0.01f, X + 0.13f, Y + 0.045f, X + 0.225f, Y + 0.005f, X + 0.255f, Y - 0.11f });
            c.Ink(0x1B1020);
            c.Poly(X - 0.215f, Y - 0.085f, X - 0.165f, Y - 0.085f, X - 0.205f, Y - 0.01f, X - 0.225f, Y - 0.03f);
            c.Poly(X + 0.075f, Y - 0.085f, X + 0.125f, Y - 0.085f, X + 0.085f, Y + 0f, X + 0.065f, Y - 0.02f);
            c.Ink(0x7CE0EA);

            // And his grin
            float[] lip = { X - 0.13f, Y + 0.105f, X, Y + 0.135f, X + 0.13f, Y + 0.105f }, chin = { X + 0.13f, Y + 0.105f, X + 0.08f, Y + 0.195f, X, Y + 0.225f, X - 0.08f, Y + 0.195f, X - 0.13f, Y + 0.105f };
            c.Curve(0.022f, lip);
            c.Curve(0.022f, chin);
            c.Outline(lip, chin);
            c.Ink(0x4A1420);
            c.Outline(new[] { X - 0.112f, Y + 0.118f, X, Y + 0.14f, X + 0.112f, Y + 0.118f }, new[] { X + 0.112f, Y + 0.118f, X + 0.09f, Y + 0.155f, X, Y + 0.176f, X - 0.09f, Y + 0.155f, X - 0.112f, Y + 0.118f });
            c.Ink(0xFFFFFF);
        }

        // ---- DONUTS ------------------------------------------------------------------------------------

        private static void DonutsBase(Canvas c)
        {
            var rnd = new ArtRandom(37);
            c.Fade((0f, 0x2FD6CB), (5f, 0x16A7C0));
            uint[] sprinkles = { 0xFF3F7F, 0xFFE13C, 0xFFFFFF, 0x6B3BD8, 0xFF8A26 };
            for (int k = 0; k < sprinkles.Length; k++)
            {
                for (int i = 0; i < 26; i++)
                {
                    float x = rnd.Next(), y = rnd.Range(0f, 5f), a = rnd.Range(0f, 6.28f);
                    c.Line(0.022f, x, y, x + MathF.Cos(a) * 0.045f, y + MathF.Sin(a) * 0.045f);
                }
                c.Ink(sprinkles[k]);
            }

            Donut(c, 0.3f, 0.5f, 0.35f, 0xFF7FB4, 0xF04B8E, sprinkles, false, ref rnd);
            Donut(c, 0.82f, 1.13f, 0.33f, 0x6E3A24, 0x4A2216, sprinkles, false, ref rnd);
            Donut(c, 0.18f, 1.62f, 0.3f, 0xFFF6E4, 0xE9CFA4, sprinkles, false, ref rnd);
            Donut(c, 0.49f, 2.4f, 0.41f, 0xFF7FB4, 0xF04B8E, sprinkles, true, ref rnd);
            Donut(c, 0.88f, 3.06f, 0.29f, 0xFFD23F, 0xEBA11C, sprinkles, false, ref rnd);
            Donut(c, 0.24f, 3.28f, 0.34f, 0x6E3A24, 0x4A2216, sprinkles, false, ref rnd);
            Donut(c, 0.76f, 3.88f, 0.34f, 0xB79CFF, 0x8A66E8, sprinkles, false, ref rnd);
            Donut(c, 0.3f, 4.5f, 0.33f, 0xFF7FB4, 0xF04B8E, sprinkles, false, ref rnd);
        }

        private static void Donut(Canvas c, float x, float y, float r, uint glaze, uint deep, uint[] sprinkles, bool bitten, ref ArtRandom rnd)
        {
            float at = rnd.Range(0f, 6.28f);
            // Shadow, dough, then the glaze that ran a little way down it
            for (int pass = 0; pass < 4; pass++)
            {
                float shift = pass == 0 ? 0.03f : 0f;
                c.Frame(x + shift, y + shift * 1.7f, r);
                if (pass < 3) c.Dot(0f, 0f, pass == 1 ? 1.045f : 1f);
                else
                {
                    const int Points = 26;
                    var edge = new float[Points * 2];
                    for (int i = 0; i < Points; i++)
                    {
                        float a = i * 2f * MathF.PI / Points, far = 0.87f + 0.045f * MathF.Sin(a * 5f + at) + 0.04f * MathF.Sin(a * 8f + at * 2f);
                        edge[i * 2] = MathF.Cos(a) * far;
                        edge[i * 2 + 1] = MathF.Sin(a) * far;
                    }
                    c.Blob(edge);
                }
                c.Cutting = true;
                c.Dot(0f, 0f, pass == 1 ? 0.27f : pass == 3 ? 0.4f : 0.31f);
                if (bitten)
                {
                    // Somebody could not wait
                    float g = pass == 1 ? -0.045f : pass == 3 ? 0.05f : 0f;
                    c.Dot(0.52f, -1.02f, 0.3f + g);
                    c.Dot(0.82f, -0.66f, 0.3f + g);
                    c.Dot(1.05f, -0.28f, 0.28f + g);
                    c.Dot(1.05f, -1f, 0.4f + g);
                }
                c.Cutting = false;
                c.Frame();
                if (pass == 0) c.Ink(0x06485E, 0.45f);
                else if (pass == 1) c.Ink(0x5A2A16);
                else if (pass == 2) c.Ink((float px, float py, ref ArtColor color) =>
                {
                    float far = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y)) / r;
                    color = Mix(0xF6C27A, 0xC47A34, Ramp(0.82f, 1f, far));
                    return 1f;
                });
                else c.Ink((float px, float py, ref ArtColor color) =>
                {
                    // Round like a tyre: light on the crown, deeper towards both edges
                    float far = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y)) / r, off = MathF.Abs(far - 0.63f) / 0.27f;
                    color = Mix(glaze, deep, Ramp(0.35f, 1.05f, off));
                    return 1f;
                });
            }
            for (int k = 0; k < sprinkles.Length; k++)
            {
                if (sprinkles[k] == glaze) continue;
                c.Frame(x, y, r);
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + (k + rnd.Range(-0.3f, 0.3f)) / sprinkles.Length) * MathF.PI / 3f, far = rnd.Range(0.5f, 0.76f), lean = rnd.Range(0f, 6.28f);
                    float sx = MathF.Cos(a) * far, sy = MathF.Sin(a) * far;
                    if (bitten && sx > 0.25f && sy < -0.1f && sx - sy > 0.75f) continue;
                    c.Line(0.055f, sx, sy, sx + MathF.Cos(lean) * 0.1f, sy + MathF.Sin(lean) * 0.1f);
                }
                c.Frame();
                c.Ink(sprinkles[k]);
            }
            c.Frame(x, y, r);
            c.Arc(0.055f, 0f, 0f, 0.7f, 0.7f, 190f, 245f);
            c.Dot(-0.12f, -0.72f, 0.032f);
            c.Frame();
            c.Ink(0xFFFFFF, 0.75f);
        }
    }
}
