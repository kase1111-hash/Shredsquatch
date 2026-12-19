using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rock on a cliff's face (bands of strata either side of the landing, outcrops by the
    /// lip, boulders beside the landing) and the hazard poles at its lip. The lane riders use
    /// stays clean snow, the rock keeps to the cliff's own ground and off the runs, each piece is
    /// built by exactly one chunk, and it all stays cheap to draw.
    /// </summary>
    [TestFixture]
    public class CliffArtTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const float ChunkSize = 256f;

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        private struct Cliff
        {
            public int Seed;
            public int I;
            public int J;
            public DropFeature Feature;
        }

        private static List<Cliff> Cliffs(TerrainFeatureSettings s, int seed)
        {
            var list = new List<Cliff>();
            for (int i = -12; i <= 12; i++)
            {
                for (int j = 0; j <= 30; j++)
                {
                    if (TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d) && d.IsCliff)
                    {
                        list.Add(new Cliff { Seed = seed, I = i, J = j, Feature = d });
                    }
                }
            }
            return list;
        }

        [Test]
        public void CliffRock_FramesTheLane_AndKeepsOutOfIt()
        {
            var s = DefaultSettings();
            var rocks = new List<CliffArt.Rock>();
            int cliffs = 0, dressed = 0;
            var kinds = new Dictionary<CliffArt.RockKind, int>();
            foreach (int seed in Seeds)
            {
                foreach (Cliff cliff in Cliffs(s, seed))
                {
                    cliffs++;
                    DropFeature d = cliff.Feature;
                    rocks.Clear();
                    int added = CliffArt.PlanRocks(seed, s, cliff.I, cliff.J, d, rocks);
                    Assert.AreEqual(rocks.Count, added);
                    if (added >= 30) dressed++;

                    foreach (CliffArt.Rock rock in rocks)
                    {
                        string at = $"seed {seed} cliff ({cliff.I}, {cliff.J}) {rock.Kind} at ({rock.X:F1}, {rock.Z:F1})";
                        double fromLip = Math.Abs(rock.X - d.LipX);
                        double u = rock.Z - d.LipZ;

                        // Nothing in the lane: the whole piece is past the core and the margin
                        Assert.GreaterOrEqual(fromLip - rock.ReachX, d.Core + CliffArt.LaneMargin - 1e-4, at);

                        // ... and nothing beyond the cliff's own ground: the reserved footprint
                        // (which scattered trees, rocks, props and park lines keep out of)
                        Assert.That(u, Is.InRange(-25.0, d.Landing + 25), at);
                        foreach (int side in new[] { -1, 1 })
                        {
                            Assert.IsTrue(TerrainFeatures.IsReserved(seed, s, rock.X + side * rock.ReachX, rock.Z), at + " off the cliff's ground");
                        }

                        Assert.Greater(rock.HalfWidth, 0f, at);
                        Assert.Greater(rock.Thickness, 0f, at);
                        kinds.TryGetValue(rock.Kind, out int n);
                        kinds[rock.Kind] = n + 1;
                    }
                }
            }

            Assert.Greater(cliffs, 30);
            Assert.Greater(dressed, cliffs * 8 / 10, "most cliffs should carry a full set of rock");
            foreach (CliffArt.RockKind kind in Enum.GetValues(typeof(CliffArt.RockKind)))
            {
                Assert.IsTrue(kinds.ContainsKey(kind) && kinds[kind] > 30, kind + " is missing or rare");
            }
        }

        [Test]
        public void CliffRock_Geometry_LeavesTheLaneClean()
        {
            // Every vertex of every chunk's rock, rotated and roughened as built, misses every lane
            var s = DefaultSettings();
            int seed = 42;
            List<Cliff> cliffs = Cliffs(s, seed);
            int vertices = 0;
            for (int cx = -11; cx <= 11; cx++)
            {
                for (int cz = 6; cz <= 36; cz++)
                {
                    double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;
                    var near = cliffs.FindAll(c => Math.Abs(c.Feature.LipX - ox) < 300 && Math.Abs(c.Feature.LipZ - oz) < 400);

                    ArtModel model = CliffArt.BuildRocks(seed, s, cx, cz, ChunkSize, (x, z) => 0.05f * x - 0.15f * z);
                    foreach (ArtPart part in model.Parts)
                    {
                        foreach (Vec3 v in part.Vertices)
                        {
                            vertices++;
                            double x = ox + v.X, z = oz + v.Z;
                            foreach (Cliff cliff in near)
                            {
                                DropFeature d = cliff.Feature;
                                double u = z - d.LipZ;
                                if (u < -(d.RunUp + d.Table) || u > d.Landing + TerrainFeatures.DropRunout) continue;
                                Assert.GreaterOrEqual(Math.Abs(x - d.LipX), d.Core + 1, $"{part.Name} vertex at ({x:F2}, {z:F2}) in the lane of cliff ({cliff.I}, {cliff.J})");
                            }

                            // Never on a run's snow either
                            Assert.IsFalse(RunLayout.IsOnRun(seed, s, x, z), $"{part.Name} vertex at ({x:F2}, {z:F2}) on a run");
                        }
                    }
                }
            }
            Assert.Greater(vertices, 20000);
        }

        [Test]
        public void CliffRock_KeepsOffTheRuns()
        {
            // As scattered rocks do: a rider on a run would pass straight through it
            var s = DefaultSettings();
            var noRuns = DefaultSettings();
            noRuns.Runs = false;
            var rocks = new List<CliffArt.Rock>();
            var all = new List<CliffArt.Rock>();
            int left = 0;
            foreach (int seed in Seeds)
            {
                foreach (Cliff cliff in Cliffs(s, seed))
                {
                    rocks.Clear();
                    all.Clear();
                    CliffArt.PlanRocks(seed, s, cliff.I, cliff.J, cliff.Feature, rocks);
                    CliffArt.PlanRocks(seed, noRuns, cliff.I, cliff.J, cliff.Feature, all);
                    Assert.GreaterOrEqual(all.Count, rocks.Count);
                    left += all.Count - rocks.Count;

                    foreach (CliffArt.Rock rock in rocks)
                    {
                        Assert.IsFalse(RunLayout.ClearsTrees(seed, s, rock.X, rock.Z), $"seed {seed} {rock.Kind} at ({rock.X:F1}, {rock.Z:F1})");
                        Assert.IsFalse(RunLayout.ClearsTrees(seed, s, rock.X - rock.ReachX, rock.Z));
                        Assert.IsFalse(RunLayout.ClearsTrees(seed, s, rock.X + rock.ReachX, rock.Z));
                    }

                    // The pieces kept are the same pieces, in the same places, with runs or without
                    int k = 0;
                    foreach (CliffArt.Rock rock in all)
                    {
                        if (k < rocks.Count && rocks[k].X == rock.X && rocks[k].Z == rock.Z) k++;
                    }
                    Assert.AreEqual(rocks.Count, k, "the run filter moved rock about");
                }
            }
            Assert.Greater(left, 0, "no cliff met a run, so this proves nothing");
        }

        [Test]
        public void CliffRock_EachPieceIsBuiltByOneChunk()
        {
            // The nine chunks of a 3 x 3 block build exactly the rock a plan over the block does
            var s = DefaultSettings();
            int total = 0;
            foreach (int seed in Seeds)
            {
                for (int kx = -3; kx <= 3; kx++)
                {
                    for (int kz = 3; kz <= 11; kz++)
                    {
                        ArtModel whole = CliffArt.BuildRocks(seed, s, kx, kz, 3f * ChunkSize, (x, z) => 0f);
                        int sum = 0;
                        for (int cx = 3 * kx - 1; cx <= 3 * kx + 1; cx++)
                        {
                            for (int cz = 3 * kz - 1; cz <= 3 * kz + 1; cz++)
                            {
                                sum += CliffArt.BuildRocks(seed, s, cx, cz, ChunkSize, (x, z) => 0f).TriangleCount;
                            }
                        }
                        Assert.AreEqual(whole.TriangleCount, sum, $"seed {seed} block ({kx}, {kz})");
                        total += sum;
                    }
                }
            }
            Assert.Greater(total, 10000);
        }

        [Test]
        public void CliffRock_StaysCheapToDraw()
        {
            var s = DefaultSettings();
            int most = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = -11; cx <= 11; cx++)
                {
                    for (int cz = 6; cz <= 36; cz++)
                    {
                        ArtModel model = CliffArt.BuildRocks(seed, s, cx, cz, ChunkSize, (x, z) => -0.15f * z);
                        most = Math.Max(most, model.TriangleCount);
                        Assert.LessOrEqual(model.Parts.Count, 2, "rock and its snow: two renderers at most");
                        foreach (ArtPart part in model.Parts)
                        {
                            Assert.That(part.Name, Is.EqualTo(CliffArt.RockPart).Or.EqualTo(GroundScatter.SnowPart));
                            Assert.AreEqual(0f, part.Metallic);
                            Assert.AreEqual(0f, part.Emission.R + part.Emission.G + part.Emission.B);
                        }
                    }
                }
            }
            Assert.Greater(most, 300);
            Assert.LessOrEqual(most, 6000, "triangles in the rockiest chunk");
        }

        [Test]
        public void CliffRock_IsDeterministic_AndSwitchesOff()
        {
            var s = DefaultSettings();
            var first = new List<CliffArt.Rock>();
            var second = new List<CliffArt.Rock>();
            foreach (Cliff cliff in Cliffs(s, 7))
            {
                first.Clear();
                second.Clear();
                CliffArt.PlanRocks(7, s, cliff.I, cliff.J, cliff.Feature, first);
                CliffArt.PlanRocks(7, s, cliff.I, cliff.J, cliff.Feature, second);
                Assert.AreEqual(first.Count, second.Count);
                for (int k = 0; k < first.Count; k++)
                {
                    Assert.AreEqual(first[k].X, second[k].X);
                    Assert.AreEqual(first[k].Z, second[k].Z);
                    Assert.AreEqual(first[k].Kind, second[k].Kind);
                    Assert.AreEqual(first[k].Seed, second[k].Seed);
                }

                // A drop is not a cliff: no rock for it
                DropFeature drop = cliff.Feature;
                drop.IsCliff = false;
                Assert.AreEqual(0, CliffArt.PlanRocks(7, s, cliff.I, cliff.J, drop, first));
                Assert.AreEqual(0, CliffArt.PlanRocks(7, s, cliff.I, cliff.J, cliff.Feature, null));
            }

            var noCliffs = DefaultSettings();
            noCliffs.Cliffs = false;
            var noDrops = DefaultSettings();
            noDrops.Drops = false;
            var none = DefaultSettings();
            none.Enabled = false;
            foreach (TerrainFeatureSettings settings in new[] { noCliffs, noDrops, none, null })
            {
                for (int cx = -6; cx <= 6; cx++)
                {
                    for (int cz = 8; cz <= 30; cz += 2)
                    {
                        Assert.AreEqual(0, CliffArt.BuildRocks(42, settings, cx, cz, ChunkSize, (x, z) => 0f).TriangleCount);
                    }
                }
            }
            Assert.AreEqual(0, CliffArt.BuildRocks(42, s, 0, 20, ChunkSize, null).TriangleCount);
        }

        [Test]
        public void CliffRock_LedgesStandOutOfTheSlope()
        {
            // On a steep face the slabs' tops sit above the snow under them, and their feet in it
            var s = DefaultSettings();
            int seed = 42;
            int checkedChunks = 0;
            foreach (Cliff cliff in Cliffs(s, seed))
            {
                int cx = (int)Math.Round(cliff.Feature.LipX / ChunkSize);
                int cz = (int)Math.Round((cliff.Feature.LipZ + 20) / ChunkSize);
                Func<float, float, float> height = (x, z) => -0.4f * z + 0.1f * x;
                ArtModel model = CliffArt.BuildRocks(seed, s, cx, cz, ChunkSize, height);
                ArtPart rock = model.Parts.Find(p => p.Name == CliffArt.RockPart);
                if (rock == null) continue;
                checkedChunks++;

                float lowest = float.MaxValue, highest = float.MinValue;
                foreach (Vec3 v in rock.Vertices)
                {
                    float above = v.Y - height(v.X, v.Z);
                    lowest = Math.Min(lowest, above);
                    highest = Math.Max(highest, above);
                }
                Assert.Less(lowest, -0.2f, "the rock should reach into the snow");
                Assert.Greater(highest, 0.8f, "the rock should stand out of the snow");
                Assert.Less(highest, 4.5f, "no rock towers over the face");
            }
            Assert.Greater(checkedChunks, 5);
        }

        [Test]
        public void HazardPole_IsBandedOrangeAndBlack_WithAPennant()
        {
            ArtModel pole = CliffArt.BuildHazardPole();
            Assert.AreEqual(2, pole.Parts.Count);

            ArtPart orange = pole.Parts.Find(p => p.Name == CliffArt.HazardOrangePart);
            ArtPart black = pole.Parts.Find(p => p.Name == CliffArt.HazardBlackPart);
            Assert.IsNotNull(orange);
            Assert.IsNotNull(black);

            // The orange glows a little, so the lip still reads at dusk; the black does not
            Assert.Greater(orange.Emission.R, 0f);
            Assert.LessOrEqual(Math.Max(orange.Emission.R, Math.Max(orange.Emission.G, orange.Emission.B)), 1f);
            Assert.AreEqual(0f, black.Emission.R + black.Emission.G + black.Emission.B);
            foreach (ArtPart part in pole.Parts)
            {
                Assert.AreEqual(0f, part.Metallic);
                Assert.That(part.Smoothness, Is.InRange(0.5f, 0.6f), part.Name + " is toy plastic");
            }

            Assert.IsTrue(pole.Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(-0.45f, min.Y, 0.01f, "the foot is in the snow");
            Assert.That(max.Y, Is.InRange(CliffArt.PoleHeight, CliffArt.PoleHeight + 0.25f));
            Assert.That(max.X, Is.InRange(0.7f, 0.9f), "the pennant flies out to +x");
            Assert.Greater(min.X, -0.15f, "nothing but the pole on the other side");
            Assert.Less(pole.TriangleCount, 300);
        }
    }
}
