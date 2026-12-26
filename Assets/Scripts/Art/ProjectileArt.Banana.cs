using System;

namespace Shredsquatch.Art
{
    // The banana, in the air and in the hand, and the splat it makes. One part each like the rest: its brown
    // ends are in a strip of texels the UVs run along (BananaShade), which the game lays on the part.
    public static partial class ProjectileArt
    {
        /// <summary>From end to end in the air: a good deal bigger than it need be, for it is seen from far off.</summary>
        public const float BananaLength = 0.32f;

        /// <summary>From end to end in the hand.</summary>
        public const float HeldBananaLength = 0.22f;

        public const string SkinPart = "Skin";

        /// <summary>Texels in the strip along it, from its blossom end to its stalk.</summary>
        public const int BananaShades = 32;

        private const int BananaSides = 5;
        private const float BananaBend = 48f;       // degrees either way of its middle
        private const float BananaGirth = 0.125f;   // its half thickness, share of its length

        private static readonly ArtColor BananaYellow = new ArtColor(1f, 0.80f, 0.13f);
        private static readonly ArtColor BananaGlow = new ArtColor(0.15f, 0.115f, 0.01f);
        private static readonly ArtColor BananaBrown = new ArtColor(0.34f, 0.20f, 0.07f);
        private static readonly ArtColor BananaGreen = new ArtColor(0.72f, 0.76f, 0.16f);
        private static readonly ArtColor BananaFlesh = new ArtColor(1f, 0.85f, 0.30f);

        // Where along it its rings are and how thick it is there: a snub end, a long belly, a thin stalk
        private static readonly float[] BananaAt = { 0f, 0.05f, 0.15f, 0.34f, 0.58f, 0.76f, 0.86f, 1f };
        private static readonly float[] BananaThick = { 0.30f, 0.50f, 0.84f, 1f, 0.98f, 0.76f, 0.36f, 0.32f };

        /// <summary>The banana as it flies: its length along Z, bent toward +X, its middle on the origin.</summary>
        public static ArtModel Banana()
        {
            var b = new ModelBuilder("Crescent");
            b.Paint(SkinPart, BananaYellow, BananaGlow, 0.35f);
            Bend(b, BananaLength);
            return b.Build();
        }

        /// <summary>The same in the throwing hand (RiderSocket.HandRight), lying across the palm with the hand closed round
        /// its middle (HandGrip), an end out at either side, bent the way the fingers go.</summary>
        public static ArtModel HeldBanana()
        {
            var b = new ModelBuilder("HeldCrescent");
            b.Paint(SkinPart, BananaYellow, BananaGlow, 0.35f);
            // Its middle is the far side of the bend from its ends, so up a little to have that in the hand
            b.Push().Translate(0f, HandGrip.HeldY + 0.01f, HandGrip.HeldZ).RotateY(90f).RotateZ(90f);
            Bend(b, HeldBananaLength);
            b.Pop();
            return b.Build();
        }

        /// <summary>
        /// The strip's colour at texel i: what BananaYellow is multiplied by there. Brown at both ends, a little
        /// green toward the stalk.
        /// </summary>
        public static ArtColor BananaShade(int i)
        {
            float at = (i + 0.5f) / BananaShades;
            ArtColor c = BananaYellow;
            if (at < 0.13f) c = ArtColor.Lerp(BananaBrown, BananaYellow, Math.Clamp((at - 0.06f) / 0.06f, 0f, 1f));
            else if (at > 0.70f) c = ArtColor.Lerp(BananaYellow, BananaGreen, Math.Clamp((at - 0.70f) / 0.12f, 0f, 1f));
            if (at > 0.90f) c = ArtColor.Lerp(BananaGreen, BananaBrown, Math.Clamp((at - 0.90f) / 0.04f, 0f, 1f));
            return new ArtColor(Math.Min(1f, c.R / BananaYellow.R), Math.Min(1f, c.G / BananaYellow.G), Math.Min(1f, c.B / BananaYellow.B));
        }

        /// <summary>
        /// What it bursts into: mashed banana in a heap with strips of skin splayed out round it, on y = 0 with +Y
        /// the way the struck surface faces.
        /// </summary>
        public static ArtModel BananaSplat()
        {
            var b = new ModelBuilder("Mush");
            b.Paint(SkinPart, BananaFlesh, BananaFlesh.Scaled(0.16f), 0.3f);

            b.Push().Translate(0f, 0.04f, 0f).Scale(1f, 0.5f, 1f).Ball(0.12f, 0, 0.25f, 11).Pop();
            for (int i = 0; i < 5; i++)
            {
                b.Push().RotateY(i * 72f).RotateX(62f + 9f * (i % 2))
                    .Tube(Vec3.Zero, new Vec3(0f, 0.25f, 0f), 0.034f, 0f, 4, true, false).Pop();
                float reach = i % 2 == 0 ? 0.19f : 0.24f;
                b.Push().RotateY(i * 72f + 36f).Translate(0f, 0.05f + 0.035f * (i % 3), reach)
                    .Scale(1f, 0.75f, 1f).Ball(0.045f, 0, 0.3f, 30 + i).Pop();
            }
            return b.Build();
        }

        private static void Bend(ModelBuilder b, float length)
        {
            float half = BananaBend * MathF.PI / 180f;
            float round = length * 0.5f / MathF.Sin(half);
            float middle = round * (1f + MathF.Cos(half)) * 0.5f;     // so that the bend lies either side of the origin
            for (int ring = 0; ring + 1 < BananaAt.Length; ring++)
            {
                for (int side = 0; side < BananaSides; side++)
                {
                    Vec3 a = Skin(ring, side), c = Skin(ring + 1, side), d = Skin(ring + 1, side + 1), e = Skin(ring, side + 1);
                    Vec2 near = At(ring), far = At(ring + 1);
                    Vec3 outward = (a + c + d + e) * 0.25f - (Centre(ring) + Centre(ring + 1)) * 0.5f;
                    Face(a, c, d, near, far, far, outward);
                    Face(a, d, e, near, far, near, outward);
                }
            }

            int last = BananaAt.Length - 1;
            for (int side = 1; side + 1 < BananaSides; side++)
            {
                Face(Skin(0, 0), Skin(0, side), Skin(0, side + 1), At(0), At(0), At(0), Centre(0) - Centre(1));
                Face(Skin(last, 0), Skin(last, side), Skin(last, side + 1), At(last), At(last), At(last), Centre(last) - Centre(last - 1));
            }

            float Turn(int ring) => (2f * BananaAt[ring] - 1f) * half;

            Vec3 Centre(int ring) => new Vec3(middle - round * MathF.Cos(Turn(ring)), 0f, round * MathF.Sin(Turn(ring)));

            Vec2 At(int ring) => new Vec2(BananaAt[ring], 0.5f);

            Vec3 Skin(int ring, int side)
            {
                float angle = (side % BananaSides + 0.25f) * 2f * MathF.PI / BananaSides;
                float thick = BananaGirth * length * BananaThick[ring];
                float turn = Turn(ring);
                Vec3 inward = new Vec3(MathF.Cos(turn), 0f, -MathF.Sin(turn));
                return Centre(ring) + inward * (MathF.Cos(angle) * thick) + new Vec3(0f, MathF.Sin(angle) * thick, 0f);
            }

            void Face(Vec3 a, Vec3 c, Vec3 d, Vec2 ua, Vec2 uc, Vec2 ud, Vec3 outward)
            {
                if (Vec3.Dot(Vec3.Cross(c - a, d - a), outward) >= 0f) b.Triangle(a, c, d, ua, uc, ud);
                else b.Triangle(a, d, c, ua, ud, uc);
            }
        }
    }
}
