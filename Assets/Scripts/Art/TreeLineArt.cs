using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The tree line's tall forest (CourseMap.TreesInRect) as two models in a chunk's space plus a
    /// trunk capsule per tree. Three shapes, built once per variant at ReferenceHeight and scaled to
    /// each tree's height: Tall (edge trees, the tunnels' walls: a spruce with undersides on every
    /// tier, seen from below), Glade (lighter, an underside on the lowest tier) and Far (backing
    /// and filler rows: two open tiers). Every crown starts at CrownLow of the height, so the
    /// lowest boughs of an edge tree leaning 16 degrees into a tunnel are still 4.5 m over the
    /// corridor's centre. Part names and colours are ForestArt's, so the chunk draws them with
    /// the forest's materials. Light (the Low quality level, on a smaller budget) draws the edge
    /// trees in the Glade shape and the glade trees in the Far shape, so it keeps every tree
    /// there is to ride round and leaves out rows behind them. The wood by the ice river (IceRiverWood) has two
    /// shapes more, green down to the snow: Skirted (its edge) and Young (among its trunks), and on Light
    /// the edge in the Young shape and the young trees in one lighter still, Low. No UnityEngine.
    /// </summary>
    public static class TreeLineArt
    {
        /// <summary>The most triangles a chunk's tree line may have, canopy and understorey together.</summary>
        public const int MaxTriangles = 24000;

        /// <summary>The tree line is drawn while the camera is within this of a chunk's trees (m).</summary>
        public const float ShowDistance = 288f;

        /// <summary>The same two on the Low quality level, which phones run (with Build's light shapes).</summary>
        public const int LowMaxTriangles = 16000;
        public const float LowShowDistance = 224f;

        /// <summary>The height the shapes are built at (m); a tree is scaled by its Height over this.</summary>
        public const float ReferenceHeight = 24f;

        /// <summary>Where every crown starts, and how far its lowest tier spreads, as shares of the height.</summary>
        public const float CrownLow = 0.30f, CrownSpread = 0.18f;

        /// <summary>Triangles of each shape: Tall (edge trees), Glade, Far (backing and filler).</summary>
        public const int TallTriangles = 46, GladeTriangles = 31, FarTriangles = 14;

        /// <summary>And of the ice river's: Skirted (the wood's edge), Young, and Low (the young ones on Light).</summary>
        public const int SkirtedTriangles = 60, YoungTriangles = 26, LowTriangles = 14;

        /// <summary>
        /// A trunk's capsule (m): upright, CapsuleHeight tall, CapsuleRadius at 24 m (scaled with
        /// the tree, 0.4-0.6), reaching CapsuleSink below the tree's foot, which stands FootSink
        /// into the snow.
        /// </summary>
        public const float CapsuleHeight = 3.5f, CapsuleRadius = 0.5f, CapsuleSink = 0.2f, FootSink = 0.05f;

        /// <summary>A chunk's tree line, built.</summary>
        public sealed class ChunkTrees
        {
            /// <summary>The needles: casts shadows.</summary>
            public ArtModel Canopy;

            /// <summary>Trunks and snow: casts none.</summary>
            public ArtModel Understorey;

            /// <summary>One upright capsule per tree built, in the chunk's space.</summary>
            public readonly List<ForestArt.Trunk> Trunks = new List<ForestArt.Trunk>();

            /// <summary>How many trees were built, and how many were left out to stay inside the budget.</summary>
            public int Trees;
            public int LeftOut;

            /// <summary>The highest Keep of the trees left out, or -1 when none was.</summary>
            public float HighestKeepLeftOut = -1f;

            public int TriangleCount => Canopy.TriangleCount + Understorey.TriangleCount;
        }

        /// <summary>How many variants of each shape there are (TreeLineTree.Variant wraps round them).</summary>
        public const int Variants = 8;

        // ForestArt's colours and finishes, so the parts share the forest's materials
        private static readonly ArtColor PineGreen = new ArtColor(0.20f, 0.42f, 0.18f);
        private static readonly ArtColor FirGreen = new ArtColor(0.26f, 0.46f, 0.17f);
        private static readonly ArtColor SpruceGreen = new ArtColor(0.13f, 0.33f, 0.18f);
        private static readonly ArtColor Bark = new ArtColor(0.34f, 0.24f, 0.16f);
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private const float NeedleSmoothness = 0.1f;
        private const float SnowSmoothness = 0.3f;

        // The tiers of the Tall and Glade shapes at ReferenceHeight: bases, and their points' heights above them
        private static readonly float[] TierBase = { 7.2f, 12.5f, 17.3f };
        private static readonly float[] TierApex = { 8.2f, 7.2f, 6.7f };
        private static readonly float[] TallRadius = { 4.3f, 3.1f, 2.0f };
        private static readonly float[] GladeRadius = { 3.6f, 2.6f, 1.7f };

        // The Far shape's two open tiers: bases, points above them and radii
        private static readonly float[] FarBase = { 7.2f, 13.92f };
        private static readonly float[] FarApex = { 9.6f, 10.08f };
        private static readonly float[] FarRadius = { 4.0f, 2.6f };

        // The shapes that are green down to the snow: slim, so that a rider between two rows of them has room
        private static readonly float[] SkirtBase = { 0.8f, 6.2f, 11.6f, 16.8f }, SkirtApex = { 8.6f, 8.4f, 7.8f, 7.2f };
        private static readonly float[] SkirtRadius = { 2.95f, 2.5f, 1.9f, 1.25f };
        private static readonly float[] YoungBase = { 0.9f, 8.0f, 15.0f }, YoungApex = { 11.0f, 10.0f, 9.0f };
        private static readonly float[] YoungRadius = { 3.6f, 2.8f, 1.8f };
        private static readonly float[] LowBase = { 0.9f, 10.5f }, LowApex = { 13.5f, 13.5f }, LowRadius = { 3.6f, 2.5f };
        private const float SkirtTrunkTop = 4f;

        // Trunks: from TrunkFoot below the foot up to their top, base and top radius (ReferenceHeight)
        private const float TrunkFoot = 0.4f;
        private const float TallTrunkTop = 9.6f, GladeTrunkTop = 9.6f, FarTrunkTop = 8.4f;

        // The snow on a top tier: from this share of its height to just over its point, a little proud
        private const float TallSnowFrom = 0.6f, GladeSnowFrom = 0.55f, SkirtSnowFrom = 0.45f;
        private const float SnowProud = 1.07f;
        private const float SnowLift = 0.03f;

        // The snow on a lower tier: a band this high, up to just under the boughs above it
        private const float SnowBand = 1.9f, SnowBandUnder = 0.15f;

        // The capsule's radius, whatever the tree's height (m)
        private const float CapsuleMinRadius = 0.4f, CapsuleMaxRadius = 0.6f;

        private enum Shape
        {
            Tall,
            Glade,
            Far,
            Skirted,
            Young,
            Low
        }

        private const int ShapeCount = 6;
        private static readonly ArtModel[] Models = new ArtModel[ShapeCount * Variants];

        /// <summary>
        /// The second tier of a glade tree height metres tall, in its lighter shape when light: its base
        /// above the tree's foot, the height of its point above that base, and the radius of the base
        /// (m). Where birds sit.
        /// </summary>
        public static void GladeSecondTier(float height, bool light, out float baseY, out float apex, out float radius)
        {
            float scale = height / ReferenceHeight;
            baseY = (light ? FarBase : TierBase)[1] * scale;
            apex = (light ? FarApex : TierApex)[1] * scale;
            radius = (light ? FarRadius : GladeRadius)[1] * scale;
        }

        /// <summary>
        /// The model of a role's variant (any variant number wraps round), built once at
        /// ReferenceHeight; light gives the lighter shape the Low quality level draws it with.
        /// </summary>
        public static ArtModel Model(TreeLineRole role, int variant, bool light = false)
        {
            Shape shape = ShapeOf(role, light);
            int v = ((variant % Variants) + Variants) % Variants;
            int index = (int)shape * Variants + v;
            if (Models[index] == null) Models[index] = BuildModel(shape, v);
            return Models[index];
        }

        /// <summary>
        /// Builds a chunk's tree line from its trees (world positions, CourseMap.TreesInRect), in
        /// the space of the chunk centred on (originX, originZ), within MaxTriangles. groundHeight
        /// gives the snow's height at a chunk-local point.
        /// </summary>
        public static ChunkTrees Build(List<TreeLineTree> trees, double originX, double originZ,
            Func<float, float, float> groundHeight)
        {
            return Build(trees, originX, originZ, groundHeight, MaxTriangles);
        }

        /// <summary>
        /// As above within maxTriangles, with the light shapes when light. When the trees would
        /// come to more, the ones with the lowest Keep (filler, then backing) are left out, in a
        /// fixed order. The lists are borrowed: ArtModel.Release both models once they are meshes.
        /// </summary>
        public static ChunkTrees Build(List<TreeLineTree> trees, double originX, double originZ,
            Func<float, float, float> groundHeight, int maxTriangles, bool light = false)
        {
            var result = new ChunkTrees
            {
                Canopy = new ArtModel { Name = "TreeLineCanopy" },
                Understorey = new ArtModel { Name = "TreeLineUnderstorey" }
            };
            // In PartIndex's order
            ArtPart[] parts =
            {
                AddPart(result.Canopy, ForestArt.PinePart, PineGreen, NeedleSmoothness),
                AddPart(result.Canopy, ForestArt.SprucePart, SpruceGreen, NeedleSmoothness),
                AddPart(result.Canopy, ForestArt.FirPart, FirGreen, NeedleSmoothness),
                AddPart(result.Understorey, ForestArt.BarkPart, Bark, NeedleSmoothness),
                AddPart(result.Understorey, GroundScatter.SnowPart, Snow, SnowSmoothness)
            };
            parts[3].Texture = ArtTexture.Bark;
            if (trees == null || trees.Count == 0 || groundHeight == null) return result;

            // The trees kept first come first, in a fixed order
            var order = new int[trees.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) =>
            {
                int byKeep = trees[b].Keep.CompareTo(trees[a].Keep);
                return byKeep != 0 ? byKeep : a.CompareTo(b);
            });

            // Which trees fit, and how much room each part needs for them, so no list grows as it fills
            var built = new bool[order.Length];
            var room = new int[parts.Length];
            int triangles = 0;
            for (int n = 0; n < order.Length; n++)
            {
                TreeLineTree tree = trees[order[n]];
                ArtModel model = Model(tree.Role, tree.Variant, light);
                if (triangles + model.TriangleCount > maxTriangles)
                {
                    result.LeftOut++;
                    result.HighestKeepLeftOut = MathF.Max(result.HighestKeepLeftOut, tree.Keep);
                    continue;
                }
                triangles += model.TriangleCount;
                built[n] = true;

                for (int p = 0; p < model.Parts.Count; p++)
                {
                    room[PartIndex(model.Parts[p].Name)] += model.Parts[p].Vertices.Count;
                }
            }
            for (int p = 0; p < parts.Length; p++)
            {
                if (parts[p].Vertices.Capacity < room[p]) parts[p].Vertices.Capacity = room[p];
                if (parts[p].Normals.Capacity < room[p]) parts[p].Normals.Capacity = room[p];
            }
            result.Trunks.Capacity = order.Length - result.LeftOut;

            for (int n = 0; n < order.Length; n++)
            {
                if (!built[n]) continue;

                TreeLineTree tree = trees[order[n]];
                float x = (float)(tree.X - originX);
                float z = (float)(tree.Z - originZ);
                float ground = groundHeight(x, z);
                if (float.IsNaN(ground) || float.IsInfinity(ground)) continue;
                float foot = ground - FootSink;

                float height = (float)tree.Height;
                float scale = height > 0f ? height / ReferenceHeight : 1f;
                float yaw = (float)tree.Yaw * (MathF.PI / 180f);
                float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw);

                // The lean turns the tree about z through its foot, its top toward +x * LeanSide
                float lean = (float)tree.Lean * (MathF.PI / 180f);
                float side = tree.LeanSide < 0 ? -1f : (tree.LeanSide > 0 ? 1f : 0f);
                float leanCos = side != 0f ? MathF.Cos(lean) : 1f;
                float leanSin = side * MathF.Sin(lean);

                ArtModel model = Model(tree.Role, tree.Variant, light);
                for (int p = 0; p < model.Parts.Count; p++)
                {
                    ArtPart from = model.Parts[p];
                    ArtPart to = parts[PartIndex(from.Name)];

                    to.CarryUvs(from, 0, from.Vertices.Count);
                    for (int v = 0; v < from.Vertices.Count; v++)
                    {
                        Vec3 a = from.Vertices[v];
                        Vec3 normal = from.Normals[v];

                        float ax = (cos * a.X + sin * a.Z) * scale;
                        float ay = a.Y * scale;
                        float az = (cos * a.Z - sin * a.X) * scale;
                        to.Vertices.Add(new Vec3(x + ax * leanCos + ay * leanSin, foot + ay * leanCos - ax * leanSin, z + az));

                        float nx = cos * normal.X + sin * normal.Z;
                        float nz = cos * normal.Z - sin * normal.X;
                        to.Normals.Add(new Vec3(nx * leanCos + normal.Y * leanSin, normal.Y * leanCos - nx * leanSin, nz));
                    }
                }

                // Upright, its middle on the leaning trunk
                float rise = CapsuleHeight * 0.5f - CapsuleSink;
                result.Trees++;
                result.Trunks.Add(new ForestArt.Trunk
                {
                    X = x + rise * leanSin / leanCos,
                    Y = foot + rise,
                    Z = z,
                    Radius = Math.Clamp(CapsuleRadius * scale, CapsuleMinRadius, CapsuleMaxRadius),
                    Height = CapsuleHeight
                });
            }

            return result;
        }

        private static Shape ShapeOf(TreeLineRole role, bool light)
        {
            switch (role)
            {
                case TreeLineRole.Edge: return light ? Shape.Glade : Shape.Tall;
                case TreeLineRole.Glade: return light ? Shape.Far : Shape.Glade;
                case TreeLineRole.Bank: return light ? Shape.Young : Shape.Skirted;
                case TreeLineRole.Thicket: return light ? Shape.Low : Shape.Young;
                default: return Shape.Far;
            }
        }

        // Which of a chunk's parts a shape's part goes into: pine, spruce, fir, bark, snow
        private static int PartIndex(string name)
        {
            if (name == ForestArt.SprucePart) return 1;
            if (name == ForestArt.FirPart) return 2;
            if (name == ForestArt.BarkPart) return 3;
            if (name == GroundScatter.SnowPart) return 4;
            return 0;
        }

        private static ArtPart AddPart(ArtModel model, string name, ArtColor color, float smoothness)
        {
            var part = new ArtPart { Name = name, Color = color, Emission = ArtColor.Black, Smoothness = smoothness, Metallic = 0f };
            model.Parts.Add(part);
            return part.Borrow();
        }

        #region Shapes

        private static ArtModel BuildModel(Shape shape, int variant)
        {
            var b = new ModelBuilder("TreeLine" + shape + variant);
            var random = new ArtRandom(907 + variant * 41 + (int)shape * 1013);

            switch (shape)
            {
                case Shape.Tall:
                    // A tall dark spruce: every tier closed underneath, as the tunnels see them from below
                    b.Paint(ForestArt.BarkPart, Bark).Texture(ArtTexture.Bark).Tube(new Vec3(0f, -TrunkFoot, 0f), new Vec3(0f, TallTrunkTop, 0f), 0.45f, 0.28f, 5,
                        false, false);
                    Tiers(b, ref random, TierBase, TierApex, TallRadius, 6, 3, ForestArt.SprucePart, SpruceGreen, TallSnowFrom);
                    break;
                case Shape.Glade:
                    // A lighter fir column: only its lowest tier closed underneath
                    b.Paint(ForestArt.BarkPart, Bark).Texture(ArtTexture.Bark).Tube(new Vec3(0f, -TrunkFoot, 0f), new Vec3(0f, GladeTrunkTop, 0f), 0.38f, 0.24f, 4,
                        false, false);
                    Tiers(b, ref random, TierBase, TierApex, GladeRadius, 5, 1, ForestArt.FirPart, FirGreen, GladeSnowFrom);
                    break;
                case Shape.Skirted:
                    // A dark spruce with its boughs on the snow, and snow lying on three of its tiers
                    SkirtTrunk(b);
                    Tiers(b, ref random, SkirtBase, SkirtApex, SkirtRadius, 6, 0, ForestArt.SprucePart, SpruceGreen, SkirtSnowFrom, 2);
                    break;
                case Shape.Young:
                    SkirtTrunk(b);
                    Tiers(b, ref random, YoungBase, YoungApex, YoungRadius, 5, 0, ForestArt.FirPart, FirGreen, GladeSnowFrom);
                    break;
                case Shape.Low:
                    SkirtTrunk(b);
                    Tiers(b, ref random, LowBase, LowApex, LowRadius, 4, 0, ForestArt.FirPart, FirGreen, 0f);
                    break;
                default:
                    // The rows behind: two open tiers, no snow
                    b.Paint(ForestArt.BarkPart, Bark).Texture(ArtTexture.Bark).Tube(new Vec3(0f, -TrunkFoot, 0f), new Vec3(0f, FarTrunkTop, 0f), 0.40f, 0.26f, 3,
                        false, false);
                    Tiers(b, ref random, FarBase, FarApex, FarRadius, 4, 0, ForestArt.PinePart, PineGreen, 0f);
                    break;
            }

            return b.Build();
        }

        /// <summary>
        /// Tiers of boughs, each a cone to a point turned its own way, its radius varied by the
        /// variant. The lowest closedUnder tiers are closed underneath in their own green; snow
        /// covers the top tier from snowFrom of its height up (none when snowFrom is 0), and lies in a
        /// band under the next tier's boughs on the lowest banded ones.
        /// </summary>
        private static void Tiers(ModelBuilder b, ref ArtRandom random, float[] bases, float[] apex, float[] radii, int sides,
            int closedUnder, string part, ArtColor green, float snowFrom, int banded = 0)
        {
            for (int i = 0; i < bases.Length; i++)
            {
                float radius = radii[i] * random.Range(0.92f, 1.08f);
                float turn = random.Range(0f, 360f);

                b.Push();
                b.Translate(0f, bases[i], 0f);
                b.RotateY(turn);
                b.Paint(part, green, NeedleSmoothness).Tube(Vec3.Zero, new Vec3(0f, apex[i], 0f), radius, 0f, sides, false, false);
                if (i < closedUnder) Underside(b, radius, sides);
                if (i < banded)
                {
                    float top = bases[i + 1] - bases[i] + SnowBandUnder, low = top - SnowBand;
                    b.Paint(GroundScatter.SnowPart, Snow, SnowSmoothness).Tube(new Vec3(0f, low, 0f), new Vec3(0f, top, 0f),
                        radius * (1f - low / apex[i]) * SnowProud + SnowLift, radius * (1f - top / apex[i]) * SnowProud + SnowLift, sides, false, false);
                }

                if (snowFrom > 0f && i == bases.Length - 1)
                {
                    float from = apex[i] * snowFrom;
                    float snowBase = radius * (1f - snowFrom) * SnowProud + SnowLift;
                    b.Paint(GroundScatter.SnowPart, Snow, SnowSmoothness)
                        .Tube(new Vec3(0f, from, 0f), new Vec3(0f, apex[i] + 0.05f, 0f), snowBase, 0f, sides, false, false);
                }
                b.Pop();
            }
        }

        // The short trunk of a tree whose boughs hide the rest of it
        private static void SkirtTrunk(ModelBuilder b)
        {
            b.Paint(ForestArt.BarkPart, Bark).Texture(ArtTexture.Bark).Tube(new Vec3(0f, -TrunkFoot, 0f), new Vec3(0f, SkirtTrunkTop, 0f), 0.40f, 0.34f, 3, false, false);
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

        #endregion
    }
}
