using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What is drawn on the frozen lake's ice besides the ice: the pale broken rim round every thin patch, cracks
    /// and bubbles in the thick ice, and the low pressure ridges. All of one part, a hand over the ice; nothing of
    /// it is solid, and nothing of it is dark, for dark is what thin ice alone may be. No UnityEngine.
    /// </summary>
    public static class LakeIceArt
    {
        public const string FrostPart = "LakeFrost";

        private static readonly ArtColor Frost = new ArtColor(0.90f, 0.97f, 1.00f);
        private static readonly ArtColor FrostGlow = new ArtColor(0.10f, 0.16f, 0.20f);

        /// <summary>The drawn ice's own look (TerrainGenerator.Glacier makes the materials): the lake's thick ice, and thin ice.</summary>
        public static readonly ArtColor Thick = new ArtColor(0.55f, 0.78f, 0.86f), ThickGlow = new ArtColor(0.04f, 0.08f, 0.11f);
        public static readonly ArtColor Thin = new ArtColor(0.10f, 0.21f, 0.28f);
        public const float ThickSmoothness = 0.85f, ThinSmoothness = 0.9f;

        /// <summary>How far over the ice the rim and the cracks lie (m), and how high a ridge stands.</summary>
        public const float Lift = 0.035f, RidgeHeight = 0.25f;

        private const double Quad = GlacierLayout.Quad;
        private const int RimSteps = 3, LightRimSteps = 2;    // pieces along a side of a thin cell
        private const int SaltRim = 426;

        internal static ModelBuilder PaintFrost(ModelBuilder b) => b.Paint(FrostPart, Frost, FrostGlow, 0.5f);

        /// <summary>
        /// The drawing on the ice of the rectangle (course metres) in the space of the chunk centred on
        /// (originX, originZ). ground gives the ice's height at a chunk-local point. light leaves the bubbles out and
        /// draws the rims plainer.
        /// </summary>
        public static ArtModel Build(int seed, double minX, double minZ, double maxX, double maxZ, double originX, double originZ,
            Func<float, float, float> ground, bool light)
        {
            var b = new ModelBuilder("LakeIceDetail");
            PaintFrost(b);
            Vec3 On(double x, double z, float up)
            {
                float lx = (float)(x - originX), lz = (float)(z - originZ);
                return new Vec3(lx, ground(lx, lz) + up, lz);
            }

            var patches = new List<LakePatch>();
            LakeLayout.PatchesInRect(seed, minX, minZ, maxX, maxZ, patches);
            for (int i = 0; i < patches.Count; i++) Rim(b, seed, patches[i], minX, minZ, maxX, maxZ, light ? LightRimSteps : RimSteps, On);

            var lines = new List<LakeLine>();
            LakeDressing.CracksInRect(seed, minX, minZ, maxX, maxZ, lines);
            for (int i = 0; i < lines.Count; i++) Crack(b, lines[i], On);
            lines.Clear();
            LakeDressing.RidgesInRect(seed, minX, minZ, maxX, maxZ, lines);
            for (int i = 0; i < lines.Count; i++) Ridge(b, lines[i], On);

            if (light) return b.Build();
            var bubbles = new List<(double X, double Z, uint Shape)>();
            LakeDressing.BubblesInRect(seed, minX, minZ, maxX, maxZ, bubbles);
            for (int i = 0; i < bubbles.Count; i++) Bubbles(b, bubbles[i].X, bubbles[i].Z, bubbles[i].Shape, On);
            return b.Build();
        }

        // Round every thin cell on the side where the ice is thick (or snow): a band about a metre wide, jagged on
        // both its sides, and a crack running in from it to every cell
        private static void Rim(ModelBuilder b, int seed, in LakePatch patch, double minX, double minZ, double maxX, double maxZ, int steps, Func<double, double, float, Vec3> on)
        {
            int c0 = Cell(Math.Max(patch.MinX, minX)), c1 = Cell(Math.Min(patch.MaxX, maxX));
            int r0 = Cell(Math.Max(patch.StartZ, minZ)), r1 = Cell(Math.Min(patch.EndZ, maxZ));
            for (int r = r0; r < r1; r++)
            {
                for (int c = c0; c < c1; c++)
                {
                    if (!ThinCell(seed, c, r)) continue;
                    if (!ThinCell(seed, c - 1, r)) Edge(b, seed, c * Quad, r, true, 1, steps, on);
                    if (!ThinCell(seed, c + 1, r)) Edge(b, seed, (c + 1) * Quad, r, true, -1, steps, on);
                    if (!ThinCell(seed, c, r - 1)) Edge(b, seed, r * Quad, c, false, 1, steps, on);
                    if (!ThinCell(seed, c, r + 1)) Edge(b, seed, (r + 1) * Quad, c, false, -1, steps, on);
                }
            }
        }

        // One side of a thin cell: on the line across = at, along cell number along of it, the thin ice toward inward
        private static void Edge(ModelBuilder b, int seed, double at, int along, bool downhill, int inward, int steps, Func<double, double, float, Vec3> on)
        {
            int line = (int)Math.Round(at / Quad);
            Vec3 Point(double far, double a, float up) => downhill ? on(at + inward * far, a, up) : on(a, at + inward * far, up);
            Vec3 outer = default, inner = default;
            for (int k = 0; k <= steps; k++)
            {
                int place = along * steps + k;
                uint shape = TerrainFeatures.Hash(seed, place, line * 4 + (downhill ? 2 : 0) + (inward > 0 ? 1 : 0), SaltRim);
                double a = place * Quad / steps;
                Vec3 o = Point(-0.08 - 0.34 * (shape & 0xFF) / 255.0, a, Lift);
                double reach = 0.35 + 0.95 * (shape >> 8 & 0xFF) / 255.0;
                Vec3 i = Point(reach, a, Lift);
                if (k > 0)
                {
                    b.Triangle(outer, o, i, Vec3.Up);
                    b.Triangle(outer, i, inner, Vec3.Up);
                }
                if (k == 1 + (int)(shape >> 16 & 1))
                {
                    double tip = reach + 1.0 + 1.6 * (shape >> 17 & 0x7F) / 127.0, slant = ((shape >> 24 & 0xFF) / 127.5 - 1) * 0.9;
                    b.Triangle(Point(reach - 0.05, a - 0.13, Lift), Point(reach - 0.05, a + 0.13, Lift), Point(tip, a + slant, Lift), Vec3.Up);
                }
                outer = o;
                inner = i;
            }
        }

        private static int Cell(double at) => (int)Math.Round(at / Quad);
        private static bool ThinCell(int seed, int c, int r) => LakeLayout.ThinAt(seed, (c + 0.5) * Quad, (r + 0.5) * Quad);

        // A thread that thins out to a point, with a splinter off it here and there
        private static void Crack(ModelBuilder b, LakeLine line, Func<double, double, float, Vec3> on)
        {
            int last = line.Points.Count - 1;
            for (int i = 0; i < last; i++)
            {
                (double x0, double z0) = line.Points[i];
                (double x1, double z1) = line.Points[i + 1];
                double dx = x1 - x0, dz = z1 - z0, length = Math.Sqrt(dx * dx + dz * dz);
                double sx = dz / length, sz = -dx / length;
                double w0 = 0.085 * (1 - i / (double)last) + 0.02, w1 = 0.085 * (1 - (i + 1) / (double)last) + 0.02;
                Vec3 a = on(x0 - sx * w0, z0 - sz * w0, Lift), c = on(x0 + sx * w0, z0 + sz * w0, Lift);
                Vec3 d = on(x1 - sx * w1, z1 - sz * w1, Lift), e = on(x1 + sx * w1, z1 + sz * w1, Lift);
                b.Triangle(a, c, e, Vec3.Up);
                b.Triangle(a, e, d, Vec3.Up);

                if ((line.Shape >> (4 + i) & 3) != 0) continue;
                double way = (line.Shape >> i & 1) == 0 ? 1 : -1;
                b.Triangle(on(x0 - dx * 0.03, z0 - dz * 0.03, Lift), on(x0 + dx * 0.03, z0 + dz * 0.03, Lift),
                    on(x0 + dx * 0.45 + way * sx * 1.4, z0 + dz * 0.45 + way * sz * 1.4, Lift), Vec3.Up);
            }
        }

        // Slabs leant on each other, low at its two ends
        private static void Ridge(ModelBuilder b, LakeLine line, Func<double, double, float, Vec3> on)
        {
            int last = line.Points.Count - 1;
            for (int i = 0; i < last; i++)
            {
                (double x0, double z0) = line.Points[i];
                (double x1, double z1) = line.Points[i + 1];
                uint shape = line.Shape * 2654435761u + (uint)i * 40503u;
                float ends = Math.Min(1f, 0.35f + 0.4f * Math.Min(i, last - 1 - i));
                float h0 = RidgeHeight * ends * (0.55f + 0.45f * (shape >> 8 & 0xFF) / 255f), h1 = RidgeHeight * ends * (0.55f + 0.45f * (shape >> 16 & 0xFF) / 255f);
                double wide = 0.38 + 0.2 * (shape >> 24 & 0xFF) / 255.0, over = 0.12 * ((shape >> 4 & 0xF) / 7.5 - 1);
                Vec3 up0 = on(x0, z0 - wide, 0f), up1 = on(x1, z1 - wide, 0f), down0 = on(x0, z0 + wide, 0f), down1 = on(x1, z1 + wide, 0f);
                Vec3 top0 = on(x0, z0 + over, h0), top1 = on(x1, z1 + over, h1);
                var uphill = new Vec3(0f, 1f, -1f);
                var downhill = new Vec3(0f, 1f, 1f);
                b.Triangle(up0, up1, top1, uphill);
                b.Triangle(up0, top1, top0, uphill);
                b.Triangle(down0, down1, top1, downhill);
                b.Triangle(down0, top1, top0, downhill);
                b.Triangle(up0, down0, top0, new Vec3(-1f, 0f, 0f));
                b.Triangle(up1, down1, top1, new Vec3(1f, 0f, 0f));
            }
        }

        // A handful of round white coins under the ice
        private static void Bubbles(ModelBuilder b, double x, double z, uint shape, Func<double, double, float, Vec3> on)
        {
            var random = new ArtRandom((int)(shape & 0x7FFFFFFF));
            int count = random.Range(5, 9);
            for (int i = 0; i < count; i++)
            {
                double cx = x + random.Range(-0.95f, 0.95f), cz = z + random.Range(-0.95f, 0.95f);
                float r = random.Range(0.04f, 0.16f);
                const int sides = 6;
                Vec3 Corner(int k) => on(cx + r * Math.Sin(Math.PI * 2 * k / sides), cz + r * Math.Cos(Math.PI * 2 * k / sides), Lift);
                Vec3 first = Corner(0);
                for (int k = 1; k + 1 < sides; k++) b.Triangle(first, Corner(k), Corner(k + 1), Vec3.Up);
            }
        }
    }
}
