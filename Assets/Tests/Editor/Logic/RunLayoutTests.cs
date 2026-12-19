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
            }
        }
    }
}
