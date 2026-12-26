using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The forest bands and thickets of a chunk (ForestLayout) as two models in the chunk's own
    /// space, plus the trunks that can be hit. Each species is built once per variant and copied
    /// into the chunk's parts, turned and scaled, so a chunk of a hundred trees is five meshes.
    ///
    /// The trees are lighter cousins of the art kit's pine: a short trunk and tiers of boughs,
    /// each tier a cone closed underneath in its own green, with snow only where it shows past the
    /// tier above. Forest pine and fir wear the art kit's yellow greens, spruce a darker one, and
    /// a few bare broadleaf trees stand among them in brown. Saplings are young firs under 4 m. Now
    /// and then there is a blue spruce or a tall ponderosa (EvergreenArt). The needles of all of them
    /// are one part, coloured out of one small picture (NeedleColours).
    ///
    /// The canopy (the needles of every tree of 4 m or more, and the ponderosas' long bare trunks)
    /// casts shadows; the understorey (the other trunks and branches, saplings and the snow) does
    /// not, as each part is drawn whole into the shadow maps and these are thin or small.
    /// </summary>
    public static class ForestArt
    {
        /// <summary>Part names of the canopy, which casts shadows: all the needles, and the ponderosas' trunks.</summary>
        public const string NeedlesPart = "Needles";
        public const string OrangeBarkPart = "OrangeBark";

        /// <summary>What the tree line, whose trees are one green each, calls its needles (TreeLineArt).</summary>
        public const string PinePart = "PineNeedles";
        public const string SprucePart = "SpruceNeedles";
        public const string FirPart = "FirNeedles";

        /// <summary>
        /// Part names of the understorey, which does not. Its snow is GroundScatter.SnowPart, so it
        /// is drawn with the terrain's own snow material, as the drifts are.
        /// </summary>
        public const string BarkPart = "Bark";
        public const string SaplingPart = "SaplingNeedles";

        /// <summary>Trees this tall or more (m, scaled) cast shadows and have a trunk to hit.</summary>
        public const float TallTree = 4f;

        /// <summary>The most triangles a chunk's forest may have, canopy and understorey together.</summary>
        public const int MaxTriangles = 12500;

        /// <summary>A trunk's collider: radius per unit of the tree's scale, height and centre as shares of the tree's height.</summary>
        public const float TrunkRadius = 0.35f;
        public const float TrunkHeight = 0.6f;

        /// <summary>A trunk reaches this far below the foot of the tree (m), so it never shows a gap on a slope.</summary>
        public const float TrunkFoot = 0.4f;

        /// <summary>A trunk that can be hit, in the chunk's own space: a capsule standing upright.</summary>
        public struct Trunk
        {
            /// <summary>The capsule's centre.</summary>
            public float X, Y, Z;
            public float Radius;
            public float Height;
        }

        /// <summary>A chunk's forest, built.</summary>
        public sealed class ChunkForest
        {
            /// <summary>The needles of the tall trees and the ponderosas' trunks: casts shadows.</summary>
            public ArtModel Canopy;

            /// <summary>The other trunks and branches, saplings and the snow: casts none.</summary>
            public ArtModel Understorey;

            public readonly List<Trunk> Trunks = new List<Trunk>();

            /// <summary>How many trees were built, and how many were left out to stay inside MaxTriangles.</summary>
            public int Trees;
            public int LeftOut;

            /// <summary>The highest Keep of the trees left out, or -1 when none was.</summary>
            public float HighestKeepLeftOut = -1f;

            public int TriangleCount => Canopy.TriangleCount + Understorey.TriangleCount;
        }

        // Colours. The tall trees' needles take theirs from NeedleColours; the saplings share a green
        // with the art kit's pines, and the bark is its bark, so their materials are the same ones
        private static readonly ArtColor FirGreen = new ArtColor(0.26f, 0.46f, 0.17f);
        private static readonly ArtColor Bark = new ArtColor(0.34f, 0.24f, 0.16f);
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);

        // The tiers of a conifer overlap by this share of their height, and its crown runs from
        // CrownLow to CrownHigh of the tree's height over a trunk to TrunkTop
        private const float Overlap = 0.58f;
        private const float CrownLow = 0.14f;
        private const float CrownHigh = 0.95f;
        private const float TrunkTop = 0.28f;

        // Snow sits a little proud of the boughs, and is left off where less than this much of it shows (m)
        private const float SnowProud = 1.07f;
        private const float SnowLift = 0.03f;
        private const float SnowShows = 0.02f;

        private const int SpeciesCount = 7;
        private static readonly ArtModel[] Models = new ArtModel[SpeciesCount * ForestLayout.Variants];
        private static readonly float[] Heights = new float[SpeciesCount * ForestLayout.Variants];

        /// <summary>The model of a species' variant (any variant number wraps round), built once.</summary>
        public static ArtModel Model(ForestLayout.Species species, int variant)
        {
            int index = Index(species, variant);
            if (Models[index] == null)
            {
                Models[index] = Build(species, index % ForestLayout.Variants, out float height);
                Heights[index] = height;
            }
            return Models[index];
        }

        /// <summary>How tall a species' variant is before its scale (m): what its trunk's collider is measured from.</summary>
        public static float Height(ForestLayout.Species species, int variant)
        {
            Model(species, variant);
            return Heights[Index(species, variant)];
        }

        /// <summary>
        /// Builds a chunk's forest from its trees (world positions, ForestLayout), in the space of
        /// the chunk centred on (originX, originZ). groundHeight gives the snow's height at a
        /// chunk-local point. When the trees would come to more than MaxTriangles, the ones
        /// ForestLayout keeps last (a band's back row first) are left out.
        /// </summary>
        public static ChunkForest Build(List<ForestLayout.Tree> trees, double originX, double originZ,
            Func<float, float, float> groundHeight)
        {
            var forest = new ChunkForest
            {
                Canopy = new ArtModel { Name = "ForestCanopy" },
                Understorey = new ArtModel { Name = "ForestUnderstorey" }
            };
            ArtPart needles = AddPart(forest.Canopy, NeedlesPart, NeedleColours.Of(NeedleTone.Pine), NeedleColours.Smoothness);
            needles.Needles = true;
            ArtPart orange = AddPart(forest.Canopy, OrangeBarkPart, EvergreenArt.OrangeBark);
            orange.Texture = ArtTexture.Bark;
            ArtPart bark = AddPart(forest.Understorey, BarkPart, Bark);
            bark.Texture = ArtTexture.Bark;
            ArtPart sapling = AddPart(forest.Understorey, SaplingPart, FirGreen);
            ArtPart snow = AddPart(forest.Understorey, GroundScatter.SnowPart, Snow, 0.3f);
            if (trees == null || trees.Count == 0 || groundHeight == null) return forest;

            // The trees ForestLayout keeps first come first, in a fixed order
            var order = new int[trees.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) =>
            {
                int byKeep = trees[b].Keep.CompareTo(trees[a].Keep);
                return byKeep != 0 ? byKeep : a.CompareTo(b);
            });

            int triangles = 0;
            for (int n = 0; n < order.Length; n++)
            {
                ForestLayout.Tree tree = trees[order[n]];
                ArtModel model = Model(tree.Species, tree.Variant);
                if (triangles + model.TriangleCount > MaxTriangles)
                {
                    forest.LeftOut++;
                    forest.HighestKeepLeftOut = MathF.Max(forest.HighestKeepLeftOut, tree.Keep);
                    continue;
                }

                float x = (float)(tree.X - originX);
                float z = (float)(tree.Z - originZ);
                float y = groundHeight(x, z);
                if (float.IsNaN(y) || float.IsInfinity(y)) continue;

                float scale = tree.Scale > 0f ? tree.Scale : 1f;
                float yaw = tree.Yaw * (MathF.PI / 180f);
                float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw);

                for (int p = 0; p < model.Parts.Count; p++)
                {
                    ArtPart from = model.Parts[p];
                    ArtPart to;
                    if (from.Name == BarkPart) to = bark;
                    else if (from.Name == GroundScatter.SnowPart) to = snow;
                    else if (from.Name == SaplingPart) to = sapling;
                    else if (from.Name == OrangeBarkPart) to = orange;
                    else to = needles;

                    to.CarryUvs(from, 0, from.Vertices.Count);
                    for (int v = 0; v < from.Vertices.Count; v++)
                    {
                        Vec3 a = from.Vertices[v];
                        Vec3 normal = from.Normals[v];
                        to.Vertices.Add(new Vec3(x + (cos * a.X + sin * a.Z) * scale, y + a.Y * scale, z + (cos * a.Z - sin * a.X) * scale));
                        to.Normals.Add(new Vec3(cos * normal.X + sin * normal.Z, normal.Y, cos * normal.Z - sin * normal.X));
                    }
                }

                triangles += model.TriangleCount;
                forest.Trees++;

                float height = Height(tree.Species, tree.Variant) * scale;
                if (height >= TallTree)
                {
                    forest.Trunks.Add(new Trunk
                    {
                        X = x,
                        Y = y + height * TrunkHeight * 0.5f,
                        Z = z,
                        Radius = TrunkRadius * scale,
                        Height = height * TrunkHeight
                    });
                }
            }

            return forest;
        }

        private static ArtPart AddPart(ArtModel model, string name, ArtColor color, float smoothness = 0.1f)
        {
            var part = new ArtPart { Name = name, Color = color, Emission = ArtColor.Black, Smoothness = smoothness, Metallic = 0f }.Borrow();
            model.Parts.Add(part);
            return part;
        }

        private static int Index(ForestLayout.Species species, int variant)
        {
            int s = (int)species;
            if (s < 0 || s >= SpeciesCount) s = 0;
            int v = ((variant % ForestLayout.Variants) + ForestLayout.Variants) % ForestLayout.Variants;
            return s * ForestLayout.Variants + v;
        }

        #region Species

        // A value from min to max by variant (0, 1 and 2 give min, the middle and max), the
        // spread of the crown turned a step on so tall and wide do not go together
        private static float Step(float min, float max, int variant)
        {
            return min + (max - min) * 0.5f * (variant % 3);
        }

        // How many boughs the tiers of a blue spruce have, from the ground up, and on how many of them snow lies
        private static readonly int[] BlueBoughs = { 6, 6, 5, 5, 4, 3 };
        private static readonly int[] BlueLoads = { 3, 3, 2, 2, 1, 0 };

        // The forest's names for the parts of a tree EvergreenArt draws
        private static EvergreenArt.Parts Named(string bark)
        {
            return new EvergreenArt.Parts { Bark = bark, Needles = NeedlesPart, Snow = GroundScatter.SnowPart, SnowSmoothness = 0.3f, Foot = TrunkFoot };
        }

        private static ArtModel Build(ForestLayout.Species species, int variant, out float height)
        {
            var b = new ModelBuilder(species.ToString() + variant);
            var random = new ArtRandom(701 + variant * 43 + (int)species * 1013);
            int turned = (variant + 1) % 3;

            switch (species)
            {
                case ForestLayout.Species.Spruce:
                    // A narrow dark spire
                    height = Step(10.0f, 11.5f, variant);
                    Conifer(b, ref random, height, Step(1.45f, 1.55f, turned), 6, 6, 0.22f, 0.86f, 0.62f, 0.20f, 5,
                        NeedleTone.Spruce);
                    break;
                case ForestLayout.Species.Fir:
                    // Full, blunt tiers
                    height = Step(6.7f, 7.8f, variant);
                    Conifer(b, ref random, height, Step(2.25f, 2.40f, turned), 5, 7, 0.42f, 0.70f, 0.58f, 0.24f, 5,
                        NeedleTone.Fir);
                    break;
                case ForestLayout.Species.Sapling:
                    height = Step(1.65f, 2.7f, variant);
                    Conifer(b, ref random, height, Step(0.75f, 0.91f, variant), 3, 5, 0.30f, 0.60f, 0.72f, 0.05f, 3,
                        NeedleTone.Fir, true);
                    break;
                case ForestLayout.Species.Broadleaf:
                    height = Step(5.4f, 7.0f, variant);
                    Broadleaf(b, ref random, height, variant);
                    break;
                case ForestLayout.Species.BlueSpruce:
                    // Silver blue, whole to the snow
                    height = Step(8.6f, 10.2f, variant);
                    EvergreenArt.BlueSpruce(b, ref random, Named(BarkPart), NeedleTone.BlueSilver + variant, height, Step(2.10f, 2.24f, turned),
                        BlueBoughs, BlueLoads);
                    break;
                case ForestLayout.Species.Ponderosa:
                    // Head and shoulders above the rest
                    height = Step(13.2f, 15.2f, variant);
                    EvergreenArt.Ponderosa(b, ref random, Named(OrangeBarkPart), height, Step(2.55f, 2.75f, turned), 5, 0.34f, 4, 5, 1);
                    break;
                default:
                    height = Step(7.8f, 9.0f, variant);
                    Conifer(b, ref random, height, Step(1.80f, 1.92f, turned), 5, 6, 0.30f, 0.74f, 0.55f, 0.22f, 5,
                        NeedleTone.Pine);
                    break;
            }

            return b.Build();
        }

        /// <summary>
        /// A conifer after the art kit's pine: a trunk and tiers of boughs, the tiers overlapping
        /// and narrowing by taper toward the top. Each tier is a cone to a point, at the slope of
        /// a tier whose top is tierTop of its base (the next tier up hides the point), closed
        /// underneath in its own green (young: a sapling's, in a part of their own). Snow covers a
        /// tier from snowFrom of its height up, and is only built where it shows past the tier above.
        /// </summary>
        private static void Conifer(ModelBuilder b, ref ArtRandom random, float height, float spread, int tiers, int sides,
            float tierTop, float taper, float snowFrom, float trunkRadius, int trunkSides, NeedleTone tone, bool young = false)
        {
            b.Paint(BarkPart, Bark).Texture(ArtTexture.Bark).Tube(new Vec3(0f, -TrunkFoot, 0f), new Vec3(0f, height * TrunkTop, 0f), trunkRadius,
                trunkRadius * 0.65f, trunkSides, false, false);

            float crownBase = height * CrownLow;
            float spacing = (height * CrownHigh - crownBase) / (tiers - 1 + 1f / Overlap);
            float tierHeight = spacing / Overlap;

            var radius = new float[tiers];
            var turn = new float[tiers];
            for (int i = 0; i < tiers; i++)
            {
                radius[i] = spread * (1f - taper * i / (tiers - 1)) * random.Range(0.92f, 1.08f);
                turn[i] = random.Range(0f, 360f);
            }

            // Where each tier's point is: the top tier's at its own height; any other's inside the
            // tier above it, well short of that one's point
            var apex = new float[tiers];
            apex[tiers - 1] = tierHeight;
            for (int i = tiers - 2; i >= 0; i--)
            {
                apex[i] = MathF.Min(tierHeight / (1f - tierTop), spacing + 0.8f * apex[i + 1]);
            }

            float inner = MathF.Cos(MathF.PI / sides);
            for (int i = 0; i < tiers; i++)
            {
                bool last = i == tiers - 1;
                b.Push();
                b.Translate(0f, crownBase + i * spacing, 0f);
                b.RotateY(turn[i]);

                if (young) b.Paint(SaplingPart, FirGreen);
                else b.Paint(NeedlesPart, NeedleColours.Of(NeedleTone.Pine), NeedleColours.Smoothness).Needles().Spot(NeedleColours.At(tone));
                b.Tube(Vec3.Zero, new Vec3(0f, apex[i], 0f), radius[i], 0f, sides, false, false);
                Underside(b, radius[i], sides);

                // The snow, from the snow line to a little over the point. Past the top tier it
                // shows only where it stands out from under the tier above (whose cross-section
                // is at least inner of its radius, however the two are turned)
                float from = tierHeight * snowFrom;
                float snowBase = radius[i] * (1f - from / apex[i]) * SnowProud + SnowLift;
                bool shows = last;
                if (!last)
                {
                    float at = MathF.Max(from, spacing);
                    float snowAt = snowBase * (1f - (at - from) / (apex[i] + 0.05f - from));
                    float above = radius[i + 1] * (1f - (at - spacing) / apex[i + 1]) * inner;
                    shows = from <= spacing - 0.15f || snowAt - above > SnowShows;
                }

                if (shows && from < apex[i])
                {
                    b.Paint(GroundScatter.SnowPart, Snow, 0.3f)
                        .Tube(new Vec3(0f, from, 0f), new Vec3(0f, apex[i] + 0.05f, 0f), snowBase, 0f, sides, false, false);
                }
                b.Pop();
            }
        }

        // A tier's flat underside: the polygon of its rim, facing down, in as few triangles as it takes
        private static void Underside(ModelBuilder b, float radius, int sides)
        {
            var down = new Vec3(0f, -1f, 0f);
            Vec3 first = Rim(radius, 0, sides);
            for (int k = 1; k < sides - 1; k++)
            {
                b.Triangle(first, Rim(radius, k, sides), Rim(radius, k + 1, sides), down);
            }
        }

        // Corner k of a tier's rim, where ModelBuilder.Tube puts it for an upright tube
        private static Vec3 Rim(float radius, int k, int sides)
        {
            float a = MathF.PI * 2f * k / sides;
            return new Vec3(MathF.Sin(a) * radius, 0f, MathF.Cos(a) * radius);
        }

        /// <summary>
        /// A bare broadleaf tree in winter: a trunk to half its height and a leader to the top,
        /// four or five limbs reaching up and out, two twigs off each, and a lump of snow in every
        /// other fork. All of it brown.
        /// </summary>
        private static void Broadleaf(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            float fork = height * 0.5f;
            b.Paint(BarkPart, Bark).Texture(ArtTexture.Bark);
            b.Tube(new Vec3(0f, -TrunkFoot, 0f), new Vec3(0f, fork, 0f), 0.22f, 0.13f, 6, false, false);
            b.Tube(new Vec3(0f, fork, 0f), new Vec3(random.Range(-0.3f, 0.3f), height, random.Range(-0.3f, 0.3f)), 0.13f, 0f, 4,
                false, false);

            int limbs = 4 + variant % 2;
            for (int i = 0; i < limbs; i++)
            {
                float yaw = 360f / limbs * i + random.Range(-20f, 20f);
                Vec3 from = new Vec3(0f, fork * random.Range(0.6f, 1.0f), 0f);
                Vec3 to = from + Heading(yaw, random.Range(32f, 52f)) * (height * random.Range(0.36f, 0.48f));
                b.Paint(BarkPart, Bark).Texture(ArtTexture.Bark).Tube(from, to, 0.10f, 0f, 4, false, false);

                for (int k = 0; k < 2; k++)
                {
                    Vec3 at = Vec3.Lerp(from, to, random.Range(0.45f, 0.9f));
                    Vec3 twig = at + Heading(yaw + random.Range(-60f, 60f), random.Range(12f, 55f)) * random.Range(0.9f, 1.5f);
                    b.Tube(at, twig, 0.035f, 0f, 3, false, false);
                }

                if (i % 2 == 0)
                {
                    Vec3 lump = Vec3.Lerp(from, to, 0.12f);
                    b.Paint(GroundScatter.SnowPart, Snow, 0.3f).Push().Translate(lump.X, lump.Y + 0.08f, lump.Z).Scale(1f, 0.45f, 1f);
                    Lump(b, 0.2f);
                    b.Pop();
                }
            }
        }

        // A direction yaw degrees round from +Z, tipped fromVertical degrees off straight up
        private static Vec3 Heading(float yaw, float fromVertical)
        {
            float y = yaw * (MathF.PI / 180f), v = fromVertical * (MathF.PI / 180f);
            return new Vec3(MathF.Sin(v) * MathF.Sin(y), MathF.Cos(v), MathF.Sin(v) * MathF.Cos(y));
        }

        // A lump of snow: an eight-faced ball of radius r
        private static void Lump(ModelBuilder b, float r)
        {
            var up = new Vec3(0f, r, 0f);
            var down = new Vec3(0f, -r, 0f);
            Vec3[] ring = { new Vec3(r, 0f, 0f), new Vec3(0f, 0f, r), new Vec3(-r, 0f, 0f), new Vec3(0f, 0f, -r) };
            for (int k = 0; k < 4; k++)
            {
                Vec3 a = ring[k], c = ring[(k + 1) % 4];
                b.Triangle(up, a, c, up + a + c);
                b.Triangle(down, a, c, down + a + c);
            }
        }

        #endregion
    }
}
