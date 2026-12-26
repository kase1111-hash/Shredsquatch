using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the long rails run (RailLineLayout): each terrain type has its own, about one to every
    /// 500 m of slope and always one near the rider, on ground nothing else has, and the ground they
    /// stand on is kept by TerrainFeatures.IsReserved and BlocksPark.
    /// </summary>
    [TestFixture]
    public class RailLineLayoutTests
    {
        private static readonly int[] Seeds = { 42, 2026 };
        private const double MinX = -1500, MaxX = 1500;

        private static List<RailLineSpec> Lines(int seed, double z0, double z1, double x0 = MinX, double x1 = MaxX, TerrainFeatureSettings s = null)
        {
            var lines = new List<RailLineSpec>();
            RailLineLayout.LinesInRect(seed, s ?? new TerrainFeatureSettings(), x0, z0, x1, z1, lines);
            return lines;
        }

        private static bool IsLong(RailLineSpec line) => line.PlanLength >= LongRailSupers.Shortest;

        private static double Start(CourseSection section) => CourseMap.SectionStart(section, 0);
        private static double End(CourseSection section) => CourseMap.SectionEnd(section, 0);

        // The line's x at z, or NaN past its ends
        private static double XAt(in RailLineSpec line, double z)
        {
            for (int i = 1; i < line.X.Length; i++)
            {
                if (z < line.Z[i - 1] || z > line.Z[i]) continue;
                return line.X[i - 1] + (line.X[i] - line.X[i - 1]) * (z - line.Z[i - 1]) / (line.Z[i] - line.Z[i - 1]);
            }
            return double.NaN;
        }

        [Test]
        public void EachTerrainType_HasItsOwnLook()
        {
            foreach (int seed in Seeds)
            {
                Check(seed, RailLineLayout.FirstZ, CourseMap.HighCountryZ, RailLineLook.SplitRailFence);
                Check(seed, Start(CourseSection.Moguls), End(CourseSection.Moguls), RailLineLook.SnowFence);
                Check(seed, Start(CourseSection.TreeLine), End(CourseSection.TreeLine), RailLineLook.FallenTrees);

                List<RailLineSpec> ice = Lines(seed, GlacierLayout.FieldStart(0), GlacierLayout.FieldEnd(seed, 0));
                Assert.Greater(ice.Count, 0);
                Assert.IsTrue(ice.All(l => l.Look == RailLineLook.IceFin || !IsLong(l) && l.Look == RailLineLook.RopeLine));
                Assert.AreEqual(2, ice.Select(l => l.Look).Distinct().Count(), "both looks");
            }

            void Check(int seed, double z0, double z1, RailLineLook look)
            {
                List<RailLineSpec> lines = Lines(seed, z0, z1);
                Assert.Greater(lines.Count, 0, look.ToString());
                Assert.IsTrue(lines.All(l => IsLong(l) || l.Look == look), "seed " + seed + ": only " + look);
                Assert.IsTrue(lines.All(l => l.Z[l.Z.Length - 1] < z1), look + " ends in its own section");
            }
        }

        [Test]
        public void ARiderHoldingAStraightLine_AlwaysPassesOneWithin100Metres()
        {
            foreach (int seed in Seeds)
            {
                Check(seed, "mountain", RailLineLayout.FirstZ, CourseMap.HighCountryZ);
                Check(seed, "glacier", GlacierLayout.FieldStart(0), GlacierLayout.FieldEnd(seed, 0));
                Check(seed, "moguls", Start(CourseSection.Moguls), End(CourseSection.Moguls));
                Check(seed, "tree line", Start(CourseSection.TreeLine), End(CourseSection.TreeLine));
            }

            void Check(int seed, string what, double z0, double z1)
            {
                List<RailLineSpec> lines = Lines(seed, z0, z1);
                double per = lines.Count / ((z1 - z0) / 500) / ((MaxX - MinX) / RailLineLayout.ColumnWidth);
                Assert.Greater(per, 0.7, $"seed {seed}, {what}: one line every 500 m of a 192 m column");
                int missed = 0, tried = 0;
                for (double x = MinX + 100; x <= MaxX - 100; x += 10)
                {
                    tried++;
                    if (!lines.Any(l => Math.Abs(l.X[0] - x) <= 100)) missed++;
                }
                Assert.LessOrEqual(missed, tried * 0.05, $"seed {seed}, {what}");
            }
        }

        [Test]
        public void Lines_AreLongEnough_AndRunDownTheFallLine()
        {
            foreach (int seed in Seeds)
            {
                foreach (RailLineSpec line in Lines(seed, 0, End(CourseSection.TreeLine)))
                {
                    int last = line.X.Length - 1;
                    if (IsLong(line)) Assert.That(line.PlanLength, Is.InRange(LongRailSupers.MinRun - 3, LongRailSupers.MaxRun * 1.06));
                    else Assert.That(line.PlanLength, Is.InRange((CourseMap.SectionAt(line.Z[0]) == CourseSection.Couloir ? CouloirRails.ShortRun : RailLineLayout.MinRun) - 1e-6, RailLineLayout.MaxRun * 1.06));
                    Assert.Less(Math.Abs(line.X[last] - line.X[0]) / (line.Z[last] - line.Z[0]), Math.Tan(30 * Math.PI / 180));
                    for (int i = 1; i <= last; i++) Assert.Greater(line.Z[i], line.Z[i - 1], "downhill all the way");
                }
            }
        }

        [Test]
        public void SomeAreA250MetreRail_KnownByItsLookAndItsSign()
        {
            foreach (int seed in Seeds)
            {
                Check(seed, "mountain", RailLineLayout.FirstZ, CourseMap.HighCountryZ, 4.0, RailLineLook.Pipe, RailLineLook.SteelCable);
                Check(seed, "glacier", GlacierLayout.FieldStart(0), GlacierLayout.FieldEnd(seed, 0), 2.5, RailLineLook.IceFin);
                Check(seed, "moguls", Start(CourseSection.Moguls), End(CourseSection.Moguls), 2.5, RailLineLook.SnowFence);
                Assert.IsFalse(Lines(seed, Start(CourseSection.TreeLine), End(CourseSection.TreeLine)).Any(IsLong), "none between the trees");
            }

            void Check(int seed, string what, double z0, double z1, double everyKm, params RailLineLook[] looks)
            {
                List<RailLineSpec> lines = Lines(seed, z0, z1);
                List<RailLineSpec> longs = lines.Where(IsLong).ToList();
                foreach (RailLineSpec line in lines) Assert.AreEqual(IsLong(line), line.Gate, "every one has the sign, and nothing else has");
                CollectionAssert.AreEquivalent(looks, longs.Select(l => l.Look).Distinct().ToList(), what + ": all its looks");
                Assert.IsTrue(longs.All(l => l.Name == LongRailSupers.Name(l.Look) && l.Name != RailLineLooks.Name(l.Look)), what + ": names of their own");
                Assert.That(longs.Count / (double)lines.Count, Is.InRange(0.08, 0.6), $"seed {seed}, {what}: some, not most");

                // A rider holding a straight line has one within 100 m every so many km
                int met = 0;
                double km = 0;
                for (double x = MinX + 100; x <= MaxX - 100; x += 20)
                {
                    km += (z1 - z0) / 1000;
                    met += longs.Count(l => Math.Abs(l.X[0] - x) <= 100);
                }
                Assert.Less(km / met, everyKm, $"seed {seed}, {what}: km between them");
            }
        }

        [Test]
        public void TheLake_HasOneOnEveryLane_OverItsFirstThinIce()
        {
            foreach (int seed in Seeds)
            {
                List<RailLineSpec> lines = Lines(seed, Start(CourseSection.Lake), End(CourseSection.Lake), -768, 768);
                Assert.AreEqual(3, lines.Count);
                Assert.IsTrue(lines.All(l => IsLong(l) && l.Gate && l.Look == RailLineLook.RopeLine && l.Name == "Lake Crossing"));
                foreach (RailLineSpec line in lines)
                {
                    int last = line.X.Length - 1;
                    Assert.IsFalse(LakeLayout.ThinAt(seed, line.X[0], line.Z[0] - 5), "from thick ice");
                    Assert.IsFalse(LakeLayout.ThinAt(seed, line.X[last], line.Z[last] + 5), "to thick ice");
                }
            }
        }

        [Test]
        public void Chunks_ShareTheLinesOut_EachOnce()
        {
            foreach (int seed in Seeds)
            {
                List<RailLineSpec> whole = Lines(seed, 640, 6784, -896, 896);
                var parts = new List<RailLineSpec>();
                for (double z = 640; z < 6784; z += 256)
                {
                    for (double x = -896; x < 896; x += 256) parts.AddRange(Lines(seed, z, z + 256, x, x + 256));
                }
                CollectionAssert.AreEquivalent(whole.Select(Key).ToList(), parts.Select(Key).ToList());
            }

            string Key(RailLineSpec l) => l.Look + " " + l.X[0].ToString("R") + " " + l.Z[0].ToString("R") + " " + l.Variant;
        }

        [Test]
        public void TheSameSeed_GivesTheSameLines_InAnyOrder()
        {
            List<RailLineSpec> before = Lines(42, 2000, 4000);
            // Enough other worlds that the first one's lines are worked out afresh
            for (int seed = 100; seed < 104; seed++) Lines(seed, 3000, 3500);
            List<RailLineSpec> after = Lines(42, 3000, 4000);
            after.AddRange(Lines(42, 2000, 3000));

            CollectionAssert.AreEquivalent(before.Select(l => l.X[0]).ToList(), after.Select(l => l.X[0]).ToList());
            CollectionAssert.AreNotEquivalent(before.Select(l => l.X[0]).ToList(), Lines(43, 2000, 4000).Select(l => l.X[0]).ToList());
        }

        [Test]
        public void TheGround_IsFree_AndThenKept()
        {
            var s = new TerrainFeatureSettings();
            foreach (int seed in Seeds)
            {
                foreach (RailLineSpec line in Lines(seed, 0, End(CourseSection.TreeLine), -800, 800))
                {
                    double z0 = line.Z[0], z1 = line.Z[line.Z.Length - 1];
                    for (double z = z0; z <= z1; z += 3)
                    {
                        double x = XAt(line, z);
                        string at = $"seed {seed}: {line.Look} at ({x:F0}, {z:F0})";
                        Assert.IsFalse(TerrainFeatures.IsReservedByTerrain(seed, s, x, z), at + " is on the terrain's ground");
                        Assert.IsFalse(StructureLayout.IsReserved(seed, s, x, z), at + " is at a cabin");
                        Assert.IsFalse(LiftLayout.IsReserved(seed, s, x, z), at + " is on a lift's ground");
                        Assert.IsFalse(SlalomLayout.IsReserved(seed, s, x, z), at + " is on a slalom");
                        Assert.IsFalse(TownLayout.IsReserved(seed, s, x, z), at + " is in the town");

                        Assert.IsTrue(TerrainFeatures.IsReserved(seed, s, x, z), at + " is kept");
                        Assert.IsTrue(TerrainFeatures.IsReservedApartFromWalls(seed, s, x, z), at + " is kept");
                        Assert.IsTrue(TerrainFeatures.IsReserved(seed, s, x + 2, z), at + " is kept beside it");
                        Assert.IsTrue(TerrainFeatures.BlocksPark(seed, s, x + 7, z), at + " keeps park lines off");
                    }
                    // (back along the line's first metres: a cable down the couloir starts on a bend)
                    double wayOn = line.X[0] - 8 * (line.X[1] - line.X[0]) / (line.Z[1] - line.Z[0]);
                    Assert.IsTrue(RailLineLayout.IsReserved(seed, s, wayOn, z0 - 8), "the way onto it is kept");
                    Assert.IsFalse(RailLineLayout.IsReserved(seed, s, line.X[0] + 8, z0), "and no more than its strip");
                }
            }
        }

        [Test]
        public void FencesOffTheRuns_KeepOffThem()
        {
            var s = new TerrainFeatureSettings();
            foreach (int seed in Seeds)
            {
                foreach (RailLineSpec line in Lines(seed, 0, CourseMap.HighCountryZ))
                {
                    for (double z = line.Z[0]; z <= line.Z[line.Z.Length - 1]; z += 5)
                    {
                        double x = XAt(line, z);
                        double off = Math.Abs(x - RunLayout.CentreX(seed, RunLayout.TrackOf(x), z));
                        Assert.IsTrue(!RunLayout.IsOnRun(seed, s, x, z) || off > RunLayout.HalfWidth, "no fence stands in the way down a run");
                    }
                }
            }
        }

        [Test]
        public void SwitchedOff_NothingStands_AndNothingIsKept()
        {
            var off = new TerrainFeatureSettings { RailLines = false };
            var allOff = new TerrainFeatureSettings { Enabled = false };
            List<RailLineSpec> lines = Lines(42, 1000, 3000);
            foreach (TerrainFeatureSettings s in new[] { off, allOff, null })
            {
                Assert.IsFalse(RailLineLayout.Enabled(s));
                var none = new List<RailLineSpec>();
                Assert.AreEqual(0, RailLineLayout.LinesInRect(42, s, MinX, 1000, MaxX, 3000, none));
                foreach (RailLineSpec line in lines)
                {
                    Assert.IsFalse(RailLineLayout.IsReserved(42, s, line.X[0], line.Z[0]));
                    Assert.IsFalse(RailLineLayout.BlocksPark(42, s, line.X[0], line.Z[0]));
                }
            }
        }

        [Test]
        public void Nonsense_IsAnsweredQuietly()
        {
            var s = new TerrainFeatureSettings();
            var lines = new List<RailLineSpec>();
            Assert.AreEqual(0, RailLineLayout.LinesInRect(1, s, 10, 10, 10, 20, lines));
            Assert.AreEqual(0, RailLineLayout.LinesInRect(1, s, 0, 0, 1, 1, null));
            Assert.IsFalse(RailLineLayout.IsReserved(1, s, double.NaN, 2000));
            Assert.IsFalse(RailLineLayout.IsReserved(1, s, 0, double.PositiveInfinity));
            Assert.IsFalse(RailLineLayout.IsReserved(1, s, 0, 100), "none on the bunny hill");
        }
    }
}
