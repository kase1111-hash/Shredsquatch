using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the slalom courses stand: on groomed segments and never back to back, ten gates 30 m
    /// apart alternating sides and colours, every pole and arch post on clear ground, about one a
    /// couple of kilometres down a run, and their corridors kept clear by the keep-off calls.
    /// </summary>
    [TestFixture]
    public class SlalomLayoutTests
    {
        private static readonly int[] Seeds = { 42, 7, 1234 };
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private static List<SlalomCourse> Courses(int seed, int tracks = 40)
        {
            var courses = new List<SlalomCourse>();
            for (int t = -tracks; t < tracks; t++)
            {
                for (int g = SlalomLayout.FirstSegment; g <= SlalomLayout.LastSegment; g++)
                {
                    if (SlalomLayout.TryGetCourse(seed, Settings, t, g, out SlalomCourse course)) courses.Add(course);
                }
            }
            return courses;
        }

        private static string Name(SlalomCourse c) => $"track {c.Track} segment {c.Segment}";

        [Test]
        public void Salts_StayInTheSlalomBlock()
        {
            int[] salts = { SlalomLayout.SaltCourseOn, SlalomLayout.SaltFirstSide, SlalomLayout.SaltLook };
            Assert.AreEqual(salts.Length, salts.Distinct().Count());
            foreach (int salt in salts) Assert.That(salt, Is.InRange(210, 219));
        }

        [Test]
        public void Courses_AreOnGroomedSegments_NeverBackToBack()
        {
            foreach (int seed in Seeds)
            {
                List<SlalomCourse> courses = Courses(seed);
                Assert.Greater(courses.Count, 50);
                foreach (SlalomCourse c in courses)
                {
                    RunKind kind = RunLayout.KindOf(seed, Settings, c.Track, c.Segment);
                    Assert.IsTrue(kind == RunKind.Open || kind == RunKind.Fenced || kind == RunKind.Lit, Name(c));
                    Assert.IsFalse(SlalomLayout.TryGetCourse(seed, Settings, c.Track, c.Segment + 1, out _), Name(c));
                    Assert.IsTrue(SlalomLayout.TryGetCourse(seed, Settings, c.Track, c.Segment, out SlalomCourse again));
                    Assert.AreSame(c, again);
                    Assert.AreEqual(RunLayout.SegmentOf(c.StartZ), c.Segment);
                    Assert.AreEqual(RunLayout.SegmentOf(c.FinishZ), c.Segment);
                    Assert.That(c.Look, Is.InRange(0, 3));
                }
            }
        }

        [Test]
        public void Gates_Are30mApart_Alternate_AndStayOnTheRun()
        {
            foreach (SlalomCourse c in Courses(42))
            {
                Assert.AreEqual(SlalomLayout.GateCount, SlalomCourse.Gates);
                Assert.Less(c.StartZ, c.GateZ(0));
                Assert.Greater(c.FinishZ, c.GateZ(SlalomCourse.Gates - 1));
                Assert.AreEqual((c.FinishZ - c.StartZ) / SlalomLayout.ParSpeed, c.ParSeconds, 1e-9);
                for (int k = 0; k < SlalomCourse.Gates; k++)
                {
                    if (k > 0)
                    {
                        Assert.AreEqual(SlalomLayout.GateSpacing, c.GateZ(k) - c.GateZ(k - 1), 1e-9);
                        Assert.AreEqual(-c.GateSide(k - 1), c.GateSide(k), Name(c));
                        Assert.AreNotEqual(c.GateIsRed(k - 1), c.GateIsRed(k));
                    }
                    double centre = c.CentreX(c.GateZ(k));
                    Assert.AreEqual(SlalomLayout.GateOffset, c.GateSide(k) * (c.GateX(k) - centre), 1e-9, Name(c));
                    Assert.LessOrEqual(Math.Abs(c.GateX(k) + c.GateSide(k) * SlalomLayout.GateHalfWidth - centre), 7.5 + 1e-9);
                }
                Assert.AreEqual(c.FirstSide, c.GateSide(0));
                Assert.IsTrue(c.GateIsRed(0));
            }
        }

        [Test]
        public void Poles_AndArches_StandOnClearGround()
        {
            foreach (int seed in Seeds)
            {
                foreach (SlalomCourse c in Courses(seed))
                {
                    for (int k = 0; k < SlalomCourse.Gates; k++)
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            double x = c.GateX(k) + side * SlalomLayout.GateHalfWidth, z = c.GateZ(k);
                            Assert.IsFalse(TerrainFeatures.IsReservedByTerrain(seed, Settings, x, z), Name(c));
                            Assert.IsFalse(StructureLayout.BlocksPark(seed, Settings, x, z), Name(c));
                        }
                    }
                    foreach (double z in new[] { c.StartZ, c.FinishZ })
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            double x = c.CentreX(z) + side * SlalomLayout.BannerHalfWidth;
                            Assert.IsFalse(TerrainFeatures.IsReservedByTerrain(seed, Settings, x, z), Name(c));
                            Assert.IsFalse(StructureLayout.BlocksPark(seed, Settings, x, z), Name(c));
                        }
                    }
                }
            }
        }

        [Test]
        public void Frequency_AboutOneEveryCoupleOfKilometres()
        {
            int courses = 0, tracks = 0;
            foreach (int seed in Seeds)
            {
                courses += Courses(seed, 100).Count;
                tracks += 200;
            }
            double trackKm = tracks * (SlalomLayout.LastSegment + 1 - SlalomLayout.FirstSegment) * RunLayout.SegmentLength / 1000.0;
            Assert.That(courses / trackKm, Is.InRange(0.24, 0.32));
        }

        [Test]
        public void IsReserved_AndBlocksPark_FollowTheCorridor()
        {
            foreach (SlalomCourse c in Courses(42, 10))
            {
                string name = Name(c);
                double z = 0.5 * (c.GateZ(3) + c.GateZ(4));
                double centre = c.CentreX(z);
                Assert.IsTrue(SlalomLayout.IsReserved(42, Settings, centre + SlalomLayout.CorridorHalfWidth - 0.2, z), name);
                Assert.IsTrue(SlalomLayout.IsReserved(42, Settings, centre - SlalomLayout.CorridorHalfWidth + 0.2, z), name);
                Assert.IsFalse(SlalomLayout.IsReserved(42, Settings, centre + SlalomLayout.CorridorHalfWidth + 0.2, z), name);
                Assert.IsTrue(SlalomLayout.BlocksPark(42, Settings, centre + SlalomLayout.BlockHalfWidth - 0.2, z), name);
                Assert.IsFalse(SlalomLayout.BlocksPark(42, Settings, centre + SlalomLayout.BlockHalfWidth + 0.2, z), name);

                // The arches are wider; the corridor ends CorridorMargin past the lines
                double s = c.StartZ;
                Assert.IsTrue(SlalomLayout.IsReserved(42, Settings, c.CentreX(s) + SlalomLayout.ArchHalfWidth - 0.2, s), name);
                Assert.IsFalse(SlalomLayout.IsReserved(42, Settings, c.CentreX(s) + SlalomLayout.ArchHalfWidth + 0.2, s), name);
                Assert.IsTrue(SlalomLayout.IsReserved(42, Settings, c.CentreX(s), s - SlalomLayout.CorridorMargin + 0.2), name);
                Assert.IsFalse(SlalomLayout.IsReserved(42, Settings, c.CentreX(s), s - SlalomLayout.CorridorMargin - 0.2), name);
                Assert.IsTrue(SlalomLayout.BlocksPark(42, Settings, c.CentreX(s), s - SlalomLayout.BlockMargin + 0.2), name);
                Assert.IsFalse(SlalomLayout.BlocksPark(42, Settings, c.CentreX(s), s - SlalomLayout.BlockMargin - 0.2), name);
                double f = c.FinishZ;
                Assert.IsTrue(SlalomLayout.IsReserved(42, Settings, c.CentreX(f), f + SlalomLayout.CorridorMargin - 0.2), name);
                Assert.IsFalse(SlalomLayout.IsReserved(42, Settings, c.CentreX(f), f + SlalomLayout.CorridorMargin + 0.2), name);

                // And it is part of the mountain's keep-off
                Assert.IsTrue(TerrainFeatures.IsReserved(42, Settings, centre, z), name);
                Assert.IsTrue(TerrainFeatures.BlocksPark(42, Settings, centre, z), name);

                // The course and the corridor list find it
                var found = new List<SlalomCourse>();
                SlalomLayout.CoursesInRect(42, Settings, centre - 1, z - 1, centre + 1, z + 1, found);
                CollectionAssert.Contains(found, c);
            }
        }

        [Test]
        public void Disabled_PlacesNothing()
        {
            List<SlalomCourse> courses = Courses(42, 10);
            Assert.Greater(courses.Count, 0);
            var settings = new[]
            {
                new TerrainFeatureSettings { Slalom = false },
                new TerrainFeatureSettings { Runs = false },
                new TerrainFeatureSettings { Enabled = false },
                null
            };
            foreach (TerrainFeatureSettings s in settings)
            {
                var found = new List<SlalomCourse>();
                Assert.AreEqual(0, SlalomLayout.CoursesInRect(42, s, -3000, 0, 3000, 9000, found));
                foreach (SlalomCourse c in courses)
                {
                    Assert.IsFalse(SlalomLayout.TryGetCourse(42, s, c.Track, c.Segment, out _));
                    double z = c.GateZ(2);
                    Assert.IsFalse(SlalomLayout.IsReserved(42, s, c.CentreX(z), z));
                    Assert.IsFalse(SlalomLayout.BlocksPark(42, s, c.CentreX(z), z));
                }
            }

            // Back on, the same courses
            foreach (SlalomCourse c in courses)
            {
                Assert.IsTrue(SlalomLayout.TryGetCourse(42, Settings, c.Track, c.Segment, out SlalomCourse again));
                Assert.AreEqual(c.FirstSide, again.FirstSide);
                Assert.AreEqual(c.GateX(5), again.GateX(5));
            }
        }

        [Test]
        public void TheScan_ShowsTheRidersOwnCourse_BeforeItsStartLine()
        {
            // SlalomDirector's scan, step by step: a rider down the middle of a run at 25 m/s, a scan
            // every 0.5 s, two pole sets; the courses on the runs either side must never keep the
            // rider's own course from a set somewhere in the window it is armed in
            int checkedCourses = 0;
            var missing = new List<string>();
            var found = new List<SlalomCourse>();
            var shown = new SlalomCourse[2];
            var locked = new bool[2];
            foreach (int seed in new[] { 42, 7, 1234, 99, 5 })
            {
                for (int t = -15; t <= 15; t++)
                {
                    Array.Clear(shown, 0, shown.Length);
                    var hadSet = new Dictionary<int, bool>();
                    double x = RunLayout.BaseX(t);
                    for (double z = 0; z < 9000; z += 12.5)
                    {
                        found.Clear();
                        SlalomLayout.CoursesInRect(seed, Settings, x - SlalomLayout.ScanSide, z - SlalomLayout.ScanBehind,
                            x + SlalomLayout.ScanSide, z + SlalomLayout.ScanAhead, found);

                        // The course being ridden is never taken; the rest leave with the window
                        for (int i = 0; i < shown.Length; i++)
                        {
                            SlalomCourse c = shown[i];
                            locked[i] = c != null && c.Track == t && z >= c.StartZ && z <= c.FinishZ;
                            if (c != null && !locked[i] && !found.Exists(f => f.Track == c.Track && f.Segment == c.Segment)) shown[i] = null;
                        }
                        for (int step = 0; step < 32; step++)
                        {
                            int index = SlalomLayout.NextShown(x, z, found, shown, locked, out SlalomCourse best);
                            if (index < 0) break;
                            Assert.IsNotNull(best);
                            shown[index] = best;
                            Assert.Less(step, 31, "the scan settles");
                        }

                        foreach (SlalomCourse c in found)
                        {
                            double above = c.StartZ - z;
                            if (c.Track != t || above <= 0 || above > SlalomLayout.ArmAbove) continue;
                            bool has = Array.Exists(shown, s => s != null && s.Track == c.Track && s.Segment == c.Segment);
                            hadSet[c.Segment] = (hadSet.TryGetValue(c.Segment, out bool had) && had) || has;
                        }
                    }
                    foreach (KeyValuePair<int, bool> kv in hadSet)
                    {
                        checkedCourses++;
                        if (!kv.Value) missing.Add($"seed {seed} track {t} segment {kv.Key}");
                    }
                }
            }
            Assert.Greater(checkedCourses, 100);
            Assert.IsEmpty(missing, "own courses with no pole set before the start line");
        }

        [Test]
        public void TheScan_PrefersTheRidersRun_AndNeverTakesALockedSet()
        {
            List<SlalomCourse> courses = Courses(42);
            SlalomCourse own = courses[0];
            SlalomCourse beside = courses.First(c => c.Track != own.Track);
            SlalomCourse other = courses.First(c => c != own && c != beside);
            double x = own.CentreX(own.StartZ), z = own.StartZ - 50;

            // Across counts three times over
            Assert.AreEqual(3 * Math.Abs(x - beside.CentreX(beside.StartZ)) + Math.Abs(z - beside.StartZ),
                SlalomLayout.ScanDistance(x, z, beside), 1e-9);

            var found = new List<SlalomCourse> { own, beside, other };
            var shown = new SlalomCourse[] { beside, other };
            var locked = new bool[2];
            int index = SlalomLayout.NextShown(x, z, found, shown, locked, out SlalomCourse best);
            Assert.AreSame(own, best, "the rider's own course is the nearest");
            int farthest = SlalomLayout.ScanDistance(x, z, beside) >= SlalomLayout.ScanDistance(x, z, other) ? 0 : 1;
            Assert.AreEqual(farthest, index, "taken from the farthest course");

            // Both sets locked (being ridden): nothing changes
            locked[0] = locked[1] = true;
            Assert.AreEqual(-1, SlalomLayout.NextShown(x, z, found, shown, locked, out best));
            Assert.IsNull(best);

            // A free set is used first; nothing left to show changes nothing
            shown = new SlalomCourse[] { own, null };
            locked[0] = locked[1] = false;
            Assert.AreEqual(1, SlalomLayout.NextShown(x, z, found, shown, locked, out _));
            shown = new SlalomCourse[] { own, beside };
            found = new List<SlalomCourse> { own, beside };
            Assert.AreEqual(-1, SlalomLayout.NextShown(x, z, found, shown, locked, out best));
            Assert.IsNull(best);
        }
    }
}
