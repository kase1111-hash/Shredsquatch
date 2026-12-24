using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Props;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ground items (GroundItemsLayout): rock outcrops out on the open mountain, stumps and
    /// logs on the groomed runs' margins and split-rail fences along the open runs. Each is
    /// planned by one chunk, keeps off the runs, reserved ground, the ice, blocked ground and the
    /// start lane over its whole footprint, the outcrops keep out of the forest's thickets and
    /// off its trees, they come about as often as the vegetation brief asks, and a chunk of them
    /// stays cheap to draw.
    /// </summary>
    [TestFixture]
    public class GroundItemsLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const float ChunkSize = 256f;

        // Chunks over the run tracks -6..5, from the spawn down past the glacier's edge
        private const int ChunkMinX = -6, ChunkMaxX = 6;
        private const int ChunkMinZ = 0, ChunkMaxZ = 37;

        private const double Tiny = 1e-6;

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        private static List<GroundItemsLayout.Item> PlanChunk(int seed, TerrainFeatureSettings s, int cx, int cz,
            Func<double, double, bool> blocked = null)
        {
            var items = new List<GroundItemsLayout.Item>();
            GroundItemsLayout.Plan(seed, s, cx, cz, ChunkSize, (x, z) => GroveStandIn.Cover(seed, x, z), blocked, items);
            return items;
        }

        // A rolling slope, so the models are stood on snow that is neither flat nor plane
        private static double Snow(double x, double z) => -0.15 * z + 1.5 * Math.Sin(x / 17.0) + 1.2 * Math.Cos(z / 23.0);

        private static GroundItemsLayout.ChunkModels BuildChunk(int seed, TerrainFeatureSettings s, int cx, int cz)
        {
            return GroundItemsLayout.Build(seed, s, cx, cz, ChunkSize, Snow, (x, z) => GroveStandIn.Cover(seed, x, z), null);
        }

        private static bool IsWood(GroundItemsLayout.Item item)
        {
            return item.Kind == GroundItemsLayout.ItemKind.Stump || item.Kind == GroundItemsLayout.ItemKind.Log;
        }

        private static bool IsSolid(GroundItemsLayout.Item item) => item.Kind != GroundItemsLayout.ItemKind.Post;

        // Points over an item's footprint: an outcrop's on a 5 x 5 grid, a stump's or a log's at
        // its corners, the middle of each side and its centre (in the footprint's own frame), a
        // post's at its foot (it is 15 cm across)
        private static IEnumerable<(double X, double Z)> Footprint(GroundItemsLayout.Item item)
        {
            if (item.Kind == GroundItemsLayout.ItemKind.Post)
            {
                yield return (item.X, item.Z);
                yield break;
            }

            int n = item.Kind == GroundItemsLayout.ItemKind.Outcrop ? 5 : 3;
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    double along = item.HalfLength * (2.0 * i / (n - 1) - 1.0);
                    double across = item.HalfWidth * (2.0 * j / (n - 1) - 1.0);
                    yield return (item.X + item.DirX * along + item.DirZ * across, item.Z + item.DirZ * along - item.DirX * across);
                }
            }
        }

        [Test]
        public void Plan_IsTheSameEveryTime_InAnyOrder()
        {
            var s = DefaultSettings();
            var first = new List<List<GroundItemsLayout.Item>>();
            for (int cx = -3; cx <= 3; cx++)
            {
                for (int cz = 1; cz <= 35; cz += 2) first.Add(PlanChunk(42, s, cx, cz));
            }

            // Planned again the other way round: no chunk's plan depends on what was planned before it
            int compared = 0;
            int k = first.Count;
            for (int cx = 3; cx >= -3; cx--)
            {
                for (int cz = 35; cz >= 1; cz -= 2)
                {
                    List<GroundItemsLayout.Item> a = first[--k];
                    List<GroundItemsLayout.Item> b = PlanChunk(42, s, cx, cz);
                    Assert.AreEqual(a.Count, b.Count, $"chunk ({cx}, {cz})");
                    for (int i = 0; i < a.Count; i++)
                    {
                        GroundItemsLayout.Item p = a[i], q = b[i];
                        Assert.IsTrue(p.Kind == q.Kind && p.X == q.X && p.Z == q.Z && p.Variant == q.Variant && p.Yaw == q.Yaw
                            && p.DirX == q.DirX && p.DirZ == q.DirZ && p.HalfLength == q.HalfLength && p.HalfWidth == q.HalfWidth
                            && p.Spans == q.Spans && p.NextX == q.NextX && p.NextZ == q.NextZ, $"item {i} of chunk ({cx}, {cz})");
                        compared++;
                    }
                }
            }
            Assert.Greater(compared, 500);

            // And the models, vertex for vertex
            for (int cz = 2; cz <= 32; cz += 6)
            {
                GroundItemsLayout.ChunkModels one = BuildChunk(42, s, 1, cz);
                GroundItemsLayout.ChunkModels two = BuildChunk(42, s, 1, cz);
                foreach ((ArtModel x, ArtModel y) in new[] { (one.Rocks, two.Rocks), (one.Ground, two.Ground) })
                {
                    Assert.AreEqual(x.Parts.Count, y.Parts.Count);
                    for (int p = 0; p < x.Parts.Count; p++)
                    {
                        Assert.AreEqual(x.Parts[p].Name, y.Parts[p].Name);
                        Assert.AreEqual(x.Parts[p].Vertices.Count, y.Parts[p].Vertices.Count);
                        for (int v = 0; v < x.Parts[p].Vertices.Count; v++)
                        {
                            Vec3 a = x.Parts[p].Vertices[v], b = y.Parts[p].Vertices[v];
                            Assert.IsTrue(a.X == b.X && a.Y == b.Y && a.Z == b.Z, $"{x.Name}/{x.Parts[p].Name} vertex {v}");
                        }
                    }
                }
                Assert.AreEqual(one.RockSolids.Count, two.RockSolids.Count);
                Assert.AreEqual(one.WoodSolids.Count, two.WoodSolids.Count);
            }
        }

        [Test]
        public void EveryItem_IsPlannedByOneChunk()
        {
            var s = DefaultSettings();
            int total = 0;
            foreach (int seed in Seeds)
            {
                var seen = new HashSet<string>();
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        double minX = (cx - 0.5) * ChunkSize, maxX = (cx + 0.5) * ChunkSize;
                        double minZ = (cz - 0.5) * ChunkSize, maxZ = (cz + 0.5) * ChunkSize;
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            total++;
                            string at = $"seed {seed} {item.Kind} at ({item.X:F2}, {item.Z:F2}) in chunk ({cx}, {cz})";
                            Assert.IsTrue(seen.Add($"{item.Kind} {item.X:R} {item.Z:R}"), at + " is planned twice");

                            // Outcrops and posts stand in the chunk that plans them (half-open); the
                            // wood of a station near its edge may lie a few metres over it
                            double margin = IsWood(item) ? 5 : 0;
                            Assert.IsTrue(item.X >= minX - margin && item.X < maxX + margin
                                && item.Z >= minZ - margin && item.Z < maxZ + margin, at);
                        }
                    }
                }
            }
            Assert.Greater(total, 10000);
        }

        [Test]
        public void Items_KeepOffTheRuns_AndSolidOnesOffTheTreeClearings()
        {
            var s = DefaultSettings();
            int solids = 0, posts = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            string at = $"seed {seed} {item.Kind} at ({item.X:F2}, {item.Z:F2})";
                            foreach ((double x, double z) in Footprint(item))
                            {
                                Assert.IsFalse(RunLayout.IsOnRun(seed, s, x, z), at + $" on a run at ({x:F2}, {z:F2})");

                                // Nothing solid where the scattered trees are cleared for the runs
                                if (IsSolid(item)) Assert.IsFalse(RunLayout.ClearsTrees(seed, s, x, z), at + $" in a clearing at ({x:F2}, {z:F2})");
                            }

                            if (IsSolid(item))
                            {
                                solids++;
                                continue;
                            }

                            posts++;
                            if (!item.Spans) continue;
                            Assert.IsFalse(RunLayout.IsOnRun(seed, s, item.NextX, item.NextZ), at + " next post");
                            Assert.IsFalse(RunLayout.IsOnRun(seed, s, (item.X + item.NextX) * 0.5, (item.Z + item.NextZ) * 0.5), at + " span");
                        }
                    }
                }
            }
            Assert.Greater(solids, 5000);
            Assert.Greater(posts, 2000);
        }

        [Test]
        public void Wood_LiesBetweenTheRunsClearingAndItsForest()
        {
            var s = DefaultSettings();
            int stumps = 0, logs = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            if (!IsWood(item)) continue;
                            string at = $"seed {seed} {item.Kind} at ({item.X:F2}, {item.Z:F2})";
                            RunSegment segment = RunLayout.Segment(seed, s, item.Track, RunLayout.SegmentOf(item.Z));
                            Assert.IsTrue(segment.IsGroomed, at + " beside no groomed run");
                            Assert.AreEqual(1, Math.Abs(item.Side), at);

                            // Every corner of it between the run's tree clearing (18 m) and the forest bands (22 m)
                            for (int k = 0; k < 4; k++)
                            {
                                GroundItemsLayout.Corner(item, k, out double x, out double z);
                                double fromCentre = item.Side * (x - RunLayout.CentreX(seed, item.Track, z));
                                Assert.GreaterOrEqual(fromCentre, GroundItemsLayout.WoodNear - Tiny, at + $" corner {k}");
                                Assert.LessOrEqual(fromCentre, GroundItemsLayout.WoodFar + Tiny, at + $" corner {k}");
                                Assert.IsTrue(z >= segment.StartZ && z < segment.EndZ, at + $" corner {k} off its segment");
                            }

                            if (item.Kind == GroundItemsLayout.ItemKind.Stump)
                            {
                                stumps++;
                                continue;
                            }

                            // A log lies within LogTurn degrees of the run's own direction
                            logs++;
                            Assert.AreEqual(1.0, item.DirX * item.DirX + item.DirZ * item.DirZ, 1e-9, at);
                            double run = RunLayout.CentreX(seed, item.Track, item.Z + 0.5) - RunLayout.CentreX(seed, item.Track, item.Z - 0.5);
                            double turn = (Math.Atan2(item.DirX, item.DirZ) - Math.Atan(run)) * 180.0 / Math.PI;
                            Assert.LessOrEqual(Math.Abs(turn), GroundItemsLayout.LogTurn + 1e-6, at);
                        }
                    }
                }
            }

            // A station is a group of one to three stumps 60% of the time and a log 25%
            Assert.Greater(stumps, 3000);
            Assert.Greater(logs, 500);
            Assert.Greater(stumps, 3 * logs);
            Assert.Less(stumps, 7 * logs);
        }

        [Test]
        public void Outcrops_KeepWellClearOfTheRuns_InACellOfTheirOwn()
        {
            var s = DefaultSettings();
            int outcrops = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            if (item.Kind != GroundItemsLayout.ItemKind.Outcrop) continue;
                            outcrops++;
                            string at = $"seed {seed} outcrop at ({item.X:F2}, {item.Z:F2})";
                            Assert.AreEqual(OutcropArt.Get(item.Variant).Reach, item.HalfLength, 1e-6, at);

                            // Its whole footprint, skirt and grass, outside the forest bands of every
                            // groomed run and well off every tree run's corridor (the whole segment's)
                            foreach ((double x, double z) in Footprint(item))
                            {
                                for (int track = RunLayout.TrackOf(x) - 1; track <= RunLayout.TrackOf(x) + 1; track++)
                                {
                                    RunKind kind = RunLayout.KindOf(seed, s, track, RunLayout.SegmentOf(z));
                                    if (kind == RunKind.Open || kind == RunKind.Fenced || kind == RunKind.Lit)
                                    {
                                        Assert.GreaterOrEqual(Math.Abs(x - RunLayout.CentreX(seed, track, z)),
                                            GroundItemsLayout.OutcropRunClear - Tiny, at + $" by a groomed run at ({x:F2}, {z:F2})");
                                    }
                                    else if (kind == RunKind.TreeRun)
                                    {
                                        Assert.GreaterOrEqual(Math.Abs(x - RunLayout.TreeRunCentreX(seed, track, z)),
                                            RunLayout.TreeRunHalfWidth + GroundItemsLayout.OutcropTreeRunClear - Tiny,
                                            at + $" by a tree run at ({x:F2}, {z:F2})");
                                    }
                                }
                            }

                            // In the 64 m cell it was rolled for, so no two outcrops overlap, and not in a grove
                            double cellX = Math.Floor(item.X / GroundItemsLayout.OutcropCell);
                            double cellZ = Math.Floor(item.Z / GroundItemsLayout.OutcropCell);
                            for (int k = 0; k < 4; k++)
                            {
                                GroundItemsLayout.Corner(item, k, out double x, out double z);
                                Assert.AreEqual(cellX, Math.Floor(x / GroundItemsLayout.OutcropCell), at + $" corner {k}");
                                Assert.AreEqual(cellZ, Math.Floor(z / GroundItemsLayout.OutcropCell), at + $" corner {k}");
                            }
                            double cover = GroveStandIn.Cover(seed, (cellX + 0.5) * GroundItemsLayout.OutcropCell,
                                (cellZ + 0.5) * GroundItemsLayout.OutcropCell);
                            Assert.Less(cover, GroundItemsLayout.GroveSkip, at + " in a grove");
                        }
                    }
                }
            }
            Assert.Greater(outcrops, 2000);
        }

        [Test]
        public void Outcrops_RollOnTheForestsCells()
        {
            // An outcrop's cell is a thicket's cell, so it can tell whether the forest plants one
            // there; and a cell whose centre is deep enough in a grove for a thicket holds none
            Assert.AreEqual(ForestLayout.ThicketCell, GroundItemsLayout.OutcropCell);
            Assert.LessOrEqual(GroundItemsLayout.GroveSkip, ForestLayout.ThicketCover);
        }

        [Test]
        public void Outcrops_KeepOutOfThicketCells_AndOffTheForestsTrees()
        {
            // Both layouts as the generator plans them, with one grove cover. A thicket is judged
            // by the groves at its own centre, so it can stand in a cell whose centre is in the
            // open: no outcrop there all the same, and no tree of the forest (band, thicket or
            // sapling) on an outcrop's footprint or within a trunk's radius of it
            const double Cell = GroundItemsLayout.OutcropCell;
            var s = DefaultSettings();
            int outcrops = 0, near = 0, openThicketCells = 0;
            var trees = new List<ForestLayout.Tree>();
            foreach (int seed in Seeds)
            {
                Func<double, double, double> cover = (x, z) => GroveStandIn.Cover(seed, x, z);
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        // The chunk's forest, and a metre past its edges for a trunk just over one
                        double minX = (cx - 0.5) * ChunkSize, minZ = (cz - 0.5) * ChunkSize;
                        trees.Clear();
                        ForestLayout.Plan(seed, s, minX - 1, minZ - 1, minX + ChunkSize + 1, minZ + ChunkSize + 1, cover, null, trees);

                        // The chunk's 4 x 4 cells that hold a thicket though their centre is in the
                        // open: those the cell's centre alone would not keep an outcrop out of
                        int i0 = (int)Math.Floor(minX / Cell), j0 = (int)Math.Floor(minZ / Cell);
                        for (int i = i0; i < i0 + 4; i++)
                        {
                            for (int j = j0; j < j0 + 4; j++)
                            {
                                ForestLayout.ThicketCentre(seed, i, j, out double tx, out double tz);
                                bool open = cover((i + 0.5) * Cell, (j + 0.5) * Cell) < GroundItemsLayout.GroveSkip;
                                if (open && ForestLayout.HasThicket(seed, i, j, tx, tz, cover)) openThicketCells++;
                            }
                        }

                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            if (item.Kind != GroundItemsLayout.ItemKind.Outcrop) continue;
                            outcrops++;
                            string at = $"seed {seed} outcrop at ({item.X:F2}, {item.Z:F2})";

                            int cellX = (int)Math.Floor(item.X / Cell), cellZ = (int)Math.Floor(item.Z / Cell);
                            ForestLayout.ThicketCentre(seed, cellX, cellZ, out double thicketX, out double thicketZ);
                            Assert.IsFalse(ForestLayout.HasThicket(seed, cellX, cellZ, thicketX, thicketZ, cover),
                                at + $" shares cell ({cellX}, {cellZ}) with a thicket centred at ({thicketX:F2}, {thicketZ:F2})");

                            foreach (ForestLayout.Tree tree in trees)
                            {
                                // How far out of the footprint the trunk stands, along it and across it
                                double dx = tree.X - item.X, dz = tree.Z - item.Z;
                                double along = Math.Abs(dx * item.DirX + dz * item.DirZ) - item.HalfLength;
                                double across = Math.Abs(dx * item.DirZ - dz * item.DirX) - item.HalfWidth;
                                double trunk = ForestArt.TrunkRadius * tree.Scale;
                                Assert.IsFalse(along < trunk && across < trunk,
                                    at + $": a {tree.Species} at ({tree.X:F2}, {tree.Z:F2}) stands on it");
                                if (along < 10 && across < 10) near++;
                            }
                        }
                    }
                }
            }
            Assert.Greater(outcrops, 2000);
            Assert.Greater(openThicketCells, 300, "no thicket in a cell whose centre is in the open");
            Assert.Greater(near, 100, "no forest near enough to the outcrops to test");
        }

        [Test]
        public void Outcrops_NeverMoreThanEightToAChunk()
        {
            // With no groves at all the Extreme zone's chunks roll the most of them
            var s = DefaultSettings();
            int most = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = 18; cz <= 34; cz++)
                    {
                        var items = new List<GroundItemsLayout.Item>();
                        GroundItemsLayout.Plan(seed, s, cx, cz, ChunkSize, null, null, items);
                        int outcrops = 0;
                        double priority = double.MinValue;
                        foreach (GroundItemsLayout.Item item in items)
                        {
                            if (item.Kind != GroundItemsLayout.ItemKind.Outcrop) continue;
                            outcrops++;

                            // The surest cells first
                            Assert.GreaterOrEqual(item.Priority, priority);
                            priority = item.Priority;
                        }
                        Assert.LessOrEqual(outcrops, GroundItemsLayout.MaxOutcropsPerChunk, $"seed {seed} chunk ({cx}, {cz})");
                        most = Math.Max(most, outcrops);
                    }
                }
            }
            Assert.AreEqual(GroundItemsLayout.MaxOutcropsPerChunk, most, "the cap never came into play");
        }

        [Test]
        public void Items_KeepOffReservedGround_AndTheIce()
        {
            var s = DefaultSettings();
            int items = 0, onGlacierRows = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            items++;
                            string at = $"seed {seed} {item.Kind} at ({item.X:F2}, {item.Z:F2})";
                            foreach ((double x, double z) in Footprint(item))
                            {
                                Assert.IsFalse(TerrainFeatures.IsReserved(seed, s, x, z), at + $" on reserved ground at ({x:F2}, {z:F2})");
                            }

                            double r = Math.Max(item.HalfLength, item.HalfWidth);
                            Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, s, item.X, item.Z - r), at + " on the ice");
                            Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, s, item.X, item.Z + r), at + " on the ice");
                            if (item.Z > GlacierLayout.StartZ - 600) onGlacierRows++;

                            if (!item.Spans) continue;
                            Assert.IsFalse(TerrainFeatures.IsReserved(seed, s, item.NextX, item.NextZ), at + " next post");
                            Assert.IsFalse(TerrainFeatures.IsReserved(seed, s, (item.X + item.NextX) * 0.5, (item.Z + item.NextZ) * 0.5), at + " span");
                            Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, s, item.NextX, item.NextZ), at + " next post on the ice");
                        }
                    }
                }
            }
            Assert.Greater(items, 10000);
            Assert.Greater(onGlacierRows, 0, "nothing near the glacier's edge to test");
        }

        [Test]
        public void Items_KeepOffBlockedGround()
        {
            // Discs of blocked ground (as the generator's props, coins and rails make), 37 m apart
            var s = DefaultSettings();
            Func<double, double, bool> blocked = (x, z) =>
            {
                double dx = x - 37.0 * Math.Round(x / 37.0), dz = z - 37.0 * Math.Round(z / 37.0);
                return dx * dx + dz * dz < 4.0 * 4.0;
            };

            int free = 0, kept = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = 1; cz <= 34; cz++)
                    {
                        free += PlanChunk(seed, s, cx, cz).Count;
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz, blocked))
                        {
                            kept++;
                            string at = $"seed {seed} {item.Kind} at ({item.X:F2}, {item.Z:F2})";
                            foreach ((double x, double z) in Footprint(item)) Assert.IsFalse(blocked(x, z), at + $" at ({x:F2}, {z:F2})");
                            if (!item.Spans) continue;
                            Assert.IsFalse(blocked(item.NextX, item.NextZ), at + " next post");
                            Assert.IsFalse(blocked((item.X + item.NextX) * 0.5, (item.Z + item.NextZ) * 0.5), at + " span");
                        }
                    }
                }
            }
            Assert.Greater(kept, 5000);
            Assert.Less(kept, free - 200, "the blocked ground hardly took anything");
        }

        [Test]
        public void Items_KeepOffTheStartLane()
        {
            // PropLayout's start rule, over each item's whole reach: nothing by the spawn, and
            // nothing in the lane down from it
            var s = DefaultSettings();
            int near = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = -2; cx <= 2; cx++)
                {
                    for (int cz = -1; cz <= 2; cz++)
                    {
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            string at = $"seed {seed} {item.Kind} at ({item.X:F2}, {item.Z:F2})";
                            double r = Math.Max(item.HalfLength, item.HalfWidth);
                            Assert.GreaterOrEqual(item.Z - r, PropLayout.SpawnZ, at + " by the spawn");
                            Assert.IsFalse(item.Z - r < PropLayout.StartLaneZ && Math.Abs(item.X) < PropLayout.StartLaneHalfWidth + r,
                                at + " in the start lane");
                            if (item.Z - r < PropLayout.StartLaneZ + 64) near++;
                        }
                    }
                }
            }
            Assert.Greater(near, 0, "nothing near the start to test");
        }

        [Test]
        public void Fences_StandOnlyAlongTheOpenRuns()
        {
            var s = DefaultSettings();
            int posts = 0, spans = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            if (item.Kind != GroundItemsLayout.ItemKind.Post) continue;
                            posts++;
                            string at = $"seed {seed} post at ({item.X:F2}, {item.Z:F2})";

                            RunSegment segment = RunLayout.Segment(seed, s, item.Track, RunLayout.SegmentOf(item.Z));
                            Assert.AreEqual(RunKind.Open, segment.Kind, at);
                            Assert.AreEqual(RunLayout.CentreX(seed, item.Track, item.Z) + item.Side * GroundItemsLayout.FenceOffset, item.X, Tiny, at);
                            Assert.AreEqual(0.0, Math.IEEERemainder(item.Z, GroundItemsLayout.FenceSpan), Tiny, at + " off the post grid");

                            // Clear of the trail sign at the top and of the next segment at the bottom, as the lining is
                            Assert.GreaterOrEqual(item.Z, segment.StartZ + 16 - Tiny, at);
                            Assert.LessOrEqual(item.Z, segment.EndZ - 8 + Tiny, at);

                            if (!item.Spans) continue;
                            spans++;
                            Assert.AreEqual(item.Z + GroundItemsLayout.FenceSpan, item.NextZ, Tiny, at);
                            Assert.AreEqual(RunLayout.CentreX(seed, item.Track, item.NextZ) + item.Side * GroundItemsLayout.FenceOffset,
                                item.NextX, Tiny, at);
                            Assert.LessOrEqual(item.NextZ, segment.EndZ - 8 + Tiny, at);
                        }
                    }
                }
            }
            Assert.Greater(posts, 2000);
            Assert.Greater(spans, posts * 0.85, "most posts carry rails");
        }

        [Test]
        public void Counts_AreWhatTheVegetationBriefAsks()
        {
            // As the brief measured them: seed 42, chunks x -6 to 6, its stand-in for the grove
            // noise, and Relief off. The terrain relief is still a stub in this workstream's tree
            // (TerrainFeatures.Relief.cs), so the crests come from the drops and chutes alone. The long
            // rails are off as well: one that runs along a run stands in the place of its fence. So are the
            // great rocks, which came later and take room of their own.
            var s = new TerrainFeatureSettings { Relief = false, RailLines = false, GreatRocks = false };
            const int seed = 42;
            var zones = new[]
            {
                ("Tutorial", 2, 7, 2.0, 18.7),
                ("Forest", 8, 19, 2.9, 11.8),
                ("Extreme", 20, 34, 5.0, 4.7)
            };

            foreach ((string name, int z0, int z1, double outcropsWanted, double spansWanted) in zones)
            {
                int chunks = 0, outcrops = 0, wood = 0, spans = 0;
                for (int cx = -6; cx <= 6; cx++)
                {
                    for (int cz = z0; cz <= z1; cz++)
                    {
                        chunks++;
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            if (item.Kind == GroundItemsLayout.ItemKind.Outcrop) outcrops++;
                            else if (IsWood(item)) wood++;
                            else if (item.Spans) spans++;
                        }
                    }
                }

                double perChunk = outcrops / (double)chunks;
                Assert.That(perChunk, Is.InRange(outcropsWanted * 0.7, outcropsWanted * 1.3), name + " outcrops per chunk");
                perChunk = wood / (double)chunks;
                Assert.That(perChunk, Is.InRange(8 * 0.7, 12 * 1.3), name + " stumps and logs per chunk");
                perChunk = spans / (double)chunks;
                Assert.That(perChunk, Is.InRange(spansWanted * 0.7, spansWanted * 1.3), name + " fence spans per chunk");
            }
        }

        [Test]
        public void Chunk_StaysCheapToDraw()
        {
            var s = DefaultSettings();
            var rockParts = new HashSet<string> { OutcropArt.StonePart, OutcropArt.DarkStonePart, GroundScatter.SnowPart };
            var groundParts = new HashSet<string>
            {
                MarginWoodArt.BarkPart, MarginWoodArt.CutPart, RailFenceArt.RailPart, OutcropArt.GrassPart, GroundScatter.SnowPart
            };

            int most = 0, mostParts = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = 1; cz <= 35; cz++)
                    {
                        GroundItemsLayout.ChunkModels models = BuildChunk(seed, s, cx, cz);
                        string at = $"seed {seed} chunk ({cx}, {cz})";
                        int triangles = models.Rocks.TriangleCount + models.Ground.TriangleCount;
                        int parts = models.Rocks.Parts.Count + models.Ground.Parts.Count;
                        Assert.LessOrEqual(triangles, GroundItemsLayout.MaxTriangles, at);
                        Assert.LessOrEqual(parts, GroundItemsLayout.MaxParts, at + ": each part is a draw call");
                        most = Math.Max(most, triangles);
                        mostParts = Math.Max(mostParts, parts);

                        foreach ((ArtModel model, HashSet<string> names) in new[] { (models.Rocks, rockParts), (models.Ground, groundParts) })
                        {
                            foreach (ArtPart part in model.Parts)
                            {
                                Assert.IsTrue(names.Contains(part.Name), at + $" {model.Name} has a part {part.Name}");
                                Assert.Greater(part.TriangleCount, 0, at);
                                Assert.Less(part.TriangleCount, 21845, at + " a mesh past 65,535 vertices");
                                Assert.AreEqual(0f, part.Metallic, at);
                                Assert.AreEqual(0f, part.Emission.R + part.Emission.G + part.Emission.B, at + " nothing here glows");
                            }
                        }
                    }
                }
            }
            Assert.Greater(most, 2500);
            Assert.Greater(mostParts, 5);
        }

        [Test]
        public void Build_CountsWhatItCosts()
        {
            // Every planned item is built when the chunk is under its budget, and Triangles says
            // exactly what each one adds (the budget is kept with it)
            var s = DefaultSettings();
            int chunks = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = -4; cx <= 4; cx++)
                {
                    for (int cz = 1; cz <= 34; cz += 3)
                    {
                        List<GroundItemsLayout.Item> items = PlanChunk(seed, s, cx, cz);
                        int planned = 0, outcrops = 0, stumps = 0, logs = 0, posts = 0, spans = 0;
                        foreach (GroundItemsLayout.Item item in items)
                        {
                            planned += GroundItemsLayout.Triangles(item);
                            if (item.Kind == GroundItemsLayout.ItemKind.Outcrop) outcrops++;
                            else if (item.Kind == GroundItemsLayout.ItemKind.Stump) stumps++;
                            else if (item.Kind == GroundItemsLayout.ItemKind.Log) logs++;
                            else
                            {
                                posts++;
                                if (item.Spans) spans++;
                            }
                        }
                        if (planned > GroundItemsLayout.MaxTriangles) continue;

                        chunks++;
                        string at = $"seed {seed} chunk ({cx}, {cz})";
                        GroundItemsLayout.ChunkModels models = BuildChunk(seed, s, cx, cz);
                        Assert.AreEqual(planned, models.Rocks.TriangleCount + models.Ground.TriangleCount, at);
                        Assert.AreEqual(outcrops, models.Outcrops, at);
                        Assert.AreEqual(stumps, models.Stumps, at);
                        Assert.AreEqual(logs, models.Logs, at);
                        Assert.AreEqual(posts, models.Posts, at);
                        Assert.AreEqual(spans, models.Spans, at);
                    }
                }
            }
            Assert.Greater(chunks, 200);
        }

        [Test]
        public void Build_StandsEverythingOnTheSnow_WithBoxesForTheSolids()
        {
            var s = DefaultSettings();
            int boxes = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = -4; cx <= 4; cx++)
                {
                    for (int cz = 1; cz <= 34; cz += 3)
                    {
                        GroundItemsLayout.ChunkModels models = BuildChunk(seed, s, cx, cz);
                        double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;
                        string at = $"seed {seed} chunk ({cx}, {cz})";

                        // A box for every boulder (two or three to an outcrop), stump and log; none for a fence
                        Assert.AreEqual(models.Stumps + models.Logs, models.WoodSolids.Count, at);
                        Assert.GreaterOrEqual(models.RockSolids.Count, 2 * models.Outcrops, at);
                        Assert.LessOrEqual(models.RockSolids.Count, 3 * models.Outcrops, at);

                        foreach ((List<CliffArt.RockCollider> solids, double highest) in new[] { (models.RockSolids, 4.0), (models.WoodSolids, 0.7) })
                        {
                            foreach (CliffArt.RockCollider box in solids)
                            {
                                boxes++;
                                Assert.AreEqual(1f, box.Up.Length, 1e-4f, at);
                                Assert.AreEqual(1f, box.Forward.Length, 1e-4f, at);
                                Assert.AreEqual(0f, Vec3.Dot(box.Up, box.Forward), 1e-4f, at);
                                Assert.Greater(box.Up.Y, 0.9f, at + " a box tipped over");
                                Assert.IsTrue(box.HalfSize.X > 0f && box.HalfSize.Y > 0f && box.HalfSize.Z > 0f, at);

                                // Sunk into the snow at every corner, and no higher than the thing it makes solid
                                for (int k = 0; k < 4; k++)
                                {
                                    Vec3 low = box.Corner(k % 2 == 0 ? -1 : 1, -1, k < 2 ? -1 : 1);
                                    Vec3 high = box.Corner(k % 2 == 0 ? -1 : 1, 1, k < 2 ? -1 : 1);
                                    Assert.Less(low.Y, Snow(ox + low.X, oz + low.Z), at + " a box floats");
                                    Assert.Less(high.Y, Snow(ox + high.X, oz + high.Z) + highest, at + " a box stands too high");
                                    Assert.Less(Math.Abs(low.X), ChunkSize * 0.5 + 8, at);
                                    Assert.Less(Math.Abs(low.Z), ChunkSize * 0.5 + 8, at);
                                }
                            }
                        }

                        // The models stand on the snow: nothing far under it or floating over it
                        // (a boulder is squashed into the snow down to most of its radius)
                        foreach ((ArtModel model, double below, double above) in new[] { (models.Rocks, 4.0, 4.5), (models.Ground, 1.0, 1.5) })
                        {
                            foreach (ArtPart part in model.Parts)
                            {
                                foreach (Vec3 v in part.Vertices)
                                {
                                    double snow = Snow(ox + v.X, oz + v.Z);
                                    Assert.Greater(v.Y, snow - below, at + $" {part.Name} buried at ({v.X:F1}, {v.Z:F1})");
                                    Assert.Less(v.Y, snow + above, at + $" {part.Name} floating at ({v.X:F1}, {v.Z:F1})");
                                }
                            }
                        }
                    }
                }
            }
            Assert.Greater(boxes, 2000);
        }

        [Test]
        public void Salts_AreTheGroundItemsOwn()
        {
            int[] salts = GroundItemsLayout.Salts();
            Assert.Greater(salts.Length, 5);
            var seen = new HashSet<int>();
            foreach (int salt in salts)
            {
                Assert.IsTrue(seen.Add(salt), $"salt {salt} twice");
                Assert.That(salt, Is.InRange(131, 139), $"salt {salt} outside the ground items' block");
            }
        }

        [Test]
        public void CouloirSalts_AreTheCoursesOwn()
        {
            int[] salts = GroundItemsLayout.CouloirSalts();
            Assert.AreEqual(4, salts.Length);
            var seen = new HashSet<int>();
            foreach (int salt in salts)
            {
                Assert.IsTrue(seen.Add(salt), $"salt {salt} twice");
                Assert.That(salt, Is.InRange(160, 163), $"salt {salt} outside the couloir boulders' block");
                Assert.AreEqual(-1, Array.IndexOf(GroundItemsLayout.Salts(), salt), $"salt {salt} is the ground items' too");
            }

            // Nothing else in the game claims the block
            foreach (Type type in typeof(GroundItemsLayout).Assembly.GetTypes())
            {
                if (type == typeof(GroundItemsLayout)) continue;
                foreach (FieldInfo f in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                {
                    if (!f.IsLiteral || f.FieldType != typeof(int) || !f.Name.StartsWith("Salt", StringComparison.Ordinal)) continue;
                    int v = (int)f.GetRawConstantValue();
                    Assert.IsFalse(v >= 160 && v <= 163, $"{type.Name}.{f.Name} = {v} is in the couloir boulders' block");
                }
            }
        }

        [Test]
        public void NoItems_InTheSectionsPastTheGlacier_OnlyBouldersInTheCouloir()
        {
            var s = DefaultSettings();
            int couloir = 0;
            foreach (int seed in new[] { 1, 42 })
            {
                for (int cx = -4; cx <= 4; cx++)
                {
                    for (int cz = CourseRows.First(CourseSection.Glacier); cz <= CourseRows.Last(CourseSection.Moguls); cz++)
                    {
                        foreach (GroundItemsLayout.Item item in PlanChunk(seed, s, cx, cz))
                        {
                            string at = $"seed {seed} {item.Kind} at ({item.X:F2}, {item.Z:F2})";
                            foreach ((double x, double z) in Footprint(item))
                            {
                                CourseSection section = CourseMap.SectionAt(z);
                                Assert.IsTrue(section == CourseSection.Glacier || section == CourseSection.Couloir, at + " in the " + section);
                            }

                            if (CourseMap.SectionAt(item.Z) != CourseSection.Couloir) continue;
                            Assert.AreEqual(GroundItemsLayout.ItemKind.Outcrop, item.Kind, at);
                            Assert.IsTrue(CourseMap.TryGetGully(seed, item.X, item.Z, out CouloirGully g) && g.OnFloor, at + " off the gully floors");
                            Assert.IsTrue(item.Bare, at + ": bare boulders on the snow, with no earth or grass round them");
                            Assert.Less(GroundItemsLayout.Triangles(item), OutcropArt.Get(item.Variant).TriangleCount, at + ": the boulders' triangles only");
                            couloir++;
                        }
                    }
                }
            }
            Assert.Greater(couloir, 200);
        }

        [Test]
        public void CouloirBoulders_KeepTheCentreLineClear()
        {
            var s = DefaultSettings();
            int boulders = 0, longLines = 0, longLinesWithOne = 0, most = 0;
            foreach (int seed in Seeds)
            {
                var seen = new HashSet<string>();
                for (int cx = -4; cx <= 4; cx++)
                {
                    for (int cz = CourseRows.First(CourseSection.Couloir); cz <= CourseRows.Last(CourseSection.Couloir); cz++)
                    {
                        double minX = (cx - 0.5) * ChunkSize, maxX = (cx + 0.5) * ChunkSize;
                        double minZ = (cz - 0.5) * ChunkSize, maxZ = (cz + 0.5) * ChunkSize;
                        List<GroundItemsLayout.Item> items = PlanChunk(seed, s, cx, cz);
                        List<GroundItemsLayout.Item> again = PlanChunk(seed, s, cx, cz);
                        Assert.AreEqual(items.Count, again.Count);

                        int inChunk = 0;
                        for (int i = 0; i < items.Count; i++)
                        {
                            GroundItemsLayout.Item item = items[i];
                            string at = $"seed {seed} chunk ({cx}, {cz}): boulder at ({item.X:F2}, {item.Z:F2})";
                            Assert.AreEqual(item.X, again[i].X, at + " moved between two plans");
                            Assert.AreEqual(item.Z, again[i].Z, at);
                            Assert.AreEqual(item.Variant, again[i].Variant, at);
                            if (CourseMap.SectionAt(item.Z) != CourseSection.Couloir) continue;

                            inChunk++;
                            Assert.IsTrue(seen.Add($"{item.X:R} {item.Z:R}"), at + " is planned twice");
                            Assert.IsTrue(item.X >= minX && item.X < maxX && item.Z >= minZ && item.Z < maxZ, at + " outside its chunk");
                            Assert.That(item.Variant, Is.InRange(0, 3), at);

                            double reach = OutcropArt.Get(item.Variant).Reach;
                            Assert.AreEqual(reach, item.HalfLength, 1e-9, at);
                            Assert.IsTrue(CourseMap.TryGetGully(seed, item.X, item.Z, out CouloirGully g), at);
                            double off = Math.Abs(item.X - g.CentreX);
                            Assert.GreaterOrEqual(off, GroundItemsLayout.CouloirCentreClear + reach - 1e-9, at + " on the clear line");
                            Assert.LessOrEqual(off + reach, g.FloorHalfWidth + 1e-9, at + " up the wall");
                            foreach ((double x, double z) in Footprint(item))
                            {
                                Assert.IsFalse(TerrainFeatures.IsReserved(seed, s, x, z), at + $" on reserved ground at ({x:F2}, {z:F2})");
                            }
                            boulders++;
                        }
                        Assert.LessOrEqual(inChunk, GroundItemsLayout.MaxCouloirItemsPerChunk, $"seed {seed} chunk ({cx}, {cz})");
                        most = Math.Max(most, inChunk);

                        // Chunks a good length of gully runs down, where the couloir is fully there, mostly hold one
                        if (CentreLine(seed, minX, minZ, maxX, maxZ) >= 200)
                        {
                            longLines++;
                            if (inChunk > 0) longLinesWithOne++;
                        }
                    }
                }
            }
            Assert.Greater(boulders, 300);
            Assert.Greater(longLines, 30);
            Assert.GreaterOrEqual(longLinesWithOne, 0.8 * longLines, $"{longLinesWithOne} of {longLines} chunks");
            Assert.Greater(most, 6);
        }

        // Metres of gully centre line inside the rectangle where the couloir is fully there
        private static double CentreLine(int seed, double minX, double minZ, double maxX, double maxZ)
        {
            double metres = 0;
            for (double z = minZ + 0.5; z < maxZ; z += 1)
            {
                if (CourseMap.SectionAt(z) != CourseSection.Couloir || CourseMap.Presence(CourseSection.Couloir, z) < 0.9) continue;
                int cycle = CourseMap.CycleOf(z);
                int first = (int)Math.Floor((minX - 300) / CourseMap.GullyPitch);
                int last = (int)Math.Ceiling((maxX + 300) / CourseMap.GullyPitch);
                for (int index = first; index <= last; index++)
                {
                    double x = CourseMap.GullyCentreX(seed, cycle, index, z);
                    if (x >= minX && x < maxX) metres += 1;
                }
            }
            return metres;
        }

        [Test]
        public void Items_SwitchOffWithTheFeaturesAndTheRuns()
        {
            var off = DefaultSettings();
            off.Enabled = false;
            var noRuns = DefaultSettings();
            noRuns.Runs = false;
            var items = new List<GroundItemsLayout.Item>();
            int outcrops = 0;
            for (int cx = -3; cx <= 3; cx++)
            {
                for (int cz = 2; cz <= 30; cz += 2)
                {
                    items.Clear();
                    Assert.AreEqual(0, GroundItemsLayout.Plan(42, null, cx, cz, ChunkSize, null, null, items));
                    Assert.AreEqual(0, GroundItemsLayout.Plan(42, off, cx, cz, ChunkSize, null, null, items));
                    Assert.AreEqual(0, items.Count);
                    Assert.AreEqual(0, GroundItemsLayout.Build(42, off, cx, cz, ChunkSize, Snow, null, null).Ground.TriangleCount);

                    // Without the runs there are no margins and no fences, only the outcrops
                    GroundItemsLayout.Plan(42, noRuns, cx, cz, ChunkSize, null, null, items);
                    foreach (GroundItemsLayout.Item item in items)
                    {
                        Assert.AreEqual(GroundItemsLayout.ItemKind.Outcrop, item.Kind);
                        outcrops++;
                    }
                }
            }
            Assert.Greater(outcrops, 50);

            items.Clear();
            Assert.AreEqual(0, GroundItemsLayout.Plan(42, DefaultSettings(), 1, 20, ChunkSize, null, null, null));
            Assert.AreEqual(0, GroundItemsLayout.Plan(42, DefaultSettings(), 1, 20, 0f, null, null, items));
            Assert.AreEqual(0, items.Count);
            GroundItemsLayout.ChunkModels none = GroundItemsLayout.Build(42, DefaultSettings(), 1, 20, ChunkSize, null, null, null);
            Assert.AreEqual(0, none.Rocks.TriangleCount + none.Ground.TriangleCount);
            Assert.AreEqual(0, none.RockSolids.Count + none.WoodSolids.Count);
        }

        /// <summary>
        /// A stand-in for the generator's grove cover (TerrainGenerator.GroveCover: Perlin noise
        /// at 1/75 per metre shifted by the seed, eased in from 0.40 to 0.60, never under 0.08)
        /// with a Perlin noise of its own, the one the vegetation brief measured its counts with
        /// (Mathf.PerlinNoise needs the engine).
        /// </summary>
        private static class GroveStandIn
        {
            private static readonly int[] P = Permutation();

            private static int[] Permutation()
            {
                var random = new Random(1234);
                var p = new int[256];
                for (int i = 0; i < 256; i++) p[i] = i;
                for (int i = 255; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    int t = p[i];
                    p[i] = p[j];
                    p[j] = t;
                }

                var doubled = new int[512];
                for (int i = 0; i < 512; i++) doubled[i] = p[i & 255];
                return doubled;
            }

            public static double Cover(int seed, double wx, double wz)
            {
                float shift = Math.Abs(seed % 4096) * 0.731f;
                double grove = 0.5 + 0.5 * Noise(wx / 75.0 + shift, wz / 75.0 + shift * 1.618);
                double t = Math.Min(1.0, Math.Max(0.0, (grove - 0.40) / 0.20));
                return Math.Max(0.08, t * t * (3 - 2 * t));
            }

            private static double Noise(double x, double y)
            {
                double fx = Math.Floor(x), fy = Math.Floor(y);
                int cx = (int)fx & 255, cy = (int)fy & 255;
                x -= fx;
                y -= fy;
                double u = Fade(x), v = Fade(y);
                int a = P[cx] + cy, b = P[cx + 1] + cy;
                return Lerp(v, Lerp(u, Grad(P[a], x, y), Grad(P[b], x - 1, y)),
                    Lerp(u, Grad(P[a + 1], x, y - 1), Grad(P[b + 1], x - 1, y - 1)));
            }

            private static double Fade(double t) => t * t * t * (t * (t * 6 - 15) + 10);

            private static double Lerp(double t, double a, double b) => a + t * (b - a);

            private static double Grad(int hash, double x, double y)
            {
                switch (hash & 7)
                {
                    case 0: return x + y;
                    case 1: return -x + y;
                    case 2: return x - y;
                    case 3: return -x - y;
                    case 4: return x;
                    case 5: return -x;
                    case 6: return y;
                    default: return -y;
                }
            }
        }
    }
}
