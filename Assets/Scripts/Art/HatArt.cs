using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The hats, in the Head socket's space: the middle of the head, facing +Z. A hat is its crown, and
    /// where it has them a pom-pom and two braids, which are models of their own because they swing
    /// (HatBounce). Every part wears one of GearLook's materials; the knit, the rib and the pom's fleece
    /// need the texture set on the paint. For now every hat is one plain dome.
    /// </summary>
    public static class HatArt
    {
        /// <summary>The parts by name.</summary>
        public const string HatPart = "Hat", TrimPart = "HatTrim", ShellPart = "Shell", PomPart = "HatPom";

        private const float Radius = RiderProportions.HeadRadius + 0.015f;
        private const float BrimHeight = 0.02f;
        private const float PomRadius = 0.05f;
        private const int Sides = 16;
        private const float Crease = 60f;

        /// <summary>The hat without what swings on it. OutfitsOwn is none of them: an empty model.</summary>
        public static ArtModel Build(HatStyle style)
        {
            var b = new ModelBuilder("Hat" + style);
            if (style == HatStyle.OutfitsOwn) return b.Build();

            if (style == HatStyle.Helmet) b.Paint(ShellPart, Color(0), 0.6f).Soft(Crease);
            else b.Paint(HatPart, Color(0)).Soft(Crease).Texture(ArtTexture.Knit);
            Dome(b);

            b.Paint(TrimPart, Color(1)).Soft(Crease).Texture(ArtTexture.Rib);
            b.Tube(new Vec3(0f, BrimHeight - 0.015f, 0f), new Vec3(0f, BrimHeight + 0.025f, 0f), Radius + 0.008f, Radius + 0.006f, Sides);
            return b.Build();
        }

        /// <summary>The pom-pom round its own middle; null for a hat without one.</summary>
        public static ArtModel Pom(HatStyle style)
        {
            if (style != HatStyle.Bobble && style != HatStyle.Striped) return null;

            var b = new ModelBuilder("HatPom" + style);
            b.Paint(PomPart, Color(1)).Soft(Crease).Texture(ArtTexture.Fleece);
            b.Ball(PomRadius, 1);
            return b.Build();
        }

        /// <summary>Both braids in one model, hanging from TiesAnchor; null for a hat without them.</summary>
        public static ArtModel Ties(HatStyle style)
        {
            if (style != HatStyle.EarFlap) return null;

            var b = new ModelBuilder("HatTies" + style);
            b.Paint(TrimPart, Color(1)).Soft(Crease).Texture(ArtTexture.Rib);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * Radius;
                b.Tube(new Vec3(x, 0f, 0f), new Vec3(x, -0.16f, 0f), 0.012f, 0.016f, 6);
            }
            return b.Build();
        }

        /// <summary>Where the pom-pom's middle sits on the hat.</summary>
        public static Vec3 PomAnchor(HatStyle style)
        {
            return new Vec3(0f, BrimHeight + Radius + PomRadius * 0.6f, 0f);
        }

        /// <summary>The middle of the line the braids hang from, at the ears' height.</summary>
        public static Vec3 TiesAnchor(HatStyle style)
        {
            return new Vec3(0f, -0.02f, 0f);
        }

        private static void Dome(ModelBuilder b)
        {
            const int Rings = 5;
            for (int i = 0; i < Rings; i++)
            {
                float a0 = MathF.PI * 0.5f * i / Rings, a1 = MathF.PI * 0.5f * (i + 1) / Rings;
                float r1 = i == Rings - 1 ? 0f : Radius * MathF.Cos(a1);
                b.Tube(new Vec3(0f, BrimHeight + Radius * MathF.Sin(a0), 0f), new Vec3(0f, BrimHeight + Radius * MathF.Sin(a1), 0f),
                    Radius * MathF.Cos(a0), r1, Sides, false, false);
            }
        }

        // The first pair of hat colours, for where the model is not worn with GearLook's materials
        private static ArtColor Color(int of)
        {
            CosmeticColor c = CosmeticColor.FromHex(of == 0 ? Gear.HatColors[0].Main : Gear.HatColors[0].Trim);
            return new ArtColor(c.R, c.G, c.B);
        }
    }
}
