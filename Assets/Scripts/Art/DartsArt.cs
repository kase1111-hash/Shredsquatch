using System;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The darts on the lodge's wall: a cupboard with its doors open and the board in it, a lamp over it, the mat to
    /// throw from, the darts, the hand that holds one and the ring that shows where it points. Space: DartsGame's (the
    /// line on the floor at the origin, x to the right, z to the board). The rings are DartsBoard's own, so what is
    /// drawn is what counts.
    /// </summary>
    public static class DartsArt
    {
        /// <summary>The player's gold and the regular's red, as in every game against somebody.</summary>
        public static readonly ArtColor Gold = CurlingArt.Gold, Red = CurlingArt.Red;

        private static readonly ArtColor Wood = new ArtColor(0.43f, 0.26f, 0.14f);
        private static readonly ArtColor Bull = new ArtColor(0.86f, 0.10f, 0.10f);
        private static readonly ArtColor Green = new ArtColor(0.06f, 0.42f, 0.24f);
        private static readonly ArtColor Cream = new ArtColor(0.96f, 0.90f, 0.74f);
        private static readonly ArtColor Coal = new ArtColor(0.10f, 0.10f, 0.12f);
        private static readonly ArtColor Wire = new ArtColor(0.78f, 0.80f, 0.84f);
        private static readonly ArtColor Slate = new ArtColor(0.09f, 0.16f, 0.15f);
        private static readonly ArtColor Glow = new ArtColor(1.00f, 0.90f, 0.66f);
        private static readonly ArtColor Brass = new ArtColor(0.86f, 0.62f, 0.20f);
        private static readonly ArtColor Glove = new ArtColor(0.16f, 0.36f, 0.72f);

        /// <summary>The colour of each ring from the middle out: neighbours differ in brightness, not in hue alone.</summary>
        private static readonly string[] RingParts = { "Bull", "Green", "Cream", "Coal", "Bull" };

        private const int Sides = 40;

        /// <summary>What lies on the board is this far before it, in steps.</summary>
        private const float Lift = 0.0016f;

        /// <summary>The cupboard, half as wide and as high as this inside, and how deep its frame is (m).</summary>
        private const float Inside = 0.285f, Frame = 0.035f, Deep = 0.10f;

        private const float Wall = DartsBoard.Distance;

        /// <summary>The board in its open cupboard on the wall, with its lamp and its name over it.</summary>
        public static ArtModel Board(string word)
        {
            var b = new ModelBuilder("DartsBoard");
            const float back = 0.02f, y = DartsBoard.MiddleY;

            b.Paint("Wood", Wood, new ArtColor(0.05f, 0.028f, 0.012f), 0.25f).Texture(ArtTexture.Wood);
            b.Push().Translate(0f, y, Wall - back * 0.5f).Box(2f * Inside, 2f * Inside, back).Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * (Inside + Frame * 0.5f), y, Wall - Deep * 0.5f).Box(Frame, 2f * (Inside + Frame), Deep).Pop();
                b.Push().Translate(0f, y + s * (Inside + Frame * 0.5f), Wall - Deep * 0.5f).Box(2f * Inside, Frame, Deep).Pop();

                // A door each side, open: half a cupboard wide, slate on its inside
                b.Push().Translate(s * (Inside + Frame), y, Wall - Deep).RotateY(s * 16f).Translate(s * 0.155f, 0f, 0f);
                b.Paint("Wood", Wood).Box(0.31f, 2f * (Inside + Frame), 0.022f);
                b.Paint("Slate", Slate, Slate.Scaled(0.4f), 0.15f);
                b.Push().Translate(0f, 0f, -0.013f).Box(0.25f, 2f * Inside - 0.02f, 0.006f).Pop();
                b.Paint("Cream", Cream, Cream.Scaled(0.40f), 0.1f);
                Chalk(b, s);
                b.Pop();
                b.Paint("Wood", Wood);
            }
            // The plank with the name, and the arm the lamp hangs from
            const float plankY = y + Inside + Frame + 0.14f;
            b.Push().Translate(0f, plankY, Wall - 0.03f).Box(PropArt.TextWidth(word, 0.034f) + 0.16f, 0.23f, 0.03f).Pop();
            b.Paint("Gold", Gold, Gold.Scaled(0.5f), 0.3f);
            b.Push().Translate(0f, plankY, 0f);
            PropArt.BlockText(b, word, 0.034f, Wall - 0.049f);
            b.Pop();

            Lamp(b, plankY + 0.16f);
            Face(b, y);
            return b.Build();
        }

        // Old scores, and how somebody is doing
        private static void Chalk(ModelBuilder b, int side)
        {
            const float z = -0.0175f;
            b.Push().Translate(0f, 0.20f, 0f);
            PropArt.BlockText(b, side < 0 ? "GUEST" : "HOME", 0.0115f, z);
            b.Pop();
            Bar(b, -0.09f, 0.155f, 0.09f, 0.160f, z);
            for (int row = 0; row < 3; row++)
            {
                float y = 0.10f - 0.095f * row;
                int marks = side < 0 ? 4 - row : 2 + row;
                for (int i = 0; i < marks; i++) Bar(b, -0.075f + 0.032f * i, y - 0.028f, -0.069f + 0.032f * i, y + 0.028f, z);
            }
        }

        private static void Bar(ModelBuilder b, float x0, float y0, float x1, float y1, float z)
        {
            var toward = new Vec3(0f, 0f, -1f);
            b.Triangle(new Vec3(x0, y0, z), new Vec3(x1, y0, z), new Vec3(x1, y1, z), toward);
            b.Triangle(new Vec3(x0, y0, z), new Vec3(x1, y1, z), new Vec3(x0, y1, z), toward);
        }

        private static void Lamp(ModelBuilder b, float y)
        {
            const float outZ = Wall - 0.42f;
            b.Paint("Coal", Coal, Coal.Scaled(0.35f), 0.2f);
            b.Tube(new Vec3(0f, y, Wall), new Vec3(0f, y + 0.12f, Wall - 0.20f), 0.012f, 0.012f, 5, false, false);
            b.Tube(new Vec3(0f, y + 0.12f, Wall - 0.20f), new Vec3(0f, y + 0.10f, outZ), 0.012f, 0.012f, 5, false, false);
            b.Paint("Green", Green, Green.Scaled(0.42f), 0.35f).Soft(35f);
            b.Tube(new Vec3(0f, y + 0.11f, outZ), new Vec3(0f, y - 0.01f, outZ + 0.03f), 0.035f, 0.15f, 12, true, false);
            b.Paint("Glow", Glow, new ArtColor(1f, 0.76f, 0.42f), 0.1f);
            // Its light, seen from under it: the shade is hollow
            b.Tube(new Vec3(0f, y + 0.10f, outZ), new Vec3(0f, y - 0.004f, outZ + 0.03f), 0.03f, 0.142f, 12, false, true);
        }

        // The board itself: a drum with its rings, the wires between them and what each is worth
        private static void Face(ModelBuilder b, float y)
        {
            const float z = DartsBoard.FaceZ;
            b.Push().Translate(0f, y, 0f);
            Colour(b, "Coal");
            b.Tube(new Vec3(0f, 0f, Wall - 0.02f), new Vec3(0f, 0f, z), DartsBoard.Radius, DartsBoard.Radius, Sides, false, false);
            Ring(b, DartsBoard.Radius, DartsBoard.ReachOf(DartsBoard.Rings - 1), z);
            for (int i = DartsBoard.Rings - 1; i >= 0; i--)
            {
                Colour(b, RingParts[i]);
                Ring(b, DartsBoard.ReachOf(i), i > 0 ? DartsBoard.ReachOf(i - 1) : 0f, z);
            }

            b.Paint("Wire", Wire, Wire.Scaled(0.30f), 0.5f, 0.2f);
            for (int i = 0; i < DartsBoard.Rings; i++) Ring(b, DartsBoard.ReachOf(i) + 0.0013f, DartsBoard.ReachOf(i) - 0.0013f, z - Lift);
            // The spokes of a real one, from the green out
            for (int i = 0; i < 20; i++)
            {
                float a = 2f * MathF.PI * (i + 0.5f) / 20f;
                b.Push().Translate(0f, 0f, z - Lift).RotateZ(-a * 180f / MathF.PI);
                Bar(b, -0.0008f, DartsBoard.ReachOf(1), 0.0008f, DartsBoard.ReachOf(DartsBoard.Rings - 1), 0f);
                b.Pop();
            }

            // A number at the top and the bottom of each ring, dark on light and light on dark
            for (int i = 0; i < DartsBoard.Rings; i++)
            {
                float outer = DartsBoard.ReachOf(i), inner = i > 0 ? DartsBoard.ReachOf(i - 1) : 0f, middle = i > 0 ? 0.5f * (outer + inner) : 0f;
                float cell = i == 0 ? 0.0046f : i == 1 ? 0.0052f : 0.0064f;
                Colour(b, RingParts[i] == "Cream" ? "Coal" : "Cream");
                string worth = Worth(DartsBoard.PointsOf(i));
                int places = i == 0 ? 1 : 2;
                for (int k = 0; k < places; k++)
                {
                    float a = MathF.PI * k;
                    b.Push().Translate(MathF.Sin(a) * middle, MathF.Cos(a) * middle, 0f);
                    PropArt.BlockText(b, worth, cell, z - 2f * Lift);
                    b.Pop();
                }
            }
            b.Pop();
        }

        private static string Worth(int points) => points.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // The board shines a little by itself: it hangs under a lamp, and the lamp is no light
        private static void Colour(ModelBuilder b, string part)
        {
            switch (part)
            {
                case "Bull": b.Paint(part, Bull, Bull.Scaled(0.42f), 0.1f); break;
                case "Green": b.Paint(part, Green, Green.Scaled(0.42f), 0.35f); break;
                case "Cream": b.Paint(part, Cream, Cream.Scaled(0.40f), 0.1f); break;
                default: b.Paint(part, Coal, Coal.Scaled(0.35f), 0.2f); break;
            }
        }

        private static void Ring(ModelBuilder b, float outer, float inner, float z)
        {
            var toward = new Vec3(0f, 0f, -1f);
            for (int i = 0; i < Sides; i++)
            {
                float a = 2f * MathF.PI * i / Sides, c = 2f * MathF.PI * (i + 1) / Sides;
                Vec3 u = new Vec3(MathF.Sin(a), MathF.Cos(a), 0f), v = new Vec3(MathF.Sin(c), MathF.Cos(c), 0f), at = new Vec3(0f, 0f, z);
                b.Triangle(at + u * inner, at + u * outer, at + v * outer, toward);
                if (inner > 0f) b.Triangle(at + u * inner, at + v * outer, at + v * inner, toward);
            }
        }

        /// <summary>
        /// What lies on the floor: a dark runner from the line to the wall, and the brass line to stand behind. Under y 0 a
        /// little, so that no floor shows through where it is not quite even.
        /// </summary>
        public static ArtModel Runner()
        {
            var b = new ModelBuilder("DartsRunner");
            b.Paint("Runner", new ArtColor(0.50f, 0.11f, 0.12f), 0.1f);
            b.Push().Translate(0f, 0.045f, 0.5f * (Wall - 0.75f)).Box(0.86f, 0.05f, Wall + 0.55f).Pop();
            b.Paint("Brass", Brass, Brass.Scaled(0.12f), 0.6f, 0.3f);
            b.Push().Translate(0f, 0.052f, 0f).Box(0.86f, 0.05f, 0.05f).Pop();
            for (int s = -1; s <= 1; s += 2) b.Push().Translate(s * 0.40f, 0.05f, 0.5f * (Wall - 0.75f)).Box(0.022f, 0.05f, Wall + 0.55f).Pop();
            return b.Build();
        }

        /// <summary>From the point of a dart to its tail (m): a little bigger than a real one.</summary>
        public const float DartLength = 0.185f;

        /// <summary>A dart along +z, its point at the origin: steel, and flights in its side's colour.</summary>
        public static ArtModel Dart(bool gold)
        {
            ArtColor colour = gold ? Gold : Red;
            var b = new ModelBuilder(gold ? "DartGold" : "DartRed");
            b.Paint("Steel", Wire, Wire.Scaled(0.12f), 0.7f, 0.3f);
            b.Tube(new Vec3(0f, 0f, 0f), new Vec3(0f, 0f, -0.038f), 0.0006f, 0.0022f, 5, false, false);
            b.Tube(new Vec3(0f, 0f, -0.038f), new Vec3(0f, 0f, -0.046f), 0.0022f, 0.0062f, 7, false, false);
            b.Tube(new Vec3(0f, 0f, -0.046f), new Vec3(0f, 0f, -0.092f), 0.0062f, 0.0052f, 7, false, true);

            b.Paint("Flight", colour, colour.Scaled(0.42f), 0.3f);
            b.Tube(new Vec3(0f, 0f, -0.092f), new Vec3(0f, 0f, -DartLength), 0.0030f, 0.0026f, 5, false, true);
            for (int i = 0; i < 4; i++)
            {
                b.Push().RotateZ(45f + 90f * i);
                // Swept back, and thick enough to be seen from right behind
                Vec3 a = new Vec3(0f, 0f, -0.128f), c = new Vec3(0f, 0.021f, -0.146f), d = new Vec3(0f, 0.021f, -0.180f), e = new Vec3(0f, 0f, -DartLength);
                var out1 = new Vec3(0.0011f, 0f, 0f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vec3 o = out1 * s, n = new Vec3(s, 0f, 0f);
                    b.Triangle(a + o, c + o, d + o, n);
                    b.Triangle(a + o, d + o, e + o, n);
                }
                b.Triangle(c - out1, c + out1, d + out1, Vec3.Up);
                b.Triangle(c - out1, d + out1, d - out1, Vec3.Up);
                b.Triangle(d - out1, d + out1, e + out1, new Vec3(0f, 0f, -1f));
                b.Triangle(d - out1, e + out1, e - out1, new Vec3(0f, 0f, -1f));
                b.Pop();
            }
            return b.Build();
        }

        /// <summary>
        /// The player's own hand, holding a dart by its barrel (the dart's point is at the origin of that dart, so
        /// the fingers close round z -0.07): a mitten with a thumb, and the cuff of a sleeve that comes up from below.
        /// </summary>
        public static ArtModel Hand()
        {
            var b = new ModelBuilder("DartsHand");
            b.Paint("Glove", Glove, Glove.Scaled(0.25f), 0.2f).Soft(50f);
            // Two fingers over the barrel, the thumb under it, the others curled behind
            b.Tube(new Vec3(0.012f, 0.010f, -0.058f), new Vec3(0.036f, 0.004f, -0.100f), 0.0085f, 0.012f, 8);
            b.Tube(new Vec3(0.012f, 0.004f, -0.074f), new Vec3(0.038f, -0.008f, -0.112f), 0.0085f, 0.012f, 8);
            b.Tube(new Vec3(-0.008f, -0.010f, -0.066f), new Vec3(0.020f, -0.030f, -0.112f), 0.0088f, 0.013f, 8);
            b.Push().Translate(0.036f, -0.026f, -0.130f).RotateX(-35f).Scale(0.030f, 0.040f, 0.036f).Ball(1f, 1).Pop();
            b.Push().Translate(0.030f, -0.044f, -0.104f).Scale(0.022f, 0.020f, 0.022f).Ball(1f, 1).Pop();
            b.Tube(new Vec3(0.040f, -0.046f, -0.146f), new Vec3(0.050f, -0.088f, -0.180f), 0.027f, 0.030f, 10, false, false);

            b.Paint("Cuff", Gold, Gold.Scaled(0.25f), 0.2f);
            b.Tube(new Vec3(0.047f, -0.078f, -0.172f), new Vec3(0.054f, -0.102f, -0.190f), 0.035f, 0.036f, 10);
            b.Paint("Glove", Glove);
            b.Tube(new Vec3(0.052f, -0.098f, -0.187f), new Vec3(0.085f, -0.260f, -0.300f), 0.033f, 0.050f, 10, false, false);
            return b.Build();
        }

        /// <summary>Where the dart points: a bright ring round a dot, a unit across the ring, facing the thrower.</summary>
        public static ArtModel Aim()
        {
            var b = new ModelBuilder("DartsAim");
            var white = new ArtColor(1f, 1f, 1f);
            b.Paint("Ink", new ArtColor(0.05f, 0.05f, 0.08f), 0.1f);
            Hoop(b, 1.10f, 0.74f, 0f);
            b.Paint("Ring", white, white.Scaled(0.85f), 0.1f);
            Hoop(b, 1.02f, 0.82f, -0.06f);
            return b.Build();
        }

        /// <summary>...and the dot itself, the exact place: it does not grow and shrink with the ring.</summary>
        public static ArtModel AimDot()
        {
            var b = new ModelBuilder("DartsAimDot");
            var white = new ArtColor(1f, 1f, 1f);
            b.Paint("Ink", new ArtColor(0.05f, 0.05f, 0.08f), 0.1f);
            Hoop(b, 1.45f, 0f, 0f);
            b.Paint("Ring", white, white.Scaled(0.85f), 0.1f);
            Hoop(b, 0.95f, 0f, -0.06f);
            return b.Build();
        }

        private static void Hoop(ModelBuilder b, float outer, float inner, float z)
        {
            var toward = new Vec3(0f, 0f, -1f);
            const int sides = 24;
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * MathF.PI * i / sides, c = 2f * MathF.PI * (i + 1) / sides;
                Vec3 u = new Vec3(MathF.Sin(a), MathF.Cos(a), 0f), v = new Vec3(MathF.Sin(c), MathF.Cos(c), 0f), at = new Vec3(0f, 0f, z);
                b.Triangle(at + u * inner, at + u * outer, at + v * outer, toward);
                if (inner > 0f) b.Triangle(at + u * inner, at + v * outer, at + v * inner, toward);
            }
        }
    }
}
