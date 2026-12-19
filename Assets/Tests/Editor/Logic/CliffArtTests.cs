using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rock of a cliff (a snow-capped ridge either side of the lip, bands and boulders on the
    /// table above it, strata lying flush in the face below it) and the hazard poles at its lip.
    /// The lane riders use stays clean snow, the rock keeps to the cliff's own ground and off the
    /// runs, the solid rock stands above the lip with a box collider each and nothing solid
    /// stands on the face below it, each piece is built by exactly one chunk, and it all stays
    /// cheap to draw.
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
            var colliders = new List<CliffArt.RockCollider>();
            int most = 0, mostBoxes = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = -11; cx <= 11; cx++)
                {
                    for (int cz = 6; cz <= 36; cz++)
                    {
                        colliders.Clear();
                        ArtModel model = CliffArt.BuildRocks(seed, s, cx, cz, ChunkSize, (x, z) => -0.15f * z, colliders);
                        most = Math.Max(most, model.TriangleCount);
                        mostBoxes = Math.Max(mostBoxes, colliders.Count);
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
            Assert.Greater(mostBoxes, 10);
            Assert.LessOrEqual(mostBoxes, 96, "box colliders in the rockiest chunk: each is an object made on its frame");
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
        public void CliffRock_NothingSolidStandsBelowTheLip()
        {
            // Riders launched off the lip come down anywhere on the face below it, up to 45 degrees
            // off the lane: only strata lie there, flush with the snow. The solid rock ends above
            // the lip, LipClearance short of it.
            var s = DefaultSettings();
            var rocks = new List<CliffArt.Rock>();
            int solid = 0, flush = 0;
            foreach (int seed in Seeds)
            {
                foreach (Cliff cliff in Cliffs(s, seed))
                {
                    rocks.Clear();
                    CliffArt.PlanRocks(seed, s, cliff.I, cliff.J, cliff.Feature, rocks);
                    foreach (CliffArt.Rock rock in rocks)
                    {
                        double u = rock.Z - cliff.Feature.LipZ;
                        string at = $"seed {seed} cliff ({cliff.I}, {cliff.J}) {rock.Kind} at u {u:F2}";
                        Assert.AreEqual(rock.Kind != CliffArt.RockKind.Stratum, rock.Solid, at);

                        if (rock.Solid)
                        {
                            solid++;
                            Assert.LessOrEqual(u + rock.ReachZ, -CliffArt.LipClearance + 1e-4, at + " reaches the lip");
                        }
                        else
                        {
                            flush++;
                            Assert.Greater(u, 0.0, at + ": strata belong to the face below the lip");
                            Assert.LessOrEqual(rock.Thickness, CliffArt.FlushHeight, at);
                        }
                    }
                }
            }
            Assert.Greater(solid, 500);
            Assert.Greater(flush, 500);
        }

        [Test]
        public void CliffRock_StandsProudAboveTheLip_AndLiesFlushBelowIt()
        {
            // On a steep slope: above the lip the rock stands out of the snow with its foot in it;
            // below the lip, where riders land, nothing stands higher than FlushHeight above it
            var s = DefaultSettings();
            int seed = 42;
            Func<float, float, float> height = (x, z) => -0.4f * z + 0.1f * x;
            int checkedCliffs = 0, faces = 0;
            foreach (Cliff cliff in Cliffs(s, seed))
            {
                DropFeature d = cliff.Feature;
                float lowest = float.MaxValue, highest = float.MinValue, flushHighest = float.MinValue;
                int above = 0, below = 0;

                // Every chunk the cliff's rock can stand on
                int cx0 = (int)Math.Round((d.LipX - d.Core - d.Shoulder) / ChunkSize);
                int cx1 = (int)Math.Round((d.LipX + d.Core + d.Shoulder) / ChunkSize);
                int cz0 = (int)Math.Round((d.LipZ - 30) / ChunkSize);
                int cz1 = (int)Math.Round((d.LipZ + d.Landing + 30) / ChunkSize);
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    for (int cz = cz0; cz <= cz1; cz++)
                    {
                        double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;
                        ArtModel model = CliffArt.BuildRocks(seed, s, cx, cz, ChunkSize, height);
                        foreach (ArtPart part in model.Parts)
                        {
                            foreach (Vec3 v in part.Vertices)
                            {
                                double u = oz + v.Z - d.LipZ;
                                if (Math.Abs(ox + v.X - d.LipX) > d.Core + d.Shoulder + 2 || u < -30 || u > d.Landing + 30) continue;

                                float rise = v.Y - height(v.X, v.Z);
                                if (u < 0)
                                {
                                    above++;
                                    if (part.Name != CliffArt.RockPart) continue;
                                    lowest = Math.Min(lowest, rise);
                                    highest = Math.Max(highest, rise);
                                }
                                else
                                {
                                    below++;
                                    flushHighest = Math.Max(flushHighest, rise);
                                }
                            }
                        }
                    }
                }

                if (above == 0) continue;   // every piece above the lip kept off a run
                checkedCliffs++;
                string at = $"cliff ({cliff.I}, {cliff.J})";
                Assert.Less(lowest, -0.2f, at + ": the rock should reach into the snow");
                Assert.Greater(highest, 0.8f, at + ": the rock above the lip should stand out of the snow");
                Assert.Less(highest, 4.5f, at + ": no rock towers over the lip");

                if (below == 0) continue;
                faces++;
                Assert.LessOrEqual(flushHighest, CliffArt.FlushHeight, at + ": the face below the lip is flush");
            }
            Assert.Greater(checkedCliffs, 5);
            Assert.Greater(faces, 5);
        }

        [Test]
        public void CliffRock_SolidPiecesGetABoxEach_AboveTheLipAndOutOfTheLane()
        {
            // The boxes the generator turns into colliders (tagged Rock): one for each solid piece
            // built, square to the snow, standing out of it, and like the rock clear of the lane
            // and ending above the lip, so the launch and the landing stay clear
            var s = DefaultSettings();
            Func<float, float, float> height = (x, z) => 0.05f * x - 0.15f * z;
            var rocks = new List<CliffArt.Rock>();
            var colliders = new List<CliffArt.RockCollider>();
            int boxes = 0;
            foreach (int seed in Seeds)
            {
                List<Cliff> cliffs = Cliffs(s, seed);
                for (int kx = -3; kx <= 3; kx++)
                {
                    for (int kz = 3; kz <= 11; kz++)
                    {
                        // A block of 3 x 3 chunks, built as one
                        float size = 3f * ChunkSize;
                        double ox = kx * (double)size, oz = kz * (double)size, half = size * 0.5;
                        colliders.Clear();
                        CliffArt.BuildRocks(seed, s, kx, kz, size, height, colliders);

                        int expected = 0;
                        foreach (Cliff cliff in cliffs)
                        {
                            if (Math.Abs(cliff.Feature.LipX - ox) > size || Math.Abs(cliff.Feature.LipZ - oz) > size) continue;
                            rocks.Clear();
                            CliffArt.PlanRocks(seed, s, cliff.I, cliff.J, cliff.Feature, rocks);
                            foreach (CliffArt.Rock rock in rocks)
                            {
                                if (rock.Solid && rock.X >= ox - half && rock.X < ox + half && rock.Z >= oz - half && rock.Z < oz + half) expected++;
                            }
                        }
                        Assert.AreEqual(expected, colliders.Count, $"seed {seed} block ({kx}, {kz}): one box for each solid piece");
                        boxes += colliders.Count;

                        foreach (CliffArt.RockCollider box in colliders)
                        {
                            string at = $"seed {seed} box at ({ox + box.Centre.X:F1}, {oz + box.Centre.Z:F1})";
                            Assert.AreEqual(1.0, box.Up.Length, 1e-3, at);
                            Assert.AreEqual(1.0, box.Forward.Length, 1e-3, at);
                            Assert.AreEqual(0.0, Vec3.Dot(box.Up, box.Forward), 1e-3, at);
                            // Square to the snow: up along the plane's own normal (a level or
                            // tipped-the-wrong-way box fails this)
                            Vec3 snowUp = new Vec3(-0.05f, 1f, 0.15f).Normalized();
                            Assert.Greater(Vec3.Dot(box.Up, snowUp), 0.9999f, at + " is square to the snow");
                            Assert.Greater(Math.Min(box.HalfSize.X, box.HalfSize.Z), 0.3f, at);

                            Vec3 top = box.Centre + box.Up * box.HalfSize.Y;
                            Vec3 foot = box.Centre - box.Up * box.HalfSize.Y;
                            Assert.Greater(top.Y - height(top.X, top.Z), 0.4f, at + " stands out of the snow");
                            Assert.That(foot.Y - height(foot.X, foot.Z), Is.InRange(-0.5f, 0f), at + " has its foot in the snow");

                            // Its own cliff: the nearest lip
                            DropFeature d = default;
                            double best = double.MaxValue;
                            foreach (Cliff cliff in cliffs)
                            {
                                double dx = cliff.Feature.LipX - (ox + box.Centre.X), dz = cliff.Feature.LipZ - (oz + box.Centre.Z);
                                if (dx * dx + dz * dz < best)
                                {
                                    best = dx * dx + dz * dz;
                                    d = cliff.Feature;
                                }
                            }

                            for (int sx = -1; sx <= 1; sx += 2)
                            {
                                for (int sy = -1; sy <= 1; sy += 2)
                                {
                                    for (int sz = -1; sz <= 1; sz += 2)
                                    {
                                        Vec3 corner = box.Corner(sx, sy, sz);
                                        double x = ox + corner.X, z = oz + corner.Z;
                                        Assert.LessOrEqual(z - d.LipZ, 0.0, at + ": a box reaches past the lip");
                                        Assert.GreaterOrEqual(Math.Abs(x - d.LipX), d.Core + 1, at + ": a box in the lane");
                                    }
                                }
                            }
                        }
                    }
                }
            }
            Assert.Greater(boxes, 300);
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
