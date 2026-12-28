using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the jump gaps are (JumpGapLayout, JumpGapLips): five in every section whichever way down it one takes, each inside its section and
    /// long enough to be a jump, the same whoever asks; and the ramps built for them stand free, have a landing, and are kept free.
    /// </summary>
    [TestFixture]
    public class JumpGapLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 1337, 90210 };
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private const int FirstLane = -4, LastLane = 4;

        private static IEnumerable<(int Seed, CourseSection Section, int Cycle, int Lane, JumpGap[] Gaps)> Lanes()
        {
            foreach (int seed in Seeds)
                foreach (CourseSection section in JumpGapLayout.High)
                    for (int cycle = 0; cycle < 2; cycle++)
                        for (int lane = FirstLane; lane <= LastLane; lane++)
                            yield return (seed, section, cycle, lane, JumpGapLayout.Of(seed, Settings, section, cycle, lane));
        }

        private static IEnumerable<(int Seed, JumpGapLip Lip)> Ramps()
        {
            foreach (int seed in Seeds)
                foreach (CourseSection section in JumpGapLayout.High)
                    for (int cycle = 0; cycle < 2; cycle++)
                        for (int lane = FirstLane; lane <= LastLane; lane++)
                            foreach (JumpGapLip lip in JumpGapLips.Of(seed, Settings, section, cycle, lane))
                                yield return (seed, lip);
        }

        [Test]
        public void EverySection_HasFive_InEveryLane()
        {
            var sections = new HashSet<CourseSection>(JumpGapLayout.High);
            foreach (CourseSection section in Enum.GetValues(typeof(CourseSection)))
            {
                if (section != CourseSection.Mountain) Assert.IsTrue(sections.Contains(section), section + " has no gaps");
            }
            foreach (var (seed, section, cycle, lane, gaps) in Lanes())
            {
                Assert.AreEqual(5, gaps.Length, $"{section}, seed {seed}, lap {cycle}, lane {lane}");
            }
        }

        /// <summary>Lanes in which no ramp had the whole landing free.</summary>
        [Test]
        public void WhereThereIsLittleRoom_ThereAreFiveToo()
        {
            Assert.AreEqual(5, JumpGapLayout.Of(190069, Settings, CourseSection.TreeLine, 0, -5).Length, "tree line");
            Assert.AreEqual(5, JumpGapLayout.Of(55446, Settings, CourseSection.Couloir, 4, 5).Length, "couloir");
        }

        /// <summary>On the ice river the terrain is the bed, and the ski jump's table stands over the snow: the take-off is looked for from above what is ridden.</summary>
        [Test]
        public void WhatIsRiddenOverTheTerrain_IsLookedForFromAbove()
        {
            int jumps = 0;
            foreach (var (seed, section, cycle, lane, gaps) in Lanes())
            {
                foreach (JumpGap gap in gaps)
                {
                    string where = $"{gap.Name}, seed {seed}, lap {cycle}, lane {lane}";
                    if (section == CourseSection.IceRiver)
                    {
                        Assert.IsTrue(IceRiverLayout.TryTop(seed, Settings, (float)gap.X, gap.Z - 1.2, out float rise), where + ": no ice before it");
                        Assert.AreEqual(rise, gap.Over, 0.3, where);
                    }
                    if (section != CourseSection.Cliffs || gap.Length < JumpGapLayout.SkiJumpGap) continue;
                    jumps++;
                    Assert.Greater(gap.Over, 3.2, where);
                }
            }
            Assert.Greater(jumps, 0);
        }

        [Test]
        public void EachGap_LiesInItsSection_AndIsWhole()
        {
            var names = new HashSet<string>(JumpGapLayout.AllNames());
            foreach (var (seed, section, cycle, lane, gaps) in Lanes())
            {
                string where = $"{section}, seed {seed}, lap {cycle}, lane {lane}";
                double start = CourseMap.SectionStart(section, cycle), end = CourseMap.SectionEnd(section, cycle);
                var keys = new HashSet<long>();
                for (int i = 0; i < gaps.Length; i++)
                {
                    JumpGap gap = gaps[i];
                    Assert.AreEqual(section, gap.Section, where);
                    Assert.AreEqual(cycle, gap.Cycle, where);
                    Assert.AreEqual(i, gap.Index, where);
                    Assert.IsTrue(gap.Z > start && gap.Z + gap.DirZ * gap.Length < end + 60, where + ": " + gap.Name + " at " + (gap.Z - start));
                    Assert.IsTrue(names.Contains(gap.Name), where + ": " + gap.Name);
                    Assert.AreEqual(1, gap.DirX * gap.DirX + gap.DirZ * gap.DirZ, 1e-6, where);
                    Assert.Greater(gap.DirZ, 0.5, where + ": jumped down the hill");
                    Assert.IsTrue(gap.Length >= 8 && gap.Length <= JumpGapLayout.SkiJumpGap, where + ": " + gap.Name + " is " + gap.Length + " m");
                    Assert.IsTrue(gap.HalfWidth >= 1 && gap.Zone > 0, where);
                    Assert.IsTrue(keys.Add(gap.Key), where + ": two are one");
                    if (i > 0) Assert.GreaterOrEqual(gap.Z, gaps[i - 1].Z, where + ": out of order");
                }
            }
        }

        // The same from wherever one looks, none twice, and what a wide look finds is what many small ones find
        [Test]
        public void AnyRectangle_FindsTheSameGaps()
        {
            foreach (CourseSection section in JumpGapLayout.High)
            {
                const int seed = 42;
                double z0 = CourseMap.SectionStart(section, 0), z1 = CourseMap.SectionEnd(section, 0);
                var whole = new List<JumpGap>();
                JumpGapLayout.GapsInRect(seed, Settings, -512, z0, 512, z1, whole);
                Assert.IsNotEmpty(whole, section.ToString());
                CollectionAssert.AllItemsAreUnique(whole.Select(g => g.Key).ToArray(), section.ToString());

                var pieces = new List<JumpGap>();
                for (double z = z0; z < z1; z += 128)
                    for (double x = -512; x < 512; x += 128)
                        JumpGapLayout.GapsInRect(seed, Settings, x, z, x + 128, Math.Min(z + 128, z1), pieces);
                CollectionAssert.AreEquivalent(whole.Select(g => g.Key).ToArray(), pieces.Select(g => g.Key).ToArray(), section.ToString());

                // And every gap a lane there has is among them
                for (int lane = -1; lane <= 1; lane++)
                    foreach (JumpGap gap in JumpGapLayout.Of(seed, Settings, section, 0, lane))
                        if (Math.Abs(gap.X) < 512) Assert.IsTrue(whole.Any(g => g.Key == gap.Key), section + ": " + gap.Name);
            }
        }

        [Test]
        public void TheOpenMountain_NamesItsDropsAndRoofs()
        {
            var gaps = new List<JumpGap>();
            foreach (int seed in Seeds) JumpGapLayout.GapsInRect(seed, Settings, -900, 0, 900, CourseMap.HighCountryZ, gaps);
            Assert.Greater(gaps.Count, 20);
            foreach (JumpGap gap in gaps)
            {
                Assert.AreEqual(-1, gap.Cycle);
                Assert.IsTrue(gap.Z < CourseMap.HighCountryZ && gap.Length >= 8 && gap.Name != null, gap.Name);
            }
            Assert.Greater(gaps.Select(g => g.Name).Distinct().Count(), 2);
        }

        [Test]
        public void Names_AreShortEnoughForTheirLine()
        {
            foreach (string name in JumpGapLayout.AllNames())
            {
                Assert.IsTrue(name.Length > 0 && name.Length <= RideNews.LongestText, name);
                Assert.AreEqual(name.ToUpperInvariant(), name);
            }
        }

        [Test]
        public void SwitchedOff_ThereAreNone()
        {
            foreach (TerrainFeatureSettings s in new[] { new TerrainFeatureSettings { JumpGaps = false }, new TerrainFeatureSettings { Enabled = false }, null })
            {
                var gaps = new List<JumpGap>();
                var lips = new List<JumpGapLip>();
                JumpGapLayout.GapsInRect(42, s, -500, 0, 500, 25000, gaps);
                JumpGapLips.InRect(42, s, -500, 0, 500, 25000, lips);
                Assert.IsEmpty(gaps);
                Assert.IsEmpty(lips);
            }
        }

        // ------------------------------------------------------------------ the ramps that are built

        [Test]
        public void Ramps_StandOnlyWhereThereIsNothingElse()
        {
            var counts = new Dictionary<CourseSection, int>();
            foreach (var (_, lip) in Ramps()) counts[lip.Section] = counts.TryGetValue(lip.Section, out int n) ? n + 1 : 1;
            CollectionAssert.AreEquivalent(new[] { CourseSection.LightShow, CourseSection.Lake, CourseSection.Couloir, CourseSection.TreeLine, CourseSection.Cliffs }, counts.Keys);
        }

        // From a rider's length before the foot to where they come down and on: no tree, no body, no thin ice to land on
        [Test]
        public void Ramps_HaveARunInAndALanding()
        {
            foreach (var (seed, lip) in Ramps())
            {
                string where = $"{lip.Section}, seed {seed}, lap {lip.Cycle}, lane {lip.Lane}, {lip.Index}";
                for (double along = -lip.Run - 12; along <= lip.Gap + 14; along += 1)
                {
                    if (along > 0 && along < lip.Gap) continue;
                    for (int side = -1; side <= 1; side++)
                    {
                        lip.At(along, side * lip.HalfWidth, out double x, out double z);
                        Assert.IsFalse(StructureLayout.Blocks(seed, Settings, x, z), where + ": a house at " + along);
                        Assert.IsFalse(CragLayout.Blocks(seed, Settings, x, z, 0.5), where + ": a crag at " + along);
                        switch (lip.Section)
                        {
                            case CourseSection.LightShow: Assert.IsFalse(LightShowLayout.Blocks(seed, Settings, x, z), where + ": a figure at " + along); break;
                            case CourseSection.Lake: Assert.IsFalse(LakeLayout.ThinAt(seed, x, z), where + ": thin ice at " + along); break;
                        }
                    }
                }
            }
        }

        [Test]
        public void Ramps_KeepScatteredThingsOff()
        {
            foreach (var (seed, lip) in Ramps())
            {
                Assert.IsTrue(lip.Landing.Exists);
                for (double along = -lip.Run - 15; along <= lip.Landing.Far + JumpGapLips.RunOut - 0.1; along += 5)
                {
                    lip.At(along, 0, out double x, out double z);
                    if (CourseMap.SectionAt(z) != lip.Section) continue;
                    Assert.IsTrue(TerrainFeatures.IsReserved(seed, Settings, x, z), lip.Section + " at " + along);
                    Assert.IsTrue(TerrainFeatures.BlocksPark(seed, Settings, x, z), lip.Section + " at " + along);
                }
                Assert.IsTrue(JumpGapLips.Blocks(seed, Settings, lip.X, lip.Z - 1, 0));

                // Its landing is part of it, the metres before and after that are not
                lip.At(lip.Landing.Near + 2, 0, out double onX, out double onZ);
                Assert.IsTrue(JumpGapLips.Blocks(seed, Settings, onX, onZ, 0) && JumpGapLips.BlocksLanding(seed, Settings, onX, onZ, 0));
                lip.At(lip.Landing.Far + 3, 0, out onX, out onZ);
                Assert.IsFalse(JumpGapLips.Blocks(seed, Settings, onX, onZ, 1), "a landing reaches no further than it does");
                Assert.IsFalse(JumpGapLips.Blocks(seed, new TerrainFeatureSettings { JumpGaps = false }, lip.X, lip.Z - 1, 0));
            }
        }

        // Metres over an even slope: off the ground at speed, height metres up
        private static double Flight(double kmh, double height, double grade)
        {
            const double gravity = 20;
            double v = kmh / 3.6, up = Math.Sqrt(2 * gravity * height);
            return v * 2 * (up + grade * v) / gravity;
        }

        // A full charge off a ramp of the small kind goes 4.5 m up, off the big kind 9 m (JumpController)
        [Test]
        public void Ramps_AreClearedAtARidersPace_AndNotByAHop()
        {
            foreach (var (seed, lip) in Ramps())
            {
                double grade = CourseMap.Grade(lip.Z), height = lip.Gap > 30 ? 9 : 4.5;
                string where = $"{lip.Section}, {lip.Gap} m";
                Assert.Greater(Flight(90, height, grade), lip.Gap, where + " at 90 km/h");
                if (lip.Gap < 30) Assert.Greater(Flight(65, height, grade), lip.Gap, where + " at 65 km/h");
                Assert.Less(Flight(35, 1.25, 0), lip.Gap - 2, where + " by a hop");
            }
        }

        [Test]
        public void NoLayoutThatIsAskedByOthers_AsksForTheGaps()
        {
            // The reservations ask the ramps, and the ramps must not ask them back: this would not return
            Assert.DoesNotThrow(() => TerrainFeatures.IsReserved(777, new TerrainFeatureSettings(), 12, CourseMap.SectionStart(CourseSection.LightShow, 3) + 130));
        }
    }
}
