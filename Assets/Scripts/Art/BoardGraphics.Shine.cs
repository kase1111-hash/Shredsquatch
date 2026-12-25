using System;

namespace Shredsquatch.Art
{
    // The brightest tops: TROPIC, STAINED and COMET.
    public static partial class BoardGraphics
    {
        // ---- TROPIC ------------------------------------------------------------------------------------

        private static void TropicTop(Canvas c)
        {
            c.Fade((0f, 0xFFE45C), (1.6f, 0xFFC445), (3.2f, 0xFF9A4A), (5f, 0xFB6A5C));
            c.Dot(0.5f, 2.3f, 0.45f);
            c.Ink(0xFFF3B0, 0.75f);

            // Far leaves, only shadows
            float[] far = { 0.05f, 1.2f, 0.95f, 60f, 0.95f, 0.9f, 0.9f, -50f, 0f, 3.1f, 0.95f, 70f, 1f, 3.3f, 1f, -70f, 0.1f, 4.4f, 0.9f, 40f, 0.95f, 4.6f, 0.9f, -40f };
            for (int i = 0; i < far.Length; i += 4) Frond(c, far[i], far[i + 1], far[i + 2], far[i + 3], (i & 4) == 0 ? 0.25f : -0.25f);
            c.Ink(0xE8823A, 0.55f);

            // From the nose down, and from the tail up, the bird between them
            Leaf(c, 0.02f, -0.02f, 0.85f, 150f, 0.2f, 0x0E7A55, 0x4FC27A);
            Leaf(c, 1f, -0.05f, 0.95f, 207f, -0.2f, 0x0B6B5B, 0x3FB890);
            Frond(c, 0.5f, -0.1f, 1.25f, 186f, 0.2f);
            InkLeaf(c, 0x12925A, 0x6FD36A, 0f, 1.1f);
            Monstera(c, 0.02f, 0.62f, 0.78f, 112f, 0x0C6E4E);
            Monstera(c, 1f, 0.78f, 0.72f, 236f, 0x138A5A);

            Frond(c, 0.02f, 4.1f, 1.2f, 28f, 0.25f);
            InkLeaf(c, 0x0F8A66, 0x55C98A, 3f, 4.2f);
            Frond(c, 1f, 4.25f, 1.25f, -30f, -0.25f);
            InkLeaf(c, 0x0C7A52, 0x5CCB6A, 3f, 4.3f);
            Leaf(c, 0.55f, 5.1f, 1.3f, -8f, -0.15f, 0x0B6B5B, 0x3FB890);
            Monstera(c, 0.06f, 4.55f, 0.85f, 52f, 0x0C6E4E);
            Monstera(c, 0.98f, 4.72f, 0.85f, -44f, 0x138A5A);
            Monstera(c, 0.45f, 5.2f, 0.72f, 4f, 0x18A066);

            Toucan(c);

            Hibiscus(c, 0.72f, 0.95f, 0.27f, 15f, 0xFF2F6E, 0xB0104A);
            Hibiscus(c, 0.2f, 1.28f, 0.19f, 70f, 0xFFF4EC, 0xF0467E);
            Hibiscus(c, 0.24f, 3.98f, 0.27f, -20f, 0xFF2F6E, 0xB0104A);
            Hibiscus(c, 0.78f, 3.72f, 0.18f, 30f, 0xFFF4EC, 0xF0467E);
            Hibiscus(c, 0.66f, 4.5f, 0.2f, 50f, 0xFFB52E, 0xE0482A);
        }

        /// <summary>A palm's leaf from its foot, so long, its fingers hanging on both sides of a bent rib.</summary>
        private static void Frond(Canvas c, float x, float y, float size, float degrees, float bend)
        {
            c.Frame(x, y, size, degrees);
            c.Brush(0.035f, 0.022f, 0.005f, 0f, 0f, bend * 0.35f, -0.5f, bend, -0.98f);
            const int Fingers = 17;
            for (int i = 1; i <= Fingers; i++)
            {
                float t = (float)i / Fingers, rx = bend * (0.4f * t + 0.6f * t * t), ry = -0.98f * t, reach = 0.4f * MathF.Sin(MathF.PI * (0.16f + 0.8f * t)) + 0.04f;
                for (int side = -1; side <= 1; side += 2)
                {
                    c.Brush(0.012f, 0.044f, 0f, rx, ry, rx + side * reach * 0.55f, ry - reach * 0.32f, rx + side * reach, ry - reach * 0.22f + 0.05f);
                }
            }
            c.Frame();
        }

        private static void InkLeaf(Canvas c, uint dark, uint light, float from, float to)
        {
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(dark, light, Ramp(from, to, y) * 0.55f + 0.5f * Noise(x * 6f, y * 6f, 1501));
                return 1f;
            });
        }

        /// <summary>A long whole leaf with a pale rib and fine veins.</summary>
        private static void Leaf(Canvas c, float x, float y, float size, float degrees, float bend, uint dark, uint light)
        {
            float[] left = { 0f, 0f, -0.14f, -0.2f, -0.17f + bend * 0.3f, -0.5f, -0.07f + bend * 0.7f, -0.82f, bend, -1f };
            float[] right = { bend, -1f, 0.1f + bend * 0.7f, -0.8f, 0.19f + bend * 0.3f, -0.48f, 0.15f, -0.18f, 0f, 0f };
            c.Frame(x + 0.02f, y + 0.035f, size, degrees);
            c.Outline(left, right);
            c.Frame();
            c.Ink(0x3A2418, 0.3f);
            c.Frame(x, y, size, degrees);
            c.Outline(left, right);
            c.Frame();
            InkLeaf(c, dark, light, -9f, 9f);
            c.Frame(x, y, size, degrees);
            for (int i = 1; i < 14; i++)
            {
                float t = i / 14f, rx = bend * (0.45f * t + 0.55f * t * t), ry = -t, reach = 0.15f * MathF.Sin(MathF.PI * MathF.Sqrt(t));
                c.Brush(0.008f, 0.006f, 0.002f, rx, ry, rx - reach * 0.6f, ry - reach * 0.35f, rx - reach, ry - reach * 0.75f);
                c.Brush(0.008f, 0.006f, 0.002f, rx, ry, rx + reach * 0.6f, ry - reach * 0.35f, rx + reach, ry - reach * 0.75f);
            }
            c.Brush(0.026f, 0.016f, 0.004f, 0f, 0f, bend * 0.36f, -0.5f, bend, -0.99f);
            c.Frame();
            c.Ink(0xBDF0B0, 0.6f);
        }

        /// <summary>The big leaf with the slits: its stalk at (x, y), its tip a leaf's length on.</summary>
        private static void Monstera(Canvas c, float x, float y, float size, float degrees, uint green)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                c.Frame(x + (pass == 0 ? 0.025f : 0f), y + (pass == 0 ? 0.045f : 0f), size, degrees);
                c.Outline(new[] { 0f, -0.1f, -0.14f, -0.02f, -0.32f, -0.08f, -0.42f, -0.3f, -0.36f, -0.6f, -0.16f, -0.86f, 0f, -1f }, new[] { 0f, -1f, 0.16f, -0.86f, 0.36f, -0.6f, 0.42f, -0.3f, 0.32f, -0.08f, 0.14f, -0.02f, 0f, -0.1f });
                c.Cutting = true;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        // Slits from the rim towards the rib, wider at the rim
                        float ry = -0.2f - i * 0.145f, out0 = 0.5f;
                        c.Brush(0.07f, 0.045f, 0.012f, side * out0, ry - 0.2f + i * 0.012f, side * 0.3f, ry - 0.11f, side * (0.13f - i * 0.012f), ry - 0.02f);
                    }
                    for (int i = 0; i < 3; i++) c.Ellipse(side * 0.085f, -0.27f - i * 0.17f, 0.018f, 0.036f, side * 35f);
                }
                c.Cutting = false;
                c.Frame();
                if (pass == 0)
                {
                    c.Ink(0x2A1A20, 0.35f);
                    continue;
                }
                ArtColor leaf = Hex(green);
                c.Ink((float px, float py, ref ArtColor color) =>
                {
                    float far = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y)) / size;
                    color = Mix(leaf.Scaled(0.78f), leaf.Scaled(1.5f), Ramp(0.1f, 1f, far) * 0.7f + 0.3f * Noise(px * 8f, py * 8f, 1511));
                    return 1f;
                });
            }
            c.Frame(x, y, size, degrees);
            c.Brush(0.022f, 0.016f, 0.004f, 0f, 0.05f, 0.005f, -0.5f, 0f, -0.97f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++) c.Brush(0.011f, 0.009f, 0.002f, 0f, -0.14f - i * 0.15f, side * 0.17f, -0.23f - i * 0.15f, side * (0.35f - 0.04f * i), -0.31f - i * 0.145f);
            }
            c.Frame();
            c.Ink(0xB6F0B4, 0.65f);
        }

        private static void Hibiscus(Canvas c, float x, float y, float r, float degrees, uint petal, uint heart)
        {
            ArtColor pale = Hex(petal), deep = Hex(heart);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float shift = pass == 0 ? 0.02f : 0f;
                    c.Frame(x + shift, y + shift * 1.8f, r, degrees + i * 72f);
                    c.Blob(0f, 0f, -0.26f, -0.34f, -0.46f, -0.68f, -0.36f, -0.94f, -0.16f, -0.98f, 0f, -1.05f, 0.2f, -0.97f, 0.4f, -0.88f, 0.44f, -0.6f, 0.24f, -0.3f);
                    c.Frame();
                    if (pass == 0) continue;
                    c.Ink((float px, float py, ref ArtColor color) =>
                    {
                        float far = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y)) / r;
                        color = Mix(deep, pale, Ramp(0.05f, 0.62f, far));
                        return 1f;
                    });
                    // Every petal ends in a line where the next one lies on it
                    c.Frame(x, y, r, degrees + i * 72f);
                    c.Brush(0.01f, 0.03f, 0.01f, -0.12f, -0.16f, -0.26f, -0.34f, -0.46f, -0.68f, -0.36f, -0.94f);
                    c.Brush(0.01f, 0.03f, 0.01f, 0f, -0.2f, 0f, -0.5f, 0.02f, -0.8f);
                    c.Brush(0.01f, 0.02f, 0.01f, 0.04f, -0.2f, 0.14f, -0.48f, 0.24f, -0.72f);
                    c.Frame();
                    c.Ink(heart, 0.55f);
                }
                if (pass == 0) c.Ink(0x2A1A20, 0.35f);
            }
            c.Frame(x, y, r, degrees + 40f);
            c.Brush(0.1f, 0.07f, 0.05f, 0f, 0f, 0.08f, -0.35f, 0.02f, -0.7f);
            c.Ink(0xFFE27A);
            c.Frame(x, y, r, degrees + 40f);
            for (int i = 0; i < 9; i++) c.Dot(0.03f + 0.09f * MathF.Sin(i * 2.4f), -0.46f - i * 0.036f, 0.034f);
            c.Frame();
            c.Ink(0xFFA51E);
        }

        // On his branch between the rider's feet, looking left
        private static void Toucan(Canvas c)
        {
            // The branch
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 0.03f : 0f;
                c.Brush(0.1f + g, 0.085f + g, 0.07f + g, -0.1f, 3.16f, 0.3f, 3.08f, 0.7f, 3.12f, 1.1f, 2.96f);
                c.Brush(0.05f + g, 0.03f + g, 0.01f + g, 0.78f, 3.08f, 0.9f, 2.86f, 0.94f, 2.7f);
                c.Ink(pass == 0 ? 0x2A1420u : 0x9A5A34u);
            }
            c.Brush(0.004f, 0.012f, 0.004f, -0.05f, 3.14f, 0.3f, 3.06f, 0.6f, 3.09f);
            c.Brush(0.004f, 0.01f, 0.004f, 0.4f, 3.12f, 0.7f, 3.13f, 0.95f, 3.02f);
            c.Ink(0xD99A63);

            const float X = 0.64f, Y = 2.54f, S = 0.0098f;
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 3f : 0f;
                c.Frame(X, Y, S);
                // Tail, body and head
                c.Brush(15f + g, 14f + g, 9f + g, 10, 42, 16, 70, 19, 96);
                c.Brush(10f + g, 9f + g, 6f + g, 4, 44, 6, 70, 6, 90);
                c.Brush(30f + g, 45f + g, 24f + g, -4, -18, 6, 14, 9, 46);
                c.Ellipse(-4, -22, 19f + g * 0.5f, 19.5f + g * 0.5f);
                c.Frame();
                c.Ink(pass == 0 ? 0x0A0612u : 0x20203Cu);
            }
            c.Frame(X, Y, S);
            c.Blob(12, -10, 26, 8, 30, 34, 22, 56, 14, 44, 6, 20);
            c.Ink(0x34386A);
            c.Frame(X, Y, S);
            c.Brush(1f, 2f, 0.5f, 14, 6, 20, 24, 21, 48);
            c.Brush(1f, 2f, 0.5f, 19, 4, 26, 22, 25, 44);
            c.Ink(0x6B74C0);
            c.Frame(X, Y, S);
            c.Blob(0, 46, 12, 44, 15, 54, 8, 62, -2, 56);
            c.Ink(0xF0302E);
            // His bib
            c.Frame(X, Y, S);
            c.Blob(-20, -30, -8, -36, 5, -30, 7, -14, 0, 4, -10, 14, -18, 2, -21, -14);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFFBE8, 0xFFC92E, Ramp(2.3f, 2.62f, y));
                return 1f;
            });
            c.Frame(X, Y, S);
            c.Brush(1f, 4f, 1f, -18, 6, -9, 14, 0, 5);
            c.Ink(0xF0302E);

            // The beak he is known for
            float[] over = { -18, -37, -30, -42, -44, -38, -53, -25, -53, -12 }, under = { -53, -12, -46, -19, -34, -20, -17, -18 };
            float[] low = { -17, -18, -34, -20, -46, -19, -50, -14 }, lowUnder = { -50, -14, -40, -8, -28, -8, -17, -12 };
            c.Frame(X, Y, S);
            c.Curve(4f, over);
            c.Curve(4f, lowUnder);
            c.Outline(over, under, new[] { -17f, -18f, -18f, -37f });
            c.Ink(0x0A0612);
            c.Frame(X, Y, S);
            c.Outline(low, lowUnder, new[] { -17f, -12f, -17f, -18f });
            c.Ink(0xF0521E);
            c.Frame(X, Y, S);
            c.Outline(over, under, new[] { -17f, -18f, -18f, -37f });
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                float t = (X - x) / S;
                color = t > 44f ? Mix(0xF0401A, 0x1A1024, Ramp(44f, 46f, t)) : Mix(0xFFD42A, 0xFF7A1A, Ramp(20f, 42f, t));
                return 1f;
            });
            c.Frame(X, Y, S);
            c.Brush(1f, 2.6f, 0.6f, -22, -36, -34, -38, -45, -31);
            c.Ink(0xFFF6C0, 0.85f);
            // Eye
            c.Frame(X, Y, S);
            c.Dot(-8, -27, 6.6f);
            c.Ink(0x24B4E8);
            c.Frame(X, Y, S);
            c.Dot(-8.4f, -27, 4f);
            c.Ink(0x0A0612);
            c.Frame(X, Y, S);
            c.Dot(-9.8f, -28.6f, 1.4f);
            c.Ink(0xFFFFFF);
            // Toes round the branch
            c.Frame(X, Y, S);
            for (int i = 0; i < 4; i++) c.Brush(4.6f, 4.6f, 3f, -4 + i * 6, 50, -6 + i * 6, 55, -6 + i * 6, 61);
            c.Frame();
            c.Ink(0x3F8FD0);
        }

        // ---- STAINED -----------------------------------------------------------------------------------

        // One pane: its glass is a little uneven, lighter in one corner and with a few bubbles in it
        private static void Pane(Canvas c, uint glass, int seed)
        {
            ArtColor tone = Hex(glass).Scaled(0.86f + 0.3f * Speck(seed, 5, 1601));
            float slant = Speck(seed, 6, 1602) * 6.28f, sx = MathF.Cos(slant), sy = MathF.Sin(slant), at = Speck(seed, 7, 1603) * 6f;
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                float streak = Noise((x * sx + y * sy) * 26f + at, (y * sx - x * sy) * 5f, 1604), light = Noise(x * 5f + at, y * 5f, 1605);
                color = Mix(tone.Scaled(0.8f + 0.42f * light), new ArtColor(1f, 1f, 1f), 0.2f * Ramp(0.55f, 1f, streak) + 0.12f * light);
                return 1f;
            });
        }

        // The lead between the panes: a dark line, and a thin light on its upper side
        private static void Lead(Canvas c, float width, Action<Canvas, float> draw)
        {
            c.Frame();
            draw(c, width);
            c.Ink(0x14141C);
            c.Frame(-0.003f, -0.005f, 1f);
            draw(c, width * 0.22f);
            c.Frame();
            c.Ink(0x7C8296, 0.8f);
        }

        // Petals of a round window from one ring to another, all alike
        private static void Petals(Canvas c, float x, float y, float r, int count, float from, float to, float wide, float degrees, uint[] glass, int seed)
        {
            float mid = from + (to - from) * 0.58f;
            for (int i = 0; i < count; i++)
            {
                c.Frame(x, y, r, degrees + i * 360f / count);
                c.Outline(new[] { 0f, -from, -wide * 0.7f, -from - (mid - from) * 0.5f, -wide, -mid, -wide * 0.6f, -to + wide * 0.35f, 0f, -to }, new[] { 0f, -to, wide * 0.6f, -to + wide * 0.35f, wide, -mid, wide * 0.7f, -from - (mid - from) * 0.5f, 0f, -from });
                c.Frame();
                Pane(c, glass[i % glass.Length], seed + i);
            }
            Lead(c, 0.02f, (canvas, width) =>
            {
                float ox = width < 0.01f ? -0.003f : 0f;
                for (int i = 0; i < count; i++)
                {
                    canvas.Frame(x + ox, y + ox * 1.6f, r, degrees + i * 360f / count);
                    canvas.Curve(width / r, 0f, -from, -wide * 0.7f, -from - (mid - from) * 0.5f, -wide, -mid, -wide * 0.6f, -to + wide * 0.35f, 0f, -to);
                    canvas.Curve(width / r, 0f, -to, wide * 0.6f, -to + wide * 0.35f, wide, -mid, wide * 0.7f, -from - (mid - from) * 0.5f, 0f, -from);
                }
            });
        }

        // Pieces of a ring between two circles
        private static void Ring(Canvas c, float x, float y, float r, int count, float from, float to, float degrees, uint[] glass, int seed)
        {
            const int Steps = 6;
            for (int i = 0; i < count; i++)
            {
                var at = new float[(Steps + 1) * 4];
                for (int k = 0; k <= Steps; k++)
                {
                    float a = (degrees + (i + (float)k / Steps) * 360f / count - 90f) * MathF.PI / 180f;
                    at[k * 2] = x + MathF.Cos(a) * r * to;
                    at[k * 2 + 1] = y + MathF.Sin(a) * r * to;
                    at[at.Length - 2 - k * 2] = x + MathF.Cos(a) * r * from;
                    at[at.Length - 1 - k * 2] = y + MathF.Sin(a) * r * from;
                }
                c.Poly(at);
                Pane(c, glass[i % glass.Length], seed + i);
            }
            Lead(c, 0.018f, (canvas, width) =>
            {
                for (int i = 0; i < count; i++)
                {
                    float a = (degrees + i * 360f / count - 90f) * MathF.PI / 180f, cos = MathF.Cos(a) * r, sin = MathF.Sin(a) * r;
                    canvas.Line(width, x + cos * from, y + sin * from, x + cos * to, y + sin * to);
                }
                canvas.Arc(width, x, y, r * from, r * from);
                canvas.Arc(width * 1.3f, x, y, r * to, r * to);
            });
        }

        private static void StainedTop(Canvas c)
        {
            const uint Ruby = 0xD0152E, Blue = 0x1746C8, Sky = 0x29A3E0, Gold = 0xFFB81F, Leaf = 0x149A50, Violet = 0x7A2BC0, Amber = 0xF26A1B, Pale = 0xFFEFB0;
            c.Fade((0f, 0x14141C), (5f, 0x14141C));

            // Diamonds from end to end behind the round windows
            const float Across = 1f / 3f, Down = 0.42f;
            uint[] field = { Blue, Leaf, Sky, Violet, Blue, Sky };
            int pane = 0;
            for (int row = -1; row < 25; row++)
            {
                for (int i = -1; i < 4; i++)
                {
                    float x = (i + 0.5f * (row & 1)) * Across + Across * 0.5f, y = row * Down * 0.5f;
                    // The round windows cover the rest
                    float far = MathF.Min(Apart(x, y, 0.5f, 0.78f) + 0.06f, MathF.Min(Apart(x, y, 0.5f, 2.5f), Apart(x, y, 0.5f, 4.22f) + 0.06f));
                    if (far < 0.26f) continue;
                    c.Poly(x, y - Down * 0.5f, x + Across * 0.5f, y, x, y + Down * 0.5f, x - Across * 0.5f, y);
                    Pane(c, field[(int)(Speck(row, i, 1611) * 5.99f)], 200 + pane++);
                }
            }
            Lead(c, 0.02f, (canvas, width) =>
            {
                float slope = Down / Across;
                for (int i = -20; i < 24; i++)
                {
                    float x = i * Across * 0.5f * 2f;
                    canvas.Line(width, x, 0f, x + 5f / slope, 5f);
                    canvas.Line(width, x, 5f, x + 5f / slope, 0f);
                }
            });

            // The small windows at the ends: a sun for the nose, a snow flower for the tail
            Disc(c, 0.5f, 0.78f, 0.43f, 0x14141C);
            Ring(c, 0.5f, 0.78f, 0.42f, 16, 0.8f, 1f, 0f, new[] { Ruby, Gold }, 400);
            Disc(c, 0.5f, 0.78f, 0.336f, 0x1746C8);
            Petals(c, 0.5f, 0.78f, 0.336f, 12, 0.34f, 0.98f, 0.2f, 15f, new[] { Amber, Gold }, 430);
            Heart(c, 0.5f, 0.78f, 0.135f, Pale, 450);

            Disc(c, 0.5f, 4.22f, 0.43f, 0x14141C);
            Ring(c, 0.5f, 4.22f, 0.42f, 16, 0.8f, 1f, 0f, new[] { Violet, Sky }, 500);
            Disc(c, 0.5f, 4.22f, 0.336f, 0xA01030);
            Petals(c, 0.5f, 4.22f, 0.336f, 6, 0.2f, 0.98f, 0.26f, 0f, new[] { 0xBFEBFFu, 0x7CCBF5u }, 530);
            Petals(c, 0.5f, 4.22f, 0.336f, 6, 0.2f, 0.6f, 0.16f, 30f, new[] { Gold }, 545);
            Heart(c, 0.5f, 4.22f, 0.075f, Pale, 550);

            // The rose between the feet, as wide as the board there
            Disc(c, 0.5f, 2.5f, 0.5f, 0x14141C);
            Ring(c, 0.5f, 2.5f, 0.49f, 24, 0.86f, 1f, 0f, new[] { Gold, Leaf, Ruby }, 600);
            Disc(c, 0.5f, 2.5f, 0.4214f, 0x0F2F9A);
            Petals(c, 0.5f, 2.5f, 0.42f, 12, 0.46f, 0.99f, 0.21f, 0f, new[] { Ruby, Ruby }, 640);
            Petals(c, 0.5f, 2.5f, 0.42f, 12, 0.72f, 0.99f, 0.075f, 15f, new[] { Gold }, 660);
            Petals(c, 0.5f, 2.5f, 0.42f, 6, 0.16f, 0.6f, 0.2f, 0f, new[] { Sky, 0xFF7FB0u }, 680);
            Heart(c, 0.5f, 2.5f, 0.09f, Gold, 700);

            // A lens of ruby where the windows leave the most room
            for (int end = 0; end < 2; end++)
            {
                float y = end == 0 ? 1.61f : 3.39f;
                float[] left = { 0.5f, y - 0.33f, 0.36f, y - 0.14f, 0.31f, y, 0.36f, y + 0.14f, 0.5f, y + 0.33f }, right = { 0.5f, y + 0.33f, 0.64f, y + 0.14f, 0.69f, y, 0.64f, y - 0.14f, 0.5f, y - 0.33f };
                c.Outline(left, right);
                Pane(c, Ruby, 720 + end);
                c.Outline(new[] { 0.5f, y - 0.19f, 0.41f, y, 0.5f, y + 0.19f }, new[] { 0.5f, y + 0.19f, 0.59f, y, 0.5f, y - 0.19f });
                Pane(c, Gold, 730 + end);
                Lead(c, 0.022f, (canvas, width) =>
                {
                    canvas.Curve(width, left);
                    canvas.Curve(width, right);
                    canvas.Curve(width, 0.5f, y - 0.19f, 0.41f, y, 0.5f, y + 0.19f);
                    canvas.Curve(width, 0.5f, y - 0.19f, 0.59f, y, 0.5f, y + 0.19f);
                    canvas.Line(width, 0.31f, y, 0.41f, y);
                    canvas.Line(width, 0.59f, y, 0.69f, y);
                    canvas.Line(width, 0.5f, y - 0.33f, 0.5f, y - 0.19f);
                    canvas.Line(width, 0.5f, y + 0.19f, 0.5f, y + 0.33f);
                });
            }

            // Sunlight falls through it on a slant
            c.Wash(0xFFF6D8, (x, y) =>
            {
                float band = MathF.Sin((x * 0.8f + y) * 1.9f + 0.6f);
                return 0.15f * Ramp(0.2f, 1f, band);
            });
        }

        private static float Apart(float ax, float ay, float bx, float by) => MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));

        private static void Disc(Canvas c, float x, float y, float r, uint color)
        {
            c.Dot(x, y, r);
            c.Ink(color);
        }

        private static void Heart(Canvas c, float x, float y, float r, uint glass, int seed)
        {
            c.Dot(x, y, r);
            Pane(c, glass, seed);
            Lead(c, 0.022f, (canvas, width) => canvas.Arc(width, x, y, r, r));
        }

        // ---- COMET -------------------------------------------------------------------------------------

        private static void CometTop(Canvas c)
        {
            const float Hx = 0.38f, Hy = 0.76f;
            var rnd = new ArtRandom(58);
            c.Fade((0f, 0x0A1240), (2f, 0x101A5C), (3.6f, 0x1B1F74), (5f, 0x2B2480));
            c.Wash(0x3E5BE0, (x, y) => 0.4f * Ramp(0.5f, 0.85f, Clouds(x * 2.4f, y * 2.4f, 1701, 3)));
            Stars(c, 150, 0f, 5f, 0.013f, ref rnd);
            c.Ink(0xFFFFFF, 0.95f);

            // Planets it swings round
            Planet(c, 0.16f, 2.12f, 0.24f, 0x1FC8C0, 0x0B4C74, false);
            Planet(c, 0.79f, 3.34f, 0.17f, 0xFFB83E, 0xC2402E, true);
            Planet(c, 0.13f, 4.42f, 0.17f, 0xF25FA0, 0x7A2480, false);
            Planet(c, 0.86f, 0.42f, 0.08f, 0xE9E6FF, 0x8C88C8, false);

            // The tail: bands of colour side by side that end one after the other
            uint[] bands = { 0x6A34F0, 0x1E78F5, 0x17CFE0, 0x3BE08C, 0xFFE03C, 0xFF8A26, 0xFF3565 };
            var way = new Spine(t => 0.21f + 0.1f * t, Hx, Hy, 0.52f, 1.2f, 0.66f, 1.75f, 0.6f, 2.35f, 0.38f, 2.95f, 0.36f, 3.55f, 0.56f, 4.15f, 0.7f, 4.85f);
            float[] ends = { 0.7f, 0.86f, 0.79f, 1f, 0.82f, 0.93f, 0.74f };
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < bands.Length; i++)
                {
                    Band(c, way, (3 - i) / 3.4f, ends[i], pass == 0 ? 0.03f : 0f);
                    if (pass == 1) c.Ink(bands[i]);
                }
                if (pass == 0) c.Ink(0x060926);
            }
            // A bright line down each band
            for (int i = 0; i < bands.Length; i++)
            {
                var at = new float[20];
                for (int k = 0; k < 10; k++) way.At((ends[i] - 0.14f) * k / 9f, (3 - i) / 3.4f + 0.05f, out at[k * 2], out at[k * 2 + 1], out _, out _, out _);
                c.Brush(0.016f, 0.022f, 0f, at);
            }
            c.Ink(0xFFFFFF, 0.5f);

            // Sparks that fell out of it
            float[] sparks = { 0.24f, 1.5f, 0.05f, 0.9f, 1.3f, 0.045f, 0.1f, 1.62f, 0.03f, 0.88f, 2.6f, 0.06f, 0.76f, 2.86f, 0.03f, 0.13f, 2.86f, 0.05f, 0.1f, 3.5f, 0.04f, 0.9f, 3.92f, 0.045f, 0.32f, 4.72f, 0.05f, 0.42f, 4.4f, 0.03f, 0.12f, 0.3f, 0.035f, 0.55f, 0.2f, 0.04f };
            for (int i = 0; i < sparks.Length; i += 3) Spark(c, sparks[i], sparks[i + 1], sparks[i + 2]);
            c.Ink(0xFFFBE0);

            // Its head, with the air burning round it and streaming back over the bands
            c.Dot(Hx, Hy, 0.46f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                float far = MathF.Sqrt((x - Hx) * (x - Hx) + (y - Hy) * (y - Hy));
                color = new ArtColor(1f, 0.72f, 0.4f);
                return 0.6f * (1f - Ramp(0.28f, 0.46f, far));
            });
            uint[] fire = { 0xF5342A, 0xFF7A1E, 0xFFC22E, 0xFFF08A };
            for (int pass = 0; pass < fire.Length; pass++)
            {
                float r = 0.335f - pass * 0.032f;
                c.Dot(Hx, Hy, r);
                for (int i = 0; i < 7; i++)
                {
                    // Tongues that leave the ball on both sides and fall in behind it
                    float s = (i - 3) / 3f, back = (0.2f + 0.05f * ((i * 3 + 1) % 4) - 0.035f * pass - 0.07f * MathF.Abs(s)) * 1.05f;
                    way.At(back * 0.5f, s * 0.95f, out float mx, out float my, out _, out _, out _);
                    way.At(back, s * 0.98f + 0.1f * (1 - 2 * (i & 1)), out float tx, out float ty, out _, out _, out _);
                    float a = 0.35f + 1.15f * -s + 0.95f, sx = Hx + MathF.Cos(a) * r * 0.72f, sy = Hy + MathF.Sin(a) * r * 0.72f;
                    c.Brush(r * 0.56f, r * 0.4f, 0f, sx, sy, mx, my, tx, ty);
                }
                c.Ink(fire[pass]);
            }
            c.Dot(Hx, Hy, 0.205f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                float far = MathF.Sqrt((x - Hx + 0.05f) * (x - Hx + 0.05f) + (y - Hy + 0.08f) * (y - Hy + 0.08f));
                color = Mix(0xFFFFFF, 0xFFE28A, Ramp(0.05f, 0.27f, far));
                return 1f;
            });
            float[] pits = { -0.07f, -0.05f, 0.045f, 0.075f, 0.06f, 0.055f, 0.05f, -0.12f, 0.027f, -0.06f, 0.1f, 0.027f, 0.13f, -0.05f, 0.02f };
            for (int i = 0; i < pits.Length; i += 3) c.Ellipse(Hx + pits[i], Hy + pits[i + 1], pits[i + 2], pits[i + 2] * 0.9f);
            c.Ink(0xF0A840, 0.85f);
            for (int i = 0; i < pits.Length; i += 3) c.Arc(0.01f, Hx + pits[i], Hy + pits[i + 1], pits[i + 2], pits[i + 2] * 0.9f, 20f, 160f);
            c.Ink(0xFFFFFF);
        }

        // One band of the tail, from the head to a point: so far aside of the way it all goes
        private static void Band(Canvas c, Spine way, float aside, float end, float grow)
        {
            const int Steps = 14;
            var at = new float[(Steps + 1) * 4];
            for (int i = 0; i <= Steps; i++)
            {
                float t = (float)i / Steps, thin = 1f - Ramp(0.55f, 1f, t);
                way.At((end + grow) * t, aside, out float x, out float y, out float dx, out float dy, out float half);
                float r = (half * 0.152f + grow) * thin;
                at[i * 2] = x - dy * r;
                at[i * 2 + 1] = y + dx * r;
                at[at.Length - 2 - i * 2] = x + dy * r;
                at[at.Length - 1 - i * 2] = y - dx * r;
            }
            c.Poly(at);
        }

        private static void Spark(Canvas c, float x, float y, float r)
        {
            const float In = 0.24f;
            c.Poly(x, y - r * 1.5f, x + r * In, y - r * In, x + r, y, x + r * In, y + r * In, x, y + r * 1.5f, x - r * In, y + r * In, x - r, y, x - r * In, y - r * In);
        }

        private static void Planet(Canvas c, float x, float y, float r, uint light, uint dark, bool ringed)
        {
            if (ringed)
            {
                c.Frame(x, y, r, -24f);
                c.Arc(0.2f, 0f, 0f, 1.75f, 0.5f, 180f, 360f);
                c.Frame();
                c.Ink(0xFFF0C2);
            }
            c.Dot(x, y, r);
            c.Ink((float px, float py, ref ArtColor color) =>
            {
                float dx = (px - x) / r, dy = (py - y) / r, band = Noise(dx * 0.8f + 3f, dy * 5f + dx * 1.2f, 1711);
                color = Mix(light, dark, Ramp(-0.4f, 1.1f, dx * 0.6f + dy * 0.8f) * 0.85f + 0.3f * (band - 0.4f));
                return 1f;
            });
            if (!ringed) return;
            c.Frame(x, y, r, -24f);
            c.Arc(0.2f, 0f, 0f, 1.75f, 0.5f, -4f, 184f);
            c.Frame();
            c.Ink(0xFFF0C2);
        }
    }
}
