using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The crevasses of one terrain chunk, drawn. The chunk's mesh already leaves their quads out
    /// (GlacierMesh); this lines every edge of those holes with a wall of ice that drops 26 m in
    /// bands, glowing pale at the lip and darkening through blue to black, closes the bottom
    /// with a black floor, hangs a jagged snow overhang and icicles over the lip, and plants
    /// bamboo marker wands with glowing tips along both long sides, so a rider can see the slot
    /// coming at night and line up beside it.
    ///
    /// One model per chunk in the chunk's own space (x and z from -size/2 to +size/2), a part per
    /// surface. Walls are built from the chunk's own rim heights, so they meet the surface with
    /// no gap. Each wall belongs to the chunk holding its hole cell and each wand to the chunk
    /// holding its foot, so a crevasse across a chunk edge is drawn once, whole.
    /// </summary>
    public static class CrevasseArt
    {
        /// <summary>Part names. The overhang is the terrain's own snow (GroundDetail draws it with the terrain material).</summary>
        public const string LipPart = "IceLip";
        public const string WallPart = "IceWall";
        public const string DeepPart = "IceDeep";
        public const string AbyssPart = "Abyss";
        public const string SnowPart = GroundScatter.SnowPart;
        public const string PolePart = "WandPole";
        public const string TipPart = "WandTip";

        /// <summary>Where each band of the walls ends, metres below the rim; the floor is at FloorDepth.</summary>
        public const float LipDepth = 1f;
        public const float WallDepth = 5f;
        public const float DeepDepth = 12f;
        public const float FloorDepth = 26f;

        /// <summary>Marker wands stand this far outside the long sides of a crevasse...</summary>
        public const double WandOffset = 3;

        /// <summary>... this far apart down its length (metres)...</summary>
        public const double WandSpacing = 16;

        /// <summary>... and this tall above the snow, tip included.</summary>
        public const float WandHeight = 2.7f;

        /// <summary>Seeds the chunk's random lip and icicles (glacier detail's per-chunk salt).</summary>
        public const int ChunkSalt = 0x5A1C;

        /// <summary>Salt for each wand's lean and flag (glacier detail: 67-69).</summary>
        public const int WandSalt = 69;

        private static readonly ArtColor LipColor = new ArtColor(0.70f, 0.93f, 1.00f);
        private static readonly ArtColor LipGlow = new ArtColor(0.12f, 0.30f, 0.40f);
        private static readonly ArtColor WallColor = new ArtColor(0.38f, 0.72f, 0.96f);
        private static readonly ArtColor WallGlow = new ArtColor(0.03f, 0.09f, 0.15f);
        private static readonly ArtColor DeepColor = new ArtColor(0.12f, 0.34f, 0.66f);
        private static readonly ArtColor DeepGlow = new ArtColor(0.01f, 0.04f, 0.10f);
        private static readonly ArtColor AbyssColor = new ArtColor(0.02f, 0.03f, 0.07f);
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor PoleColor = new ArtColor(0.86f, 0.70f, 0.34f);
        private static readonly ArtColor TipColor = new ArtColor(1.00f, 0.34f, 0.06f);
        private static readonly ArtColor TipGlow = new ArtColor(1.00f, 0.30f, 0.04f);

        // The lip's snow overhang: where its back edge is buried in the snow, and how long each
        // lump of it is (chunky, one per 4 m grid edge)
        private const float OverhangBack = 0.9f;
        private const float OverhangSegment = 4f;

        /// <summary>
        /// Build a chunk's crevasses. height gives the surface height at chunk-local (x, z), as the
        /// chunk's SampleHeight does; resolution is the chunk mesh's vertices per side.
        /// </summary>
        public static ArtModel Build(int seed, TerrainFeatureSettings s, int chunkX, int chunkZ,
            float chunkSize, int resolution, Func<float, float, float> height)
        {
            var b = new ModelBuilder("Crevasses_" + chunkX + "_" + chunkZ);
            if (height == null || resolution < 2 || !(chunkSize > 0f) || !GlacierLayout.Enabled(s)) return b.Build();

            var chunk = new Grid(chunkX, chunkZ, chunkSize, resolution);
            if (chunk.MaxZ < GlacierLayout.StartZ + GlacierLayout.CrevasseInset) return b.Build();

            var crevasses = new List<Crevasse>(8);
            GlacierLayout.CrevassesInRect(seed, s, chunk.MinX - WandOffset - 1, chunk.MinZ,
                chunk.MaxX + WandOffset + 1, chunk.MaxZ, crevasses);
            if (crevasses.Count == 0) return b.Build();

            var random = new ArtRandom(unchecked((int)TerrainFeatures.Hash(seed, chunkX, chunkZ, ChunkSalt)));
            for (int k = 0; k < crevasses.Count; k++)
            {
                Walls(b, ref random, crevasses[k], chunk, height);
                Wands(b, seed, crevasses[k], chunk, height);
            }

            return b.Build();
        }

        /// <summary>
        /// The marker wands of a crevasse (world X and Z of each foot), every WandSpacing down
        /// both long sides, WandOffset outside them. All of them, in whatever chunk.
        /// </summary>
        public static void WandFeet(Crevasse c, List<double> xs, List<double> zs)
        {
            double length = c.MaxZ - c.MinZ;
            int count = Math.Max(2, (int)Math.Floor((length - 8) / WandSpacing) + 1);
            double first = c.MinZ + (length - (count - 1) * WandSpacing) * 0.5;

            for (int side = 0; side < 2; side++)
            {
                double x = side == 0 ? c.MinX - WandOffset : c.MaxX + WandOffset;
                for (int k = 0; k < count; k++)
                {
                    xs.Add(x);
                    zs.Add(first + k * WandSpacing);
                }
            }
        }

        #region Walls

        private static void Walls(ModelBuilder b, ref ArtRandom random, Crevasse c, Grid chunk, Func<float, float, float> height)
        {
            int n = chunk.Cells;
            int i0 = Math.Max(0, (int)Math.Floor((c.MinX - chunk.MinX) / chunk.Spacing));
            int i1 = Math.Min(n - 1, (int)Math.Ceiling((c.MaxX - chunk.MinX) / chunk.Spacing));
            int j0 = Math.Max(0, (int)Math.Floor((c.MinZ - chunk.MinZ) / chunk.Spacing));
            int j1 = Math.Min(n - 1, (int)Math.Ceiling((c.MaxZ - chunk.MinZ) / chunk.Spacing));

            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    if (!Open(c, chunk.CellX(i), chunk.CellZ(j))) continue;

                    float x0 = chunk.LocalX(i), x1 = chunk.LocalX(i + 1);
                    float z0 = chunk.LocalZ(j), z1 = chunk.LocalZ(j + 1);
                    float h00 = height(x0, z0), h10 = height(x1, z0);
                    float h01 = height(x0, z1), h11 = height(x1, z1);

                    // The black floor, far below
                    b.Paint(AbyssPart, AbyssColor, 0.2f);
                    Vec3 f00 = new Vec3(x0, h00 - FloorDepth, z0), f10 = new Vec3(x1, h10 - FloorDepth, z0);
                    Vec3 f01 = new Vec3(x0, h01 - FloorDepth, z1), f11 = new Vec3(x1, h11 - FloorDepth, z1);
                    b.Triangle(f00, f01, f11, Vec3.Up);
                    b.Triangle(f00, f11, f10, Vec3.Up);

                    // A wall wherever the next cell is solid, facing into the hole
                    double step = chunk.Spacing;
                    if (!Open(c, chunk.CellX(i) - step, chunk.CellZ(j)))
                        Wall(b, ref random, new Vec3(x0, h00, z0), new Vec3(x0, h01, z1), new Vec3(1f, 0f, 0f), height);
                    if (!Open(c, chunk.CellX(i) + step, chunk.CellZ(j)))
                        Wall(b, ref random, new Vec3(x1, h10, z0), new Vec3(x1, h11, z1), new Vec3(-1f, 0f, 0f), height);
                    if (!Open(c, chunk.CellX(i), chunk.CellZ(j) - step))
                        Wall(b, ref random, new Vec3(x0, h00, z0), new Vec3(x1, h10, z0), new Vec3(0f, 0f, 1f), height);
                    if (!Open(c, chunk.CellX(i), chunk.CellZ(j) + step))
                        Wall(b, ref random, new Vec3(x0, h01, z1), new Vec3(x1, h11, z1), new Vec3(0f, 0f, -1f), height);
                }
            }
        }

        /// <summary>One edge of a hole, rim p to rim q: the banded wall below it, the overhang and icicles over it.</summary>
        private static void Wall(ModelBuilder b, ref ArtRandom random, Vec3 p, Vec3 q, Vec3 inward, Func<float, float, float> height)
        {
            Band(b, p, q, inward, 0f, LipDepth, LipPart, LipColor, LipGlow, 0.8f);
            Band(b, p, q, inward, LipDepth, WallDepth, WallPart, WallColor, WallGlow, 0.8f);
            Band(b, p, q, inward, WallDepth, DeepDepth, DeepPart, DeepColor, DeepGlow, 0.7f);
            Band(b, p, q, inward, DeepDepth, FloorDepth, AbyssPart, AbyssColor, ArtColor.Black, 0.2f);

            // The rim is straight between the two vertices, so pieces of it are straight too
            float length = (q - p).Length;
            int pieces = Math.Max(1, (int)MathF.Round(length / OverhangSegment));
            for (int k = 0; k < pieces; k++)
            {
                Vec3 a = Vec3.Lerp(p, q, k / (float)pieces);
                Vec3 c = Vec3.Lerp(p, q, (k + 1) / (float)pieces);
                Overhang(b, ref random, a, c, inward, height);
            }
        }

        private static void Band(ModelBuilder b, Vec3 p, Vec3 q, Vec3 inward, float top, float bottom,
            string part, ArtColor color, ArtColor glow, float smoothness)
        {
            b.Paint(part, color, glow, smoothness);
            Vec3 pt = new Vec3(p.X, p.Y - top, p.Z), qt = new Vec3(q.X, q.Y - top, q.Z);
            Vec3 pb = new Vec3(p.X, p.Y - bottom, p.Z), qb = new Vec3(q.X, q.Y - bottom, q.Z);
            b.Triangle(pt, qt, qb, inward);
            b.Triangle(pt, qb, pb, inward);
        }

        /// <summary>
        /// A lump of snow along the lip from a to c, its back buried in the snow, its front hanging
        /// over the hole. Each lump reaches out its own way, so the lip is jagged.
        /// </summary>
        private static void Overhang(ModelBuilder b, ref ArtRandom random, Vec3 a, Vec3 c, Vec3 inward,
            Func<float, float, float> height)
        {
            float reach = random.Range(0.3f, 0.85f);
            float rise = random.Range(0.22f, 0.42f);
            float drop = random.Range(0.45f, 0.7f);
            float icicle = random.Next();
            float icicleAt = random.Range(0.2f, 0.8f);
            float icicleLength = random.Range(0.5f, 1.3f);
            float icicleRadius = random.Range(0.1f, 0.2f);

            b.Paint(SnowPart, SnowColor, 0.3f);

            Vec3 up = Vec3.Up;
            Vec3 a0 = Back(a, inward, height), c0 = Back(c, inward, height);
            Vec3 a1 = a - inward * 0.2f + up * rise, c1 = c - inward * 0.2f + up * rise;
            Vec3 a2 = a + inward * reach + up * 0.06f, c2 = c + inward * reach + up * 0.06f;
            Vec3 a3 = a + inward * 0.02f - up * drop, c3 = c + inward * 0.02f - up * drop;

            b.Triangle(a0, c0, c1, up - inward);
            b.Triangle(a0, c1, a1, up - inward);
            b.Triangle(a1, c1, c2, up + inward);
            b.Triangle(a1, c2, a2, up + inward);
            b.Triangle(a2, c2, c3, inward - up);
            b.Triangle(a2, c3, a3, inward - up);

            // Ends: where the next lump reaches further or less far, the step shows
            Vec3 along = (c - a).Normalized();
            Vec3 back = along * -1f;
            b.Triangle(a0, a1, a2, back);
            b.Triangle(a0, a2, a3, back);
            b.Triangle(c0, c1, c2, along);
            b.Triangle(c0, c2, c3, along);

            if (icicle > 0.6f) return;

            // An icicle from the underside, just in front of the wall
            b.Paint(LipPart, LipColor, LipGlow, 0.8f);
            Vec3 foot = Vec3.Lerp(a, c, icicleAt);
            float outFromWall = 0.12f;
            float under = -drop + (outFromWall - 0.02f) / Math.Max(0.05f, reach - 0.02f) * (drop + 0.06f) - 0.05f;
            Vec3 top = foot + inward * outFromWall + up * under;
            b.Tube(top, top - up * icicleLength, icicleRadius, 0f, 4, false, false);
        }

        // Behind the lip, a little under the snow so the lump never floats
        private static Vec3 Back(Vec3 rim, Vec3 inward, Func<float, float, float> height)
        {
            float x = rim.X - inward.X * OverhangBack;
            float z = rim.Z - inward.Z * OverhangBack;
            float y = height(x, z);
            if (float.IsNaN(y) || float.IsInfinity(y)) y = rim.Y;
            return new Vec3(x, Math.Min(y, rim.Y) - 0.12f, z);
        }

        #endregion

        #region Wands

        private static void Wands(ModelBuilder b, int seed, Crevasse c, Grid chunk, Func<float, float, float> height)
        {
            var xs = new List<double>(16);
            var zs = new List<double>(16);
            WandFeet(c, xs, zs);

            for (int k = 0; k < xs.Count; k++)
            {
                double wx = xs[k], wz = zs[k];

                // Every wand belongs to the one chunk its foot is in
                if (wx < chunk.MinX || wx >= chunk.MaxX || wz < chunk.MinZ || wz >= chunk.MaxZ) continue;

                float x = (float)(wx - chunk.CentreX);
                float z = (float)(wz - chunk.CentreZ);
                float y = height(x, z);
                if (float.IsNaN(y) || float.IsInfinity(y)) continue;

                var look = new ArtRandom(unchecked((int)TerrainFeatures.Hash(seed, (int)Math.Floor(wx), (int)Math.Floor(wz), WandSalt)));
                Wand(b, ref look, x, y, z, wx < c.MinX ? -1f : 1f);
            }
        }

        /// <summary>
        /// A bamboo marker wand: a pole with two knuckles, its top painted and glowing, a pennant
        /// and a knob. The pennant flies away from the crevasse, so the tips read as a fence line.
        /// </summary>
        private static void Wand(ModelBuilder b, ref ArtRandom look, float x, float y, float z, float side)
        {
            float lean = look.Range(-5f, 5f);
            float tilt = look.Range(-4f, 4f);
            float flagYaw = look.Range(-30f, 30f);

            b.Push();
            b.Translate(x, y, z);
            b.RotateZ(lean);
            b.RotateX(tilt);

            // Ends buried in the snow or hidden under the tip need no caps
            b.Paint(PolePart, PoleColor, 0.45f);
            b.Tube(new Vec3(0f, -0.3f, 0f), new Vec3(0f, 2.2f, 0f), 0.08f, 0.065f, 5, false, false);
            b.Tube(new Vec3(0f, 0.72f, 0f), new Vec3(0f, 0.8f, 0f), 0.1f, 0.1f, 5, false, false);
            b.Tube(new Vec3(0f, 1.48f, 0f), new Vec3(0f, 1.56f, 0f), 0.092f, 0.092f, 5, false, false);

            b.Paint(TipPart, TipColor, TipGlow, 0.5f);
            b.Tube(new Vec3(0f, 2.2f, 0f), new Vec3(0f, WandHeight - 0.08f, 0f), 0.075f, 0.065f, 5, false, false);

            b.Push();
            b.Translate(0f, WandHeight - 0.02f, 0f);
            b.Ball(0.11f, 0);
            b.Pop();

            // The pennant, flying outward from the crevasse
            b.Push();
            b.RotateY((side < 0f ? 180f : 0f) + flagYaw);
            Vec3 high = new Vec3(0.05f, WandHeight - 0.1f, 0f);
            Vec3 low = new Vec3(0.05f, WandHeight - 0.55f, 0f);
            Vec3 point = new Vec3(0.72f, WandHeight - 0.34f, 0f);
            b.Triangle(high, low, point, new Vec3(0f, 0f, 1f));
            b.Triangle(high, low, point, new Vec3(0f, 0f, -1f));
            b.Pop();

            b.Pop();
        }

        #endregion

        private static bool Open(Crevasse c, double x, double z)
        {
            return c.ContainsQuad((int)Math.Floor(x / GlacierLayout.Quad), (int)Math.Floor(z / GlacierLayout.Quad));
        }

        /// <summary>A chunk's vertex grid in world and chunk-local terms (the same sums as its mesh).</summary>
        private readonly struct Grid
        {
            private readonly int _chunkX;
            private readonly int _chunkZ;
            private readonly double _size;
            private readonly int _resolution;

            public readonly int Cells;
            public readonly double Spacing;
            public readonly double MinX, MaxX, MinZ, MaxZ;
            public readonly double CentreX, CentreZ;

            public Grid(int chunkX, int chunkZ, double size, int resolution)
            {
                _chunkX = chunkX;
                _chunkZ = chunkZ;
                _size = size;
                _resolution = resolution;
                Cells = resolution - 1;
                Spacing = size / Cells;
                MinX = GlacierMesh.VertexCoord(chunkX, size, resolution, 0);
                MaxX = GlacierMesh.VertexCoord(chunkX, size, resolution, Cells);
                MinZ = GlacierMesh.VertexCoord(chunkZ, size, resolution, 0);
                MaxZ = GlacierMesh.VertexCoord(chunkZ, size, resolution, Cells);
                CentreX = chunkX * size;
                CentreZ = chunkZ * size;
            }

            public double CellX(int i) => GlacierMesh.CellCentre(_chunkX, _size, _resolution, i);
            public double CellZ(int j) => GlacierMesh.CellCentre(_chunkZ, _size, _resolution, j);

            // Chunk-local vertex positions, as the chunk lays its vertices out
            public float LocalX(int i) => (float)(-_size / 2 + i * Spacing);
            public float LocalZ(int j) => (float)(-_size / 2 + j * Spacing);
        }
    }
}
