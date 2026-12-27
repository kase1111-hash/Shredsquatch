using System;
using Shredsquatch.Lake;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The hockey rink on the lake: heaps of cleared snow along its sides, the painted lines, two red goals
    /// with their nets, the puck with the streak behind it, and a scoreboard. Metres, the middle of the rink at the
    /// origin on the ice, +Z down the hill (HockeyRules). Few surfaces and few triangles: it is all drawn at once.
    /// </summary>
    public static class RinkArt
    {
        /// <summary>The painted lines lie this far over the ice (m).</summary>
        public const float LineLift = 0.03f;
        public const float RedLift = LineLift + PropArt.DecalLift;
        public const float TextZ = -0.045f - PropArt.DecalLift;

        /// <summary>How high the snow is heaped along the sides and across the ends (m). Nobody is stopped by it.</summary>
        public const float HeapHeight = 0.42f, EndHeight = 0.13f;

        /// <summary>Half the length of the gap in the middle of each side.</summary>
        public const float GapHalf = 4f;

        /// <summary>The scoreboard's middle over its foot, its size, and where its two numbers are from its middle (m).</summary>
        public const float BoardY = 2.15f, BoardWidth = 4.3f, BoardHeight = 1.7f, DigitX = 1.05f, DigitY = 1.95f;

        private const float DigitCell = 0.17f, NameCell = 0.085f;

        private static readonly ArtColor Snow = new ArtColor(0.93f, 0.96f, 1f), LineRed = RinkLooks.Rgb(0xE23A44), LineBlue = RinkLooks.Rgb(0x2C6BE8);
        private static readonly ArtColor Net = new ArtColor(0.97f, 0.98f, 1f), Black = new ArtColor(0.07f, 0.07f, 0.09f), Orange = RinkLooks.Rgb(0xFF7A12);
        private static readonly Vec3 Up = new Vec3(0f, 1f, 0f);

        /// <summary>The heaps, the lines and the goals.</summary>
        public static ArtModel Rink()
        {
            var b = new ModelBuilder("Rink");
            b.Paint("Snow", Snow, 0.12f).Soft(50f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (HockeyRules.HalfWidth + 0.25f);
                Heap(b, x, -HockeyRules.HalfLength, x, -GapHalf, 0.62f, HeapHeight, 11 + side);
                Heap(b, x, GapHalf, x, HockeyRules.HalfLength, 0.62f, HeapHeight, 23 + side);
                Heap(b, -HockeyRules.HalfWidth, side * HockeyRules.HalfLength, HockeyRules.HalfWidth, side * HockeyRules.HalfLength, 0.34f, EndHeight, 37 + side);
            }

            const float wide = HockeyRules.HalfWidth - 0.45f;
            b.Paint("Red", LineRed, 0.25f);
            Line(b, -wide, 0f, wide, 0f, 0.6f, RedLift);
            Line(b, -wide, -HockeyRules.GoalLine, wide, -HockeyRules.GoalLine, 0.22f, RedLift);
            Line(b, -wide, HockeyRules.GoalLine, wide, HockeyRules.GoalLine, 0.22f, RedLift);
            Goal(b, -1f);
            Goal(b, 1f);

            b.Paint("Blue", LineBlue, 0.25f);
            Line(b, -wide, -HockeyRules.BlueLine, wide, -HockeyRules.BlueLine, 0.5f);
            Line(b, -wide, HockeyRules.BlueLine, wide, HockeyRules.BlueLine, 0.5f);
            Ring(b, 0f, 0f, HockeyRules.RingRadius, 0.28f, 0f, 360f, 28);
            Ring(b, 0f, -HockeyRules.GoalLine, HockeyRules.CreaseRadius, 0.2f, 0f, 180f, 12);
            Ring(b, 0f, HockeyRules.GoalLine, HockeyRules.CreaseRadius, 0.2f, 180f, 360f, 12);

            b.Paint("Net", Net, 0.1f);
            Netting(b, -1f);
            Netting(b, 1f);
            return b.Build();
        }

        // A long heap of snow, lumpy, its ends run out onto the ice
        private static void Heap(ModelBuilder b, float x0, float z0, float x1, float z1, float half, float height, int seed)
        {
            var random = new ArtRandom(seed * 7 + 3);
            float dx = x1 - x0, dz = z1 - z0, length = MathF.Sqrt(dx * dx + dz * dz);
            int count = Math.Max(3, (int)MathF.Round(length / 2.2f));
            float sx = dz / length, sz = -dx / length;
            Vec3 lowA = default, topA = default, lowB = default;
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count, end = i == 0 || i == count ? 0.25f : 1f;
                float h = height * end * random.Range(0.72f, 1.15f), w = half * (0.6f + 0.4f * end) * random.Range(0.85f, 1.15f), lean = random.Range(-0.2f, 0.2f) * half;
                float x = x0 + dx * t, z = z0 + dz * t;
                var a = new Vec3(x - sx * w, -0.02f, z - sz * w);
                var top = new Vec3(x + sx * lean, h, z + sz * lean);
                var c = new Vec3(x + sx * w, -0.02f, z + sz * w);
                if (i > 0)
                {
                    var outA = new Vec3(-sx, 0.6f, -sz);
                    var outC = new Vec3(sx, 0.6f, sz);
                    Face(b, lowA, a, top, topA, outA);
                    Face(b, topA, top, c, lowB, outC);
                }
                lowA = a;
                topA = top;
                lowB = c;
            }
        }

        private static void Face(ModelBuilder b, Vec3 a, Vec3 c, Vec3 d, Vec3 e, Vec3 outward)
        {
            b.Triangle(a, c, d, outward);
            b.Triangle(a, d, e, outward);
        }

        private static void Line(ModelBuilder b, float x0, float z0, float x1, float z1, float breadth, float lift = LineLift)
        {
            float half = breadth * 0.5f;
            Face(b, new Vec3(x0, lift, z0 - half), new Vec3(x1, lift, z1 - half), new Vec3(x1, lift, z1 + half), new Vec3(x0, lift, z0 + half), Up);
        }

        // Part of a ring, degrees from +X toward +Z
        private static void Ring(ModelBuilder b, float x, float z, float radius, float breadth, float from, float to, int pieces)
        {
            for (int i = 0; i < pieces; i++)
            {
                float a = (from + (to - from) * i / pieces) * MathF.PI / 180f, c = (from + (to - from) * (i + 1) / pieces) * MathF.PI / 180f;
                float inner = radius - breadth * 0.5f, outer = radius + breadth * 0.5f;
                Face(b, On(inner, a), On(outer, a), On(outer, c), On(inner, c), Up);
            }

            Vec3 On(float r, float a) => new Vec3(x + r * MathF.Cos(a), LineLift, z + r * MathF.Sin(a));
        }

        // Its red frame: two posts and a crossbar at the mouth, and the rail on the ice round the back
        private static void Goal(ModelBuilder b, float end)
        {
            const float w = HockeyRules.GoalHalfWidth, h = HockeyRules.GoalHeight, r = 0.05f;
            float mouth = end * HockeyRules.GoalLine, back = end * (HockeyRules.GoalLine + HockeyRules.GoalDepth), top = end * (HockeyRules.GoalLine + 0.42f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * w;
                b.Tube(new Vec3(x, 0f, mouth), new Vec3(x, h, mouth), r, r, 6);
                b.Tube(new Vec3(x, 0.04f, mouth), new Vec3(x * 0.92f, 0.04f, back), r * 0.7f, r * 0.7f, 5);
                b.Tube(new Vec3(x, h, mouth), new Vec3(x * 0.95f, h, top), r * 0.7f, r * 0.7f, 5);
                b.Tube(new Vec3(x * 0.95f, h, top), new Vec3(x * 0.92f, 0.04f, back), r * 0.6f, r * 0.6f, 5);
            }
            b.Tube(new Vec3(-w - r, h, mouth), new Vec3(w + r, h, mouth), r, r, 6);
            b.Tube(new Vec3(-w * 0.92f, 0.04f, back), new Vec3(w * 0.92f, 0.04f, back), r * 0.7f, r * 0.7f, 5);
            b.Tube(new Vec3(-w * 0.95f, h, top), new Vec3(w * 0.95f, h, top), r * 0.6f, r * 0.6f, 5);
        }

        // The net: thin strings down its sloping back, over its top and across both sides, seen from either side
        private static void Netting(ModelBuilder b, float end)
        {
            const float w = HockeyRules.GoalHalfWidth, h = HockeyRules.GoalHeight, thin = 0.026f;
            float mouth = end * HockeyRules.GoalLine, back = end * (HockeyRules.GoalLine + HockeyRules.GoalDepth), top = end * (HockeyRules.GoalLine + 0.42f);
            for (int i = 1; i < 8; i++)
            {
                float x = -w * 0.94f + 2f * w * 0.94f * i / 8f;
                String(b, new Vec3(x, h, mouth), new Vec3(x, h, top), Up, thin);
                String(b, new Vec3(x, h, top), new Vec3(x, 0.04f, back), new Vec3(0f, 0.4f, end), thin);
            }
            for (int i = 1; i < 6; i++)
            {
                float t = i / 6f, y = h + (0.04f - h) * t, z = top + (back - top) * t;
                String(b, new Vec3(-w * 0.94f, y, z), new Vec3(w * 0.94f, y, z), new Vec3(0f, 0.4f, end), thin);
                for (int side = -1; side <= 1; side += 2) String(b, new Vec3(side * w, y, mouth), new Vec3(side * w * 0.94f, y, z), new Vec3(side, 0f, 0f), thin);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 1; i < 4; i++)
                {
                    float z = mouth + (back - mouth) * i / 4f, up = i * 0.25f <= 0.42f / HockeyRules.GoalDepth ? h : h * (1f - (i * 0.25f - 0.42f / HockeyRules.GoalDepth) / (1f - 0.42f / HockeyRules.GoalDepth));
                    String(b, new Vec3(side * w * 0.98f, 0.04f, z), new Vec3(side * w * 0.98f, up, z), new Vec3(side, 0f, 0f), thin);
                }
            }
        }

        private static void String(ModelBuilder b, Vec3 from, Vec3 to, Vec3 outward, float thin)
        {
            Vec3 across = Vec3.Cross(to - from, outward).Normalized() * (thin * 0.5f);
            Face(b, from - across, to - across, to + across, from + across, outward);
            Face(b, from - across, to - across, to + across, from + across, outward * -1f);
        }

        /// <summary>The puck, flat on the ice at the origin: black with a bright band, a good deal bigger than life.</summary>
        public static ArtModel Puck()
        {
            var b = new ModelBuilder("Puck");
            const float r = HockeyRules.PuckRadius, h = HockeyRules.PuckHeight;
            b.Paint("Puck", Black, 0.3f);
            b.Tube(new Vec3(0f, 0.01f, 0f), new Vec3(0f, h, 0f), r, r, 10);
            b.Paint("Streak", Orange, Orange.Scaled(0.35f), 0.1f);
            b.Tube(new Vec3(0f, h * 0.35f, 0f), new Vec3(0f, h * 0.75f, 0f), r + 0.012f, r + 0.012f, 10);
            return b.Build();
        }

        /// <summary>The streak behind a fast puck: from the puck at the origin back along -Z, one metre long, drawn longer the faster it goes.</summary>
        public static ArtModel Streak()
        {
            var b = new ModelBuilder("PuckStreak");
            b.Paint("Streak", Orange, Orange.Scaled(0.35f), 0.1f);
            const float r = HockeyRules.PuckRadius * 0.95f, y = 0.07f;
            b.Triangle(new Vec3(-r, y, 0f), new Vec3(r, y, 0f), new Vec3(0f, y, -1f), Up);
            return b.Build();
        }

        /// <summary>The scoreboard on two posts, its foot at the origin, read from -Z: RED and BLUE, with room for a number under each.</summary>
        public static ArtModel Scoreboard()
        {
            var b = new ModelBuilder("Scoreboard");
            const float half = BoardWidth * 0.5f;
            b.Paint("Wood", new ArtColor(0.45f, 0.30f, 0.18f), 0.1f);
            for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * (half - 0.35f), 1.45f, 0.10f).Box(0.16f, 3.1f, 0.16f).Pop();
            b.Push().Translate(0f, BoardY, 0.03f).Box(BoardWidth, BoardHeight, 0.07f).Pop();
            b.Paint("Snow", Snow, 0.12f);
            b.Push().Translate(0f, BoardY + BoardHeight * 0.5f + 0.05f, 0.03f).TaperedBox(BoardWidth + 0.08f, 0.22f, 0.13f, BoardWidth - 0.15f, 0.12f).Pop();
            PropArt.BlockText(At(b, 0f, DigitY), ":", DigitCell, 0f);
            b.Pop();
            b.Paint("Red", LineRed, 0.25f);
            Panel(b, -DigitX);
            b.Paint("Blue", LineBlue, 0.25f);
            Panel(b, DigitX);
            b.Paint("Snow", Snow, 0.12f);
            PropArt.BlockText(At(b, -DigitX, BoardY + 0.58f), "RED", NameCell, 0f);
            b.Pop();
            PropArt.BlockText(At(b, DigitX, BoardY + 0.58f), "BLUE", NameCell, 0f);
            b.Pop();
            return b.Build();
        }

        private static void Panel(ModelBuilder b, float x)
        {
            b.Push().Translate(x, BoardY, -0.02f).Box(BoardWidth * 0.5f - 0.36f, BoardHeight - 0.14f, 0.05f).Pop();
        }

        private static ModelBuilder At(ModelBuilder b, float x, float y)
        {
            return b.Push().Translate(x, y, TextZ);
        }

        /// <summary>A number for the scoreboard, its middle at the origin, read from -Z.</summary>
        public static ArtModel Digit(int number)
        {
            number = Math.Min(9, Math.Max(0, number));
            var b = new ModelBuilder("ScoreDigit" + number);
            b.Paint("Snow", Snow, 0.12f);
            PropArt.BlockText(b, number.ToString(System.Globalization.CultureInfo.InvariantCulture), DigitCell, 0f);
            return b.Build();
        }
    }
}
