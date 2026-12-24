using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What the Sasquatch rides on and wears when it rides for the joy of it: a board of its own, split
    /// from a log and painted by hand (a big hand), goggles, a knitted hat far too small for it, a grin
    /// and a scarf. In metres; the head's things from the middle of the head, +Z the way it faces.
    /// </summary>
    public static class SasquatchFilmArt
    {
        // As SasquatchBoardPose has it (which is not free of the engine, so a test holds the two together)
        public const float HalfLength = 1.4f, HalfWidth = 0.3f, HalfThickness = 0.035f;

        /// <summary>One piece of the scarf's tail, from its top down.</summary>
        public const float TailLength = 0.34f;

        private const float KickStart = 0.98f, KickHeight = 0.17f, Paint = 0.004f;

        private static readonly ArtColor Wood = new ArtColor(0.86f, 0.62f, 0.36f), EndWood = new ArtColor(0.93f, 0.76f, 0.5f);
        private static readonly ArtColor Bark = new ArtColor(0.36f, 0.23f, 0.14f);
        private static readonly ArtColor Orange = new ArtColor(0.98f, 0.42f, 0.09f), Teal = new ArtColor(0.05f, 0.62f, 0.62f);
        private static readonly ArtColor Yellow = new ArtColor(1f, 0.8f, 0.12f), Cream = new ArtColor(0.97f, 0.93f, 0.84f);
        private static readonly ArtColor Ink = new ArtColor(0.12f, 0.09f, 0.1f), Red = new ArtColor(0.86f, 0.12f, 0.13f);
        private static readonly ArtColor Rope = new ArtColor(0.8f, 0.68f, 0.44f), Leaf = new ArtColor(0.16f, 0.45f, 0.2f);

        /// <summary>Half the plank's width z metres ahead of its middle: hewn, so its sides are not quite straight.</summary>
        public static float WidthAt(float z)
        {
            float t = MathF.Abs(z) / HalfLength;
            if (t >= 1f) return 0f;
            float end = MathF.Pow(1f - MathF.Pow(t, 5f), 1f / 2.4f);
            return HalfWidth * end * (0.94f + 0.035f * MathF.Sin(z * 5.1f + 0.6f) + 0.025f * MathF.Sin(z * 11.3f));
        }

        /// <summary>How far the plank has bent up there.</summary>
        public static float Kick(float z)
        {
            float t = (MathF.Abs(z) - KickStart) / (HalfLength - KickStart);
            return t <= 0f ? 0f : KickHeight * t * t;
        }

        /// <summary>
        /// The board: a split log with the bark still on its edges. A big footprint and stripes on top, rope
        /// to put the feet under, a sprig on the nose, and a laughing face on its base for whoever is below.
        /// </summary>
        public static ArtModel Board()
        {
            var b = new ModelBuilder("SasquatchFilmBoard");
            const int rows = 30;

            b.Paint("Wood", Wood, 0.2f).Texture(ArtTexture.Wood).Grain(0f, 0f, 1f);
            for (int i = 0; i < rows; i++) Slab(b, i, rows, true);
            b.Paint("Base", EndWood, 0.35f).Texture(ArtTexture.Wood).Grain(0f, 0f, 1f);
            for (int i = 0; i < rows; i++) Slab(b, i, rows, false);
            b.Paint("Bark", Bark, 0.05f);
            for (int i = 0; i < rows; i++)
            {
                float z0 = Row(i, rows), z1 = Row(i + 1, rows);
                for (int side = -1; side <= 1; side += 2) Rind(b, z0, z1, side);
            }

            // The print: a foot as it would leave in the snow, in orange
            b.Paint("Print", Orange, 0.25f);
            Blot(b, 0f, -0.06f, 0.15f, 0.2f, true);
            Blot(b, 0f, 0.13f, 0.175f, 0.13f, true);
            for (int i = 0; i < 4; i++) Blot(b, -0.145f + 0.095f * i, 0.315f - 0.014f * i * i * 0.6f, 0.04f - 0.003f * i, 0.055f, true);

            // Stripes over the ends, of two colours
            b.Paint("StripeA", Teal, 0.25f);
            Stripe(b, 0.86f, 0.98f);
            Stripe(b, -0.98f, -0.86f);
            b.Paint("StripeB", Yellow, 0.25f);
            Stripe(b, 1.03f, 1.11f);
            Stripe(b, -1.11f, -1.03f);

            // Rope over each foot, twice
            b.Paint("Rope", Rope, 0.05f);
            for (int foot = -1; foot <= 1; foot += 2)
                for (int turn = -1; turn <= 1; turn += 2) Loop(b, foot * 0.52f + turn * 0.075f);

            // A sprig and a bell where another board has a sticker
            b.Paint("Sprig", Leaf, 0.05f);
            for (int i = -1; i <= 1; i++)
                b.Push().Translate(0.05f * i, HalfThickness + Kick(1.2f) - 0.01f, 1.17f).RotateZ(-28f * i).RotateX(-24f).Cone(0.045f, 0f, 0.2f, 5).Pop();
            b.Paint("Berry", Red, 0.5f);
            b.Push().Translate(0.045f, HalfThickness + Kick(1.2f) + 0.02f, 1.2f).Ball(0.03f, 1).Pop();
            b.Push().Translate(-0.05f, HalfThickness + Kick(1.2f) + 0.018f, 1.18f).Ball(0.028f, 1).Pop();

            // The face underneath, along the board
            b.Paint("Smile", Yellow, 0.3f);
            Blot(b, 0f, 0f, 0.245f, 0.36f, false);
            b.Paint("SmileInk", Ink, 0.3f);
            Blot(b, -0.085f, 0.12f, 0.03f, 0.06f, false, 2f);
            Blot(b, 0.085f, 0.12f, 0.03f, 0.06f, false, 2f);
            Mouth(b);
            return b.Build();
        }

        private static float Row(int i, int rows) => -HalfLength * MathF.Cos(MathF.PI * i / rows);

        private static void Slab(ModelBuilder b, int i, int rows, bool top)
        {
            float z0 = Row(i, rows), z1 = Row(i + 1, rows), w0 = WidthAt(z0), w1 = WidthAt(z1);
            float y0 = Kick(z0) + (top ? HalfThickness : -HalfThickness), y1 = Kick(z1) + (top ? HalfThickness : -HalfThickness);
            Four(b, new Vec3(-w0, y0, z0), new Vec3(w0, y0, z0), new Vec3(w1, y1, z1), new Vec3(-w1, y1, z1), new Vec3(0f, top ? 1f : -1f, 0f));
        }

        // The bark bulges out between the two faces
        private static void Rind(ModelBuilder b, float z0, float z1, int side)
        {
            float w0 = WidthAt(z0) * side, w1 = WidthAt(z1) * side, k0 = Kick(z0), k1 = Kick(z1), out0 = 0.022f * side, out1 = 0.022f * side;
            var outward = new Vec3(side, 0f, 0f);
            Vec3 t0 = new Vec3(w0, k0 + HalfThickness, z0), t1 = new Vec3(w1, k1 + HalfThickness, z1);
            Vec3 m0 = new Vec3(w0 + out0, k0, z0), m1 = new Vec3(w1 + out1, k1, z1);
            Vec3 u0 = new Vec3(w0, k0 - HalfThickness, z0), u1 = new Vec3(w1, k1 - HalfThickness, z1);
            Four(b, m0, m1, t1, t0, outward + new Vec3(0f, 0.4f, 0f));
            Four(b, u0, u1, m1, m0, outward + new Vec3(0f, -0.4f, 0f));
        }

        private static void Four(ModelBuilder b, Vec3 p, Vec3 q, Vec3 r, Vec3 s, Vec3 outward)
        {
            b.Triangle(p, q, r, outward);
            b.Triangle(p, r, s, outward);
        }

        /// <summary>A daub of paint, an ellipse, on the top or the base.</summary>
        private static void Blot(ModelBuilder b, float x, float z, float across, float along, bool top, float over = 1f)
        {
            const int sides = 14;
            float y = (HalfThickness + Paint * over) * (top ? 1f : -1f);
            var up = new Vec3(0f, top ? 1f : -1f, 0f);
            var middle = new Vec3(x, y, z);
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * MathF.PI * i / sides, c = 2f * MathF.PI * (i + 1) / sides;
                b.Triangle(middle, new Vec3(x + across * MathF.Cos(a), y, z + along * MathF.Sin(a)), new Vec3(x + across * MathF.Cos(c), y, z + along * MathF.Sin(c)), up);
            }
        }

        private static void Stripe(ModelBuilder b, float from, float to)
        {
            const int steps = 3;
            for (int i = 0; i < steps; i++)
            {
                float z0 = from + (to - from) * i / steps, z1 = from + (to - from) * (i + 1) / steps;
                float w0 = WidthAt(z0) - 0.004f, w1 = WidthAt(z1) - 0.004f, y0 = Kick(z0) + HalfThickness + Paint, y1 = Kick(z1) + HalfThickness + Paint;
                Four(b, new Vec3(-w0, y0, z0), new Vec3(w0, y0, z0), new Vec3(w1, y1, z1), new Vec3(-w1, y1, z1), Vec3.Up);
            }
        }

        private static void Loop(ModelBuilder b, float z)
        {
            const int steps = 7;
            Vec3 last = default;
            for (int i = 0; i <= steps; i++)
            {
                // The sine of a float's pi is a hair under nothing, and a power of that is not a number
                float a = MathF.PI * i / steps, up = MathF.Max(0f, MathF.Sin(a));
                var at = new Vec3(-(WidthAt(z) + 0.01f) * MathF.Cos(a), 0.215f * MathF.Pow(up, 0.7f), z + 0.02f * MathF.Sin(2f * a));
                if (i > 0) b.Tube(last, at, 0.022f, 0.022f, 5);
                last = at;
            }
        }

        private static void Mouth(ModelBuilder b)
        {
            const int steps = 10;
            float y = -HalfThickness - 2f * Paint;
            for (int i = 0; i < steps; i++)
            {
                float t0 = -1f + 2f * i / steps, t1 = -1f + 2f * (i + 1) / steps;
                Vec3 High(float t) => new Vec3(0.15f * t, y, -0.02f - 0.05f * (1f - t * t));
                Vec3 Low(float t) => new Vec3(0.15f * t, y, -0.02f - 0.19f * (1f - t * t));
                Four(b, Low(t0), Low(t1), High(t1), High(t0), new Vec3(0f, -1f, 0f));
            }
        }

        /// <summary>
        /// The head's: big round goggles over that scowl, a grin from cheek to cheek, and the hat.
        /// </summary>
        public static ArtModel Head()
        {
            var b = new ModelBuilder("SasquatchFilmHead");

            // The strap goes right round
            b.Paint("Strap", Teal, 0.1f);
            const int sides = 16;
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * MathF.PI * i / sides, c = 2f * MathF.PI * (i + 1) / sides;
                Vec3 At(float angle, float y, float r) => new Vec3((0.350f + r) * MathF.Sin(angle), y + 0.02f * MathF.Cos(angle), (0.366f + r) * MathF.Cos(angle));
                float mid = 0.5f * (a + c);
                var outward = new Vec3(MathF.Sin(mid), 0f, MathF.Cos(mid));
                Four(b, At(a, 0.03f, 0f), At(c, 0.03f, 0f), At(c, 0.12f, 0f), At(a, 0.12f, 0f), outward);
            }

            // Two round glasses side by side, tipped out a little to look down the hill
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.142f, 0.075f, 0.3f).RotateY(side * 14f).RotateX(90f);
                b.Paint("Rim", Cream, 0.3f).Cone(0.165f, 0.15f, 0.13f, 16);
                b.Paint("Glass", new ArtColor(1f, 0.52f, 0.05f), new ArtColor(0.16f, 0.06f, 0f), 0.9f).Push().Translate(0f, 0.115f, 0f).Cone(0.128f, 0.085f, 0.035f, 16).Pop();
                b.Paint("Glint", Cream, new ArtColor(0.35f, 0.33f, 0.28f), 0.9f)
                    .Push().Translate(-0.045f, 0.151f, -0.035f).RotateY(35f).Box(0.024f, 0.004f, 0.062f).Pop();
                b.Pop();
            }

            Grin(b);

            // The hat sits on the crest like an egg cup
            b.Push().Translate(0.03f, 0.27f, -0.06f).RotateX(-14f).RotateZ(-9f);
            b.Paint("HatBand", Cream, 0.05f).Texture(ArtTexture.Rib).Cone(0.262f, 0.255f, 0.09f, 14);
            b.Paint("Hat", Red, 0.05f).Texture(ArtTexture.Knit).Push().Translate(0f, 0.088f, 0f).Cone(0.246f, 0.215f, 0.09f, 14, false, false).Pop();
            b.Paint("HatStripe", Yellow, 0.05f).Texture(ArtTexture.Knit).Push().Translate(0f, 0.178f, 0f).Cone(0.215f, 0.155f, 0.07f, 14, false, false).Pop();
            b.Paint("Hat", Red, 0.05f).Texture(ArtTexture.Knit).Push().Translate(0f, 0.248f, 0f).Cone(0.155f, 0.03f, 0.06f, 14, false).Pop();
            b.Paint("Bobble", Cream, 0.02f).Push().Translate(0f, 0.36f, 0f).Ball(0.092f, 1, 0.14f, 9).Pop();
            b.Pop();
            return b.Build();
        }

        // Up at the corners, all teeth
        private static void Grin(ModelBuilder b)
        {
            const int steps = 16;
            Vec3 At(float t, float down, float proud)
            {
                float a = t * 1.02f;    // round the muzzle and up the cheeks
                float y = -0.165f + 0.135f * t * t - down * (1f - t * t);
                float x = 0.24f * MathF.Sin(a);
                return new Vec3(x, y, SasquatchBodyArt.MouthFront(x) + 0.010f + proud);
            }
            void Band(float from, float to, float proud, float share)
            {
                for (int i = 0; i < steps; i++)
                {
                    float t0 = share * (-1f + 2f * i / steps), t1 = share * (-1f + 2f * (i + 1) / steps);
                    Vec3 p = At(t0, to, proud), q = At(t1, to, proud), r = At(t1, from, proud), s = At(t0, from, proud);
                    Four(b, p, q, r, s, new Vec3(MathF.Sin(0.5f * (t0 + t1)), 0f, 1f));
                }
            }

            b.Paint("GrinLip", new ArtColor(0.24f, 0.13f, 0.11f), 0.2f);
            Band(-0.022f, 0.148f, 0f, 1f);
            b.Paint("GrinMouth", new ArtColor(0.32f, 0.03f, 0.05f), 0.3f);
            Band(0f, 0.128f, 0.004f, 0.95f);
            b.Paint("GrinTongue", new ArtColor(0.93f, 0.34f, 0.38f), 0.35f);
            Band(0.094f, 0.126f, 0.007f, 0.55f);
            b.Paint("GrinTeeth", Cream, 0.5f);
            Band(0f, 0.05f, 0.009f, 0.9f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 root = At(side * 0.52f, 0.045f, 0.008f);
                b.Push().Translate(root.X, root.Y, root.Z).RotateX(180f).Cone(0.02f, 0f, 0.055f, 5, false).Pop();
            }

            // Cheeks round with it
            b.Paint("Cheeks", new ArtColor(0.93f, 0.46f, 0.38f), 0.1f);
            for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * 0.226f, -0.050f, 0.252f).Scale(1f, 0.85f, 0.7f).Ball(0.062f, 1).Pop();
        }

        /// <summary>The scarf's turn round the neck, about the neck's own middle, +Y up it: striped, as thick as an arm.</summary>
        public static ArtModel Scarf()
        {
            var b = new ModelBuilder("SasquatchFilmScarf");
            const int sides = 12;
            for (int i = 0; i < sides; i++)
            {
                b.Paint(i % 2 == 0 ? "ScarfA" : "ScarfB", i % 2 == 0 ? Teal : Yellow, 0.05f).Texture(ArtTexture.Knit);
                Vec3 At(int k)
                {
                    float a = 2f * MathF.PI * k / sides;
                    return new Vec3(0.40f * MathF.Sin(a), 0.03f * MathF.Cos(a), 0.34f * MathF.Cos(a));
                }
                b.Tube(At(i), At(i + 1), 0.105f, 0.105f, 7);
            }
            b.Paint("ScarfA", Teal, 0.05f).Texture(ArtTexture.Knit).Push().Translate(0.32f, -0.02f, -0.24f).Ball(0.13f, 1, 0.1f, 4).Pop();
            return b.Build();
        }

        /// <summary>A piece of the scarf's tail, hanging from the origin down -Y: the last one has the fringe.</summary>
        public static ArtModel ScarfTail(bool last)
        {
            var b = new ModelBuilder(last ? "SasquatchFilmScarfEnd" : "SasquatchFilmScarfTail");
            float half = TailLength * 0.5f;
            b.Paint("ScarfB", Yellow, 0.05f).Texture(ArtTexture.Knit).Push().Translate(0f, -half * 0.5f, 0f).Box(0.23f, half + 0.02f, 0.05f).Pop();
            b.Paint("ScarfA", Teal, 0.05f).Texture(ArtTexture.Knit).Push().Translate(0f, -half * 1.5f, 0f).Box(0.225f, half + 0.02f, 0.046f).Pop();
            if (last)
            {
                b.Paint("Fringe", Cream, 0.05f);
                for (int i = 0; i < 5; i++) b.Push().Translate(-0.09f + 0.045f * i, -TailLength + 0.01f, 0f).RotateX(180f).Cone(0.02f, 0.012f, 0.11f, 4).Pop();
            }
            return b.Build();
        }
    }
}
