using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What says that there are games in the lodge's lobby: a rug that is seen from the doors, a target as big as
    /// a rider's board in its middle, and a sign that hangs over it from the beam across the lobby. Engine-free.
    /// </summary>
    public static class GameCornerArt
    {
        private static readonly ArtColor Night = new ArtColor(0.13f, 0.17f, 0.42f);
        private static readonly ArtColor Cream = new ArtColor(0.98f, 0.93f, 0.80f);
        private static readonly ArtColor Red = new ArtColor(0.84f, 0.14f, 0.14f);
        private static readonly ArtColor Gold = CurlingArt.Gold;
        private static readonly ArtColor Wood = new ArtColor(0.40f, 0.24f, 0.13f);
        private static readonly ArtColor Iron = new ArtColor(0.16f, 0.17f, 0.19f);
        private static readonly ArtColor Bulb = new ArtColor(1.00f, 0.92f, 0.70f);
        private static readonly ArtColor BulbLight = new ArtColor(1.00f, 0.76f, 0.42f);

        private const int Sides = 36;

        /// <summary>
        /// The rug: x across, z 0 to length down the hill, y 0 the snow under the floor. Each colour lies a little over the
        /// one under it.
        /// </summary>
        public static ArtModel Rug(float halfWidth, float length)
        {
            var b = new ModelBuilder("GameRug");
            b.Paint("Cream", Cream, Cream.Scaled(0.10f), 0.1f);
            b.Push().Translate(0f, 0.026f, 0.5f * length).Box(2f * halfWidth, 0.092f, length).Pop();
            // Fringes at both ends
            for (int i = 0; i < 21; i++)
            {
                float x = -halfWidth + 0.1f + (2f * halfWidth - 0.2f) * i / 20f;
                Flat(b, x - 0.04f, -0.22f, x + 0.04f, 0f, 0.064f);
                Flat(b, x - 0.04f, length, x + 0.04f, length + 0.22f, 0.064f);
            }

            b.Paint("Night", Night, Night.Scaled(0.12f), 0.1f);
            Flat(b, -halfWidth + 0.22f, 0.22f, halfWidth - 0.22f, length - 0.22f, 0.084f);
            b.Paint("Gold", Gold, Gold.Scaled(0.14f), 0.15f);
            Frame(b, halfWidth - 0.38f, 0.38f, length - 0.38f, 0.10f, 0.096f);

            // Diamonds above and below the target, the big one between two small
            float mid = 0.5f * length;
            for (int s = -1; s <= 1; s += 2)
            {
                float z = mid + s * 2.55f;
                Diamond(b, 0f, z, 0.62f, 0.62f, 0.096f);
                for (int k = -1; k <= 1; k += 2) Diamond(b, k * 1.12f, z + s * 0.12f, 0.36f, 0.36f, 0.096f);
            }
            b.Paint("Night", Night);
            for (int s = -1; s <= 1; s += 2) Diamond(b, 0f, mid + s * 2.55f, 0.28f, 0.28f, 0.108f);

            // The target
            Disc(b, "Cream", mid, 1.62f, 0.096f);
            Disc(b, "Red", mid, 1.48f, 0.108f);
            Disc(b, "Cream", mid, 1.08f, 0.120f);
            Disc(b, "Red", mid, 0.70f, 0.132f);
            Disc(b, "Gold", mid, 0.30f, 0.144f);
            return b.Build();
        }

        private static void Disc(ModelBuilder b, string part, float mid, float radius, float y)
        {
            switch (part)
            {
                case "Red": b.Paint(part, Red, Red.Scaled(0.14f), 0.1f); break;
                case "Gold": b.Paint(part, Gold); break;
                default: b.Paint(part, Cream); break;
            }
            var at = new Vec3(0f, y, mid);
            for (int i = 0; i < Sides; i++)
            {
                float a = 2f * MathF.PI * i / Sides, c = 2f * MathF.PI * (i + 1) / Sides;
                b.Triangle(at, at + new Vec3(MathF.Sin(a) * radius, 0f, MathF.Cos(a) * radius), at + new Vec3(MathF.Sin(c) * radius, 0f, MathF.Cos(c) * radius), Vec3.Up);
            }
        }

        private static void Diamond(ModelBuilder b, float x, float z, float halfX, float halfZ, float y)
        {
            Vec3 l = new Vec3(x - halfX, y, z), r = new Vec3(x + halfX, y, z);
            b.Triangle(l, new Vec3(x, y, z + halfZ), r, Vec3.Up);
            b.Triangle(l, r, new Vec3(x, y, z - halfZ), Vec3.Up);
        }

        private static void Frame(ModelBuilder b, float halfX, float z0, float z1, float wide, float y)
        {
            Flat(b, -halfX, z0, halfX, z0 + wide, y);
            Flat(b, -halfX, z1 - wide, halfX, z1, y);
            Flat(b, -halfX, z0 + wide, -halfX + wide, z1 - wide, y);
            Flat(b, halfX - wide, z0 + wide, halfX, z1 - wide, y);
        }

        private static void Flat(ModelBuilder b, float x0, float z0, float x1, float z1, float y)
        {
            Vec3 a = new Vec3(x0, y, z0), c = new Vec3(x1, y, z1);
            b.Triangle(a, new Vec3(x0, y, z1), c, Vec3.Up);
            b.Triangle(a, c, new Vec3(x1, y, z0), Vec3.Up);
        }

        /// <summary>How high the board of the sign is, without its bulbs (m).</summary>
        public const float SignHeight = 1.15f;

        private const float SignCell = 0.115f;

        /// <summary>
        /// The sign: a board with the word in big gold letters on both faces, bulbs along its top and its bottom, a target at each end, and
        /// two chains up to the beam, `chain` metres over the board's middle. Its middle is the origin.
        /// </summary>
        public static ArtModel Sign(string word, float chain)
        {
            var b = new ModelBuilder("GameSign");
            const float depth = 0.14f, half = 0.5f * SignHeight;
            float text = PropArt.TextWidth(word, SignCell), width = text + 2.1f;

            b.Paint("Wood", Wood, new ArtColor(0.05f, 0.028f, 0.012f), 0.2f).Texture(ArtTexture.Wood);
            b.Box(width, SignHeight, depth);
            b.Paint("Night", Night, Night.Scaled(0.35f), 0.2f);
            b.Box(width - 0.16f, SignHeight - 0.16f, depth + 0.03f);

            b.Paint("Iron", Iron, 0.4f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (0.5f * width - 0.55f);
                b.Tube(new Vec3(x, half, 0f), new Vec3(x, chain, 0f), 0.022f, 0.022f, 4, false, false);
                b.Push().Translate(x, half + 0.05f, 0f).Box(0.16f, 0.12f, 0.2f).Pop();
            }

            for (int face = 0; face < 2; face++)
            {
                b.Push().RotateY(180f * face);
                const float z = -0.5f * depth - 0.015f;
                b.Paint("Gold", Gold, Gold.Scaled(0.75f), 0.3f);
                PropArt.BlockText(b, word, SignCell, z - 0.012f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * (0.5f * width - 0.54f);
                    Round(b, "Cream", Cream, x, 0.36f, z - 0.010f);
                    Round(b, "Red", Red, x, 0.31f, z - 0.020f);
                    Round(b, "Cream", Cream, x, 0.20f, z - 0.030f);
                    Round(b, "Red", Red, x, 0.10f, z - 0.040f);
                }
                b.Pop();
            }

            // Bulbs along both edges: fourteen, for they are seen from far away and count for nothing near by
            b.Paint("Bulb", Bulb, BulbLight, 0.2f);
            for (int i = 0; i < 14; i++)
            {
                float x = -0.5f * width + 0.2f + (width - 0.4f) * i / 13f;
                for (int s = -1; s <= 1; s += 2) b.Push().Translate(x, s * (half + 0.045f), 0f).Box(0.10f, 0.10f, 0.10f).Pop();
            }
            return b.Build();
        }

        private static void Round(ModelBuilder b, string part, ArtColor colour, float x, float radius, float z)
        {
            const int sides = 20;
            b.Paint(part, colour, colour.Scaled(0.5f), 0.2f);
            var at = new Vec3(x, 0f, z);
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * MathF.PI * i / sides, c = 2f * MathF.PI * (i + 1) / sides;
                b.Triangle(at, at + new Vec3(MathF.Sin(a) * radius, MathF.Cos(a) * radius, 0f), at + new Vec3(MathF.Sin(c) * radius, MathF.Cos(c) * radius, 0f), new Vec3(0f, 0f, -1f));
            }
        }
    }
}
