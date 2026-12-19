using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ski runs are pure math over world XZ: where each run goes, what kind it is, what it
    /// clears of trees, and that it keeps out of the chutes, the spawn and the glacier.
    /// </summary>
    [TestFixture]
    public class RunLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        [Test]
        public void NoRuns_InTheSpawnArea_OrNearTheGlacier()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int track = -10; track <= 10; track++)
                {
                    for (int segment = -2; segment < 40; segment++)
                    {
                        double top = segment * RunLayout.SegmentLength;
                        if (top >= RunLayout.FirstZ && !GlacierLayout.BlocksFeatures(s, top + RunLayout.SegmentLength)) continue;
                        Assert.AreEqual(RunKind.None, RunLayout.KindOf(seed, s, track, segment), $"track {track} segment {segment}");
                    }
                }

                for (double z = -400; z < RunLayout.FirstZ; z += 9)
                {
                    for (double x = -1500; x < 1500; x += 7)
                    {
                        Assert.IsFalse(RunLayout.ClearsTrees(seed, s, x, z), $"cleared at ({x}, {z})");
                    }
                }
            }
        }

        [Test]
        public void Runs_KeepOutOfTheChuteFloors()
        {
            // Run tracks follow the lane boundaries, which no chute floor reaches
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int track = -10; track <= 10; track++)
                {
                    for (double z = RunLayout.FirstZ; z < GlacierLayout.StartZ; z += 8)
                    {
                        RunKind kind = RunLayout.KindAt(seed, s, RunLayout.BaseX(track), z, out _, out double centre);
                        if (kind == RunKind.None) continue;

                        double reach = (kind == RunKind.TreeRun ? RunLayout.TreeRunHalfWidth + RunLayout.TreeRunClearance
                            : RunLayout.HalfWidth + RunLayout.TreeClearance);
                        for (double x = centre - reach; x <= centre + reach; x += 1)
                        {
                            int lane = TerrainFeatures.LaneOf(x);
                            if (!TerrainFeatures.TryGetChute(seed, s, lane, out double jitter, out double phase)) continue;
                            double fromChute = Math.Abs(x - TerrainFeatures.ChuteCentre(lane, z, jitter, phase));
                            Assert.GreaterOrEqual(fromChute, TerrainFeatures.ChuteHalfWidth, $"seed {seed} track {track} at ({x}, {z})");
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryKindOfRun_Appears()
        {
            var s = DefaultSettings();
            var counts = new Dictionary<RunKind, int>();
            for (int track = -20; track <= 20; track++)
            {
                for (int segment = 0; segment < 24; segment++)
                {
                    RunKind kind = RunLayout.KindOf(42, s, track, segment);
                    counts.TryGetValue(kind, out int n);
                    counts[kind] = n + 1;
                }
            }

            foreach (RunKind kind in Enum.GetValues(typeof(RunKind)))
            {
                Assert.IsTrue(counts.ContainsKey(kind) && counts[kind] > 5, kind + " is missing or rare");
            }
        }

        [Test]
        public void TreeRuns_AreForTheForestAndBeyond_AndSignedBlackOrHarder()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int track = -15; track <= 15; track++)
                {
                    for (int index = 0; index < 24; index++)
                    {
                        RunSegment segment = RunLayout.Segment(seed, s, track, index);
                        if (segment.Kind != RunKind.TreeRun) continue;

                        Assert.GreaterOrEqual((index + 0.5) * RunLayout.SegmentLength, 2000.0, "tree run before the forest");
                        Assert.GreaterOrEqual(segment.Difficulty, RunDifficulty.Black);
                        Assert.IsTrue(segment.StartsRun);
                        Assert.AreEqual(index * RunLayout.SegmentLength + RunLayout.TreeRunInset, segment.StartZ);
                        Assert.AreEqual((index + 1) * RunLayout.SegmentLength - RunLayout.TreeRunInset, segment.EndZ);
                        Assert.IsFalse(segment.IsGroomed);
                    }
                }
            }
        }

        [Test]
        public void AGroomedRun_StartsWhereTheStretchAboveIsNotGroomed()
        {
            var s = DefaultSettings();
            int starts = 0;
            for (int track = -15; track <= 15; track++)
            {
                for (int index = 0; index < 24; index++)
                {
                    RunSegment segment = RunLayout.Segment(42, s, track, index);
                    if (!segment.IsGroomed) continue;

                    bool aboveGroomed = RunLayout.Segment(42, s, track, index - 1).IsGroomed;
                    Assert.AreEqual(!aboveGroomed, segment.StartsRun, $"track {track} segment {index}");
                    Assert.AreEqual(index * RunLayout.SegmentLength, segment.StartZ);
                    Assert.AreEqual((index + 1) * RunLayout.SegmentLength, segment.EndZ);
                    Assert.AreEqual(RunLayout.DifficultyAt(segment.StartZ), segment.Difficulty);
                    if (segment.StartsRun) starts++;
                }
            }
            Assert.Greater(starts, 20);
        }

        [Test]
        public void Difficulty_GetsHarderDownTheMountain()
        {
            Assert.AreEqual(RunDifficulty.Green, RunLayout.DifficultyAt(600));
            Assert.AreEqual(RunDifficulty.Blue, RunLayout.DifficultyAt(3000));
            Assert.AreEqual(RunDifficulty.Black, RunLayout.DifficultyAt(6000));
            Assert.AreEqual(RunDifficulty.DoubleBlack, RunLayout.DifficultyAt(8000));

            RunDifficulty last = RunDifficulty.Green;
            for (double z = 0; z < 12000; z += 50)
            {
                RunDifficulty d = RunLayout.DifficultyAt(z);
                Assert.GreaterOrEqual(d, last, "at z " + z);
                last = d;
            }
        }

        [Test]
        public void ClearsTrees_CoversTheRunAndItsVerge_AndNoMore()
        {
            var s = DefaultSettings();
            int checkedRuns = 0;
            for (int track = -10; track <= 10; track++)
            {
                for (double z = RunLayout.FirstZ + 5; z < 8000; z += 97)
                {
                    RunKind kind = RunLayout.KindAt(42, s, RunLayout.BaseX(track), z, out int t, out double centre);
                    if (kind == RunKind.None) continue;
                    checkedRuns++;
                    Assert.AreEqual(track, t);

                    double half = kind == RunKind.TreeRun ? RunLayout.TreeRunHalfWidth : RunLayout.HalfWidth;
                    double clear = half + (kind == RunKind.TreeRun ? RunLayout.TreeRunClearance : RunLayout.TreeClearance);
                    foreach (int side in new[] { -1, 1 })
                    {
                        Assert.IsTrue(RunLayout.IsOnRun(42, s, centre + side * (half - 0.1), z));
                        Assert.IsFalse(RunLayout.IsOnRun(42, s, centre + side * (half + 0.1), z));
                        Assert.IsTrue(RunLayout.ClearsTrees(42, s, centre + side * (clear - 0.1), z));
                        Assert.IsFalse(RunLayout.ClearsTrees(42, s, centre + side * (clear + 0.1), z));
                    }
                }
            }
            Assert.Greater(checkedRuns, 50);
        }

        [Test]
        public void SegmentsInRect_FindsTheRunUnderEveryPointOnARun()
        {
            var s = DefaultSettings();
            var found = new List<RunSegment>();
            int points = 0;
            for (int i = 0; i < 4000; i++)
            {
                double x = (TerrainFeatures.U01(9, i, 0, 1) - 0.5) * 6000;
                double z = RunLayout.FirstZ + TerrainFeatures.U01(9, i, 0, 2) * 8000;
                if (!RunLayout.IsOnRun(42, s, x, z)) continue;
                points++;

                found.Clear();
                RunLayout.SegmentsInRect(42, s, x - 1, z - 1, x + 1, z + 1, found);
                int track = RunLayout.TrackOf(x);
                int index = RunLayout.SegmentOf(z);
                Assert.IsTrue(found.Exists(seg => seg.Track == track && seg.Index == index), $"no segment for ({x}, {z})");
            }
            Assert.Greater(points, 20);
        }

        [Test]
        public void Runs_SwitchOff()
        {
            var off = DefaultSettings();
            off.Runs = false;
            var none = DefaultSettings();
            none.Enabled = false;
            var list = new List<RunSegment>();

            foreach (TerrainFeatureSettings s in new[] { off, none, null })
            {
                for (int track = -5; track <= 5; track++)
                {
                    for (int segment = 0; segment < 24; segment++)
                    {
                        Assert.AreEqual(RunKind.None, RunLayout.KindOf(42, s, track, segment));
                    }
                }

                Assert.IsFalse(RunLayout.ClearsTrees(42, s, RunLayout.BaseX(0), 3000));
                Assert.AreEqual(0, RunLayout.SegmentsInRect(42, s, -2000, 0, 2000, 9000, list));
                Assert.IsFalse(RunLayout.IsOnGroomedRun(42, s, RunLayout.BaseX(0), 3000));

                var trees = new List<TreeRunTree>();
                Assert.AreEqual(0, RunLayout.TreeRunEdgeTrees(42, s, -2000, 0, 2000, 9000, trees));
                Assert.AreEqual(0, trees.Count);
            }
        }

        [Test]
        public void IsOnGroomedRun_IsTheGroomedSnowOnly()
        {
            // No twigs or grass on the corduroy; tree runs and open mountain keep theirs
            var s = DefaultSettings();
            int groomed = 0, treeRuns = 0;
            foreach (int seed in Seeds)
            {
                for (int track = -10; track <= 10; track++)
                {
                    for (double z = RunLayout.FirstZ - 200; z < GlacierLayout.StartZ; z += 23)
                    {
                        RunKind kind = RunLayout.KindAt(seed, s, RunLayout.BaseX(track), z, out _, out double centre);
                        if (kind == RunKind.None)
                        {
                            Assert.IsFalse(RunLayout.IsOnGroomedRun(seed, s, RunLayout.BaseX(track), z));
                            continue;
                        }

                        if (kind == RunKind.TreeRun)
                        {
                            treeRuns++;
                            Assert.IsFalse(RunLayout.IsOnGroomedRun(seed, s, centre, z), $"tree run at z {z}");
                            continue;
                        }

                        groomed++;
                        foreach (int side in new[] { -1, 1 })
                        {
                            Assert.IsTrue(RunLayout.IsOnGroomedRun(seed, s, centre + side * (RunLayout.HalfWidth - 0.1), z));
                            Assert.IsFalse(RunLayout.IsOnGroomedRun(seed, s, centre + side * (RunLayout.HalfWidth + 0.1), z));
                        }
                    }
                }
            }
            Assert.Greater(groomed, 100);
            Assert.Greater(treeRuns, 10);
        }

        // Every corridor of the tree runs tracks -12..12, with its trees (both sides, whole corridor)
        private static IEnumerable<(int seed, RunSegment segment, List<TreeRunTree> trees)> Corridors()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int track = -12; track <= 12; track++)
                {
                    for (int index = 0; index < 26; index++)
                    {
                        RunSegment segment = RunLayout.Segment(seed, s, track, index);
                        if (segment.Kind != RunKind.TreeRun) continue;

                        var trees = new List<TreeRunTree>();
                        double baseX = RunLayout.BaseX(track);
                        RunLayout.TreeRunEdgeTrees(seed, s, baseX - 60, index * RunLayout.SegmentLength,
                            baseX + 60, (index + 1) * RunLayout.SegmentLength, trees);
                        yield return (seed, segment, trees);
                    }
                }
            }
        }

        // How far (x, z) is from the corridor's winding centre line, at its nearest
        private static double FromCentreLine(int seed, int track, double x, double z)
        {
            double nearest = double.MaxValue;
            for (double dz = -15; dz <= 15; dz += 0.1)
            {
                double cx = RunLayout.TreeRunCentreX(seed, track, z + dz);
                nearest = Math.Min(nearest, Math.Sqrt((x - cx) * (x - cx) + dz * dz));
            }
            return nearest;
        }

        [Test]
        public void TreeRunEdges_LeaveTheCorridorAtLeastTwoHalfWidthsWide()
        {
            int corridors = 0;
            foreach (var (seed, segment, trees) in Corridors())
            {
                corridors++;
                Assert.Greater(trees.Count, 60, $"seed {seed} track {segment.Track} segment {segment.Index}: a thin forest");

                var left = new List<TreeRunTree>();
                var right = new List<TreeRunTree>();
                foreach (TreeRunTree tree in trees)
                {
                    string at = $"seed {seed} tree at ({tree.X:F1}, {tree.Z:F1})";
                    Assert.That(tree.Z, Is.InRange(segment.StartZ, segment.EndZ), at + " outside its corridor");

                    double centre = RunLayout.TreeRunCentreX(seed, segment.Track, tree.Z);
                    Assert.AreEqual(Math.Sign(tree.X - centre), tree.Side, at + " on the wrong side");
                    Assert.That(Math.Abs(tree.X - centre), Is.InRange(RunLayout.EdgeTreeOffset - 1e-9,
                        RunLayout.EdgeTreeOffset + RunLayout.EdgeTreeJitter + 1e-9), at);

                    // Off the corridor's snow and the strip beside it, however the corridor turns
                    Assert.IsFalse(RunLayout.IsOnRun(seed, DefaultSettings(), tree.X, tree.Z), at + " on the corridor");
                    Assert.GreaterOrEqual(FromCentreLine(seed, segment.Track, tree.X, tree.Z), RunLayout.TreeRunHalfWidth + 1, at);

                    Assert.That(tree.Scale, Is.InRange(RunLayout.EdgeTreeScaleMin, RunLayout.EdgeTreeScaleMax));
                    Assert.That(tree.Yaw, Is.InRange(0f, 360f));
                    Assert.That(tree.Pick, Is.InRange(0f, 1f));
                    (tree.Side < 0 ? left : right).Add(tree);
                }

                // Trunk to trunk across the corridor: at least the corridor's width, with room to spare
                foreach (TreeRunTree a in left)
                {
                    foreach (TreeRunTree b in right)
                    {
                        if (Math.Abs(a.Z - b.Z) > 4) continue;
                        double across = Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
                        Assert.GreaterOrEqual(across, 2 * RunLayout.TreeRunHalfWidth + 2, $"seed {seed} pinch at z {a.Z:F1}");
                    }
                }
            }
            Assert.Greater(corridors, 10, "hardly any tree runs");
        }

        [Test]
        public void TreeRunEdges_StandEverySixToNineMetres_FromEntryToExit()
        {
            foreach (var (seed, segment, trees) in Corridors())
            {
                foreach (int side in new[] { -1, 1 })
                {
                    List<double> row = trees.FindAll(t => t.Side == side).ConvertAll(t => t.Z);
                    row.Sort();
                    string at = $"seed {seed} track {segment.Track} segment {segment.Index} side {side}";

                    Assert.That(row[0], Is.InRange(segment.StartZ, segment.StartZ + 3), at + ": no tree at the entry");
                    Assert.GreaterOrEqual(row[row.Count - 1], segment.EndZ - RunLayout.EdgeTreeSpacingMax, at + ": row stops short");
                    for (int i = 1; i < row.Count; i++)
                    {
                        Assert.That(row[i] - row[i - 1], Is.InRange(RunLayout.EdgeTreeSpacingMin - 1e-9, RunLayout.EdgeTreeSpacingMax + 1e-9), at);
                    }
                }
            }
        }

        [Test]
        public void TreeRuns_OpenTheirEntryAndExit()
        {
            // Above the entry and below the exit the cleared ground widens into a funnel, so the
            // way in is easy to find and nothing stands in the way out
            var s = DefaultSettings();
            foreach (var (seed, segment, _) in Corridors())
            {
                int track = segment.Track;
                double top = segment.Index * RunLayout.SegmentLength;
                double bottom = top + RunLayout.SegmentLength;
                double corridor = RunLayout.TreeRunHalfWidth + RunLayout.TreeRunClearance;

                for (double z = top + 0.5; z < segment.StartZ; z += 2)
                {
                    double centre = RunLayout.TreeRunCentreX(seed, track, z);
                    double flare = RunLayout.TreeRunApronFlare * (segment.StartZ - z) / RunLayout.TreeRunInset;
                    Assert.IsTrue(RunLayout.ClearsTrees(seed, s, centre, z), $"seed {seed} entry at z {z}");
                    Assert.IsTrue(RunLayout.ClearsTrees(seed, s, centre - (corridor + flare - 0.1), z), $"seed {seed} entry at z {z}");
                    Assert.IsTrue(RunLayout.ClearsTrees(seed, s, centre + (corridor + flare - 0.1), z), $"seed {seed} entry at z {z}");
                    Assert.IsFalse(RunLayout.ClearsTrees(seed, s, centre + (corridor + flare + 0.1), z), $"seed {seed} entry at z {z}");
                }

                for (double z = segment.EndZ + 0.5; z < bottom; z += 2)
                {
                    double centre = RunLayout.TreeRunCentreX(seed, track, z);
                    double flare = RunLayout.TreeRunApronFlare * (z - segment.EndZ) / RunLayout.TreeRunInset;
                    Assert.IsTrue(RunLayout.ClearsTrees(seed, s, centre - (corridor + flare - 0.1), z), $"seed {seed} exit at z {z}");
                    Assert.IsTrue(RunLayout.ClearsTrees(seed, s, centre + (corridor + flare - 0.1), z), $"seed {seed} exit at z {z}");
                }

                // The widest point is the mouth itself
                double mouth = RunLayout.TreeRunCentreX(seed, track, top + 0.1);
                Assert.IsTrue(RunLayout.ClearsTrees(seed, s, mouth + corridor + RunLayout.TreeRunApronFlare - 0.5, top + 0.1));
            }
        }

        [Test]
        public void TreeRunEdges_EachTreeIsInOneChunk_AndChunksStayInBudget()
        {
            // The chunks' rectangles tile the plane, so together they find every tree exactly once
            var s = DefaultSettings();
            const double Size = 256;
            var all = new List<TreeRunTree>();
            var chunk = new List<TreeRunTree>();
            foreach (int seed in Seeds)
            {
                all.Clear();
                RunLayout.TreeRunEdgeTrees(seed, s, -7.5 * Size, -0.5 * Size, 7.5 * Size, 37.5 * Size, all);
                var expected = new HashSet<(long, long)>();
                foreach (TreeRunTree tree in all)
                {
                    Assert.IsTrue(expected.Add((BitConverter.DoubleToInt64Bits(tree.X), BitConverter.DoubleToInt64Bits(tree.Z))), "a tree listed twice");
                }

                int found = 0, most = 0;
                for (int cx = -7; cx <= 7; cx++)
                {
                    for (int cz = 0; cz <= 37; cz++)
                    {
                        chunk.Clear();
                        double minX = (cx - 0.5) * Size, minZ = (cz - 0.5) * Size;
                        int added = RunLayout.TreeRunEdgeTrees(seed, s, minX, minZ, minX + Size, minZ + Size, chunk);
                        Assert.AreEqual(chunk.Count, added);
                        most = Math.Max(most, added);
                        foreach (TreeRunTree tree in chunk)
                        {
                            Assert.IsTrue(expected.Remove((BitConverter.DoubleToInt64Bits(tree.X), BitConverter.DoubleToInt64Bits(tree.Z))),
                                $"seed {seed} tree at ({tree.X:F1}, {tree.Z:F1}) in two chunks or none");
                            Assert.That(tree.X, Is.InRange(minX, minX + Size));
                            Assert.That(tree.Z, Is.InRange(minZ, minZ + Size));
                            found++;
                        }
                    }
                }

                Assert.AreEqual(0, expected.Count, $"seed {seed}: trees no chunk plants");
                Assert.Greater(found, 500, $"seed {seed}: hardly any edge trees");
                Assert.LessOrEqual(most, 80, $"seed {seed}: the busiest chunk is past the generator's cap");
            }
        }

        [Test]
        public void TreeRunEdges_AreDeterministic()
        {
            var s = DefaultSettings();
            var first = new List<TreeRunTree>();
            var second = new List<TreeRunTree>();
            RunLayout.TreeRunEdgeTrees(11, s, -1500, 0, 1500, 9000, first);
            RunLayout.TreeRunEdgeTrees(11, s, -1500, 0, 1500, 9000, second);
            Assert.Greater(first.Count, 100);
            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].X, second[i].X);
                Assert.AreEqual(first[i].Z, second[i].Z);
                Assert.AreEqual(first[i].Scale, second[i].Scale);
                Assert.AreEqual(first[i].Yaw, second[i].Yaw);
                Assert.AreEqual(first[i].Pick, second[i].Pick);
            }

            // A list is needed; the count is of what was added, not of what the list holds
            Assert.AreEqual(0, RunLayout.TreeRunEdgeTrees(11, s, -1500, 0, 1500, 9000, null));
            int before = first.Count;
            int added = RunLayout.TreeRunEdgeTrees(11, s, -1500, 0, 1500, 9000, first);
            Assert.AreEqual(before + added, first.Count);
        }
    }
}
