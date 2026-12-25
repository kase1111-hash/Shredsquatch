using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// One cross-section of a sweep: an ellipse round Middle, A along Across and B along Out. Flute is how
    /// much of its size every other corner stands out and the ones between fall in: a lock of hair, a knit's
    /// ribs.
    /// </summary>
    internal readonly struct SweepRing
    {
        public readonly Vec3 Middle, Across, Out;
        public readonly float A, B, Flute;

        public SweepRing(Vec3 middle, Vec3 across, Vec3 outward, float a, float b, float flute = 0f)
        {
            Middle = middle;
            Across = across;
            Out = outward;
            A = a;
            B = b;
            Flute = flute;
        }

        /// <summary>The corner that is j of so many round it, from Out by Across.</summary>
        public Vec3 Corner(int j, int sides)
        {
            // As deep on the flat side of a squashed ring as on its round one
            float angle = MathF.PI * 2f * j / sides, stand = (A + B) * 0.5f * ((j & 1) == 0 ? Flute : -Flute);
            return Middle + Across * (MathF.Sin(angle) * (A + stand)) + Out * (MathF.Cos(angle) * (B + stand));
        }
    }

    /// <summary>
    /// Skins a row of cross-sections that may go any way in space, for what a loft up +Y cannot make: a bent
    /// finger, a tail of hair. The triangles go to the builder's current paint with the cloth laid on them.
    /// </summary>
    internal static class SoftSweep
    {
        // How much of the surface one tile of cloth covers, in metres
        private const float Tile = 0.12f;

        /// <summary>
        /// From ring to ring, each cut into the same number of sides, with a point beyond either end where
        /// one is given.
        /// </summary>
        public static void Draw(ModelBuilder b, int sides, SweepRing[] rings, Vec3? start = null, Vec3? end = null)
        {
            // Across, Out and the way it goes are a right hand's or a left hand's: that settles which way round it is wound
            Vec3 along = rings[rings.Length - 1].Middle - rings[0].Middle;
            bool turned = Vec3.Dot(Vec3.Cross(rings[0].Out, rings[0].Across), along) < 0f;

            float widest = 0f;
            foreach (SweepRing ring in rings) widest = MathF.Max(widest, (ring.A + ring.B) * 0.5f);
            float around = MathF.Max(1f, MathF.Round(MathF.PI * 2f * widest / Tile * ArtTextureArt.KnitStitches)) / ArtTextureArt.KnitStitches;

            float v = 0f;
            for (int i = 0; i + 1 < rings.Length; i++)
            {
                float next = v + (rings[i + 1].Middle - rings[i].Middle).Length / Tile;
                for (int j = 0; j < sides; j++)
                {
                    float u0 = around * j / sides, u1 = around * (j + 1) / sides;
                    Vec3 p00 = rings[i].Corner(j, sides), p10 = rings[i].Corner(j + 1, sides);
                    Vec3 p01 = rings[i + 1].Corner(j, sides), p11 = rings[i + 1].Corner(j + 1, sides);
                    Vec2 t00 = new Vec2(u0, v), t10 = new Vec2(u1, v), t01 = new Vec2(u0, next), t11 = new Vec2(u1, next);
                    Face(b, turned, p00, p10, p01, t00, t10, t01);
                    Face(b, turned, p10, p11, p01, t10, t11, t01);
                }
                v = next;
            }
            if (start.HasValue) Point(b, sides, rings[0], start.Value, around, 0f, !turned);
            if (end.HasValue) Point(b, sides, rings[rings.Length - 1], end.Value, around, v, turned);
        }

        // Close a ring with a fan to a point beyond it, or behind it
        private static void Point(ModelBuilder b, int sides, in SweepRing ring, Vec3 tip, float around, float v, bool turned)
        {
            for (int j = 0; j < sides; j++)
            {
                float u0 = around * j / sides, u1 = around * (j + 1) / sides;
                Face(b, turned, ring.Corner(j, sides), ring.Corner(j + 1, sides), tip, new Vec2(u0, v), new Vec2(u1, v), new Vec2((u0 + u1) * 0.5f, v));
            }
        }

        private static void Face(ModelBuilder b, bool turned, Vec3 p, Vec3 q, Vec3 r, Vec2 tp, Vec2 tq, Vec2 tr)
        {
            if (turned) b.Triangle(p, r, q, tp, tr, tq);
            else b.Triangle(p, q, r, tp, tq, tr);
        }
    }
}
