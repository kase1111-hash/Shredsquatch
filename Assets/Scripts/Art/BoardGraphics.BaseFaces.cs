using System;

namespace Shredsquatch.Art
{
    // The bases that look back: TIGER and SHARK, and the skin of something bigger: SCALES.
    public static partial class BoardGraphics
    {
        // ---- SCALES ------------------------------------------------------------------------------------

        private static void ScalesBase(Canvas c)
        {
            // Rows of round scales, each over the one behind it, the colour turning from gold through green and blue to pink
            const float Wide = 0.25f, Step = 0.165f, Half = 0.146f, Tall = 0.31f;
            (float y, uint color)[] skin = { (0f, 0xFFC93A), (0.7f, 0x7FD13B), (1.5f, 0x12B886), (2.4f, 0x0E8FC9), (3.3f, 0x3F55DC), (4.1f, 0x9A35D0), (5f, 0xF0388E) };
            // A small picture is taken from more than one place in each pixel: the rims are thinner than one
            int fine = Math.Clamp(200 / c.W + 1, 1, 4);
            float px = c.W * fine;
            ArtColor Scale(float x, float y)
            {
                // The scale on top is the one of the furthest row towards the nose that still reaches here
                int first = (int)MathF.Ceiling((y - Tall) / Step);
                for (int row = first; row <= first + 2; row++)
                {
                    float cy = row * Step, shift = (row & 1) == 0 ? 0f : 0.5f, col = MathF.Floor(x / Wide - shift + 0.5f), cx = (col + shift) * Wide;
                    float dx = x - cx, dy = y - cy, u = dx / Half, v = dy / Tall, far = MathF.Sqrt(u * u + v * v);
                    if (dy < 0f || far > 1f) continue;

                    float own = Speck((int)col + 50, row + 50, 1801);
                    ArtColor paint = Between(skin, Math.Clamp(cy + 0.5f * (own - 0.5f), 0f, 5f));
                    // Dark under the scale above, bright towards its own edge, and a rim of light
                    float shade = 0.34f + 0.86f * Ramp(0.3f, 0.95f, v + 0.18f * u * u);
                    paint = paint.Scaled(shade);
                    float gleam = Ramp(0.4f, 0f, MathF.Abs(u + 0.3f)) * Ramp(0.5f, 0.75f, v) * (1f - Ramp(0.7f, 0.86f, far));
                    paint = Mix(paint, new ArtColor(1f, 1f, 1f), 0.4f * gleam);
                    float ribs = MathF.Abs(MathF.Sin(MathF.Atan2(u, v + 0.1f) * 7f));
                    paint = paint.Scaled(1f - 0.14f * Ramp(0.35f, 0f, ribs) * Ramp(0.3f, 0.6f, far));
                    float soft = 1.2f / (Half * px);
                    float rim = Ramp(0.84f - soft, 0.88f + soft, far) * (1f - Ramp(0.93f - soft, 0.96f + soft, far));
                    paint = Mix(paint, new ArtColor(1f, 0.97f, 0.8f), 0.8f * rim);
                    return Mix(paint, new ArtColor(0.03f, 0.04f, 0.14f), 0.85f * Ramp(0.93f - soft, 0.97f + soft, far));
                }
                return new ArtColor(0.03f, 0.04f, 0.14f);
            }
            c.Ground((x, y) =>
            {
                if (fine == 1) return Scale(x, y);
                var sum = new ArtColor(0f, 0f, 0f);
                for (int i = 0; i < fine * fine; i++)
                {
                    float ox = ((i % fine + 0.5f) / fine - 0.5f) / c.W, oy = ((i / fine + 0.5f) / fine - 0.5f) * Canvas.Length / c.H;
                    sum = Mix(sum, Scale(x + ox, y + oy), 1f / (i + 1f));
                }
                return sum;
            });
        }

        // ---- TIGER -------------------------------------------------------------------------------------

        // The same stroke on both sides of the board
        private static void Twice(Canvas c, float start, float middle, float end, params float[] at)
        {
            c.Brush(start, middle, end, at);
            var other = (float[])at.Clone();
            for (int i = 0; i < other.Length; i += 2) other[i] = 1f - other[i];
            c.Brush(start, middle, end, other);
        }

        private static void TwiceBlob(Canvas c, params float[] at)
        {
            c.Blob(at);
            var other = (float[])at.Clone();
            for (int i = 0; i < other.Length; i += 2) other[i] = 1f - other[i];
            c.Blob(other);
        }

        private static void TigerBase(Canvas c)
        {
            // Short fur that runs from the nose of the cat outwards, paler along the sides
            c.Ground((x, y) =>
            {
                float side = MathF.Abs(x - 0.5f) * 2f;
                ArtColor fur = Mix(0xFF9A1C, 0xE9620E, Ramp(0.3f, 5f, y));
                fur = Mix(fur, new ArtColor(1f, 0.86f, 0.6f), 0.75f * Ramp(0.72f, 1.1f, side + 0.12f * (Noise(x * 6f, y * 6f, 1821) - 0.5f)));
                float hair = Noise(x * 60f + (x < 0.5f ? 1f : -1f) * y * 14f, y * 11f, 1822);
                return fur.Scaled(0.87f + 0.24f * hair);
            });

            // White round the eyes, on the cheeks, muzzle and chin
            TwiceBlob(c, 0.1f, 1.7f, 0.22f, 1.52f, 0.38f, 1.56f, 0.44f, 1.74f, 0.32f, 1.76f, 0.2f, 1.82f);
            TwiceBlob(c, -0.05f, 2.3f, 0.1f, 2.18f, 0.24f, 2.34f, 0.26f, 2.7f, 0.2f, 3.05f, 0.05f, 3.2f, -0.05f, 3.1f);
            TwiceBlob(c, 0.5f, 2.6f, 0.38f, 2.5f, 0.24f, 2.6f, 0.17f, 2.8f, 0.24f, 3f, 0.38f, 3.06f, 0.5f, 2.98f);
            c.Blob(0.5f, 2.9f, 0.7f, 3.02f, 0.72f, 3.3f, 0.6f, 3.5f, 0.5f, 3.54f, 0.4f, 3.5f, 0.28f, 3.3f, 0.3f, 3.02f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFFDF4, 0xE6DCCB, 0.7f * Noise(x * 40f, y * 9f, 1823) + 0.5f * Ramp(3.2f, 3.55f, y));
                return 1f;
            });

            // The marks on his forehead
            c.Brush(0.02f, 0.1f, 0.03f, 0.5f, 0.12f, 0.5f, 0.7f, 0.5f, 1.42f);
            Twice(c, 0.0f, 0.1f, 0.0f, 0.46f, 0.5f, 0.3f, 0.42f, 0.12f, 0.2f);
            Twice(c, 0.0f, 0.11f, 0.0f, 0.46f, 0.82f, 0.26f, 0.76f, 0.02f, 0.5f);
            Twice(c, 0.0f, 0.11f, 0.0f, 0.45f, 1.12f, 0.28f, 1.1f, 0.04f, 0.88f);
            Twice(c, 0.0f, 0.09f, 0.0f, 0.44f, 1.38f, 0.28f, 1.36f, 0.1f, 1.2f);
            Twice(c, 0.0f, 0.06f, 0.0f, 0.4f, 1.52f, 0.24f, 1.46f, 0.08f, 1.5f);
            // Cheeks
            Twice(c, 0.0f, 0.09f, 0.0f, -0.02f, 1.74f, 0.06f, 1.86f, 0.13f, 2.06f);
            Twice(c, 0.02f, 0.11f, 0.0f, -0.05f, 2.12f, 0.08f, 2.2f, 0.2f, 2.42f);
            Twice(c, 0.02f, 0.11f, 0.0f, -0.05f, 2.46f, 0.07f, 2.52f, 0.17f, 2.74f);
            Twice(c, 0.02f, 0.1f, 0.0f, -0.05f, 2.82f, 0.07f, 2.88f, 0.16f, 3.06f);
            // And down his back, no two sides quite alike
            for (int i = 0; i < 6; i++)
            {
                float y = 3.62f + i * 0.25f, lag = 0.1f * (Speck(i, 1, 1831) - 0.5f), reach = 0.42f + 0.1f * Speck(i, 2, 1831);
                c.Brush(0.06f, 0.115f, 0f, -0.05f, y - 0.16f, reach * 0.45f, y - 0.05f, reach, y + 0.1f);
                c.Brush(0.06f, 0.115f, 0f, 1.05f, y - 0.16f + lag, 1f - reach * 0.45f, y - 0.05f + lag, 1f - reach * 0.92f, y + 0.1f + lag);
                if ((i & 1) == 0) c.Brush(0f, 0.07f, 0f, 0.5f, y + 0.02f, 0.49f, y + 0.16f, 0.51f, y + 0.3f);
            }
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0x1C1016, 0x3A1C16, Noise(x * 40f, y * 9f, 1824));
                return 1f;
            });

            // Eyes: a black line with a corner that runs down beside the nose, green fire in it
            TwiceBlob(c, 0.1f, 1.88f, 0.18f, 1.74f, 0.32f, 1.74f, 0.42f, 1.88f, 0.46f, 2.14f, 0.36f, 2.02f, 0.22f, 2.04f);
            c.Ink(0x140C12);
            TwiceBlob(c, 0.15f, 1.875f, 0.21f, 1.785f, 0.31f, 1.785f, 0.385f, 1.9f, 0.4f, 1.985f, 0.32f, 1.985f, 0.21f, 1.975f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                float side = x < 0.5f ? x : 1f - x, dx = side - 0.275f, dy = y - 1.88f, far = MathF.Sqrt(dx * dx + dy * dy);
                color = Mix(0xF6FF7A, 0x1FAE4E, Ramp(0.03f, 0.13f, far));
                return 1f;
            });
            c.Ellipse(0.28f, 1.88f, 0.036f, 0.06f);
            c.Ellipse(0.72f, 1.88f, 0.036f, 0.06f);
            c.Ink(0x0C0A0E);
            c.Dot(0.25f, 1.84f, 0.018f);
            c.Dot(0.69f, 1.84f, 0.018f);
            c.Ink(0xFFFFFF);

            // Shadow down both sides of the nose, and the nose
            Twice(c, 0.01f, 0.03f, 0.01f, 0.42f, 2.12f, 0.37f, 2.3f, 0.36f, 2.5f);
            c.Ink(0xA83E0C, 0.7f);
            float[] nose = { 0.5f, 2.48f, 0.6f, 2.46f, 0.67f, 2.52f, 0.62f, 2.62f, 0.5f, 2.7f, 0.38f, 2.62f, 0.33f, 2.52f, 0.4f, 2.46f };
            c.Blob(nose);
            c.Ink(0xF0707C);
            TwiceBlob(c, 0.44f, 2.6f, 0.36f, 2.55f, 0.35f, 2.52f, 0.42f, 2.56f);
            c.Ink(0x5A1220);
            c.Brush(0.006f, 0.02f, 0.006f, 0.4f, 2.49f, 0.5f, 2.505f, 0.6f, 2.49f);
            c.Ink(0xFFC2C4);
            // The mouth, open over the lower teeth
            c.Outline(new[] { 0.5f, 2.86f, 0.4f, 2.99f, 0.24f, 2.98f }, new[] { 0.24f, 2.98f, 0.28f, 3.2f, 0.4f, 3.36f, 0.5f, 3.38f, 0.6f, 3.36f, 0.72f, 3.2f, 0.76f, 2.98f }, new[] { 0.76f, 2.98f, 0.6f, 2.99f, 0.5f, 2.86f });
            Twice(c, 0.03f, 0.036f, 0.012f, 0.5f, 2.86f, 0.4f, 2.995f, 0.22f, 2.96f);
            c.Brush(0.03f, 0.03f, 0.03f, 0.5f, 2.66f, 0.5f, 2.76f, 0.5f, 2.88f);
            c.Ink(0x1C0A12);
            c.Blob(0.5f, 3.1f, 0.6f, 3.13f, 0.63f, 3.24f, 0.5f, 3.33f, 0.37f, 3.24f, 0.4f, 3.13f);
            c.Ink(0xF0506A);
            c.Brush(0.004f, 0.014f, 0.004f, 0.5f, 3.13f, 0.5f, 3.22f, 0.5f, 3.3f);
            c.Ink(0xB02244);
            // Fangs, two long and two short
            c.Outline(new[] { 0.29f, 2.985f, 0.32f, 3.1f, 0.35f, 3.2f }, new[] { 0.35f, 3.2f, 0.385f, 3.1f, 0.39f, 2.99f }, new[] { 0.39f, 2.99f, 0.29f, 2.985f });
            c.Outline(new[] { 0.71f, 2.985f, 0.68f, 3.1f, 0.65f, 3.2f }, new[] { 0.65f, 3.2f, 0.615f, 3.1f, 0.61f, 2.99f }, new[] { 0.61f, 2.99f, 0.71f, 2.985f });
            c.Poly(0.35f, 3.32f, 0.4f, 3.35f, 0.385f, 3.2f);
            c.Poly(0.65f, 3.32f, 0.6f, 3.35f, 0.615f, 3.2f);
            for (int i = 0; i < 4; i++) c.Box(0.432f + i * 0.036f, 2.93f + 0.02f * MathF.Abs(i - 1.5f), 0.46f + i * 0.036f, 2.985f + 0.012f * MathF.Abs(i - 1.5f));
            c.Ink(0xFFFBEC);
            // Where the whiskers grow, and the whiskers
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = 0.25f + i * 0.05f, y = 2.72f + row * 0.065f + i * 0.012f;
                    c.Dot(x, y, 0.009f);
                    c.Dot(1f - x, y, 0.009f);
                }
            }
            c.Ink(0x3A2018);
            for (int i = 0; i < 4; i++) Twice(c, 0.011f, 0.009f, 0.002f, 0.24f, 2.74f + i * 0.055f, 0.1f, 2.69f + i * 0.1f, -0.04f, 2.72f + i * 0.17f);
            c.Ink(0xFFFFFF, 0.95f);
        }

        // ---- SHARK -------------------------------------------------------------------------------------

        private static void SharkBase(Canvas c)
        {
            // The board is the shark, seen from the snow: its flanks blue, its belly pale
            c.Ground((x, y) =>
            {
                float side = MathF.Abs(x - 0.5f) * 2f, belly = 0.8f - 0.42f * Ramp(1.2f, 0f, y) - 0.36f * Ramp(3.2f, 5f, y);
                float edge = belly + 0.07f * (Noise(x * 5f, y * 5f, 1841) - 0.5f) + 0.05f * MathF.Sin(y * 7f);
                ArtColor flank = Mix(0x2F6E9E, 0x123A66, Ramp(0.3f, 1.05f, side)), pale = Mix(0xF4F8F6, 0xBCD3DC, Ramp(0f, 1f, side / MathF.Max(belly, 0.05f)));
                ArtColor skin = Mix(pale, flank, Ramp(edge - 0.025f, edge + 0.025f, side));
                return skin.Scaled(0.98f + 0.04f * Noise(x * 90f, y * 90f, 1842));
            });
            // Freckles on the snout, small and dark
            var rnd = new ArtRandom(91);
            for (int i = 0; i < 46; i++)
            {
                float a = rnd.Range(3.5f, 5.9f), far = rnd.Range(0.1f, 0.42f);
                c.Dot(0.5f + MathF.Cos(a) * far, 0.72f + MathF.Sin(a) * far * 1.25f, rnd.Range(0.005f, 0.011f));
            }
            c.Ink(0x173F66, 0.8f);
            Twice(c, 0.012f, 0.04f, 0.012f, 0.24f, 0.86f, 0.3f, 0.82f, 0.345f, 0.88f);
            c.Ink(0x0E2036);

            // Eyes on the edges
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? 0.135f : 0.865f;
                c.Ellipse(x, 1.12f, 0.075f, 0.095f);
                c.Ink(0x0B1C30);
                c.Ellipse(x, 1.12f, 0.056f, 0.075f);
                c.Ink(0xF8FCFF);
                c.Ellipse(x + (side == 0 ? 0.012f : -0.012f), 1.135f, 0.034f, 0.046f);
                c.Ink(0x0A0C12);
                c.Dot(x - 0.004f, 1.115f, 0.012f);
                c.Ink(0xFFFFFF);
            }
            Twice(c, 0.01f, 0.045f, 0.01f, 0.04f, 1.0f, 0.13f, 1.015f, 0.235f, 1.1f);
            c.Ink(0x0B1C30);

            // The mouth, wide open, with a row of teeth above and one below
            float[] over = { 0.08f, 2.02f, 0.13f, 1.66f, 0.3f, 1.36f, 0.5f, 1.27f, 0.7f, 1.36f, 0.87f, 1.66f, 0.92f, 2.02f };
            float[] under = { 0.92f, 2.02f, 0.78f, 2.2f, 0.5f, 2.3f, 0.22f, 2.2f, 0.08f, 2.02f };
            c.Curve(0.085f, over);
            c.Curve(0.085f, under);
            c.Ink(0x0B1C30);
            c.Outline(over, under);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                float far = MathF.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 1.85f) * (y - 1.85f) * 0.8f);
                color = Mix(0x3A0410, 0xE0263A, Ramp(0.08f, 0.4f, far));
                return 1f;
            });
            c.Blob(0.5f, 1.82f, 0.68f, 1.9f, 0.72f, 2.08f, 0.5f, 2.22f, 0.28f, 2.08f, 0.32f, 1.9f);
            c.Ink(0xFF7286);
            c.Brush(0.006f, 0.022f, 0.004f, 0.5f, 1.88f, 0.505f, 2f, 0.5f, 2.16f);
            c.Ink(0xC23A54);
            Teeth(c, over, 11, 0.2f, 0.062f, 0.012f);
            Teeth(c, under, 9, 0.13f, 0.058f, 0.012f);
            c.Ink(0x0B1C30);
            Teeth(c, over, 11, 0.175f, 0.05f, 0f);
            Teeth(c, under, 9, 0.105f, 0.046f, 0f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFFFFF, 0xD5E2E6, Noise(x * 14f, y * 14f, 1843));
                return 1f;
            });

            // Gills
            for (int i = 0; i < 5; i++) Twice(c, 0.004f, 0.032f, 0.006f, 0.1f + i * 0.012f, 2.5f + i * 0.13f, 0.21f + i * 0.004f, 2.58f + i * 0.13f, 0.3f - i * 0.006f, 2.5f + i * 0.13f);
            c.Ink(0x17456E);

            // Fins folded over the belly, and the rest of him going back to the tail
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 0.022f : 0f;
                for (int side = -1; side <= 1; side += 2)
                {
                    c.Slant(0.5f, 0f, side, 0f, 0f, 1f);
                    Fin(c, 0.55f, 3.08f, 0.17f, 4.08f, 0.62f, g);
                    Fin(c, 0.55f, 4.22f, 0.13f, 4.8f, 0.34f, g);
                    c.Frame();
                }
                if (pass == 0) c.Ink(0x0B1C30);
                else c.Ink((float x, float y, ref ArtColor color) =>
                {
                    color = Mix(0x1A4A78, 0x3F86B4, Ramp(0.1f, 0.42f, MathF.Abs(x - 0.5f)));
                    return 1f;
                });
            }
            for (int side = -1; side <= 1; side += 2)
            {
                c.Slant(0.5f, 0f, side, 0f, 0f, 1f);
                for (int i = 0; i < 3; i++) c.Brush(0.004f, 0.012f, 0.003f, 0.42f - i * 0.03f, 3.24f + i * 0.09f, 0.33f - i * 0.02f, 3.46f + i * 0.08f, 0.25f - i * 0.015f, 3.8f + i * 0.04f);
                c.Frame();
            }
            c.Ink(0x9CCBE4, 0.7f);

            // A little fish that came along
            c.Frame(0.52f, 3.0f, 0.0026f, 12f);
            c.Blob(0, -34, 11, -20, 13, 2, 6, 26, 0, 36, -6, 26, -13, 2, -11, -20);
            c.Poly(0, 30, 13, 52, 0, 46, -13, 52);
            c.Ink(0xFF8A1E);
            c.Frame(0.52f, 3.0f, 0.0026f, 12f);
            c.Brush(3f, 6f, 3f, -12, -8, 0, -4, 12, -8);
            c.Brush(3f, 5f, 3f, -9, 14, 0, 18, 9, 14);
            c.Ink(0xFFFFFF);
            c.Frame(0.52f, 3.0f, 0.0026f, 12f);
            c.Dot(-6, -20, 2.6f);
            c.Dot(6, -20, 2.6f);
            c.Frame();
            c.Ink(0x10141C);
        }

        // A fin laid back along the belly: from its root at the edge down to a point, hollow behind
        private static void Fin(Canvas c, float root, float y, float tipX, float tipY, float broad, float grow)
        {
            float tall = tipY - y, wide = root - tipX;
            c.Outline(new[] { root, y - grow * 2f, root - wide * 0.45f, y + tall * 0.14f - grow * 1.6f, tipX + wide * 0.13f - grow, y + tall * 0.5f, tipX - grow * 0.6f, tipY + grow * 2.4f },
                new[] { tipX - grow * 0.6f, tipY + grow * 2.4f, tipX + wide * 0.4f, y + tall * 0.76f + grow * 1.6f, root - wide * 0.25f, y + broad + grow, root, y + broad * 0.96f + grow });
        }

        // Pointed teeth along a jaw, into the mouth (the right-hand side of the way the points run)
        private static void Teeth(Canvas c, float[] jaw, int count, float tall, float half, float back)
        {
            var line = new Spine(t => 0.01f, jaw);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count, size = 1f - 0.45f * MathF.Abs(2f * t - 1f);
                line.At(t, 0f, out float x, out float y, out float dx, out float dy, out _);
                float nx = -dy, ny = dx, w = half * (0.75f + 0.25f * size);
                c.Poly(x - dx * w - nx * back, y - dy * w - ny * back, x + dx * w - nx * back, y + dy * w - ny * back, x + nx * tall * size, y + ny * tall * size);
            }
        }
    }
}
