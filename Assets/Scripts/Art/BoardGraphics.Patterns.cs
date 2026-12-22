using System;

namespace Shredsquatch.Art
{
    // The other tops: TOPO, RETRO, SPLATTER, WOODGRAIN and HEARTS.
    public static partial class BoardGraphics
    {
        // ---- TOPO --------------------------------------------------------------------------------------

        // How high the land on the map is, 0 to about 1: a big summit between the feet, a lower one behind
        private static float MapHeight(float x, float y)
        {
            float a = (x - 0.62f) * 1.5f, b = y - 2.42f, c = (x - 0.3f) * 1.4f, d = (y - 4.05f) * 1.1f, e = (x - 0.25f) * 1.7f, f = (y - 1.05f) * 1.2f;
            float hills = 0.62f * MathF.Exp(-(a * a + b * b) * 1.5f) + 0.38f * MathF.Exp(-(c * c + d * d) * 2.6f) + 0.24f * MathF.Exp(-(e * e + f * f) * 3f);
            return hills + 0.46f * Clouds(x * 1.7f + 4f, y * 1.7f, 601, 4) - 0.1f;
        }

        private static void TopoTop(Canvas c)
        {
            // The land is worked out on a coarser grid: it has no detail finer than that
            int gw = c.W / 2 + 2, gh = c.H / 2 + 2;
            var land = new float[gw * gh];
            for (int j = 0; j < gh; j++)
            {
                for (int i = 0; i < gw; i++) land[j * gw + i] = MapHeight(i * 2f / c.W, j * 2f * Canvas.Length / c.H);
            }
            const float Lines = 26f, Lake = 0.115f;
            float px = c.W, py = c.H / Canvas.Length;
            ArtColor[] tint =
            {
                Hex(0x8DB580), Hex(0xA4C38B), Hex(0xBDCF98), Hex(0xD7DBA9), Hex(0xEADFB2), Hex(0xEFD3A2), Hex(0xE8C294), Hex(0xEBD6BC), Hex(0xF7F2E8), Hex(0xFFFFFF)
            };
            ArtColor line = Hex(0x8A5432), water = Hex(0x7FB8D6), shore = Hex(0x2F739F);
            c.Ground((x, y) =>
            {
                float fx = x * px * 0.5f, fy = y * py * 0.5f;
                int i = (int)fx, j = (int)fy, k = j * gw + i;
                fx -= i;
                fy -= j;
                float a = land[k], b = land[k + 1], d = land[k + gw], e = land[k + gw + 1];
                float h = a + (b - a) * fx + (d - a) * fy + (a - b - d + e) * fx * fy;
                float gx = (b - a) + (a - b - d + e) * fy, gy = (d - a) + (a - b - d + e) * fx;
                // How much the land climbs over one pixel, and so how far the next line is
                float climb = MathF.Sqrt(gx * gx + gy * gy) * 0.5f + 1e-5f, off = (h - Lake) / climb;
                if (off < 0f)
                {
                    ArtColor deep = Mix(water, new ArtColor(0.36f, 0.62f, 0.78f), Ramp(0f, 0.09f, Lake - h));
                    return Mix(shore, deep, Math.Clamp(-off - 0.8f, 0f, 1f));
                }

                float level = (h - Lake) * Lines, near = MathF.Round(level), away = MathF.Abs(level - near) / (climb * Lines);
                float step = Math.Clamp((h - Lake) * 10.5f, 0f, 9f);
                ArtColor land0 = tint[(int)step];
                // Lit from the top left, as maps are
                land0 = land0.Scaled(1f + Math.Clamp((gx * 0.8f + gy) * 5.5f * c.W / 256f, -0.16f, 0.07f));
                bool heavy = (int)near % 5 == 0;
                float ink = Math.Clamp((heavy ? 1.55f : 1f) * c.W / 256f + 0.1f - away, 0f, 1f) * (heavy ? 0.95f : 0.62f);
                return Mix(land0, line, ink);
            });

            // The grid
            for (int i = 1; i < 10; i++) c.Line(0.004f, 0f, i * 0.5f, 1f, i * 0.5f);
            c.Line(0.004f, 0.25f, 0f, 0.25f, 5f);
            c.Line(0.004f, 0.75f, 0f, 0.75f, 5f);
            c.Ink(0x2F6E8E, 0.35f);

            // The way down: from the summit past the lake, in red dashes, to a cross
            float[] way = { 0.6f, 2.45f, 0.5f, 2.72f, 0.66f, 3f, 0.72f, 3.28f, 0.52f, 3.5f, 0.6f, 3.8f, 0.74f, 4.05f, 0.64f, 4.32f, 0.5f, 4.5f };
            Dashes(c, 0.034f, 0.085f, 0.055f, way);
            c.Ink(0xFFFFFF, 0.75f);
            Dashes(c, 0.02f, 0.085f, 0.055f, way);
            c.Ink(0xD8262C);
            for (int pass = 0; pass < 2; pass++)
            {
                float w = pass == 0 ? 0.05f : 0.032f;
                c.Line(w, 0.43f, 4.49f, 0.55f, 4.63f);
                c.Line(w, 0.55f, 4.49f, 0.43f, 4.63f);
                c.Ink(pass == 0 ? 0xFFFFFFu : 0xD8262Cu);
            }
            c.Poly(0.6f, 2.27f, 0.69f, 2.42f, 0.51f, 2.42f);
            c.Ink(0x33241C);
            c.Dot(0.6f, 2.375f, 0.017f);
            c.Ink(0xFFFFFF);

            // Which way is up
            c.Arc(0.01f, 0.5f, 0.62f, 0.17f, 0.17f);
            c.Ink(0x33241C, 0.85f);
            c.Poly(0.5f, 0.38f, 0.565f, 0.66f, 0.5f, 0.62f);
            c.Ink(0xD8262C);
            c.Poly(0.5f, 0.38f, 0.435f, 0.66f, 0.5f, 0.62f);
            c.Ink(0x33241C);
        }

        // A smooth way through the points in dashes of one length
        private static void Dashes(Canvas c, float width, float dash, float gap, float[] way)
        {
            float run = 0f, lx = way[0], ly = way[1], sx = lx, sy = ly;
            bool on = true;
            int n = way.Length / 2;
            for (int i = 0; i + 1 < n; i++)
            {
                for (int s = 1; s <= 24; s++)
                {
                    float t = s / 24f;
                    int p = Math.Max(i - 1, 0), q = Math.Min(i + 2, n - 1);
                    float x = Through(way[p * 2], way[i * 2], way[i * 2 + 2], way[q * 2], t), y = Through(way[p * 2 + 1], way[i * 2 + 1], way[i * 2 + 3], way[q * 2 + 1], t);
                    run += MathF.Sqrt((x - lx) * (x - lx) + (y - ly) * (y - ly));
                    lx = x;
                    ly = y;
                    if (run < (on ? dash : gap)) continue;
                    if (on) c.Line(width, sx, sy, x, y);
                    on = !on;
                    run = 0f;
                    sx = x;
                    sy = y;
                }
            }
        }

        // Between b and c on the smooth line through a, b, c, d
        private static float Through(float a, float b, float c, float d, float t)
        {
            return b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));
        }

        // ---- RETRO -------------------------------------------------------------------------------------

        private static void RetroTop(Canvas c)
        {
            c.Fade((0f, 0xF6E7C6), (5f, 0xF0DCB2));
            c.Wash(0xB88C57, (x, y) => 0.16f * Ramp(0.45f, 0.8f, Clouds(x * 5f, y * 5f, 701, 3)));

            // One wide ribbon in five colours: round the nose, slanting over between the feet, round the tail
            const int Arch = 48, Slope = 40;
            const float Wide = 0.246f, Top = 0.72f, Turn = 1.55f;
            var mid = new float[(Arch + Slope + Arch + 3) * 2];
            int n = 0;
            for (int i = 0; i <= Arch; i++)
            {
                float a = MathF.PI * i / Arch;
                mid[n++] = 0.5f + Wide * MathF.Cos(a);
                mid[n++] = Top - Wide * MathF.Sin(a);
            }
            for (int i = 0; i <= Slope; i++)
            {
                float t = (float)i / Slope;
                mid[n++] = 0.5f - Wide * MathF.Cos(MathF.PI * t);
                mid[n++] = Turn + (5f - 2f * Turn) * t;
            }
            for (int i = 0; i <= Arch; i++)
            {
                float a = MathF.PI * i / Arch;
                mid[n++] = 0.5f + Wide * MathF.Cos(a);
                mid[n++] = 5f - Top + Wide * MathF.Sin(a);
            }

            uint[] colors = { 0x5A2F20, 0xC4402A, 0xEA7F2B, 0xF3BC45, 0x2E7D78 };
            const float Step = 0.08f;
            for (int k = 0; k < colors.Length; k++)
            {
                float off = (k - 2) * Step, tail = 0.36f + 0.17f * k, head = 0.36f + 0.17f * (colors.Length - 1 - k);
                var at = new float[n + 4];
                for (int i = 0; i < n; i += 2)
                {
                    int a = Math.Max(i - 2, 0), b = Math.Min(i + 2, n - 2);
                    float dx = mid[b] - mid[a], dy = mid[b + 1] - mid[a + 1];
                    if (i == 0 || i == n - 2)
                    {
                        // Both ends run straight up
                        dx = 0f;
                        dy = -1f;
                    }
                    float over = -off / MathF.Sqrt(dx * dx + dy * dy);
                    at[i + 2] = mid[i] - dy * over;
                    at[i + 3] = mid[i + 1] + dx * over;
                }
                // Its two ends stop one after the other
                at[0] = at[2];
                at[1] = Top + tail;
                at[n + 2] = at[n];
                at[n + 3] = 5f - Top - head;
                c.Line(Step - 0.009f, at);
                c.Ink(colors[k]);
            }

            // A sun in the crook of either end
            c.Dot(0.5f, Top + 0.02f, 0.042f);
            c.Dot(0.5f, 5f - Top - 0.02f, 0.042f);
            c.Ink(0xC4402A);
            c.All();
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                // The print has worn off here and there, as old prints do
                float bald = Ramp(0.45f, 0.7f, Noise(x * 4f, y * 4f, 704));
                if (bald <= 0f) return 0f;
                color = new ArtColor(0.97f, 0.91f, 0.78f);
                return 0.34f * bald * Ramp(0.66f, 0.8f, Noise(x * 85f, y * 85f, 703));
            });
        }

        // ---- SPLATTER ----------------------------------------------------------------------------------

        private static void Splat(Canvas c, float x, float y, float r, float flat, float degrees, ref ArtRandom rnd)
        {
            c.Frame(x, y, r, degrees, flat);
            const int Points = 26;
            var at = new float[Points * 2];
            for (int i = 0; i < Points; i++)
            {
                float a = i * 2f * MathF.PI / Points, far = (i & 1) == 0 ? rnd.Range(0.5f, 0.66f) : rnd.Range(0.6f, 0.86f);
                at[i * 2] = MathF.Cos(a) * far;
                at[i * 2 + 1] = MathF.Sin(a) * far;
            }
            c.Blob(at);
            int arms = rnd.Range(9, 15);
            for (int i = 0; i < arms; i++)
            {
                // An arm thins out and ends in a drop; some drops have come loose
                float a = (i + rnd.Range(-0.35f, 0.35f)) * 2f * MathF.PI / arms, far = rnd.Range(0.85f, 1.5f), cos = MathF.Cos(a), sin = MathF.Sin(a), drop = rnd.Range(0.03f, 0.1f);
                c.Brush(0.24f, 0.06f, drop * 0.9f, cos * 0.5f, sin * 0.5f, cos * 0.8f, sin * 0.8f, cos * far, sin * far);
                c.Dot(cos * far, sin * far, drop);
                if (rnd.Next() < 0.7f)
                {
                    float on = far + rnd.Range(0.16f, 0.5f), small = drop * rnd.Range(0.3f, 0.8f);
                    c.Frame(x, y, r, degrees, flat);
                    c.Ellipse(cos * on, sin * on, small * 1.5f, small, a * 180f / MathF.PI);
                }
            }
            c.Frame();
        }

        private static void SplatterTop(Canvas c)
        {
            var rnd = new ArtRandom(77);
            c.Fade((0f, 0xF8F6F1), (5f, 0xF1EEE8));
            for (int i = 0; i < 130; i++) c.Dot(rnd.Range(0f, 1f), rnd.Range(0f, 5f), rnd.Range(0.002f, 0.006f));
            c.Ink(0xB9B6B4, 0.8f);

            uint[] colors = { 0x17C0E8, 0xFFD21F, 0xFF2F86, 0x18181D, 0x7ADB2E, 0xFF6A1F };
            // Where each splash landed: x, y, size, colour
            float[] thrown =
            {
                0.85f, 0.5f, 0.3f, 0, 0.2f, 0.95f, 0.32f, 1, 0.72f, 1.4f, 0.36f, 4, 0.12f, 1.75f, 0.24f, 5, 0.66f, 2.1f, 0.3f, 1, 0.3f, 2.5f, 0.42f, 2,
                0.82f, 2.85f, 0.32f, 0, 0.2f, 3.3f, 0.32f, 4, 0.74f, 3.6f, 0.36f, 5, 0.22f, 4.05f, 0.34f, 0, 0.68f, 4.45f, 0.36f, 2, 0.35f, 4.75f, 0.2f, 1,
                0.42f, 0.55f, 0.26f, 2, 0.52f, 1.72f, 0.2f, 3, 0.62f, 2.62f, 0.2f, 3, 0.42f, 3.72f, 0.22f, 3, 0.62f, 0.92f, 0.15f, 3, 0.86f, 4.05f, 0.14f, 3
            };
            for (int i = 0; i < thrown.Length; i += 4)
            {
                float x = thrown[i], y = thrown[i + 1], r = thrown[i + 2];
                Splat(c, x, y, r, rnd.Range(0.85f, 1.15f), rnd.Range(0f, 360f), ref rnd);
                // Some of it ran
                if (r > 0.29f)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float dx = x + rnd.Range(-0.45f, 0.45f) * r, down = y + rnd.Range(0.9f, 1.7f) * r;
                        c.Brush(0.045f, 0.016f, 0.02f, dx, y, dx, (y + down) * 0.5f, dx, down);
                        c.Dot(dx, down, 0.013f);
                    }
                }
                ArtColor paint = Hex(colors[(int)thrown[i + 3]]);
                float sx = x, sy = y, sr = r;
                c.Ink((float px, float py, ref ArtColor color) =>
                {
                    // Thick in the middle, and a little deeper there
                    float dx = (px - sx) / sr, dy = (py - sy) / sr;
                    color = paint.Scaled(1f - 0.12f * (1f - Ramp(0.2f, 0.62f, MathF.Sqrt(dx * dx + dy * dy))));
                    return 1f;
                });
                // Still wet
                c.Frame(x, y, r);
                c.Brush(0.02f, 0.1f, 0.02f, -0.4f, -0.04f, -0.36f, -0.26f, -0.2f, -0.4f);
                c.Dot(-0.08f, -0.44f, 0.04f);
                c.Frame();
                c.Ink(0xFFFFFF, 0.5f);
            }

            // Flicked off the brush, right across everything
            for (int flick = 0; flick < 4; flick++)
            {
                float y = 0.75f + flick * 1.15f, tilt = (flick & 1) == 0 ? 0.6f : -0.5f;
                for (int i = 0; i < 30; i++)
                {
                    float x = rnd.Next(), near = rnd.Next();
                    c.Ellipse(x, y + tilt * (x - 0.5f) + 0.12f * MathF.Sin(x * 5f + flick) + rnd.Range(-0.03f, 0.03f), 0.003f + 0.014f * near * near, 0.003f + 0.009f * near * near, tilt * 50f);
                }
                c.Ink(colors[(flick * 2 + 3) % 6]);
            }
        }

        // ---- WOODGRAIN ---------------------------------------------------------------------------------

        private static void WoodgrainTop(Canvas c)
        {
            // Five planks: pale, honey, dark, honey, pale. Each has its own tree.
            float[] seam = { 0f, 0.2f, 0.39f, 0.61f, 0.8f, 1f };
            uint[] pale = { 0xE3B47A, 0xC98B4E, 0xA5673A, 0xCB8D50, 0xE0B077 }, dark = { 0xB98149, 0x93592B, 0x6A3B1E, 0x93592B, 0xB67D46 };
            // Where a bough grew out: x, y, size
            float[] knots = { 0.11f, 0.9f, 0.05f, 0.29f, 2.15f, 0.045f, 0.7f, 0.62f, 0.042f, 0.9f, 3.1f, 0.05f, 0.49f, 3.85f, 0.055f, 0.3f, 4.2f, 0.035f, 0.1f, 3.6f, 0.035f, 0.71f, 2.95f, 0.04f };
            c.Ground((x, y) =>
            {
                int p = x < seam[1] ? 0 : x < seam[2] ? 1 : x < seam[3] ? 2 : x < seam[4] ? 3 : 4;
                float shift = p * 7.3f, gx = x + 0.014f * MathF.Sin(y * 1.9f + shift + x * 3f), knot = 0f;
                for (int k = 0; k < knots.Length; k += 3)
                {
                    // The grain bends round a knot
                    float dx = x - knots[k], dy = (y - knots[k + 1]) * 0.42f, r = knots[k + 2];
                    if (dy > 0.12f || dy < -0.12f || knots[k] < seam[p] || knots[k] > seam[p + 1]) continue;
                    float near = MathF.Exp(-(dx * dx + dy * dy) / (r * r * 1.6f));
                    gx += dx * near * 1.5f;
                    float d = MathF.Sqrt(dx * dx + dy * dy * 3f) / r;
                    knot = MathF.Max(knot, 1f - Ramp(0.42f, 0.72f, d));
                }
                float rings = Noise(gx * 9f + shift, y * 0.42f, 802) * 6f + gx * 11f, ring = rings - MathF.Floor(rings);
                // A ring darkens slowly and ends sharply
                float grain = 0.72f * ring * ring * Ramp(1f, 0.88f, ring);
                float hair = Noise(gx * 120f, y * 3.2f + shift, 803);
                ArtColor wood = Mix(pale[p], dark[p], grain + 0.42f * (hair - 0.45f) + 0.12f);
                wood = Mix(wood, new ArtColor(0.24f, 0.12f, 0.06f), 0.85f * knot);
                float edge = MathF.Min(MathF.Abs(x - seam[p]), MathF.Abs(x - seam[p + 1]));
                return x < 0.02f || x > 0.98f ? wood : wood.Scaled(0.5f + 0.5f * Ramp(0.0005f, 0.007f, edge));
            });
            // Two thin strips let into the dark plank's edges
            c.Box(0.385f, -0.1f, 0.397f, 5.1f);
            c.Box(0.603f, -0.1f, 0.615f, 5.1f);
            c.Ink(0xF1D9A8, 0.95f);

            // Burnt in with an iron between the feet: a mountain, a tree and two waves in a ring
            const float X = 0.5f, Y = 2.5f;
            c.Dot(X, Y, 0.315f);
            c.Ink(0x3B1C0D, 0.16f);
            c.Arc(0.026f, X, Y, 0.285f, 0.285f);
            c.Arc(0.009f, X, Y, 0.25f, 0.25f);
            c.Line(0.022f, X - 0.2f, Y + 0.07f, X - 0.06f, Y - 0.15f, X + 0.02f, Y - 0.03f, X + 0.075f, Y - 0.1f, X + 0.2f, Y + 0.07f);
            c.Line(0.014f, X - 0.115f, Y - 0.062f, X - 0.08f, Y - 0.03f, X - 0.055f, Y - 0.066f, X - 0.03f, Y - 0.035f, X - 0.005f, Y - 0.066f);
            c.Brush(0.004f, 0.016f, 0.004f, X - 0.19f, Y + 0.115f, X - 0.09f, Y + 0.095f, X, Y + 0.115f, X + 0.09f, Y + 0.135f, X + 0.19f, Y + 0.115f);
            c.Brush(0.004f, 0.016f, 0.004f, X - 0.14f, Y + 0.165f, X - 0.06f, Y + 0.148f, X, Y + 0.165f, X + 0.06f, Y + 0.182f, X + 0.14f, Y + 0.165f);
            c.Dot(X + 0.13f, Y - 0.12f, 0.03f);
            InkBrand(c);
            for (int end = 0; end < 2; end++)
            {
                float y = end == 0 ? 0.72f : 4.28f;
                c.Poly(X, y - 0.13f, X + 0.07f, y - 0.02f, X + 0.035f, y - 0.02f, X + 0.09f, y + 0.07f, X + 0.012f, y + 0.07f, X + 0.012f, y + 0.13f, X - 0.012f, y + 0.13f, X - 0.012f, y + 0.07f, X - 0.09f, y + 0.07f, X - 0.035f, y - 0.02f, X - 0.07f, y - 0.02f);
                InkBrand(c);
            }
        }

        private static void InkBrand(Canvas c)
        {
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = new ArtColor(0.13f, 0.06f, 0.03f);
                return 0.72f + 0.28f * Noise(x * 22f, y * 22f, 811);
            });
        }

        // ---- HEARTS ------------------------------------------------------------------------------------

        /// <summary>A heart, 2 across, its middle at (0, 0).</summary>
        private static void Heart(Canvas c, float grow = 0f)
        {
            float g = 1f + grow;
            c.Outline(
                new[] { 0f, -0.42f * g, 0.16f * g, -0.72f * g, 0.5f * g, -0.86f * g, 0.86f * g, -0.68f * g, 1f * g, -0.3f * g, 0.86f * g, 0.12f * g, 0.46f * g, 0.58f * g, 0f, 0.98f * g },
                new[] { 0f, 0.98f * g, -0.46f * g, 0.58f * g, -0.86f * g, 0.12f * g, -1f * g, -0.3f * g, -0.86f * g, -0.68f * g, -0.5f * g, -0.86f * g, -0.16f * g, -0.72f * g, 0f, -0.42f * g });
        }

        private static void HeartsTop(Canvas c)
        {
            c.Fade((0f, 0xFFC4D3), (2.5f, 0xFF9DB8), (5f, 0xF9739C));
            // Small ones all over, in rows that lean, some full and some only a line
            var rnd = new ArtRandom(3);
            for (int kind = 0; kind < 3; kind++)
            {
                for (int row = -1; row < 22; row++)
                {
                    for (int col = -1; col < 5; col++)
                    {
                        if (((row * 2 + col) % 3 + 3) % 3 != kind) continue;
                        float x = col * 0.25f + (row & 1) * 0.125f + 0.06f, y = row * 0.245f;
                        c.Frame(x, y, kind == 1 ? 0.052f : 0.066f, ((row + col) & 1) == 0 ? -14f : 12f);
                        Heart(c);
                        if (kind == 2)
                        {
                            c.Cutting = true;
                            Heart(c, -0.34f);
                            c.Cutting = false;
                        }
                    }
                }
                c.Frame();
                c.Ink(kind == 0 ? 0xF2406Fu : kind == 1 ? 0xFFF0F0u : 0xC81E54u, kind == 2 ? 0.7f : 0.9f);
            }

            // Soft on the outside. The middle one bites.
            BigHeart(c, 0.5f, 2.5f, 0.35f, 0f);
            c.Frame(0.5f, 2.5f, 0.35f);
            c.Ellipse(-0.36f, -0.2f, 0.17f, 0.21f, 8f);
            c.Ellipse(0.36f, -0.2f, 0.17f, 0.21f, -8f);
            c.Ink(0xFFFFFF);
            c.Dot(-0.31f, -0.14f, 0.085f);
            c.Dot(0.31f, -0.14f, 0.085f);
            c.Brush(0.1f, 0.13f, 0.05f, -0.1f, -0.24f, -0.32f, -0.38f, -0.6f, -0.45f);
            c.Brush(0.1f, 0.13f, 0.05f, 0.1f, -0.24f, 0.32f, -0.38f, 0.6f, -0.45f);
            c.Outline(new[] { -0.42f, 0.18f, -0.2f, 0.26f, 0f, 0.28f, 0.2f, 0.26f, 0.42f, 0.18f }, new[] { 0.42f, 0.18f, 0.28f, 0.42f, 0f, 0.54f, -0.28f, 0.42f, -0.42f, 0.18f });
            c.Ink(0x4A0A22);
            c.Poly(-0.33f, 0.2f, -0.14f, 0.25f, -0.24f, 0.42f);
            c.Poly(0.33f, 0.2f, 0.14f, 0.25f, 0.24f, 0.42f);
            c.Ink(0xFFFFFF);

            // One has been mended, one is only sewn up
            BigHeart(c, 0.5f, 0.86f, 0.25f, -10f);
            c.Frame(0.5f, 0.86f, 0.25f, 32f);
            c.Box(-0.62f, -0.17f, 0.62f, 0.17f);
            c.Dot(-0.62f, 0f, 0.17f);
            c.Dot(0.62f, 0f, 0.17f);
            c.Ink(0xF7D9B8);
            c.Box(-0.2f, -0.17f, 0.2f, 0.17f);
            c.Ink(0xEDC096);
            for (int i = 0; i < 4; i++) c.Dot(i < 2 ? -0.08f : 0.08f, (i & 1) == 0 ? -0.07f : 0.07f, 0.026f);
            c.Ink(0xA8764F);
            BigHeart(c, 0.5f, 4.14f, 0.25f, 9f);
            c.Frame(0.5f, 4.14f, 0.25f, 9f);
            c.Line(0.05f, 0f, -0.44f, 0.12f, -0.2f, -0.1f, 0.05f, 0.1f, 0.3f, -0.05f, 0.52f, 0f, 0.95f);
            for (int i = 0; i < 6; i++) c.Line(0.05f, -0.15f, -0.24f + i * 0.17f, 0.17f, -0.3f + i * 0.17f);
            c.Ink(0x4A0A22);
            c.Frame();
        }

        private static void BigHeart(Canvas c, float x, float y, float size, float degrees)
        {
            c.Frame(x + 0.02f, y + 0.035f, size, degrees);
            Heart(c, 0.13f);
            c.Ink(0x8E1240, 0.45f);
            c.Frame(x, y, size, degrees);
            Heart(c, 0.13f);
            c.Ink(0x4A0A22);
            Heart(c);
            c.Ink((float px, float py, ref ArtColor color) =>
            {
                color = Mix(0xFF3E5E, 0xC4123F, Ramp(-0.6f, 0.9f, (py - y) / size + 0.35f * (px - x) / size));
                return 1f;
            });
            c.Brush(0.05f, 0.15f, 0.06f, -0.78f, -0.18f, -0.74f, -0.5f, -0.48f, -0.68f);
            c.Dot(-0.7f, 0.04f, 0.06f);
            c.Ink(0xFFD5DC, 0.92f);
            c.Frame();
        }
    }
}
