using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The forest's trees as the art builds them: small sound models that stay inside the reach
    /// the layout keeps clear for them, saplings too short to have a trunk to hit and every other
    /// tree tall enough to have one; a chunk's forest in at most six parts (three of them casting
    /// shadows) and 12,500 triangles however dense it is, the front rows kept first; the needles
    /// in yellow greens, the snow drawn as the terrain's own snow; the same every time.
    /// </summary>
    [TestFixture]
    public class ForestArtTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };

        private static readonly ForestLayout.Species[] AllSpecies =
        {
            ForestLayout.Species.Pine, ForestLayout.Species.Spruce, ForestLayout.Species.Fir,
            ForestLayout.Species.Sapling, ForestLayout.Species.Broadleaf
        };

        private static float Ground(float x, float z)
        {
            return -0.15f * z + 2.5f * MathF.Sin(x * 0.031f) * MathF.Cos(z * 0.027f);
        }

        private static string NeedlesOf(ForestLayout.Species species)
        {
            switch (species)
            {
                case ForestLayout.Species.Spruce: return ForestArt.SprucePart;
                case ForestLayout.Species.Fir: return ForestArt.FirPart;
                case ForestLayout.Species.Sapling: return ForestArt.SaplingPart;
                case ForestLayout.Species.Broadleaf: return null;
                default: return ForestArt.PinePart;
            }
        }

        private static ArtPart Part(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) return part;
            }
            return null;
        }

        // Every triangle a real one, wound the way its normal faces, with nothing out of range
        private static void AssertSound(ArtModel model)
        {
            foreach (ArtPart part in model.Parts)
            {
                string where = model.Name + "/" + part.Name;
                Assert.AreEqual(0, part.Vertices.Count % 3, where);
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);

                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                    Vec3 n = part.Normals[i];
                    Assert.IsFalse(float.IsNaN(a.X + a.Y + a.Z + b.X + b.Y + b.Z + c.X + c.Y + c.Z), where);
                    Assert.AreEqual(1f, n.Length, 0.001f, where + " normal length");

                    Vec3 face = Vec3.Cross(b - a, c - a);
                    Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                    Assert.Greater(Vec3.Dot(face.Normalized(), n), 0.999f, where + " winding");
                }

                Assert.That(part.Smoothness, Is.InRange(0f, 1f), where);
                Assert.IsTrue(part.Emission.IsBlack, where + " glows");
            }
        }

        private static void AssertColor(ArtColor expected, ArtColor actual, string where)
        {
            Assert.AreEqual(expected.R, actual.R, 1e-4f, where);
            Assert.AreEqual(expected.G, actual.G, 1e-4f, where);
            Assert.AreEqual(expected.B, actual.B, 1e-4f, where);
        }

        // Hue in degrees (0 to 360) of an RGB colour
        private static double Hue(ArtColor color)
        {
            double max = Math.Max(color.R, Math.Max(color.G, color.B));
            double min = Math.Min(color.R, Math.Min(color.G, color.B));
            double span = max - min;
            if (span <= 0) return 0;
            double hue;
            if (max == color.R) hue = 60 * ((color.G - color.B) / span);
            else if (max == color.G) hue = 60 * ((color.B - color.R) / span + 2);
            else hue = 60 * ((color.R - color.G) / span + 4);
            return hue < 0 ? hue + 360 : hue;
        }

        // One of every species and variant at the two ends of the scale, a few metres apart
        private static List<ForestLayout.Tree> OneOfEach()
        {
            var trees = new List<ForestLayout.Tree>();
            int k = 0;
            foreach (ForestLayout.Species species in AllSpecies)
            {
                for (int variant = 0; variant < ForestLayout.Variants; variant++)
                {
                    foreach (float scale in new[] { ForestLayout.ScaleMin, ForestLayout.ScaleMax })
                    {
                        trees.Add(new ForestLayout.Tree
                        {
                            X = 1000 + 12 * (k % 8),
                            Z = 3000 + 12 * (k / 8),
                            Species = species,
                            Variant = variant,
                            Scale = scale,
                            Yaw = 37f * k,
                            Keep = 1.5f
                        });
                        k++;
                    }
                }
            }
            return trees;
        }

        [Test]
        public void EveryModel_IsSmallSoundGeometry_InItsOwnParts()
        {
            foreach (ForestLayout.Species species in AllSpecies)
            {
                for (int variant = 0; variant < ForestLayout.Variants; variant++)
                {
                    ArtModel model = ForestArt.Model(species, variant);
                    string where = species + " " + variant;
                    Assert.Greater(model.TriangleCount, 20, where);
                    Assert.LessOrEqual(model.TriangleCount, 120, where + ": a forest tree is a light copy of the art kit's pine");
                    Assert.LessOrEqual(model.Parts.Count, 3, where);
                    AssertSound(model);

                    foreach (ArtPart part in model.Parts)
                    {
                        Assert.IsTrue(part.Name == ForestArt.BarkPart || part.Name == GroundScatter.SnowPart || part.Name == NeedlesOf(species),
                            where + " has a part " + part.Name);
                        Assert.Greater(part.TriangleCount, 0, where + "/" + part.Name);
                    }
                    Assert.IsNotNull(Part(model, ForestArt.BarkPart), where + " has no wood");
                    Assert.IsNotNull(Part(model, GroundScatter.SnowPart), where + " has no snow");
                    if (NeedlesOf(species) != null) Assert.IsNotNull(Part(model, NeedlesOf(species)), where + " has no needles");
                }
            }

            // Variants wrap round, and a model is built once
            Assert.AreSame(ForestArt.Model(ForestLayout.Species.Fir, 1), ForestArt.Model(ForestLayout.Species.Fir, 1 + ForestLayout.Variants));
            Assert.AreSame(ForestArt.Model(ForestLayout.Species.Fir, 2), ForestArt.Model(ForestLayout.Species.Fir, -1));
        }

        [Test]
        public void EveryModel_StaysInsideItsReach_AndOnlySaplingsAreUnder4m()
        {
            foreach (ForestLayout.Species species in AllSpecies)
            {
                for (int variant = 0; variant < ForestLayout.Variants; variant++)
                {
                    ArtModel model = ForestArt.Model(species, variant);
                    string where = species + " " + variant;
                    float reach = 0f, top = float.MinValue, bottom = float.MaxValue;
                    foreach (ArtPart part in model.Parts)
                    {
                        foreach (Vec3 v in part.Vertices)
                        {
                            reach = MathF.Max(reach, MathF.Sqrt(v.X * v.X + v.Z * v.Z));
                            top = MathF.Max(top, v.Y);
                            bottom = MathF.Min(bottom, v.Y);
                        }
                    }

                    // The start lane and the ice are kept clear of the whole crown by this reach
                    Assert.LessOrEqual(reach, ForestLayout.Reach(species), where + " reaches past its reach");
                    Assert.Greater(reach, ForestLayout.Reach(species) * 0.6, where + ": the reach is far too generous");

                    float height = ForestArt.Height(species, variant);
                    Assert.That(top, Is.InRange(height * 0.9f, height + 0.1f), where + " top");
                    Assert.AreEqual(-ForestArt.TrunkFoot, bottom, 1e-4f, where + ": the trunk's foot is under the snow");

                    if (species == ForestLayout.Species.Sapling)
                    {
                        Assert.Less(height * ForestLayout.ScaleMax, ForestArt.TallTree, where + ": a sapling is soft");
                    }
                    else
                    {
                        Assert.GreaterOrEqual(height * ForestLayout.ScaleMin, ForestArt.TallTree, where + ": a grown tree has a trunk to hit");
                    }
                }
            }
        }

        [Test]
        public void AChunksForest_IsSixPartsAtMost_ThreeCasting_InTheForestsColours()
        {
            ForestArt.ChunkForest forest = ForestArt.Build(OneOfEach(), 1024, 3072, Ground);
            AssertSound(forest.Canopy);
            AssertSound(forest.Understorey);
            Assert.AreEqual(AllSpecies.Length * ForestLayout.Variants * 2, forest.Trees);
            Assert.AreEqual(0, forest.LeftOut);
            Assert.AreEqual(-1f, forest.HighestKeepLeftOut);

            // The canopy casts shadows: the needles of the tall trees, one part per green
            Assert.AreEqual(3, forest.Canopy.Parts.Count);
            AssertColor(new ArtColor(0.20f, 0.42f, 0.18f), Part(forest.Canopy, ForestArt.PinePart).Color, "forest pine");
            AssertColor(new ArtColor(0.26f, 0.46f, 0.17f), Part(forest.Canopy, ForestArt.FirPart).Color, "fir");
            AssertColor(new ArtColor(0.13f, 0.33f, 0.18f), Part(forest.Canopy, ForestArt.SprucePart).Color, "spruce");

            // The understorey does not: trunks and branches, saplings and the snow
            Assert.AreEqual(3, forest.Understorey.Parts.Count);
            AssertColor(new ArtColor(0.34f, 0.24f, 0.16f), Part(forest.Understorey, ForestArt.BarkPart).Color, "bark");
            AssertColor(new ArtColor(0.26f, 0.46f, 0.17f), Part(forest.Understorey, ForestArt.SaplingPart).Color, "saplings");
            AssertColor(new ArtColor(0.95f, 0.97f, 1.00f), Part(forest.Understorey, GroundScatter.SnowPart).Color, "snow");

            foreach (ArtPart part in forest.Canopy.Parts) Assert.Greater(part.TriangleCount, 0, part.Name);
            foreach (ArtPart part in forest.Understorey.Parts) Assert.Greater(part.TriangleCount, 0, part.Name);

            // Every green a yellow green, as the art kit's needles are now
            foreach (ArtPart part in new[] { Part(forest.Canopy, ForestArt.PinePart), Part(forest.Canopy, ForestArt.FirPart),
                Part(forest.Canopy, ForestArt.SprucePart), Part(forest.Understorey, ForestArt.SaplingPart) })
            {
                Assert.That(Hue(part.Color), Is.InRange(100.0, 140.0), part.Name);
            }
            for (int variant = 0; variant < 3; variant++)
            {
                ArtPart needles = Part(ArtLibrary.Build(ArtKind.Pine, variant), "needles");
                Assert.That(Hue(needles.Color), Is.InRange(100.0, 140.0), "the art kit's pine " + variant);
            }

            // The forest pine and fir wear two of the art kit's greens, so they share its materials
            AssertColor(Part(ArtLibrary.Build(ArtKind.Pine, 0), "needles").Color, Part(forest.Canopy, ForestArt.PinePart).Color, "pine as the art kit's");
            AssertColor(Part(ArtLibrary.Build(ArtKind.Pine, 1), "needles").Color, Part(forest.Canopy, ForestArt.FirPart).Color, "fir as the art kit's");
            AssertColor(Part(ArtLibrary.Build(ArtKind.Pine, 0), "bark").Color, Part(forest.Understorey, ForestArt.BarkPart).Color, "bark as the art kit's");
        }

        [Test]
        public void TheDensestChunk_StaysInsideTheBudget_AndKeepsItsFrontRows()
        {
            var s = new TerrainFeatureSettings();
            var trees = new List<ForestLayout.Tree>();
            foreach (int seed in Seeds)
            {
                // Thickets in every cell that can have one, and nothing blocked: as dense as it gets
                int densest = -1, bestX = 0, bestZ = 0;
                for (int cz = 0; cz < 40; cz++)
                {
                    for (int cx = -8; cx <= 8; cx++)
                    {
                        trees.Clear();
                        ForestLayout.Plan(seed, s, cx * 256.0 - 128, cz * 256.0 - 128, cx * 256.0 + 128, cz * 256.0 + 128,
                            (x, z) => 1.0, null, trees);
                        if (trees.Count > densest)
                        {
                            densest = trees.Count;
                            bestX = cx;
                            bestZ = cz;
                        }
                    }
                }

                trees.Clear();
                ForestLayout.Plan(seed, s, bestX * 256.0 - 128, bestZ * 256.0 - 128, bestX * 256.0 + 128, bestZ * 256.0 + 128,
                    (x, z) => 1.0, null, trees);
                ForestArt.ChunkForest forest = ForestArt.Build(trees, bestX * 256.0, bestZ * 256.0, Ground);
                string where = $"seed {seed} chunk ({bestX}, {bestZ}) of {densest} trees";

                Assert.Greater(densest, 200, where + ": not a dense chunk");
                Assert.LessOrEqual(forest.TriangleCount, ForestArt.MaxTriangles, where);
                Assert.LessOrEqual(forest.Canopy.Parts.Count, 3, where + ": casting parts");
                Assert.LessOrEqual(forest.Canopy.Parts.Count + forest.Understorey.Parts.Count, 6, where + ": parts");
                foreach (ArtPart part in forest.Canopy.Parts) Assert.Less(part.TriangleCount, 21845, where + " " + part.Name);
                foreach (ArtPart part in forest.Understorey.Parts) Assert.Less(part.TriangleCount, 21845, where + " " + part.Name);

                // The budget thins the back rows and the thickets' rims, never a run's front row
                Assert.AreEqual(trees.Count, forest.Trees + forest.LeftOut, where);
                Assert.Greater(forest.LeftOut, 0, where + ": the budget was not needed here");
                Assert.Less(forest.HighestKeepLeftOut, 2f, where + ": a front-row tree was left out");
                Assert.Greater(forest.Trees, 140, where + ": the budget left out too much");
            }
        }

        [Test]
        public void TallTrees_HaveATrunkToHit_SaplingsNone()
        {
            List<ForestLayout.Tree> trees = OneOfEach();
            ForestArt.ChunkForest forest = ForestArt.Build(trees, 1024, 3072, (x, z) => 3f);

            int tall = 0;
            foreach (ForestLayout.Tree tree in trees)
            {
                float height = ForestArt.Height(tree.Species, tree.Variant) * tree.Scale;
                float x = (float)(tree.X - 1024), z = (float)(tree.Z - 3072);
                int found = 0;
                foreach (ForestArt.Trunk trunk in forest.Trunks)
                {
                    if (MathF.Abs(trunk.X - x) > 1e-3f || MathF.Abs(trunk.Z - z) > 1e-3f) continue;

                    found++;
                    Assert.AreEqual(ForestArt.TrunkRadius * tree.Scale, trunk.Radius, 1e-4f, "radius");
                    Assert.AreEqual(ForestArt.TrunkHeight * height, trunk.Height, 1e-3f, "height");
                    Assert.AreEqual(3f + 0.5f * ForestArt.TrunkHeight * height, trunk.Y, 1e-3f, "centre");
                    Assert.GreaterOrEqual(trunk.Height, 2f * trunk.Radius, "a capsule, not a ball");
                }

                if (tree.Species == ForestLayout.Species.Sapling) Assert.AreEqual(0, found, "a sapling is soft");
                else Assert.AreEqual(1, found, tree.Species + " has no trunk to hit");
                if (height >= ForestArt.TallTree) tall++;
            }
            Assert.AreEqual(tall, forest.Trunks.Count);
        }

        [Test]
        public void ATree_StandsOnTheGround_TurnedAndScaled()
        {
            var tree = new ForestLayout.Tree
            {
                X = 537.5,
                Z = 2100.25,
                Species = ForestLayout.Species.Fir,
                Variant = 2,
                Scale = 1.2f,
                Yaw = 90f,
                Keep = 2.5f
            };
            ForestArt.ChunkForest forest = ForestArt.Build(new List<ForestLayout.Tree> { tree }, 512, 2048, Ground);
            ArtModel model = ForestArt.Model(tree.Species, tree.Variant);
            Assert.AreEqual(model.TriangleCount, forest.TriangleCount);
            Assert.AreEqual(1, forest.Trunks.Count);

            model.Bounds(out Vec3 min, out Vec3 max);
            Vec3 lo = new Vec3(float.MaxValue, float.MaxValue, float.MaxValue), hi = new Vec3(float.MinValue, float.MinValue, float.MinValue);
            foreach (ArtModel built in new[] { forest.Canopy, forest.Understorey })
            {
                foreach (ArtPart part in built.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        lo = new Vec3(MathF.Min(lo.X, v.X), MathF.Min(lo.Y, v.Y), MathF.Min(lo.Z, v.Z));
                        hi = new Vec3(MathF.Max(hi.X, v.X), MathF.Max(hi.Y, v.Y), MathF.Max(hi.Z, v.Z));
                    }
                }
            }

            // At its place in the chunk, on the ground there, a fifth bigger and turned a quarter
            // to the right: the model's +Z now points along +X, its +X along -Z
            float x = 25.5f, z = 52.25f, y = Ground(x, z);
            const float scale = 1.2f;
            Assert.AreEqual(y + min.Y * scale, lo.Y, 1e-3f, "foot");
            Assert.AreEqual(y + max.Y * scale, hi.Y, 1e-3f, "top");
            Assert.AreEqual(x + max.Z * scale, hi.X, 1e-3f, "+Z to +X");
            Assert.AreEqual(x + min.Z * scale, lo.X, 1e-3f, "-Z to -X");
            Assert.AreEqual(z - max.X * scale, lo.Z, 1e-3f, "+X to -Z");
            Assert.AreEqual(z - min.X * scale, hi.Z, 1e-3f, "-X to +Z");
        }

        [Test]
        public void Build_IsTheSameEveryTime()
        {
            var s = new TerrainFeatureSettings();
            var trees = new List<ForestLayout.Tree>();
            ForestLayout.Plan(42, s, 0, 2048, 256, 2304, (x, z) => 1.0, null, trees);
            Assert.Greater(trees.Count, 20);

            ForestArt.ChunkForest a = ForestArt.Build(trees, 128, 2176, Ground);
            ForestArt.ChunkForest b = ForestArt.Build(trees, 128, 2176, Ground);
            Assert.AreEqual(a.Trees, b.Trees);
            Assert.AreEqual(a.Trunks.Count, b.Trunks.Count);
            foreach (string name in new[] { ForestArt.PinePart, ForestArt.SprucePart, ForestArt.FirPart })
            {
                CollectionAssert.AreEqual(Part(a.Canopy, name).Vertices, Part(b.Canopy, name).Vertices, name);
            }
            foreach (string name in new[] { ForestArt.BarkPart, ForestArt.SaplingPart, GroundScatter.SnowPart })
            {
                CollectionAssert.AreEqual(Part(a.Understorey, name).Vertices, Part(b.Understorey, name).Vertices, name);
            }

            // Nothing to build: empty parts, which the chunk leaves out
            ForestArt.ChunkForest none = ForestArt.Build(new List<ForestLayout.Tree>(), 0, 0, Ground);
            Assert.AreEqual(0, none.TriangleCount);
            Assert.AreEqual(0, none.Trunks.Count);
            Assert.AreEqual(0, ForestArt.Build(null, 0, 0, Ground).TriangleCount);
        }
    }
}
