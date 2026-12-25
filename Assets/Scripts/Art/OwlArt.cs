using System;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The two owls as chunky flat-shaded toys: one model per bone (OwlBone order), each in that
    /// bone's own space, skinned into one mesh by the game. What has to read from the board is a
    /// round head without a neck, a pale flat face and two big yellow eyes. The brown owl has two
    /// tufts and a streaked breast; the snow owl is white with a few grey bars, so it stands out
    /// from the snow by its shape and its eyes. Four surfaces each, no glow.
    /// </summary>
    public static class OwlArt
    {
        public const string FeatherPart = "Feather";
        public const string PalePart = "OwlPale";
        public const string BarPart = "OwlBar";
        public const string EyePart = "OwlEye";

        public const int MaxTriangles = 940;

        // The brown owl, the snow owl
        private static readonly ArtColor Brown = new ArtColor(0.40f, 0.26f, 0.16f);
        private static readonly ArtColor Tan = new ArtColor(0.80f, 0.66f, 0.47f);
        private static readonly ArtColor DarkBrown = new ArtColor(0.17f, 0.11f, 0.08f);
        private static readonly ArtColor White = new ArtColor(0.93f, 0.94f, 0.95f);
        private static readonly ArtColor Cream = new ArtColor(0.99f, 0.97f, 0.92f);
        private static readonly ArtColor Slate = new ArtColor(0.24f, 0.25f, 0.30f);
        private static readonly ArtColor Yellow = new ArtColor(1f, 0.74f, 0.08f);

        // A wing from above: along the span, then across it (+ the leading edge). Every pair is one rib
        private static readonly float[] Span = { 0f, 0.22f, 0.44f, 0.6f, 0.74f };
        private static readonly float[] Lead = { 0.07f, 0.11f, 0.115f, 0.08f, -0.03f };
        private static readonly float[] Trail = { -0.15f, -0.185f, -0.165f, -0.13f, -0.075f };

        /// <summary>One model per bone, in OwlBone order.</summary>
        public static ArtModel[] BuildBody(OwlKind kind)
        {
            var models = new ArtModel[OwlRig.BoneCount];
            for (int i = 0; i < models.Length; i++) models[i] = BuildBone(kind, (OwlBone)i);
            return models;
        }

        public static ArtModel BuildBone(OwlKind kind, OwlBone bone)
        {
            var b = new ModelBuilder("Wild/Owl/" + kind + "/" + bone);
            bool snow = kind == OwlKind.Snow;
            switch (bone)
            {
                case OwlBone.Body:
                    Body(b, snow);
                    break;
                case OwlBone.Head:
                    Head(b, snow);
                    break;
                case OwlBone.WingLeft:
                    Wing(b, snow, 1f);
                    break;
                case OwlBone.WingRight:
                    Wing(b, snow, -1f);
                    break;
                case OwlBone.Lids:
                    Feather(b, snow);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Push().Translate(s * EyeX, EyeY, EyeZ - 0.03f).RotateY(s * EyeTurn).RotateX(90f).Cone(0.053f, 0.03f, 0.034f, 6, false).Pop();
                    }
                    break;
            }
            return b.Build();
        }

        private const float EyeX = 0.064f, EyeY = 0.018f, EyeZ = 0.128f, EyeTurn = 14f;

        private static void Body(ModelBuilder b, bool snow)
        {
            // A barrel, widest at the shoulders, with a full breast
            Feather(b, snow);
            Lump(b, 0f, 0.02f, -0.012f, 0.152f, 0.2f, 0.14f, 1);
            Lump(b, 0f, -0.09f, -0.02f, 0.115f, 0.125f, 0.11f, 0);

            // The tail, a short flat fan, behind its seat
            b.Push().Translate(0f, -0.265f, -0.15f).RotateX(24f).TaperedBox(0.2f, 0.022f, 0.19f, 0.11f, 0.05f).Pop();

            // Feathered legs
            for (int s = -1; s <= 1; s += 2) Lump(b, s * 0.054f, -0.165f, 0.03f, 0.05f, 0.075f, 0.058f, 0);

            Pale(b, snow);
            Lump(b, 0f, 0.015f, 0.035f, 0.122f, 0.172f, 0.118f, 1);

            // Feathered feet, a little apart
            for (int s = -1; s <= 1; s += 2) Lump(b, s * 0.052f, -0.215f, 0.065f, 0.038f, 0.036f, 0.056f, 0);

            // Streaks down a brown breast; bars across a white one and its back
            Bar(b, snow);
            if (!snow)
            {
                Streak(b, -0.055f, 0.075f, 0.014f, 0.055f);
                Streak(b, 0f, 0.05f, 0.014f, 0.06f);
                Streak(b, 0.055f, 0.075f, 0.014f, 0.055f);
                Streak(b, -0.035f, -0.03f, 0.014f, 0.05f);
                Streak(b, 0.035f, -0.03f, 0.014f, 0.05f);
            }
            else
            {
                Streak(b, -0.045f, 0.045f, 0.04f, 0.012f);
                Streak(b, 0.045f, 0.045f, 0.04f, 0.012f);
                Streak(b, 0f, 0.0f, 0.04f, 0.012f);
                Streak(b, -0.05f, -0.045f, 0.036f, 0.012f);
                Streak(b, 0.05f, -0.045f, 0.036f, 0.012f);
                Streak(b, 0f, -0.085f, 0.034f, 0.012f);

                // ... and on its back
                for (int s = -1; s <= 1; s++)
                {
                    b.Push().Translate(s * 0.05f, 0.07f - 0.05f * (s & 1), -0.146f + 0.012f * (s & 1)).RotateY(s * 25f).RotateX(8f).Box(0.045f, 0.014f, 0.016f).Pop();
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int toe = 0; toe < 2; toe++)
                {
                    b.Push().Translate(s * 0.052f + (toe - 0.5f) * 0.034f, -0.232f, 0.108f).RotateX(100f).Cone(0.011f, 0f, 0.036f, 3, false).Pop();
                }
            }
        }

        // A small flat mark on the breast, at (x, y) of it, standing just clear of the feathers
        private static void Streak(ModelBuilder b, float x, float y, float halfWide, float halfHigh)
        {
            float dy = (y - 0.015f) / 0.172f;
            float dx = x / 0.122f;
            float z = 0.035f + 0.118f * MathF.Sqrt(MathF.Max(0.05f, 1f - dx * dx - dy * dy));
            b.Push().Translate(x, y, z - 0.004f).RotateY(dx * 45f).RotateX(-dy * 40f).Box(2f * halfWide, 1.2f * halfHigh, 0.012f).Pop();
        }

        private static void Head(ModelBuilder b, bool snow)
        {
            Feather(b, snow);
            Lump(b, 0f, 0f, -0.01f, 0.158f, 0.137f, 0.142f, 1);
            if (!snow)
            {
                // Two tufts, leaning out and back
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Push().Translate(s * 0.095f, 0.085f, 0.03f).RotateZ(-s * 24f).RotateX(-14f).Scale(1f, 1f, 0.6f).Cone(0.045f, 0f, 0.115f, 4, false).Pop();
                }
            }

            // The flat face: a disc round each eye, meeting over the beak
            Pale(b, snow);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * 0.062f, 0.004f, 0.082f).RotateY(s * EyeTurn).RotateX(90f).Scale(1f, 1f, 1.12f).Cone(0.092f, 0.066f, 0.042f, 8, false).Pop();
            }

            b.Paint(EyePart, Yellow, 0.7f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * EyeX, EyeY, EyeZ - 0.012f).RotateY(s * EyeTurn).RotateX(90f).Cone(0.05f, 0.036f, 0.02f, 8, false).Pop();
            }

            Bar(b, snow);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * EyeX, EyeY, EyeZ - 0.004f).RotateY(s * EyeTurn).RotateX(90f).Cone(0.03f, 0.022f, 0.015f, 7, false).Pop();

                // Brows leaning in to the beak a little: never quite pleased
                if (!snow) b.Push().Translate(s * 0.064f, 0.075f, 0.12f).RotateY(s * EyeTurn).RotateZ(s * 9f).Box(0.085f, 0.014f, 0.02f).Pop();
            }
            b.Push().Translate(0f, -0.012f, 0.118f).RotateX(128f).Scale(1f, 1f, 1.2f).Cone(0.022f, 0f, 0.066f, 4, false).Pop();

            if (snow)
            {
                // A few dark flecks on the crown
                Fleck(b, 0f, 0.128f, 0.03f);
                Fleck(b, -0.06f, 0.117f, -0.01f);
                Fleck(b, 0.06f, 0.117f, -0.01f);
                Fleck(b, 0f, 0.122f, -0.055f);
            }
        }

        private static void Fleck(ModelBuilder b, float x, float y, float z)
        {
            b.Push().Translate(x, y, z).RotateZ(-x * 420f).RotateX((z + 0.01f) * 420f).Box(0.035f, 0.012f, 0.014f).Pop();
        }

        // A broad wing with a rounded tip, thick at the leading edge; upper is the side of its own X that is the top
        private static void Wing(ModelBuilder b, bool snow, float upper)
        {
            Feather(b, snow);
            for (int i = 0; i + 1 < Span.Length; i++) Panel(b, i, upper, 0.018f, 0f);

            // Under it, pale; and the dark bars of the flight feathers, seen from above and below
            Pale(b, snow);
            Panel(b, 0, -upper, 0.02f, 0.03f);
            Panel(b, 1, -upper, 0.02f, 0.03f);

            Bar(b, snow);
            for (int i = 1; i < Span.Length - 1; i++)
            {
                float wide = snow ? 0.075f : 0.12f;
                b.Push().Translate(0f, Span[i] + 0.012f, Trail[i] + 0.02f + wide * 0.5f).Box(0.016f, snow ? 0.02f : 0.03f, wide).Pop();
                b.Push().Translate(0f, Span[i] - 0.08f, Trail[i] + 0.02f + wide * 0.35f).Box(0.014f, snow ? 0.018f : 0.026f, wide * 0.7f).Pop();
            }
        }

        // One panel between two ribs, a wedge thick at the front; with an inset only the skin of the side given, inside the edges
        private static void Panel(ModelBuilder b, int i, float side, float thick, float inset)
        {
            float half = thick * 0.5f;
            float near = Span[i], far = Span[i + 1];
            var a0 = new Vec3(0f, near, Lead[i] - inset);
            var a1 = new Vec3(0f, far, Lead[i + 1] - inset);
            var c0 = new Vec3(0f, near, Trail[i] + inset);
            var c1 = new Vec3(0f, far, Trail[i + 1] + inset);

            for (int s = -1; s <= 1; s += 2)
            {
                if (inset > 0f && s != (int)side) continue;
                float ridge = inset > 0f ? thick * 0.75f : half;
                var face = new Vec3(s, 0f, 0f);
                var m0 = new Vec3(s * ridge, near, Lead[i] * 0.45f);
                var m1 = new Vec3(s * ridge * (i + 2 == Span.Length ? 0.3f : 1f), far, Lead[i + 1] * 0.45f);
                b.Triangle(a0, a1, m1, face);
                b.Triangle(a0, m1, m0, face);
                b.Triangle(m0, m1, c1, face);
                b.Triangle(m0, c1, c0, face);
            }
        }

        private static void Feather(ModelBuilder b, bool snow)
        {
            b.Paint(FeatherPart, snow ? White : Brown, 0.2f);
        }

        private static void Pale(ModelBuilder b, bool snow)
        {
            b.Paint(PalePart, snow ? Cream : Tan, 0.2f);
        }

        private static void Bar(ModelBuilder b, bool snow)
        {
            b.Paint(BarPart, snow ? Slate : DarkBrown, 0.35f);
        }

        private static void Lump(ModelBuilder b, float x, float y, float z, float rx, float ry, float rz, int detail)
        {
            b.Push().Translate(x, y, z).Scale(rx, ry, rz).Ball(1f, detail).Pop();
        }

        /// <summary>
        /// The mound a snow owl sits on where there is no stump: a low lump of wind-packed snow, its
        /// top flat enough to stand on, its rim under the snow round it.
        /// </summary>
        public static ArtModel Mound()
        {
            var b = new ModelBuilder("Wild/OwlMound");
            b.Paint(GroundScatter.SnowPart, new ArtColor(0.95f, 0.97f, 1f), 0.3f);
            const int sides = 9;
            float[] reach = { 1.55f, 1.02f, 0.52f, 0.2f };
            float[] height = { -0.35f, 0.18f, 0.44f, OwlRules.MoundHeight - 0.01f };
            for (int ring = 0; ring + 1 < reach.Length; ring++)
            {
                for (int k = 0; k < sides; k++)
                {
                    Vec3 a = Rim(k, ring, reach[ring], height[ring], sides), c = Rim(k + 1, ring, reach[ring], height[ring], sides);
                    Vec3 d = Rim(k, ring + 1, reach[ring + 1], height[ring + 1], sides), e = Rim(k + 1, ring + 1, reach[ring + 1], height[ring + 1], sides);
                    var outward = new Vec3(a.X + c.X, 0.8f, a.Z + c.Z);
                    b.Triangle(a, c, e, outward);
                    b.Triangle(a, e, d, outward);
                }
            }
            var top = new Vec3(0f, OwlRules.MoundHeight, 0f);
            for (int k = 0; k < sides; k++) b.Triangle(Rim(k, 3, reach[3], height[3], sides), Rim(k + 1, 3, reach[3], height[3], sides), top, Vec3.Up);
            return b.Build();
        }

        // A little out of round, drawn out downwind
        private static Vec3 Rim(int k, int ring, float reach, float height, int sides)
        {
            k %= sides;
            float a = 2f * MathF.PI * k / sides + 0.2f * ring;
            float r = reach * (1f + 0.11f * MathF.Sin(k * 2.4f + ring));
            float z = MathF.Cos(a) * r;
            return new Vec3(MathF.Sin(a) * r * 0.92f, height, z > 0f ? z * 1.2f : z);
        }
    }
}
