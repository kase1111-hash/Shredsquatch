using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A rock outcrop where the wind scours a ridge bare: two or three warm grey boulders squashed
    /// into the snow, each with a cap of snow, on a skirt of bare earth with clumps of last year's
    /// grass round its foot. Warm grey and brown that still read from far off on a white slope.
    ///
    /// Each variant is built once and kept as pieces in the outcrop's own space (x across, z
    /// along, y up from the snow), which GroundItemsLayout copies into a chunk's model: every
    /// boulder settles into the snow on its own (so none floats on a slope), each grass clump
    /// stands on the snow at its own foot, and the skirt is draped over the snow vertex by
    /// vertex. The boulders are solid (each piece carries its box); the skirt and grass are not.
    /// </summary>
    public static class OutcropArt
    {
        /// <summary>How many different outcrops there are.</summary>
        public const int Variants = 8;

        /// <summary>
        /// Part names. The boulders' two greys and their snow (GroundScatter.SnowPart, drawn with
        /// the terrain's snow) cast shadows; the skirt shares the bark's material (the brief's
        /// earth brown is within a hundredth of it) and the grass is the brief's dry grass.
        /// </summary>
        public const string StonePart = "OutcropStone";
        public const string DarkStonePart = "OutcropStoneDark";
        public const string EarthPart = MarginWoodArt.BarkPart;
        public const string GrassPart = "ItemGrass";

        /// <summary>The lead boulder's radius ranges over this (m); the others are 45-75% of it.</summary>
        public const float LeadMin = 1.6f;
        public const float LeadMax = 2.6f;

        /// <summary>The earth skirt runs from this many lead radii out (in the snow) to SkirtTop (raised).</summary>
        public const float SkirtOuter = 1.9f;
        public const float SkirtTop = 1.25f;

        private const float SatelliteMin = 0.45f;
        private const float SatelliteMax = 0.75f;
        private const float SquashMin = 0.6f;
        private const float SquashMax = 0.8f;
        private const float Roughness = 0.22f;
        private const float Rise = 0.1f;            // a boulder's centre stands this many radii above the snow
        private const float CapRadius = 0.6f;       // of the boulder's radius
        private const float CapSquash = 0.35f;
        private const float CapLift = 0.78f;        // of the boulder's half height, above its centre
        private const int SkirtSides = 10;
        private const float SkirtBottom = -0.06f;   // the skirt's rim, under the snow
        private const float SkirtHeight = 0.24f;
        private const int Clumps = 4;
        private const int Blades = 7;

        // A box shrinks this much inside a boulder's own bounds and reaches no deeper than ColliderSink into the snow
        private const float ColliderShrink = 0.85f;
        private const float ColliderSink = 0.4f;

        // Warmer than the mountain's blue-grey boulders (vegetation brief, appendix B)
        private static readonly ArtColor StoneColor = new ArtColor(0.47f, 0.43f, 0.39f);
        private static readonly ArtColor DarkStoneColor = new ArtColor(0.37f, 0.34f, 0.31f);
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);

        // Dry grass (vegetation brief, appendix B) with the ground scatter's grass finish, so the
        // two share a material once the scatter's tufts take the same dry grass, as the brief asks
        private static readonly ArtColor GrassColor = new ArtColor(0.66f, 0.50f, 0.26f);
        private const float GrassSmoothness = 0.05f;

        /// <summary>
        /// One piece of an outcrop, standing on its own origin (the snow under it) in the
        /// outcrop's space. Settle is how far round its foot GroundItemsLayout looks for the
        /// lowest snow to stand it on (0: the snow at its foot). A solid piece has a box in its
        /// own space (centre and half size, square to the outcrop).
        /// </summary>
        public sealed class Piece
        {
            public ArtModel Model;
            public float X;
            public float Z;
            public float Settle;
            public bool Solid;
            public Vec3 SolidCentre;
            public Vec3 SolidHalf;
        }

        /// <summary>
        /// One variant: its boulders (rock and caps, solid), its grass clumps, and its skirt
        /// (draped). Reach is how far any of it reaches across the snow from the outcrop's centre.
        /// </summary>
        public sealed class Outcrop
        {
            public readonly List<Piece> Boulders = new List<Piece>();
            public readonly List<Piece> Clumps = new List<Piece>();
            public ArtModel Skirt;
            public float Lead;
            public float Reach;
            public int TriangleCount;
        }

        private static Outcrop[] _variants;

        /// <summary>Outcrop variant (wrapped into 0 to Variants - 1), built on first use and kept.</summary>
        public static Outcrop Get(int variant)
        {
            Outcrop[] variants = _variants;
            if (variants == null)
            {
                variants = new Outcrop[Variants];
                for (int i = 0; i < Variants; i++) variants[i] = Build(i);
                _variants = variants;
            }

            int index = variant % Variants;
            if (index < 0) index += Variants;
            return variants[index];
        }

        private static Outcrop Build(int variant)
        {
            var random = new ArtRandom(4243 + variant * 977);
            var outcrop = new Outcrop();

            // Leads from small to large across the variants, each a little off the even step
            float lead = LeadMin + (LeadMax - LeadMin) * ((variant + random.Range(0.1f, 0.9f)) / Variants);
            outcrop.Lead = lead;

            int rocks = variant % 3 == 0 ? 3 : random.Range(2, 4);
            float firstTurn = random.Range(0f, 360f);
            for (int i = 0; i < rocks; i++)
            {
                float radius = i == 0 ? lead : lead * random.Range(SatelliteMin, SatelliteMax);
                float squash = random.Range(SquashMin, SquashMax);
                float turn = random.Range(0f, 360f);

                // The others lean on the lead boulder, spread round it, and stay on the skirt
                float x = 0f, z = 0f;
                if (i > 0)
                {
                    float angle = (firstTurn + (i - 1) * random.Range(120f, 200f)) * (MathF.PI / 180f);
                    float far = Math.Max(0.8f * lead, 1.75f * lead - 1.1f * radius);
                    float distance = random.Range(0.8f * lead, far);
                    x = MathF.Sin(angle) * distance;
                    z = MathF.Cos(angle) * distance;
                }

                outcrop.Boulders.Add(Boulder(i, radius, squash, turn, x, z, variant * 5 + i));
            }

            for (int i = 0; i < Clumps; i++)
            {
                float angle = (firstTurn + 45f + i * 90f + random.Range(-25f, 25f)) * (MathF.PI / 180f);
                float distance = lead * random.Range(1.3f, 1.8f);
                outcrop.Clumps.Add(Clump(ref random, MathF.Sin(angle) * distance, MathF.Cos(angle) * distance));
            }

            outcrop.Skirt = Skirt(lead);

            // How far it all reaches, and what it costs to draw
            float reach = 0f;
            int triangles = outcrop.Skirt.TriangleCount;
            Grow(outcrop.Skirt, 0f, 0f, ref reach);
            for (int i = 0; i < outcrop.Boulders.Count; i++)
            {
                Piece piece = outcrop.Boulders[i];
                Grow(piece.Model, piece.X, piece.Z, ref reach);
                triangles += piece.Model.TriangleCount;
            }
            for (int i = 0; i < outcrop.Clumps.Count; i++)
            {
                Piece piece = outcrop.Clumps[i];
                Grow(piece.Model, piece.X, piece.Z, ref reach);
                triangles += piece.Model.TriangleCount;
            }
            outcrop.Reach = reach;
            outcrop.TriangleCount = triangles;
            return outcrop;
        }

        /// <summary>
        /// A faceted, roughened ball squashed into the snow (its centre Rise radii above it), with
        /// a flat cap of snow on its crown, and the box that makes it solid.
        /// </summary>
        private static Piece Boulder(int index, float radius, float squash, float turn, float x, float z, int seed)
        {
            var b = new ModelBuilder("OutcropBoulder");
            float centre = radius * Rise;

            if (index % 2 == 0) b.Paint(StonePart, StoneColor).Texture(ArtTexture.Rock);
            else b.Paint(DarkStonePart, DarkStoneColor).Texture(ArtTexture.Rock);
            b.Push().Translate(0f, centre, 0f).RotateY(turn).Scale(1f, squash, 1f).Ball(radius, 1, Roughness, seed).Pop();

            b.Paint(GroundScatter.SnowPart, SnowColor, 0.3f);
            b.Push().Translate(0f, centre + radius * squash * CapLift, 0f).RotateY(turn + 30f).Scale(1f, CapSquash, 1f)
                .Ball(radius * CapRadius, 0, 0.2f, seed + 50).Pop();

            ArtModel model = b.Build();
            model.Bounds(out Vec3 min, out Vec3 max);
            float bottom = Math.Max(min.Y, -ColliderSink);
            return new Piece
            {
                Model = model,
                X = x,
                Z = z,
                Settle = radius * 0.8f,
                Solid = true,
                SolidCentre = new Vec3((min.X + max.X) * 0.5f, (bottom + max.Y) * 0.5f, (min.Z + max.Z) * 0.5f),
                SolidHalf = new Vec3((max.X - min.X) * 0.5f * ColliderShrink, (max.Y - bottom) * 0.5f,
                    (max.Z - min.Z) * 0.5f * ColliderShrink)
            };
        }

        /// <summary>A clump of dry grass: thin blades leaning this way and that, their feet in the snow.</summary>
        private static Piece Clump(ref ArtRandom random, float x, float z)
        {
            var b = new ModelBuilder("OutcropGrass");
            b.Paint(GrassPart, GrassColor, GrassSmoothness);
            for (int k = 0; k < Blades; k++)
            {
                var foot = new Vec3(random.Range(-0.12f, 0.12f), -0.03f, random.Range(-0.12f, 0.12f));
                float heading = random.Range(0f, 360f) * (MathF.PI / 180f);
                float lean = random.Range(5f, 28f) * (MathF.PI / 180f);
                float length = random.Range(0.45f, 0.9f);
                var tip = foot + new Vec3(MathF.Sin(heading) * MathF.Sin(lean), MathF.Cos(lean), MathF.Cos(heading) * MathF.Sin(lean)) * length;
                b.Tube(foot, tip, 0.04f, 0f, 3, false, false);
            }
            return new Piece { Model = b.Build(), X = x, Z = z };
        }

        /// <summary>
        /// A ring of bare earth round the boulders: a low ten-sided frustum from SkirtOuter lead
        /// radii (just under the snow) up to SkirtTop, flat on top. Drawn draped, so its y is
        /// height above the snow wherever each corner lands.
        /// </summary>
        private static ArtModel Skirt(float lead)
        {
            var b = new ModelBuilder("OutcropSkirt");
            b.Paint(EarthPart, MarginWoodArt.BarkColor).Texture(ArtTexture.Bark);
            b.Plain(true);      // earth, in the logs' colour and part
            b.Push().Translate(0f, SkirtBottom, 0f).Cone(lead * SkirtOuter, lead * SkirtTop, SkirtHeight, SkirtSides, false, true).Pop();
            return b.Build();
        }

        // Widens reach to every vertex of a piece standing at (x, z)
        private static void Grow(ArtModel model, float x, float z, ref float reach)
        {
            for (int p = 0; p < model.Parts.Count; p++)
            {
                List<Vec3> vertices = model.Parts[p].Vertices;
                for (int i = 0; i < vertices.Count; i++)
                {
                    float dx = vertices[i].X + x, dz = vertices[i].Z + z;
                    float d = MathF.Sqrt(dx * dx + dz * dz);
                    if (d > reach) reach = d;
                }
            }
        }
    }
}
