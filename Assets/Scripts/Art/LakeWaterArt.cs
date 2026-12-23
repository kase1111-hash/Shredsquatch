using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What a slow rider does to thin ice (ThinIceWatcher): the white star of cracks that opens by the board, the
    /// hole it leaves when it goes, the pieces that bob in it, the splash, and a ripple. Each is a small flat
    /// model about its own middle, lying on y = 0 and looked at from above. The water is dark and not see-through:
    /// the rider goes down into it by going under the ice. No UnityEngine.
    /// </summary>
    public static class LakeWaterArt
    {
        /// <summary>The hole's radius, and how far its cracks reach round it (m).</summary>
        public const float HoleRadius = 1.75f, HoleReach = 2.9f;

        public const int StarVariants = 3, FloeVariants = 3;

        private const string CrackPart = "LakeCrack", DropPart = "LakeDrops";
        private static readonly ArtColor CrackWhite = new ArtColor(0.98f, 1.00f, 1.00f), CrackGlow = new ArtColor(0.28f, 0.34f, 0.38f);
        private static readonly ArtColor Drops = new ArtColor(0.78f, 0.93f, 1.00f), DropsGlow = new ArtColor(0.12f, 0.17f, 0.20f);

        /// <summary>Cracks running out from a point to about a metre, forking once on the way.</summary>
        public static ArtModel Star(int variant)
        {
            var b = new ModelBuilder("LakeCrackStar" + variant);
            b.Paint(CrackPart, CrackWhite, CrackGlow, 0.4f);
            var random = new ArtRandom(601 + variant * 77);
            const int arms = 7;
            for (int i = 0; i < arms; i++)
            {
                float way = MathF.PI * 2f * (i + random.Range(-0.32f, 0.32f)) / arms;
                Vec3 at = Vec3.Zero;
                float width = 0.05f, length = random.Range(0.62f, 1.05f);
                for (int k = 0; k < 3; k++)
                {
                    way += random.Range(-0.5f, 0.5f);
                    Vec3 next = at + new Vec3(MathF.Sin(way), 0f, MathF.Cos(way)) * (length / 3f);
                    float thinner = width * 0.6f;
                    Thread(b, at, next, width, k == 2 ? 0f : thinner);
                    if (k == 1)
                    {
                        float fork = way + (random.Next() < 0.5f ? 0.8f : -0.8f);
                        Thread(b, at, at + new Vec3(MathF.Sin(fork), 0f, MathF.Cos(fork)) * (length * 0.36f), thinner, 0f);
                    }
                    at = next;
                    width = thinner;
                }
            }
            return b.Build();
        }

        private static void Thread(ModelBuilder b, Vec3 from, Vec3 to, float w0, float w1)
        {
            Vec3 d = (to - from).Normalized();
            var side = new Vec3(d.Z, 0f, -d.X);
            b.Triangle(from - side * w0, from + side * w0, to + side * w1, Vec3.Up);
            if (w1 > 0f) b.Triangle(from - side * w0, to + side * w1, to - side * w1, Vec3.Up);
        }

        /// <summary>The hole: dark water, a broken white edge and cracks out over the ice round it.</summary>
        public static ArtModel Hole()
        {
            var b = new ModelBuilder("LakeHoleThrough");
            b.Paint(LakeShackArt.WaterPart, LakeShackArt.Water, 0.9f);
            LakeArtKit.Disc(b, HoleRadius, 11, 0f, 0.24f, 21);
            LakeIceArt.PaintFrost(b);
            LakeArtKit.Ring(b, HoleRadius * 0.93f, HoleRadius + 0.32f, 11, 0.03f, 0.012f, 21, 0.24f);
            var random = new ArtRandom(733);
            for (int i = 0; i < 9; i++)
            {
                float way = MathF.PI * 2f * (i + random.Range(-0.3f, 0.3f)) / 9f;
                var d = new Vec3(MathF.Sin(way), 0f, MathF.Cos(way));
                Thread(b, d * (HoleRadius + 0.05f), d * random.Range(HoleRadius + 0.6f, HoleReach), 0.06f, 0f);
            }
            return b.Build();
        }

        /// <summary>A loose piece of ice, flat, about half a metre across, its top a hand over the water.</summary>
        public static ArtModel Floe(int variant)
        {
            var b = new ModelBuilder("LakeFloe" + variant);
            LakeIceArt.PaintFrost(b);
            const int sides = 5;
            float radius = 0.34f + 0.09f * variant;
            LakeArtKit.Disc(b, radius, sides, 0.07f, 0.4f, 40 + variant);
            for (int i = 0; i < sides; i++)
            {
                Vec3 p = LakeArtKit.OnRim(radius, i, sides, 0.07f, 0.4f, 40 + variant), q = LakeArtKit.OnRim(radius, i + 1, sides, 0.07f, 0.4f, 40 + variant);
                Vec3 down = new Vec3(0f, -0.12f, 0f), away = (p + q) * 0.5f;
                b.Triangle(p, q, q + down, away);
                b.Triangle(p, q + down, p + down, away);
            }
            return b.Build();
        }

        /// <summary>The splash as it stands highest: a crown of points a metre and a half round, and drops flying over it.</summary>
        public static ArtModel Splash()
        {
            var b = new ModelBuilder("LakeSplash");
            b.Paint(DropPart, Drops, DropsGlow, 0.6f);
            var random = new ArtRandom(821);
            const int points = 13;
            for (int i = 0; i < points; i++)
            {
                float a = MathF.PI * 2f * (i + random.Range(-0.25f, 0.25f)) / points;
                var d = new Vec3(MathF.Sin(a), 0f, MathF.Cos(a));
                float tall = random.Range(0.55f, 1.15f), out1 = random.Range(0.35f, 0.65f);
                b.Tube(d * 0.95f, d * (0.95f + out1) + new Vec3(0f, tall, 0f), 0.2f, 0f, 3, false, false);
                if (i % 2 == 0) b.Push().Translate(d.X * (1.05f + out1), tall + random.Range(0.25f, 0.7f), d.Z * (1.05f + out1)).Ball(random.Range(0.06f, 0.12f), 0).Pop();
            }
            return b.Build();
        }

        /// <summary>One ring on the water, a metre in radius: it is drawn growing.</summary>
        public static ArtModel Ripple()
        {
            var b = new ModelBuilder("LakeRipple");
            b.Paint(DropPart, Drops, DropsGlow, 0.6f);
            LakeArtKit.Ring(b, 0.93f, 1f, 16, 0f, 0f, 3, 0f);
            return b.Build();
        }
    }
}
