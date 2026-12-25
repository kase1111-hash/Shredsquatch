using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>The stone a rolling rock is made of: pale for the couloir's rockfall, dark for the avalanche. Ice is for splinters only: what an icicle leaves (Chip).</summary>
    public enum RockTone
    {
        Pale = 0,
        Dark = 1,
        Ice = 2
    }

    /// <summary>
    /// The rocks that roll: broken blocks with flat faces and hard edges, no two of a group alike. Each is
    /// two or three lumps sticking out of one another, and each lump is what a handful of flat cuts
    /// leave of a solid (never a ball made rough, which goes on looking like a ball). The faces
    /// that look one way are dusted with snow, so pale ones flash past as a rock tumbles, and both stones glow a
    /// little, so they show in the headlamp and the fog. A rock is about a metre in radius, longest along x,
    /// the axis it rolls about; whoever draws it scales it. Support is how far it reaches in any
    /// direction, for a body that turns over its own corners. Engine-free.
    /// </summary>
    public static class RollingRockArt
    {
        /// <summary>How many different rocks there are, of each size.</summary>
        public const int Variants = 8;

        /// <summary>Triangles of one rock at most, and of a small one.</summary>
        public const int MaxTriangles = 120, SmallMaxTriangles = 60;

        /// <summary>The furthest corner of a rock, in its radii.</summary>
        public const float Reach = 1.12f;

        /// <summary>Part names: the stone and the snow on it. A small rock is all stone, a little paler.</summary>
        public const string StonePart = "RollingStone";
        public const string DustPart = "RollingStoneSnow";

        // A face is dusted when it looks within about 37 degrees of the rock's snowy side
        private const float DustCos = 0.8f;

        // Their glow as a share of their colour: little, but enough to show in the dark and the fog
        private const float StoneGlow = 0.12f, DustGlow = 0.2f;
        private const float StoneSmoothness = 0.15f, DustSmoothness = 0.3f;

        // How much of the snow's colour a small rock takes
        private const float SmallPaler = 0.22f;

        private static readonly ArtColor PaleStone = new ArtColor(0.60f, 0.58f, 0.55f);
        private static readonly ArtColor DarkStone = new ArtColor(0.42f, 0.40f, 0.38f);
        private static readonly ArtColor Dust = new ArtColor(0.84f, 0.87f, 0.92f);

        // One lump: how many cuts make it, how deep they go (of its radius), its stretch, size and place
        private struct Lump
        {
            public int Cuts;
            public float DepthMin, DepthMax;
            public Vec3 Stretch;
            public float Size;
            public Vec3 At;
        }

        private struct Face
        {
            public Vec3 Normal;
            public Vec3[] Corners;      // in order round it
        }

        private sealed class Shape
        {
            public Face[] Faces;
            public Vec3[] Corners;      // each once
        }

        private const int Seed = 7919;

        // Built on first use and never changed: the big ones, then the small ones
        private static Shape[] _shapes;

        private static Shape ShapeOf(int variant, bool small)
        {
            Shape[] shapes = _shapes;
            if (shapes == null)
            {
                shapes = new Shape[2 * Variants];
                for (int i = 0; i < shapes.Length; i++) shapes[i] = Make(i % Variants, i >= Variants);
                _shapes = shapes;
            }
            int at = variant % Variants;
            if (at < 0) at += Variants;
            return shapes[small ? at + Variants : at];
        }

        /// <summary>Rock variant (wrapped into 0 to Variants - 1) of a radius of one metre; a small one has fewer faces and one part.</summary>
        public static ArtModel Build(int variant, bool small, RockTone tone)
        {
            Shape shape = ShapeOf(variant, small);
            ArtColor stone = tone == RockTone.Dark ? DarkStone : PaleStone;
            if (small) stone = ArtColor.Lerp(stone, Dust, SmallPaler);
            Vec3 snowy = SnowySide(variant);

            var builder = new ModelBuilder("RollingRock");
            foreach (Face face in shape.Faces)
            {
                if (!small && Vec3.Dot(face.Normal, snowy) > DustCos) builder.Paint(DustPart, Dust, Dust.Scaled(DustGlow), DustSmoothness);
                else builder.Paint(StonePart, stone, stone.Scaled(StoneGlow), StoneSmoothness).Texture(ArtTexture.Rock);

                for (int i = 2; i < face.Corners.Length; i++)
                {
                    builder.Triangle(face.Corners[0], face.Corners[i - 1], face.Corners[i], face.Normal);
                }
            }
            return builder.Build();
        }

        /// <summary>A splinter of the same stone, one metre long: four faces, one part.</summary>
        public static ArtModel Chip(RockTone tone)
        {
            bool ice = tone == RockTone.Ice;
            ArtColor stone = ice ? IcicleArt.Pale : ArtColor.Lerp(tone == RockTone.Dark ? DarkStone : PaleStone, Dust, SmallPaler);
            var a = new Vec3(-0.5f, -0.12f, -0.2f);
            var b = new Vec3(0.5f, -0.18f, -0.05f);
            var c = new Vec3(-0.1f, -0.1f, 0.38f);
            var d = new Vec3(-0.05f, 0.3f, 0.02f);
            var builder = new ModelBuilder("RockChip");
            if (ice) builder.Paint(IcicleArt.PalePart, stone, IcicleArt.PaleGlow, IcicleArt.Smoothness);
            else builder.Paint(StonePart, stone, stone.Scaled(StoneGlow), StoneSmoothness).Texture(ArtTexture.Rock);
            Vec3 middle = (a + b + c + d) * 0.25f;
            builder.Triangle(a, b, c, (a + b + c) * (1f / 3f) - middle);
            builder.Triangle(a, b, d, (a + b + d) * (1f / 3f) - middle);
            builder.Triangle(b, c, d, (b + c + d) * (1f / 3f) - middle);
            builder.Triangle(c, a, d, (c + a + d) * (1f / 3f) - middle);
            return builder.Build();
        }

        /// <summary>How far a rock reaches from its middle in a direction of its own space (one metre long), in its radii.</summary>
        public static float Support(int variant, bool small, Vec3 direction)
        {
            Vec3[] corners = ShapeOf(variant, small).Corners;
            float furthest = 0f;
            for (int i = 0; i < corners.Length; i++)
            {
                float reach = corners[i].X * direction.X + corners[i].Y * direction.Y + corners[i].Z * direction.Z;
                if (reach > furthest) furthest = reach;
            }
            return furthest;
        }

        // The direction a rock's snow lies on
        private static Vec3 SnowySide(int variant)
        {
            float around = variant * 2.4f;
            return new Vec3(0.35f * MathF.Sin(variant * 1.7f), MathF.Cos(around), MathF.Sin(around)).Normalized();
        }

        #region Shapes

        // The characters of the eight: blocks, slabs, wedges, a long shard, a cluster. Each lump is turned
        // and cut by its variant's own seed
        private static void Describe(int variant, bool small, List<Lump> lumps)
        {
            int cuts = small ? 10 : 14;
            switch (variant)
            {
                case 0:     // a block with a corner standing out
                    Add(lumps, cuts, 0.62f, 0.90f, 1f, 0.82f, 0.92f, 1f, 0f, 0f, 0f);
                    Add(lumps, 9, 0.60f, 0.95f, 1f, 1f, 1f, 0.58f, 0.34f, 0.36f, -0.28f);
                    if (!small) Add(lumps, 8, 0.60f, 0.95f, 1f, 1f, 1f, 0.44f, -0.50f, -0.28f, 0.42f);
                    break;
                case 1:     // a thick slab, stepped
                    Add(lumps, cuts, 0.62f, 0.92f, 1f, 0.62f, 0.95f, 1f, 0f, -0.12f, 0f);
                    Add(lumps, 10, 0.62f, 0.95f, 1.1f, 0.65f, 0.9f, 0.68f, -0.24f, 0.24f, 0.12f);
                    if (!small) Add(lumps, 8, 0.60f, 0.95f, 1f, 0.8f, 1f, 0.40f, 0.52f, 0.12f, -0.42f);
                    break;
                case 2:     // a wedge
                    Add(lumps, cuts - 3, 0.48f, 0.95f, 1.05f, 0.95f, 0.80f, 1f, 0f, 0f, 0f);
                    Add(lumps, 9, 0.60f, 0.95f, 1f, 0.8f, 1f, 0.58f, -0.40f, -0.32f, 0.30f);
                    if (!small) Add(lumps, 8, 0.60f, 0.95f, 1.2f, 0.7f, 1f, 0.42f, 0.42f, 0.40f, 0.28f);
                    break;
                case 3:     // a long shard with a splinter beside it
                    Add(lumps, cuts, 0.60f, 0.92f, 1.15f, 0.68f, 0.62f, 1f, 0f, 0f, 0f);
                    Add(lumps, 8, 0.60f, 0.95f, 1.3f, 0.7f, 0.8f, 0.60f, 0.30f, 0.24f, 0.26f);
                    if (!small) Add(lumps, 8, 0.60f, 0.95f, 1f, 0.8f, 1f, 0.44f, -0.56f, -0.12f, -0.24f);
                    break;
                case 4:     // two blocks grown together
                    Add(lumps, cuts, 0.62f, 0.92f, 0.80f, 0.95f, 0.88f, 0.95f, -0.32f, 0.05f, 0f);
                    Add(lumps, small ? 9 : 12, 0.62f, 0.92f, 0.82f, 0.85f, 1f, 0.80f, 0.40f, -0.12f, 0.10f);
                    break;
                case 5:     // a chunk bitten off square
                    Add(lumps, cuts - 2, 0.52f, 0.92f, 0.95f, 0.88f, 1f, 1f, 0f, 0f, 0f);
                    Add(lumps, 9, 0.60f, 0.90f, 1.2f, 0.8f, 0.8f, 0.56f, 0.36f, -0.42f, 0.18f);
                    if (!small) Add(lumps, 8, 0.60f, 0.95f, 1f, 1f, 1f, 0.42f, -0.34f, 0.46f, 0.26f);
                    break;
                case 6:     // a leaning slab across a block
                    Add(lumps, cuts, 0.62f, 0.92f, 0.90f, 0.82f, 0.82f, 0.95f, 0.10f, 0f, 0f);
                    Add(lumps, 10, 0.65f, 0.95f, 1.3f, 0.62f, 0.9f, 0.64f, -0.16f, 0.26f, -0.14f);
                    if (!small) Add(lumps, 8, 0.60f, 0.95f, 1f, 1f, 0.8f, 0.42f, 0.46f, -0.36f, 0.30f);
                    break;
                default:    // a cluster of three
                    Add(lumps, cuts - 1, 0.62f, 0.92f, 0.95f, 0.82f, 0.82f, 0.88f, 0.16f, 0.10f, -0.06f);
                    Add(lumps, 10, 0.60f, 0.95f, 1f, 0.9f, 1f, 0.64f, -0.40f, -0.24f, 0.22f);
                    if (!small) Add(lumps, 9, 0.60f, 0.95f, 1f, 1f, 0.8f, 0.50f, 0.32f, -0.38f, -0.30f);
                    break;
            }
        }

        private static void Add(List<Lump> lumps, int cuts, float depthMin, float depthMax, float sx, float sy, float sz,
            float size, float x, float y, float z)
        {
            lumps.Add(new Lump
            {
                Cuts = cuts, DepthMin = depthMin, DepthMax = depthMax, Stretch = new Vec3(sx, sy, sz), Size = size, At = new Vec3(x, y, z)
            });
        }

        private static Shape Make(int variant, bool small)
        {
            var random = new ArtRandom(Seed + variant * 613 + (small ? 97 : 0));
            var lumps = new List<Lump>();
            Describe(variant, small, lumps);
            var faces = new List<Face>();
            foreach (Lump lump in lumps) Cut(lump, ref random, faces);

            // About its own middle, and as big as its radius
            float reach = 0f;
            Vec3 min = faces[0].Corners[0], max = min;
            foreach (Face face in faces)
            {
                foreach (Vec3 c in face.Corners)
                {
                    min = new Vec3(Math.Min(min.X, c.X), Math.Min(min.Y, c.Y), Math.Min(min.Z, c.Z));
                    max = new Vec3(Math.Max(max.X, c.X), Math.Max(max.Y, c.Y), Math.Max(max.Z, c.Z));
                }
            }
            Vec3 middle = (min + max) * 0.5f;
            foreach (Face face in faces)
            {
                foreach (Vec3 c in face.Corners) reach = Math.Max(reach, (c - middle).Length);
            }

            var corners = new List<Vec3>();
            float scale = Reach / reach;
            foreach (Face face in faces)
            {
                for (int i = 0; i < face.Corners.Length; i++)
                {
                    Vec3 c = (face.Corners[i] - middle) * scale;
                    face.Corners[i] = c;
                    if (!Near(corners, c, 1e-3f)) corners.Add(c);
                }
            }
            return new Shape { Faces = faces.ToArray(), Corners = corners.ToArray() };
        }

        private static bool Near(List<Vec3> corners, Vec3 c, float within)
        {
            foreach (Vec3 known in corners)
            {
                if ((known - c).Length < within) return true;
            }
            return false;
        }

        // What a lump's cuts leave of it: each cut's plane, trimmed by all the others, is one face
        private static void Cut(in Lump lump, ref ArtRandom random, List<Face> faces)
        {
            var normals = new Vec3[lump.Cuts];
            var depths = new float[lump.Cuts];
            for (int i = 0; i < lump.Cuts; i++)
            {
                normals[i] = Apart(ref random, normals, i);
                depths[i] = random.Range(lump.DepthMin, lump.DepthMax);
            }

            var polygon = new List<Vec3>();
            var trimmed = new List<Vec3>();
            for (int i = 0; i < lump.Cuts; i++)
            {
                Vec3 n = normals[i];
                Vec3 u = Vec3.Cross(n, MathF.Abs(n.Y) < 0.9f ? Vec3.Up : new Vec3(1f, 0f, 0f)).Normalized();
                Vec3 v = Vec3.Cross(n, u);
                const float wide = 5f;
                polygon.Clear();
                polygon.Add(n * depths[i] + (u + v) * wide);
                polygon.Add(n * depths[i] + (v - u) * wide);
                polygon.Add(n * depths[i] - (u + v) * wide);
                polygon.Add(n * depths[i] + (u - v) * wide);

                for (int j = 0; j < lump.Cuts && polygon.Count >= 3; j++)
                {
                    if (j == i) continue;
                    Trim(polygon, normals[j], depths[j], trimmed);
                    List<Vec3> swap = polygon;
                    polygon = trimmed;
                    trimmed = swap;
                }
                if (polygon.Count < 3) continue;

                var corners = new List<Vec3>(polygon.Count);
                foreach (Vec3 p in polygon)
                {
                    var placed = new Vec3(p.X * lump.Stretch.X, p.Y * lump.Stretch.Y, p.Z * lump.Stretch.Z) * lump.Size + lump.At;
                    if (!Near(corners, placed, 0.015f)) corners.Add(placed);    // corners all but on top of one another are one
                }
                if (corners.Count < 3) continue;

                var normal = new Vec3(n.X / lump.Stretch.X, n.Y / lump.Stretch.Y, n.Z / lump.Stretch.Z).Normalized();
                faces.Add(new Face { Normal = normal, Corners = corners.ToArray() });
            }
        }

        // A direction as far from those already picked as the best of a dozen: no two cuts make a sliver between them
        private static Vec3 Apart(ref ArtRandom random, Vec3[] picked, int count)
        {
            Vec3 best = Vec3.Up;
            float furthest = -1f;
            for (int k = 0; k < 12; k++)
            {
                float y = random.Range(-1f, 1f), turn = random.Range(0f, 2f * MathF.PI), flat = MathF.Sqrt(1f - y * y);
                var d = new Vec3(flat * MathF.Cos(turn), y, flat * MathF.Sin(turn));
                float nearest = 4f;
                for (int i = 0; i < count; i++) nearest = Math.Min(nearest, (d - picked[i]).Length);
                if (nearest <= furthest) continue;
                furthest = nearest;
                best = d;
            }
            return best;
        }

        // The part of a polygon on the inner side of a cut
        private static void Trim(List<Vec3> polygon, Vec3 normal, float depth, List<Vec3> output)
        {
            output.Clear();
            for (int i = 0; i < polygon.Count; i++)
            {
                Vec3 a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                float da = Vec3.Dot(a, normal) - depth, db = Vec3.Dot(b, normal) - depth;
                if (da <= 0f) output.Add(a);
                if ((da < 0f && db > 0f) || (da > 0f && db < 0f)) output.Add(Vec3.Lerp(a, b, da / (da - db)));
            }
        }

        #endregion
    }
}
