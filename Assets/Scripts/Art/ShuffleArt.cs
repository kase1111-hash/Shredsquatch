using System;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The lodge's shuffleboard: a long polished table with a gutter down each side and blue fields toward its far end, the
    /// pucks, and the dots that show the way. The fields are ShuffleTable's own, so what is drawn is what counts. Space:
    /// ShuffleTable's (the near end on the floor, z along it).
    /// </summary>
    public static class ShuffleArt
    {
        public static readonly ArtColor Gold = CurlingArt.Gold, Red = CurlingArt.Red;

        private static readonly ArtColor Maple = new ArtColor(0.90f, 0.70f, 0.44f), Honey = new ArtColor(0.80f, 0.57f, 0.32f);
        private static readonly ArtColor Dark = new ArtColor(0.32f, 0.17f, 0.09f), Walnut = new ArtColor(0.44f, 0.25f, 0.13f);
        private static readonly ArtColor Felt = new ArtColor(0.06f, 0.30f, 0.24f);
        private static readonly ArtColor Brass = new ArtColor(0.90f, 0.66f, 0.24f);
        private static readonly ArtColor Cream = new ArtColor(1.00f, 0.95f, 0.82f);
        private static readonly ArtColor[] Fields = { new ArtColor(0.40f, 0.72f, 0.90f), new ArtColor(0.17f, 0.46f, 0.80f), new ArtColor(0.09f, 0.22f, 0.56f) };

        /// <summary>The table with everything on it that does not move.</summary>
        public static ArtModel Table()
        {
            var b = new ModelBuilder("ShuffleTable");
            const float top = ShuffleTable.Height, half = ShuffleTable.Half, outer = ShuffleTable.Outer, rail = 0.032f, gutter = top - ShuffleLook.GutterDeep, end = ShuffleTable.Length;

            // The smooth wood, in strips, and the fields across it
            Strip(b, "Maple", Maple, -half, half, 0f, ShuffleTable.OneZ, top);
            for (int i = 0; i < 3; i++) Strip(b, "Honey", Honey, -half + 0.115f + i * 0.23f - 0.012f, -half + 0.115f + i * 0.23f + 0.012f, 0f, ShuffleTable.OneZ, top + 0.0012f);
            float[] from = { ShuffleTable.OneZ, ShuffleTable.TwoZ, ShuffleTable.ThreeZ, end };
            for (int i = 0; i < 3; i++)
            {
                Strip(b, "Field" + (i + 1), Fields[i], -half, half, from[i], from[i + 1], top);
                Strip(b, "Cream", Cream, -half, half, from[i] - 0.012f, from[i] + 0.012f, top + 0.0024f);
                Number(b, i + 1, 0.5f * (from[i] + from[i + 1]));
            }
            // Past here or it is taken off; before it the diamonds a hand points along
            Strip(b, "Red", Red, -half, half, ShuffleTable.ShortZ - 0.022f, ShuffleTable.ShortZ + 0.022f, top + 0.0024f);
            for (int i = 0; i < 4; i++) Diamond(b, 0f, 1.1f + i * 0.95f, top + 0.0030f);
            // A stripe right at the edge: a puck that hangs over it counts four
            Strip(b, "Gold", Gold, -half, half, end - 0.030f, end, top + 0.0024f);

            // Its body, the gutters and the rails
            b.Paint("Walnut", Walnut, Walnut.Scaled(0.10f), 0.35f);
            Block(b, -half, half, gutter - 0.16f, top - 0.001f, 0f, end);
            Block(b, -outer, outer, gutter - 0.17f, gutter - 0.01f, -0.03f, end + 0.26f);
            for (int s = -1; s <= 1; s += 2)
            {
                Strip(b, "Felt", Felt, s < 0 ? -outer : half, s < 0 ? -half : outer, 0f, end, gutter);
                b.Paint("Dark", Dark, Dark.Scaled(0.10f), 0.4f);
                float a = s < 0 ? -outer : outer - rail;
                Block(b, a, a + rail, gutter - 0.17f, top + 0.030f, -0.03f, end + 0.26f);
                b.Paint("Brass", Brass, Brass.Scaled(0.12f), 0.6f);
                for (int i = 0; i < 5; i++) b.Push().Translate(s * (outer - rail * 0.5f), top + 0.031f, 0.3f + i * 2.2f).Box(rail * 0.62f, 0.006f, 0.05f).Pop();
            }
            // The near end, and the tray behind the far one
            b.Paint("Dark", Dark);
            Block(b, -outer, outer, gutter - 0.17f, top - 0.004f, -0.034f, 0f);
            Block(b, -outer, outer, gutter - 0.17f, top - 0.02f, end + 0.235f, end + 0.265f);
            Strip(b, "Felt", Felt, -outer + rail, outer - rail, end, end + 0.235f, top - ShuffleLook.TrayDeep);

            // Turned legs, two and two
            for (int i = 0; i < 4; i++)
            {
                float z = 0.45f + i * 2.72f;
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Paint("Walnut", Walnut);
                    b.Tube(new Vec3(s * 0.36f, -0.12f, z), new Vec3(s * 0.36f, 0.30f, z), 0.045f, 0.075f, 7, false, false);
                    b.Tube(new Vec3(s * 0.36f, 0.30f, z), new Vec3(s * 0.36f, gutter - 0.16f, z), 0.075f, 0.060f, 7, false, false);
                    b.Paint("Brass", Brass);
                    b.Tube(new Vec3(s * 0.36f, 0.285f, z), new Vec3(s * 0.36f, 0.315f, z), 0.082f, 0.082f, 7, false, false);
                }
                b.Paint("Walnut", Walnut);
                Block(b, -0.36f, 0.36f, 0.27f, 0.33f, z - 0.025f, z + 0.025f);
            }
            return b.Build();
        }

        private static void Strip(ModelBuilder b, string name, ArtColor colour, float x0, float x1, float z0, float z1, float y)
        {
            b.Paint(name, colour, colour.Scaled(0.13f), 0.6f);
            Vec3 a = new Vec3(x0, y, z0), c = new Vec3(x1, y, z0), d = new Vec3(x1, y, z1), e = new Vec3(x0, y, z1);
            b.Triangle(a, e, d, Vec3.Up);
            b.Triangle(a, d, c, Vec3.Up);
        }

        private static void Block(ModelBuilder b, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            b.Push().Translate(0.5f * (x0 + x1), 0.5f * (y0 + y1), 0.5f * (z0 + z1)).Box(x1 - x0, y1 - y0, z1 - z0).Pop();
        }

        private static void Diamond(ModelBuilder b, float x, float z, float y)
        {
            b.Paint("Dark", Dark, Dark.Scaled(0.10f), 0.4f);
            Vec3 l = new Vec3(x - 0.030f, y, z), r = new Vec3(x + 0.030f, y, z);
            b.Triangle(l, new Vec3(x, y, z + 0.11f), r, Vec3.Up);
            b.Triangle(l, r, new Vec3(x, y, z - 0.11f), Vec3.Up);
        }

        // Three columns, five rows from the top; without the slanting strokes of the signs' letters, which come apart lying down
        private static readonly string[] Figures = { "010110010010111", "111001111100111", "111001111001111" };

        // A big figure lying on the wood, to be read from the near end: drawn out, as it is seen from low down
        private static void Number(ModelBuilder b, int number, float z)
        {
            const float cell = 0.058f, deep = cell * 2.1f, y = ShuffleTable.Height + 0.0026f;
            string figure = Figures[number - 1];
            b.Paint("Cream", Cream, Cream.Scaled(0.16f), 0.5f);
            for (int row = 0; row < 5; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    if (figure[row * 3 + column] != '1') continue;
                    float x = (column - 1.5f) * cell, at = z + (1.5f - row) * deep;
                    Vec3 a = new Vec3(x, y, at), c = new Vec3(x + cell, y, at), d = new Vec3(x + cell, y, at + deep), e = new Vec3(x, y, at + deep);
                    b.Triangle(a, e, d, Vec3.Up);
                    b.Triangle(a, d, c, Vec3.Up);
                }
            }
        }

        /// <summary>A puck, its underside at the origin: a steel weight with a coloured cap.</summary>
        public static ArtModel Puck(bool gold)
        {
            ArtColor colour = gold ? Gold : Red, steel = new ArtColor(0.74f, 0.78f, 0.84f);
            const float r = ShuffleTable.PuckRadius, h = ShuffleTable.PuckHeight;
            const int sides = 16;
            var b = new ModelBuilder(gold ? "PuckGold" : "PuckRed");
            b.Paint("Steel", steel, steel.Scaled(0.14f), 0.7f).Soft(40f);
            b.Tube(new Vec3(0f, 0.002f, 0f), new Vec3(0f, h * 0.34f, 0f), r * 0.90f, r, sides, false, false);
            b.Tube(new Vec3(0f, h * 0.34f, 0f), new Vec3(0f, h * 0.62f, 0f), r, r * 0.95f, sides, false, false);
            b.Paint("Cap", colour, colour.Scaled(0.24f), 0.5f);
            b.Tube(new Vec3(0f, h * 0.58f, 0f), new Vec3(0f, h * 0.88f, 0f), r * 0.93f, r * 0.88f, sides, false, false);
            b.Tube(new Vec3(0f, h * 0.88f, 0f), new Vec3(0f, h, 0f), r * 0.88f, r * 0.74f, sides, false, true);
            // A star of one's own on it: it is seen to turn
            b.Paint("Star", gold ? Dark : Cream, (gold ? Dark : Cream).Scaled(0.14f), 0.4f);
            const float y = h + 0.0012f;
            for (int i = 0; i < 5; i++)
            {
                float a = 2f * MathF.PI * i / 5f;
                Vec3 tip = new Vec3(MathF.Sin(a) * r * 0.60f, y, MathF.Cos(a) * r * 0.60f);
                Vec3 left = new Vec3(MathF.Sin(a - 0.63f) * r * 0.25f, y, MathF.Cos(a - 0.63f) * r * 0.25f), right = new Vec3(MathF.Sin(a + 0.63f) * r * 0.25f, y, MathF.Cos(a + 0.63f) * r * 0.25f);
                b.Triangle(left, tip, right, Vec3.Up);
                b.Triangle(left, right, new Vec3(0f, y, 0f), Vec3.Up);
            }
            return b.Build();
        }

        /// <summary>One dot of the way: an arrowhead flat on the wood, pointing along z.</summary>
        public static ArtModel WayDot()
        {
            var b = new ModelBuilder("ShuffleWay");
            b.Paint("Way", new ArtColor(1f, 1f, 1f), new ArtColor(0.55f, 0.55f, 0.55f), 0.1f);
            const float y = ShuffleTable.Height + 0.006f;
            Vec3 tip = new Vec3(0f, y, 0.085f), notch = new Vec3(0f, y, -0.01f);
            for (int s = -1; s <= 1; s += 2) b.Triangle(tip, notch, new Vec3(s * 0.030f, y, -0.050f), Vec3.Up);
            return b.Build();
        }
    }
}
