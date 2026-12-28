using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The tree line as the art builds it (TreeLineArt): three small sound shapes, and the lighter
    /// ones the Low quality level draws; a chunk of it inside its triangle budget however dense
    /// (the edge and glade trees kept first), and inside the Low quality level's with every edge
    /// and glade tree still there; the lowest boughs of the tunnels' edge trees well over the
    /// clear line down the middle, in either shape; a trunk capsule per tree from under the snow
    /// to over a rider's head; an upright tree inside its spread; the forest's own part names
    /// and finishes.
    /// </summary>
    [TestFixture]
    public class TreeLineArtTests
    {
        private const int Seed = 42;
        private const double ChunkSize = 256;

        private static readonly TreeLineRole[] Roles = { TreeLineRole.Edge, TreeLineRole.Backing, TreeLineRole.Filler, TreeLineRole.Glade, TreeLineRole.Bank, TreeLineRole.Thicket };

        private static float Ground(float x, float z)
        {
            return -0.3f * z + 2.0f * MathF.Sin(x * 0.029f) * MathF.Cos(z * 0.023f);
        }

        private static List<TreeLineTree> ChunkTrees(int seed, int cx, int cz)
        {
            var trees = new List<TreeLineTree>();
            double x = cx * ChunkSize, z = cz * ChunkSize;
            CourseMap.TreesInRect(seed, x - ChunkSize / 2, z - ChunkSize / 2, x + ChunkSize / 2, z + ChunkSize / 2, trees);
            return trees;
        }

        // The triangles every tree of a chunk would take, or only its edge and glade trees
        private static int Wanted(List<TreeLineTree> trees, bool light = false, bool edgesAndGlades = false)
        {
            int triangles = 0;
            foreach (TreeLineTree tree in trees)
            {
                if (edgesAndGlades && tree.Role != TreeLineRole.Edge && tree.Role != TreeLineRole.Glade) continue;
                triangles += TreeLineArt.Model(tree.Role, tree.Variant, light).TriangleCount;
            }
            return triangles;
        }

        // A row of chunks well inside the first cycle's tree line
        private static readonly int Middle = CourseRows.First(CourseSection.TreeLine) + 2;

        // The chunk of the first cycle's tree line whose trees would take the most triangles
        private static (int X, int Z) Densest(int seed)
        {
            (int X, int Z) densest = (0, 0);
            int most = -1;
            for (int cz = CourseRows.First(CourseSection.TreeLine); cz <= CourseRows.Last(CourseSection.TreeLine); cz++)
            {
                for (int cx = -5; cx <= 4; cx++)
                {
                    int wanted = Wanted(ChunkTrees(seed, cx, cz));
                    if (wanted <= most) continue;
                    most = wanted;
                    densest = (cx, cz);
                }
            }
            return densest;
        }

        private static bool IsNeedles(string part)
        {
            return part == ForestArt.PinePart || part == ForestArt.SprucePart || part == ForestArt.FirPart;
        }

        [Test]
        public void Shapes_AreSmallSoundModels()
        {
            foreach (bool light in new[] { false, true })
            {
                foreach (TreeLineRole role in Roles)
                {
                    // Light draws an edge tree as a glade tree, and a glade tree as one of the rows behind
                    int expected = role == TreeLineRole.Edge ? (light ? TreeLineArt.GladeTriangles : TreeLineArt.TallTriangles)
                        : role == TreeLineRole.Glade ? (light ? TreeLineArt.FarTriangles : TreeLineArt.GladeTriangles)
                        : role == TreeLineRole.Bank ? (light ? TreeLineArt.YoungTriangles : TreeLineArt.SkirtedTriangles)
                        : role == TreeLineRole.Thicket ? (light ? TreeLineArt.LowTriangles : TreeLineArt.YoungTriangles)
                        : TreeLineArt.FarTriangles;
                    for (int variant = 0; variant < TreeLineArt.Variants; variant++)
                    {
                        ArtModel model = TreeLineArt.Model(role, variant, light);
                        string where = role + " " + variant + (light ? " light" : "");
                        Assert.AreEqual(expected, model.TriangleCount, where);
                        Assert.AreSame(model, TreeLineArt.Model(role, variant + TreeLineArt.Variants, light), where + " wraps round");
                        if (light && role == TreeLineRole.Edge) Assert.AreSame(TreeLineArt.Model(TreeLineRole.Glade, variant), model, where);
                        if (light && role == TreeLineRole.Glade) Assert.AreSame(TreeLineArt.Model(TreeLineRole.Backing, variant), model, where);
                        if (role == TreeLineRole.Backing || role == TreeLineRole.Filler)
                        {
                            Assert.AreSame(TreeLineArt.Model(role, variant), model, where + ": the rows behind are as light as they go");
                        }

                        foreach (ArtPart part in model.Parts)
                        {
                            Assert.AreEqual(0, part.Vertices.Count % 3, where);
                            Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);
                            for (int i = 0; i < part.Vertices.Count; i += 3)
                            {
                                Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                                Vec3 face = Vec3.Cross(b - a, c - a);
                                Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                                Assert.Greater(Vec3.Dot(face.Normalized(), part.Normals[i]), 0.999f, where + " winding");
                            }
                        }
                    }
                }
            }
            Assert.AreEqual(46, TreeLineArt.TallTriangles);
            Assert.AreEqual(31, TreeLineArt.GladeTriangles);
            Assert.AreEqual(14, TreeLineArt.FarTriangles);
            Assert.AreEqual(60, TreeLineArt.SkirtedTriangles);
            Assert.AreEqual(26, TreeLineArt.YoungTriangles);
            Assert.AreEqual(14, TreeLineArt.LowTriangles);
        }

        [Test]
        public void TheRiversTrees_AreGreenDownToTheSnow()
        {
            foreach (bool light in new[] { false, true })
            foreach (TreeLineRole role in new[] { TreeLineRole.Bank, TreeLineRole.Thicket })
            {
                for (int variant = 0; variant < TreeLineArt.Variants; variant++)
                {
                    float lowest = float.MaxValue, highest = 0f;
                    foreach (ArtPart part in TreeLineArt.Model(role, variant, light).Parts)
                    {
                        if (!IsNeedles(part.Name)) continue;
                        foreach (Vec3 v in part.Vertices)
                        {
                            lowest = Math.Min(lowest, v.Y);
                            highest = Math.Max(highest, v.Y);
                        }
                    }
                    Assert.That(lowest, Is.InRange(0.3f, 1.2f), $"{role} {variant}, light {light}: its lowest boughs");
                    Assert.AreEqual(TreeLineArt.ReferenceHeight, highest, 0.8f, $"{role} {variant}, light {light}: its top");
                }
            }
        }

        [Test]
        public void ReleasedLists_AreUsedAgain_WithTheSameTreesInThem()
        {
            List<TreeLineTree> trees = ChunkTrees(Seed, 0, Middle);
            TreeLineArt.ChunkTrees first = TreeLineArt.Build(trees, 0, Middle * ChunkSize, Ground);
            var spruce = new List<Vec3>(first.Canopy.Parts[1].Vertices);
            List<Vec3> list = first.Canopy.Parts[1].Vertices;
            first.Canopy.Release();
            first.Understorey.Release();
            Assert.AreEqual(0, first.Canopy.TriangleCount, "given back");

            TreeLineArt.ChunkTrees again = TreeLineArt.Build(trees, 0, Middle * ChunkSize, Ground);
            CollectionAssert.AreEqual(spruce, again.Canopy.Parts[1].Vertices);
            bool reused = false;
            foreach (ArtModel model in new[] { again.Canopy, again.Understorey }) foreach (ArtPart part in model.Parts) reused |= ReferenceEquals(part.Vertices, list) || ReferenceEquals(part.Normals, list);
            Assert.IsTrue(reused, "the same lists filled again");
            again.Canopy.Release();
            again.Understorey.Release();
        }

        [Test]
        public void TheDensestChunk_StaysInsideItsBudget_KeepingTheEdgesAndGlades()
        {
            foreach (int seed in new[] { Seed, 1, 2026 })
            {
                (int cx, int cz) = Densest(seed);
                List<TreeLineTree> trees = ChunkTrees(seed, cx, cz);
                string at = $"seed {seed} chunk ({cx}, {cz}), {trees.Count} trees wanting {Wanted(trees)} triangles";

                TreeLineArt.ChunkTrees built = TreeLineArt.Build(trees, cx * ChunkSize, cz * ChunkSize, Ground);
                Assert.LessOrEqual(built.TriangleCount, TreeLineArt.MaxTriangles, at);
                Assert.Greater(built.TriangleCount, TreeLineArt.MaxTriangles - 100, at + ": the budget is used");
                Assert.Greater(built.LeftOut, 0, at + ": the densest chunk needs the budget");
                Assert.LessOrEqual(built.HighestKeepLeftOut, CourseMap.BackingKeep, at + ": an edge or glade tree was left out");
                Assert.AreEqual(trees.Count - built.LeftOut, built.Trees, at);
                Assert.AreEqual(built.Trees, built.Trunks.Count, at);

                foreach (ArtPart part in built.Canopy.Parts) Assert.Less(part.TriangleCount, 21845, at + " a mesh past 65,535 vertices");
                foreach (ArtPart part in built.Understorey.Parts) Assert.Less(part.TriangleCount, 21845, at);

                // The Low quality level's budget and lighter shapes, the edges and glades still all there
                TreeLineArt.ChunkTrees low = TreeLineArt.Build(trees, cx * ChunkSize, cz * ChunkSize, Ground,
                    TreeLineArt.LowMaxTriangles, true);
                Assert.LessOrEqual(low.TriangleCount, TreeLineArt.LowMaxTriangles, at);
                Assert.Greater(low.TriangleCount, TreeLineArt.LowMaxTriangles - 100, at + ": the Low budget is used");
                Assert.Greater(low.LeftOut, 0, at);
                Assert.LessOrEqual(low.HighestKeepLeftOut, CourseMap.BackingKeep, at + ": an edge or glade tree was left out on Low");
                Assert.AreEqual(trees.Count - low.LeftOut, low.Trees, at);
                Assert.AreEqual(low.Trees, low.Trunks.Count, at);
                TestContext.WriteLine($"{at}: built {built.Trees} ({built.TriangleCount} triangles), on Low {low.Trees} ({low.TriangleCount})");
            }
        }

        [Test]
        public void EveryChunk_StaysInsideItsBudget()
        {
            int chunks = 0, most = 0, mostLow = 0, mostEdgesAndGlades = 0;
            foreach (int seed in new[] { Seed, 1, 2026 })
            {
                for (int cz = CourseRows.First(CourseSection.TreeLine) - 1; cz <= CourseRows.Last(CourseSection.TreeLine) + 1; cz++)
                {
                    for (int cx = -6; cx <= 6; cx++)
                    {
                        List<TreeLineTree> trees = ChunkTrees(seed, cx, cz);
                        string at = $"seed {seed} chunk ({cx}, {cz})";
                        TreeLineArt.ChunkTrees built = TreeLineArt.Build(trees, cx * ChunkSize, cz * ChunkSize, Ground);
                        Assert.LessOrEqual(built.TriangleCount, TreeLineArt.MaxTriangles, at);
                        Assert.LessOrEqual(built.Canopy.Parts.Count + built.Understorey.Parts.Count, 5);
                        if (built.LeftOut > 0) Assert.LessOrEqual(built.HighestKeepLeftOut, CourseMap.BackingKeep, at);
                        most = Math.Max(most, built.TriangleCount);

                        // On Low every edge and glade tree, the rows behind as the budget allows
                        TreeLineArt.ChunkTrees low = TreeLineArt.Build(trees, cx * ChunkSize, cz * ChunkSize, Ground,
                            TreeLineArt.LowMaxTriangles, true);
                        Assert.LessOrEqual(low.TriangleCount, TreeLineArt.LowMaxTriangles, at + " on Low");
                        if (low.LeftOut > 0) Assert.LessOrEqual(low.HighestKeepLeftOut, CourseMap.BackingKeep, at + " on Low");
                        Assert.GreaterOrEqual(low.Trees, Math.Min(built.Trees, trees.Count - low.LeftOut), at);
                        mostLow = Math.Max(mostLow, low.TriangleCount);
                        mostEdgesAndGlades = Math.Max(mostEdgesAndGlades, Wanted(trees, true, true));
                        if (trees.Count > 0) chunks++;
                    }
                }
            }
            Assert.Greater(chunks, 200);
            Assert.Greater(most, 20000);
            Assert.Greater(mostLow, 15000);
            Assert.Less(mostEdgesAndGlades, TreeLineArt.LowMaxTriangles * 0.85, "the Low budget's room to spare");
            TestContext.WriteLine($"{chunks} chunks: the most {most} triangles, {mostLow} on Low, its edges and glades at most {mostEdgesAndGlades}");
        }

        [Test]
        public void TheTunnelsLowestBoughs_StandWellOverTheirClearLine()
        {
            foreach (bool light in new[] { false, true })
            {
                int edges = 0, checkedVertices = 0;
                double lowest = double.MaxValue;
                for (int cz = CourseRows.First(CourseSection.TreeLine); cz <= CourseRows.Last(CourseSection.TreeLine); cz++)
                {
                    for (int cx = -3; cx <= 3; cx++)
                    {
                        foreach (TreeLineTree tree in ChunkTrees(Seed, cx, cz))
                        {
                            if (tree.Role != TreeLineRole.Edge) continue;
                            Assert.IsTrue(CourseMap.TryGetLane(Seed, tree.X, tree.Z, out TreeLineLane lane));
                            if (lane.Kind != TreeLineLaneKind.Tunnel) continue;
                            Assert.AreNotEqual(0, tree.LeanSide, "an edge tree leans over its corridor");
                            Assert.AreEqual(Math.Sign(lane.ClearX - tree.X), tree.LeanSide, "it leans toward the clear line");

                            // The tree alone, on flat snow at 0, in a space round its own foot
                            TreeLineArt.ChunkTrees built = TreeLineArt.Build(new List<TreeLineTree> { tree }, tree.X, tree.Z, (x, z) => 0f,
                                TreeLineArt.MaxTriangles, light);
                            float foot = -TreeLineArt.FootSink;
                            double clear = lane.ClearX - tree.X;
                            foreach (ArtPart part in built.Canopy.Parts)
                            {
                                Assert.IsTrue(IsNeedles(part.Name));
                                foreach (Vec3 v in part.Vertices)
                                {
                                    if (Math.Abs(v.X - clear) >= 1.0) continue;
                                    double over = v.Y - foot;
                                    Assert.GreaterOrEqual(over, 4.5,
                                        $"edge tree at ({tree.X:F1}, {tree.Z:F1}) H {tree.Height:F1} lean {tree.Lean:F1}{(light ? " light" : "")}");
                                    lowest = Math.Min(lowest, over);
                                    checkedVertices++;
                                }
                            }
                            edges++;
                        }
                    }
                }
                Assert.Greater(edges, 300);
                Assert.Greater(checkedVertices, light ? 500 : 1000, "the crowns reach over the clear line");
                TestContext.WriteLine($"{(light ? "Light: " : "")}{edges} edge trees, {checkedVertices} needle vertices within 1 m of the clear line, the lowest {lowest:F2} m up");
            }
        }

        [Test]
        public void EveryTree_HasAnUprightTrunk_FromUnderTheSnowToOverARider()
        {
            int trees = 0;
            int top = CourseRows.First(CourseSection.TreeLine);
            foreach ((int cx, int cz) in new[] { (0, top + 1), (-2, top + 2), (1, top + 3), (3, top + 4) })
            {
                List<TreeLineTree> chunk = ChunkTrees(Seed, cx, cz);
                double originX = cx * ChunkSize, originZ = cz * ChunkSize;
                TreeLineArt.ChunkTrees built = TreeLineArt.Build(chunk, originX, originZ, Ground, int.MaxValue);
                Assert.AreEqual(chunk.Count, built.Trees);
                Assert.AreEqual(0, built.LeftOut);
                Assert.AreEqual(-1f, built.HighestKeepLeftOut);
                Assert.AreEqual(chunk.Count, built.Trunks.Count);

                // The trunks come in Keep order; match each to its tree by the foot under its middle
                var feet = new List<(float X, float Z, double Lean, int Side)>();
                foreach (TreeLineTree tree in chunk) feet.Add(((float)(tree.X - originX), (float)(tree.Z - originZ), tree.Lean, tree.LeanSide));

                foreach (ForestArt.Trunk trunk in built.Trunks)
                {
                    int match = -1;
                    for (int i = 0; i < feet.Count; i++)
                    {
                        if (Math.Abs(feet[i].Z - trunk.Z) > 1e-3f) continue;
                        double rise = trunk.Y - (Ground(feet[i].X, feet[i].Z) - TreeLineArt.FootSink);
                        double expectedX = feet[i].X + feet[i].Side * Math.Tan(feet[i].Lean * Math.PI / 180) * rise;
                        if (Math.Abs(expectedX - trunk.X) < 2e-3) { match = i; break; }
                    }
                    Assert.GreaterOrEqual(match, 0, $"a trunk at ({trunk.X:F2}, {trunk.Z:F2}) under no tree");
                    float ground = Ground(feet[match].X, feet[match].Z);
                    feet.RemoveAt(match);

                    Assert.LessOrEqual(trunk.Y - trunk.Height * 0.5f, ground - 0.15f, "the capsule's foot is under the snow");
                    Assert.GreaterOrEqual(trunk.Y + trunk.Height * 0.5f, ground + 3.2f, "it reaches over a rider's head");
                    Assert.That(trunk.Radius, Is.InRange(0.4f, 0.6f));
                    trees++;
                }
                Assert.AreEqual(0, feet.Count);
            }
            Assert.Greater(trees, 1000);
        }

        [Test]
        public void AnUprightTree_StaysInsideItsSpread()
        {
            int trees = 0;
            foreach (TreeLineTree tree in ChunkTrees(Seed, 0, Middle))
            {
                if (tree.LeanSide != 0) continue;
                TreeLineArt.ChunkTrees built = TreeLineArt.Build(new List<TreeLineTree> { tree }, tree.X, tree.Z, (x, z) => 0f);
                double reach = TreeLineArt.CrownSpread * tree.Height * 1.08 + 0.5;
                foreach (ArtModel model in new[] { built.Canopy, built.Understorey })
                {
                    foreach (ArtPart part in model.Parts)
                    {
                        foreach (Vec3 v in part.Vertices)
                        {
                            Assert.LessOrEqual(Math.Sqrt(v.X * v.X + v.Z * v.Z), reach, $"{tree.Role} H {tree.Height:F1} {part.Name}");
                            Assert.LessOrEqual(v.Y, tree.Height + 0.5, $"{tree.Role} H {tree.Height:F1} {part.Name}");
                        }
                    }
                }
                trees++;
            }
            Assert.Greater(trees, 200);
        }

        [Test]
        public void Parts_WearTheForestsColours_AndShareItsBarkAndSnow()
        {
            var forestTrees = new List<ForestLayout.Tree>();
            int k = 0;
            foreach (ForestLayout.Species species in new[] { ForestLayout.Species.Pine, ForestLayout.Species.Spruce, ForestLayout.Species.Fir })
            {
                forestTrees.Add(new ForestLayout.Tree { X = 10 * k++, Z = 3000, Species = species, Variant = 0, Scale = 1f, Keep = 1f });
            }
            ForestArt.ChunkForest forest = ForestArt.Build(forestTrees, 0, 3000, (x, z) => 0f);
            var forestParts = new Dictionary<string, ArtPart>();
            foreach (ArtPart part in forest.Canopy.Parts) forestParts[part.Name] = part;
            foreach (ArtPart part in forest.Understorey.Parts) forestParts[part.Name] = part;
            // The forest's needles are one part with a picture; the tree line's are one green a part, the same greens
            foreach ((string name, NeedleTone tone) in new[] { (ForestArt.PinePart, NeedleTone.Pine), (ForestArt.SprucePart, NeedleTone.Spruce), (ForestArt.FirPart, NeedleTone.Fir) })
            {
                forestParts[name] = new ArtPart { Name = name, Color = NeedleColours.Of(tone), Smoothness = NeedleColours.Smoothness };
            }

            TreeLineArt.ChunkTrees built = TreeLineArt.Build(ChunkTrees(Seed, 0, Middle), 0, Middle * ChunkSize, Ground);
            var names = new HashSet<string>();
            foreach (ArtModel model in new[] { built.Canopy, built.Understorey })
            {
                foreach (ArtPart part in model.Parts)
                {
                    Assert.IsTrue(forestParts.TryGetValue(part.Name, out ArtPart same), part.Name + " is not one of the forest's");
                    Assert.AreEqual(same.Color.R, part.Color.R, 1e-6f, part.Name);
                    Assert.AreEqual(same.Color.G, part.Color.G, 1e-6f, part.Name);
                    Assert.AreEqual(same.Color.B, part.Color.B, 1e-6f, part.Name);
                    Assert.AreEqual(same.Smoothness, part.Smoothness, 1e-6f, part.Name);
                    Assert.AreEqual(same.Metallic, part.Metallic, 1e-6f, part.Name);
                    Assert.IsTrue(part.Emission.IsBlack, part.Name);
                    names.Add(part.Name);
                }
            }

            // Needles cast shadows and go in the canopy; bark and snow do not
            foreach (ArtPart part in built.Canopy.Parts) Assert.IsTrue(IsNeedles(part.Name), part.Name);
            foreach (ArtPart part in built.Understorey.Parts) Assert.IsTrue(part.Name == ForestArt.BarkPart || part.Name == GroundScatter.SnowPart, part.Name);
            Assert.IsTrue(names.Contains(ForestArt.SprucePart) && names.Contains(ForestArt.FirPart) && names.Contains(ForestArt.PinePart));
            Assert.IsTrue(names.Contains(ForestArt.BarkPart) && names.Contains(GroundScatter.SnowPart));
        }

        [Test]
        public void Build_IsTheSameEveryTime_AndTakesNothingAmiss()
        {
            List<TreeLineTree> trees = ChunkTrees(Seed, 1, Middle);
            TreeLineArt.ChunkTrees a = TreeLineArt.Build(trees, ChunkSize, Middle * ChunkSize, Ground);
            TreeLineArt.ChunkTrees b = TreeLineArt.Build(trees, ChunkSize, Middle * ChunkSize, Ground);
            Assert.AreEqual(a.TriangleCount, b.TriangleCount);
            for (int p = 0; p < a.Canopy.Parts.Count; p++)
            {
                Assert.AreEqual(a.Canopy.Parts[p].Vertices.Count, b.Canopy.Parts[p].Vertices.Count);
                for (int v = 0; v < a.Canopy.Parts[p].Vertices.Count; v += 97)
                {
                    Assert.AreEqual(a.Canopy.Parts[p].Vertices[v].X, b.Canopy.Parts[p].Vertices[v].X);
                    Assert.AreEqual(a.Canopy.Parts[p].Vertices[v].Y, b.Canopy.Parts[p].Vertices[v].Y);
                }
            }

            // Nothing to build: empty models, no trunks
            foreach (TreeLineArt.ChunkTrees none in new[]
            {
                TreeLineArt.Build(null, 0, 0, Ground),
                TreeLineArt.Build(new List<TreeLineTree>(), 0, 0, Ground),
                TreeLineArt.Build(trees, ChunkSize, Middle * ChunkSize, null)
            })
            {
                Assert.AreEqual(0, none.TriangleCount);
                Assert.AreEqual(0, none.Trunks.Count);
                Assert.AreEqual(0, none.Trees);
            }

            // A tree on snow that cannot be found is not built
            TreeLineArt.ChunkTrees holes = TreeLineArt.Build(trees, ChunkSize, Middle * ChunkSize, (x, z) => x < 0f ? float.NaN : 0f);
            Assert.Less(holes.Trees, trees.Count - holes.LeftOut);
            Assert.AreEqual(holes.Trees, holes.Trunks.Count);
        }
    }
}
