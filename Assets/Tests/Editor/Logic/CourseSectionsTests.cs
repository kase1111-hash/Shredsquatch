using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the course's built sections share: the lodge's lanes and the valley that runs from the
    /// trick park through it, the base noise settling round it, the ends every section's own shape
    /// comes back to 0 at, and the hooks (SectionLayouts, the creeks' ice, CellHole) that the rest of
    /// the terrain asks them through. Everything here holds whatever the sections build.
    /// </summary>
    [TestFixture]
    public class CourseSectionsTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Chunk = 256;
        private const int Resolution = 65;
        private const double NoiseHeight = 50;      // the scene's height multiplier

        private static readonly CourseSection[] Shaped =
        {
            CourseSection.Boulders, CourseSection.Lake, CourseSection.Couloir, CourseSection.Cliffs, CourseSection.TrickPark,
            CourseSection.Lodge, CourseSection.Moguls, CourseSection.LightShow, CourseSection.Resort
        };

        // ---- Lanes and the valley ------------------------------------------------------------

        [Test]
        public void LodgeLane_IsTheNearestMultipleOf512()
        {
            foreach (var (x, lane) in new[] { (0.0, 0.0), (255.9, 0.0), (-255.9, 0.0), (-256.0, 0.0), (256.0, 512.0), (400.0, 512.0), (-300.0, -512.0), (5000.0, 5120.0) })
            {
                Assert.AreEqual(lane, CourseMap.LodgeLane(x), $"x {x}");
            }
            for (double x = -5000; x < 5000; x += 7.3) Assert.LessOrEqual(Math.Abs(x - CourseMap.LodgeLane(x)), 256.0);
        }

        [Test]
        public void LodgeValley_HoldsFromTheParkThroughTheLodge()
        {
            foreach (int cycle in new[] { 0, 1, 8 })
            {
                double park = CourseMap.SectionStart(CourseSection.TrickPark, cycle);
                double lodge = CourseMap.SectionStart(CourseSection.Lodge, cycle);
                double end = CourseMap.SectionEnd(CourseSection.Lodge, cycle);
                foreach (double lane in new[] { 0.0, 512, -1536 })
                {
                    for (double z = park - 50; z < end + 50; z += 10)
                    {
                        for (double dx = -100; dx <= 100; dx += 25) Assert.AreEqual(0.0, CourseMap.LodgeValley(lane + dx, z), $"the floor is level at dx {dx}, z {z}");
                        Assert.AreEqual(CourseMap.LodgeValley(lane - 180, z), CourseMap.LodgeValley(lane + 180, z), 1e-9, "both sides alike");
                    }

                    Assert.AreEqual(0.0, CourseMap.LodgeValley(lane + 256, park));
                    Assert.AreEqual(5.0, CourseMap.LodgeValley(lane + 256, park + 150), 1e-9, "half deep half way in");
                    Assert.AreEqual(10.0, CourseMap.LodgeValley(lane + 256, park + 300), 1e-9);
                    Assert.AreEqual(10.0, CourseMap.LodgeValley(lane + 256, lodge), 1e-9, "all of it where the park meets the lodge");
                    Assert.AreEqual(10.0, CourseMap.LodgeValley(lane + 256, end - 100), 1e-9);
                    Assert.AreEqual(5.0, CourseMap.LodgeValley(lane + 256, end - 50), 1e-9);
                    Assert.AreEqual(0.0, CourseMap.LodgeValley(lane + 256, end), 1e-9, "gone where the lodge ends");
                    Assert.AreEqual(5.0, CourseMap.LodgeValley(lane + 178, lodge + 200), 1e-9, "half way up its side");

                    double last = 0;
                    for (double dx = 100; dx <= 256; dx += 2)
                    {
                        double h = CourseMap.LodgeValley(lane + dx, lodge + 300);
                        Assert.GreaterOrEqual(h, last, $"the side only rises ({dx})");
                        last = h;
                    }
                }
                for (double x = -300; x < 300; x += 20)
                {
                    Assert.AreEqual(0.0, CourseMap.LodgeValley(x, park - 1));
                    Assert.AreEqual(0.0, CourseMap.LodgeValley(x, end + 1));
                }
            }
            Assert.AreEqual(0.0, CourseMap.LodgeValley(256, 5000), "nor on the mountain");
        }

        [Test]
        public void TheValley_AlwaysFallsAway_DownTheSlope()
        {
            // The valley deepening and running out never makes the plain slope climb, or lie flat
            // enough (under 0.04) to stop a rider
            double start = CourseMap.SectionStart(CourseSection.TrickPark, 0), end = CourseMap.SectionEnd(CourseSection.Lodge, 0);
            double gentlest = double.MaxValue;
            for (double x = 0; x <= 256; x += 8)
            {
                for (double z = start; z < end; z += 4)
                {
                    double fall = (CourseMap.Drop(z + 4) - CourseMap.LodgeValley(x, z + 4) - CourseMap.Drop(z) + CourseMap.LodgeValley(x, z)) / 4;
                    gentlest = Math.Min(gentlest, fall);
                }
            }
            Assert.GreaterOrEqual(gentlest, 0.079);
        }

        // ---- Joins ----------------------------------------------------------------------------

        [Test]
        public void SectionShapes_LeaveNoStepWhereTwoSectionsMeet()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    foreach (CourseSection section in Shaped)
                    {
                        foreach (double z in new[] { CourseMap.SectionStart(section, cycle), CourseMap.SectionEnd(section, cycle) })
                        {
                            for (double x = -1024; x <= 1024; x += 11)
                            {
                                double above = CourseMap.SectionHeight(seed, x, z - 1e-4), at = CourseMap.SectionHeight(seed, x, z);
                                double below = CourseMap.SectionHeight(seed, x, z + 1e-4);
                                if (Math.Abs(at - above) > 0.01 || Math.Abs(below - at) > 0.01)
                                {
                                    Assert.Fail($"seed {seed}: a step of {at - above:F3} / {below - at:F3} m at ({x}, {z}), an end of the {section}");
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void EverySectionsShapes_ComeBackToThePlainSlopeAtBothEnds()
        {
            // ParkBowlHeight, LodgeFloorHeight, CliffTerraceHeight, LakePointHeight, BoulderHeight, LightShowHeight and ResortHeight are exactly 0 at each end of their section
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    for (double x = -600; x <= 600; x += 7)
                    {
                        string at = $"seed {seed} cycle {cycle} x {x}";
                        Assert.AreEqual(0.0, CourseMap.BoulderHeight(seed, cycle, x, 0), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.BoulderHeight(seed, cycle, x, CourseMap.BouldersLength), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.LakePointHeight(x, 0), at);
                        Assert.AreEqual(0.0, CourseMap.LakePointHeight(x, CourseMap.LakeLength), at);
                        Assert.AreEqual(0.0, CourseMap.CliffTerraceHeight(seed, cycle, x, 0), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.CliffTerraceHeight(seed, cycle, x, CourseMap.CliffsLength), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.ParkBowlHeight(seed, cycle, x, 0), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.ParkBowlHeight(seed, cycle, x, CourseMap.TrickParkLength), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.LodgeFloorHeight(seed, cycle, x, 0), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.LodgeFloorHeight(seed, cycle, x, CourseMap.LodgeLength), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.LightShowHeight(seed, cycle, x, 0), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.LightShowHeight(seed, cycle, x, CourseMap.LightShowLength), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.ResortHeight(seed, cycle, x, 0), 1e-9, at);
                        Assert.AreEqual(0.0, CourseMap.ResortHeight(seed, cycle, x, CourseMap.ResortLength), 1e-9, at);
                    }
                }
            }
        }

        // ---- The base noise round the lodge -------------------------------------------------

        [Test]
        public void NoiseRoom_IsNoneOverTheShowTheRiverTheLakeAndTheLodgeToTheResort_AndAllElsewhere()
        {
            for (double z = -500; z < CourseMap.CycleStart(3); z += 1)
            {
                double room = CourseMap.NoiseRoom(37, z);
                Assert.AreEqual(room, CourseMap.NoiseRoom(-900, z), "the same right across");
                bool settled = false, whole = true;
                for (int cycle = 0; cycle < 4; cycle++)
                {
                    // The trick park is built on settled ground too: the noise eases out from a little above it over its
                    // first metres, and it stays settled through the lodge and the resort. The light show eases into its own,
                    // and the ice river and the frozen lake below it are planes from end to end
                    foreach (var (from, to, over) in new[]
                    {
                        (CourseMap.SectionStart(CourseSection.TrickPark, cycle) + CourseMap.ParkNoiseFade, CourseMap.SectionEnd(CourseSection.Resort, cycle),
                            CourseMap.ParkNoiseFade + CourseMap.ParkNoiseAbove),
                        (CourseMap.SectionStart(CourseSection.LightShow, cycle) + CourseMap.LightShowNoiseFade, CourseMap.SectionEnd(CourseSection.LightShow, cycle),
                            CourseMap.LightShowNoiseFade + CourseMap.LightShowNoiseAbove),
                        (CourseMap.SectionStart(CourseSection.IceRiver, cycle), CourseMap.SectionEnd(CourseSection.Lake, cycle), CourseMap.LakeNoiseFade)
                    })
                    {
                        settled |= z >= from && z <= to;
                        whole &= z <= from - over || z >= to + CourseMap.NoiseFade;
                    }
                }
                if (settled) Assert.AreEqual(0.0, room, 1e-12, $"z {z}");
                else if (whole) Assert.AreEqual(1.0, room, $"z {z}: exactly all of it");
                else Assert.That(room, Is.InRange(0.0, 1.0), $"z {z}");
                Assert.Less(Math.Abs(CourseMap.NoiseRoom(0, z + 1) - room), 0.0101, $"no step at {z}");
            }
            double end = CourseMap.SectionEnd(CourseSection.Resort, 0), start = CourseMap.SectionStart(CourseSection.TrickPark, 0);
            Assert.AreEqual(0.5, CourseMap.NoiseRoom(0, start + 0.5 * (CourseMap.ParkNoiseFade - CourseMap.ParkNoiseAbove)), 1e-12);
            Assert.AreEqual(0.5, CourseMap.NoiseRoom(0, end + 75), 1e-12);
            Assert.AreEqual(0.5, CourseMap.NoiseRoom(0, CourseMap.SectionStart(CourseSection.IceRiver, 0) - 0.5 * CourseMap.LakeNoiseFade), 1e-12);
            Assert.AreEqual(0.5, CourseMap.NoiseRoom(0, CourseMap.SectionEnd(CourseSection.Lake, 0) + 75), 1e-12);
            Assert.AreEqual(0.5, CourseMap.NoiseRoom(0, CourseMap.SectionStart(CourseSection.LightShow, 0)
                + 0.5 * (CourseMap.LightShowNoiseFade - CourseMap.LightShowNoiseAbove)), 1e-12);
            Assert.AreEqual(0.5, CourseMap.NoiseRoom(0, CourseMap.SectionEnd(CourseSection.LightShow, 0) + 75), 1e-12);
        }

        [Test]
        public void SettleNoise_LeavesEveryOtherHeightAsItWas_ToTheBit()
        {
            var s = new TerrainFeatureSettings();
            var off = new TerrainFeatureSettings { Sections = false };
            var disabled = new TerrainFeatureSettings { Enabled = false };
            double lodge = CourseMap.SectionStart(CourseSection.Lodge, 0) + 300;
            for (float shaped = 0; shaped <= 1; shaped += 0.0137f)
            {
                for (double z = -300; z < CourseMap.SectionStart(CourseSection.TrickPark, 0) - CourseMap.ParkNoiseAbove; z += 97.7)
                {
                    if (z > CourseMap.SectionStart(CourseSection.IceRiver, 0) - CourseMap.LakeNoiseFade
                        && z < CourseMap.SectionEnd(CourseSection.Lake, 0) + CourseMap.NoiseFade) continue;
                    if (z > CourseMap.SectionStart(CourseSection.LightShow, 0) - CourseMap.LightShowNoiseAbove
                        && z < CourseMap.SectionEnd(CourseSection.LightShow, 0) + CourseMap.NoiseFade) continue;
                    if (BitConverter.SingleToInt32Bits(shaped) != BitConverter.SingleToInt32Bits(CourseMap.SettleNoise(s, shaped, 12, z)))
                    {
                        Assert.Fail($"the noise changed at z {z}");
                    }
                }
                Assert.AreEqual(0.5f, CourseMap.SettleNoise(s, shaped, 12, lodge), "the middle of the noise, not its foot, all through the lodge");
                Assert.AreEqual(0.5f + 0.5f * (shaped - 0.5f), CourseMap.SettleNoise(s, shaped, 12, CourseMap.SectionStart(CourseSection.TrickPark, 0)
                    + 0.5 * (CourseMap.ParkNoiseFade - CourseMap.ParkNoiseAbove)), 1e-6f);
                Assert.AreEqual(shaped, CourseMap.SettleNoise(off, shaped, 12, lodge), "no sections, no lodge");
                Assert.AreEqual(shaped, CourseMap.SettleNoise(disabled, shaped, 12, lodge));
                Assert.AreEqual(shaped, CourseMap.SettleNoise(null, shaped, 12, lodge));
            }
        }

        [Test]
        public void TheNoiseSettling_KeepsTheWayInAndOutFalling()
        {
            // The scene's noise (NoiseGenerator: seed 42, scale 200, 4 octaves, half amplitude and
            // twice the frequency each) at 50 m: over the trick park's first metres, where it settles, and
            // over the 150 m above and below each of the first ten lodges (the resort's plane below), no line across the lane
            // falls by less than 0.04 a metre
            const int seed = 42;
            var s = new TerrainFeatureSettings();
            var noise = new SceneNoise(seed);
            double Height(double x, double z)
            {
                return CourseMap.SettleNoise(s, noise.At(x, z), x, z) * NoiseHeight - CourseMap.Drop(z) + CourseMap.LodgeValley(x, z);
            }

            double gentlest = double.MaxValue, low = double.MaxValue, high = double.MinValue;
            for (int cycle = 0; cycle < 10; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Lodge, cycle), end = CourseMap.SectionEnd(CourseSection.Lodge, cycle);
                for (double x = -256; x <= 256; x += 16)
                {
                    double park = CourseMap.SectionStart(CourseSection.TrickPark, cycle);
                    foreach (var (from, over) in new[] { (CourseMap.SectionEnd(CourseSection.Resort, cycle), CourseMap.NoiseFade), (park, CourseMap.ParkNoiseFade), (start - CourseMap.NoiseFade, CourseMap.NoiseFade), (end, CourseMap.NoiseFade) })
                    {
                        double grade = (Height(x, from) - Height(x, from + over)) / over;
                        Assert.GreaterOrEqual(grade, 0.04, $"lodge {cycle}, x {x}, from z {from}");
                        gentlest = Math.Min(gentlest, grade);
                    }

                    // And the lodge's floor is the plane of its grade from the end of its entry to its exit
                    double top = start + CourseMap.LodgeEntry, bottom = end - CourseMap.LodgeExit;
                    double floor = (Height(x, top) - Height(x, bottom)) / (bottom - top);
                    Assert.AreEqual(CourseMap.LodgeGrade, floor, 1e-6, $"lodge {cycle}, x {x}: the floor");
                }
                low = Math.Min(low, noise.At(0, start - 200));
                high = Math.Max(high, noise.At(0, start - 200));
            }
            Assert.Greater(high - low, 0.1, "the stand-in noise does vary");
            TestContext.WriteLine($"the gentlest way in or out of lodges 0 to 9 falls {gentlest:F3} a metre");
        }

        [Test]
        public void TheLightShowAndTheResort_AlwaysFallAway_DownTheSlope([Values(1, 42, 2026)] int seed)
        {
            // Both are ridden slowly and rested in: with the hills settling into them and coming back below them, nowhere
            // may the snow fall by less than 0.04 a metre, which still starts a stopped rider
            var s = new TerrainFeatureSettings();
            var noise = new SceneNoise(seed);
            double Height(double x, double z)
            {
                return CourseMap.SettleNoise(s, noise.At(x, z), x, z) * NoiseHeight - CourseMap.Drop(z) + CourseMap.SectionHeight(seed, x, z);
            }

            foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.Resort })
            {
                double gentlest = double.MaxValue, where = 0;
                for (int cycle = 0; cycle < 8; cycle++)
                {
                    double start = CourseMap.SectionStart(section, cycle), end = CourseMap.SectionEnd(section, cycle);
                    double from = start - (section == CourseSection.LightShow ? CourseMap.LightShowNoiseAbove : 0);
                    for (double x = -1024; x <= 1024; x += 32)
                    {
                        // Not the boulder field's or the moguls' own ground below, only the plane they lie on
                        double last = Height(x, from);
                        for (double z = from; z < end; z += 4)
                        {
                            double next = z + 4 < end ? Height(x, z + 4) : CourseMap.SettleNoise(s, noise.At(x, end), x, end) * NoiseHeight - CourseMap.Drop(end);
                            double fall = (last - next) / 4;
                            if (fall < gentlest)
                            {
                                gentlest = fall;
                                where = z;
                            }
                            last = next;
                        }
                    }

                    // From where the hills are gone it is the plane of its grade to its exit
                    double top = start + (section == CourseSection.LightShow ? CourseMap.LightShowNoiseFade : CourseMap.ResortEntry);
                    double bottom = end - (section == CourseSection.LightShow ? CourseMap.LightShowExit : CourseMap.ResortExit);
                    double grade = section == CourseSection.LightShow ? CourseMap.LightShowGrade : CourseMap.ResortGrade;
                    Assert.AreEqual(grade, (Height(300, top) - Height(300, bottom)) / (bottom - top), 1e-6, $"{section} {cycle}: a plane");
                }
                Assert.GreaterOrEqual(gentlest, 0.04, $"{section}, at z {where}");
                TestContext.WriteLine($"seed {seed}: the {section} falls {gentlest:F3} a metre at the gentlest");
            }
        }

        // ---- Hooks -------------------------------------------------------------------------

        [Test]
        public void SectionLayouts_AreAllAsked_AndByTheTerrainToo()
        {
            var s = new TerrainFeatureSettings();
            foreach (int seed in new[] { 1, 42 })
            {
                for (double z = CourseMap.SectionStart(CourseSection.LightShow, 0) - 20; z < CourseMap.SectionEnd(CourseSection.Resort, 0) + 20; z += 13)
                {
                    for (double x = -300; x <= 300; x += 17)
                    {
                        string at = $"seed {seed} at ({x}, {z})";
                        bool reserved = BoulderFieldLayout.IsReserved(seed, s, x, z) || LakeLayout.IsReserved(seed, s, x, z) || CliffSectionLayout.IsReserved(seed, s, x, z)
                            || TrickParkLayout.IsReserved(seed, s, x, z) || LodgeLayout.IsReserved(seed, s, x, z)
                            || LightShowLayout.IsReserved(seed, s, x, z) || ResortLayout.IsReserved(seed, s, x, z) || IceRiverLayout.IsReserved(seed, s, x, z) || SnowTunnelLayout.IsReserved(seed, s, x, z);
                        bool park = BoulderFieldLayout.BlocksPark(seed, s, x, z) || LakeLayout.BlocksPark(seed, s, x, z) || CliffSectionLayout.BlocksPark(seed, s, x, z)
                            || TrickParkLayout.BlocksPark(seed, s, x, z) || LodgeLayout.BlocksPark(seed, s, x, z)
                            || LightShowLayout.BlocksPark(seed, s, x, z) || ResortLayout.BlocksPark(seed, s, x, z) || IceRiverLayout.BlocksPark(seed, s, x, z) || SnowTunnelLayout.BlocksPark(seed, s, x, z);
                        bool blocks = BoulderFieldLayout.Blocks(seed, s, x, z) || LakeLayout.Blocks(seed, s, x, z) || CliffSectionLayout.Blocks(seed, s, x, z)
                            || TrickParkLayout.Blocks(seed, s, x, z) || LodgeLayout.Blocks(seed, s, x, z)
                            || LightShowLayout.Blocks(seed, s, x, z) || ResortLayout.Blocks(seed, s, x, z) || IceRiverLayout.Blocks(seed, s, x, z) || SnowTunnelLayout.Blocks(seed, s, x, z);
                        Assert.AreEqual(reserved, SectionLayouts.IsReserved(seed, s, x, z), at);
                        Assert.AreEqual(park, SectionLayouts.BlocksPark(seed, s, x, z), at);
                        Assert.AreEqual(blocks, SectionLayouts.Blocks(seed, s, x, z), at);
                        if (LakeLayout.BlocksRider(seed, s, x, z) || LightShowLayout.BlocksRider(seed, s, x, z) || ResortLayout.BlocksRider(seed, s, x, z)
                            || IceRiverLayout.BlocksRider(seed, s, x, z) || SnowTunnelLayout.BlocksRider(seed, s, x, z)) Assert.IsTrue(SectionLayouts.BlocksRider(seed, s, x, z), at);
                        if (reserved)
                        {
                            Assert.IsTrue(TerrainFeatures.IsReserved(seed, s, x, z), at);
                            Assert.IsTrue(TerrainFeatures.IsReservedApartFromWalls(seed, s, x, z), at);
                        }
                        if (park) Assert.IsTrue(TerrainFeatures.BlocksPark(seed, s, x, z), at);
                    }
                }
            }
        }

        [Test]
        public void SectionLayouts_AreNothing_WhenSwitchedOffOrOnTheMountain()
        {
            var on = new TerrainFeatureSettings();
            var off = new[] { null, new TerrainFeatureSettings { Sections = false }, new TerrainFeatureSettings { Enabled = false } };
            var lines = new List<RailLineSpec>();
            for (double z = 0; z < CourseMap.CycleStart(1); z += 41)
            {
                for (double x = -300; x <= 300; x += 31)
                {
                    foreach (TerrainFeatureSettings s in off)
                    {
                        bool any = SectionLayouts.IsReserved(42, s, x, z) || SectionLayouts.BlocksPark(42, s, x, z) || SectionLayouts.Blocks(42, s, x, z)
                            || BoulderFieldLayout.IsReserved(42, s, x, z) || CliffSectionLayout.IsReserved(42, s, x, z)
                            || TrickParkLayout.IsReserved(42, s, x, z) || LodgeLayout.IsReserved(42, s, x, z)
                            || LightShowLayout.IsReserved(42, s, x, z) || ResortLayout.IsReserved(42, s, x, z)
                            || LightShowLayout.BlocksPark(42, s, x, z) || ResortLayout.BlocksPark(42, s, x, z)
                            || BoulderFieldLayout.Blocks(42, s, x, z) || CliffSectionLayout.Blocks(42, s, x, z)
                            || TrickParkLayout.Blocks(42, s, x, z) || LodgeLayout.Blocks(42, s, x, z)
                            || LightShowLayout.Blocks(42, s, x, z) || ResortLayout.Blocks(42, s, x, z);
                        Assert.IsFalse(any, $"switched off, at ({x}, {z})");
                    }
                    if (z < CourseMap.HighCountryZ)
                    {
                        Assert.IsFalse(SectionLayouts.IsReserved(42, on, x, z) || SectionLayouts.BlocksPark(42, on, x, z) || SectionLayouts.Blocks(42, on, x, z),
                            $"on the mountain at ({x}, {z})");
                    }
                }
            }

            double end = CourseMap.CycleStart(1);
            foreach (TerrainFeatureSettings s in off) SectionLayouts.RailLines(42, s, -1000, 9000, 1000, end, lines);
            SectionLayouts.RailLines(42, on, -1000, 0, 1000, 8900, lines);
            SectionLayouts.RailLines(42, on, 1000, 9000, -1000, end, lines);
            Assert.AreEqual(0, lines.Count);
            Assert.DoesNotThrow(() => SectionLayouts.RailLines(42, on, -1000, 9000, 1000, end, null));
        }

        [Test]
        public void BoulderFieldIce_IsItsCreeks_AndOnlyWithTheGlacierAndTheSectionsOn()
        {
            var on = new TerrainFeatureSettings();
            var noGlacier = new TerrainFeatureSettings { Glacier = false };
            var noSections = new TerrainFeatureSettings { Sections = false };
            for (int cycle = 0; cycle < 2; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Boulders, cycle), end = CourseMap.SectionEnd(CourseSection.Boulders, cycle);
                Assert.IsFalse(GlacierLayout.IceVariesAcross(on, start - 1));
                double lakeEnd = CourseMap.SectionEnd(CourseSection.Lake, cycle);
                Assert.IsFalse(GlacierLayout.IceVariesAcross(on, end), "the ice river's bed is snow: its ice is built over it");
                Assert.IsTrue(GlacierLayout.IceVariesAcross(on, CourseMap.SectionStart(CourseSection.Lake, cycle)), "the frozen lake begins");
                Assert.IsFalse(GlacierLayout.IceVariesAcross(on, lakeEnd));
                Assert.IsTrue(GlacierLayout.IceVariesAcross(on, start));
                Assert.IsFalse(GlacierLayout.IceVariesAcross(noSections, start));
                Assert.IsTrue(GlacierMesh.MayHoldIce(42, on, start + 100, start + 200), "the chunk needs a plan");
                Assert.IsFalse(GlacierMesh.MayHoldIce(42, noGlacier, start + 100, start + 200));
                Assert.IsFalse(GlacierMesh.MayHoldIce(42, noSections, start + 100, start + 200));
                Assert.IsFalse(GlacierMesh.MayHoldIce(42, on, lakeEnd, lakeEnd + 200), "the couloir");

                for (double z = start + 2; z < end; z += 12)
                {
                    for (double x = -202; x <= 202; x += 4)
                    {
                        double ice = GlacierLayout.IceAmount(42, on, x, z);
                        Assert.AreEqual(BoulderFieldLayout.IceAt(42, x, z), ice, $"({x}, {z})");
                        Assert.IsTrue(ice == 0 || ice == 1, $"a creek has no fade ({x}, {z})");
                        Assert.AreEqual(ice, GlacierLayout.IceAmount(42, on, x + 1.9, z - 1.9), $"one answer to a quad ({x}, {z})");
                        Assert.AreEqual(ice > 0, GlacierMesh.IsIce(42, on, x, z), $"drawn as it rides ({x}, {z})");
                        Assert.AreEqual(0.0, GlacierLayout.IceAmount(42, noGlacier, x, z));
                        Assert.AreEqual(0.0, GlacierLayout.IceAmount(42, noSections, x, z));
                    }
                }
            }
        }

        [Test]
        public void Plan_DrawsEachSectionsIceAndHoles_CellByCell()
        {
            // Every chunk of the first cycle past the glacier: a cell is a hole where CellHole says, else
            // ice where a creek or the lake is (thin where the lake's is), else snow, and a chunk of plain snow has no plan at all
            var on = new TerrainFeatureSettings();
            var noGlacier = new TerrainFeatureSettings { Glacier = false };
            const int seed = 42;
            int first = CourseRows.First(CourseSection.LightShow) + 1;
            int last = CourseRows.Last(CourseSection.Moguls);
            for (int cz = first; cz <= last; cz++)
            {
                for (int cx = -2; cx <= 2; cx++)
                {
                    foreach (TerrainFeatureSettings s in new[] { on, noGlacier })
                    {
                        GlacierCell[] cells = GlacierMesh.Plan(seed, s, cx, cz, Chunk, Resolution);
                        int marked = 0;
                        for (int j = 0; j < Resolution - 1; j++)
                        {
                            double z = GlacierMesh.CellCentre(cz, Chunk, Resolution, j);
                            for (int i = 0; i < Resolution - 1; i++)
                            {
                                double x = GlacierMesh.CellCentre(cx, Chunk, Resolution, i);
                                int a = (int)Math.Floor(x / GlacierLayout.Quad), b = (int)Math.Floor(z / GlacierLayout.Quad);
                                GlacierCell expected = CourseMap.HasFlagAt(z, SectionFlags.OwnGround) && CourseMap.CellHole(seed, a, b) ? GlacierCell.Hole
                                    : (GlacierLayout.IceAmount(seed, s, x, z) < 0.5 ? GlacierCell.Snow
                                    : LakeLayout.ThinAt(seed, x, z) ? GlacierCell.Thin : GlacierCell.Ice);
                                GlacierCell drawn = cells == null ? GlacierCell.Snow : cells[j * (Resolution - 1) + i];
                                if (expected != drawn) Assert.Fail($"chunk ({cx}, {cz}) cell ({i}, {j}) at ({x}, {z}): {drawn}, not {expected}");
                                if (drawn != GlacierCell.Snow) marked++;
                            }
                        }
                        if (cells != null) Assert.Greater(marked, 0, $"chunk ({cx}, {cz}): a plan only where there is something to draw");
                    }
                }
            }

            double lodge = CourseMap.SectionStart(CourseSection.Lodge, 0) + 80;
            Assert.IsTrue(GlacierMesh.MayHoldHoles(on, lodge, lodge + Chunk), "the lodge's chunks may have holes, whatever the ice");
            Assert.IsTrue(GlacierMesh.MayHoldHoles(noGlacier, lodge, lodge + Chunk));
            Assert.IsFalse(GlacierMesh.MayHoldHoles(on, 9100, 9356), "not the town's");
            Assert.IsFalse(GlacierMesh.MayHoldHoles(on, 5000, 5256));
            Assert.IsFalse(GlacierMesh.MayHoldHoles(new TerrainFeatureSettings { Sections = false }, lodge, lodge + Chunk));
            Assert.IsFalse(GlacierMesh.MayHoldHoles(null, lodge, lodge + Chunk));
        }

        // NoiseGenerator's sum of octaves at a course position, with the classic Perlin noise that
        // Unity's is scaled from, in place of Mathf.PerlinNoise
        internal sealed class SceneNoise
        {
            private const double Spacing = 4, Scale = 200, Centre = 32.5;
            private readonly double[] _x = new double[4], _y = new double[4];
            private readonly int[] _p = new int[512];

            public SceneNoise(int seed)
            {
                var random = new Random(seed);
                for (int i = 0; i < 4; i++)
                {
                    _x[i] = random.Next(-100000, 100000);
                    _y[i] = random.Next(-100000, 100000);
                }

                // Any fixed shuffle of 0-255 will do
                var shuffle = new Random(256);
                for (int i = 0; i < 256; i++) _p[i] = i;
                for (int i = 255; i > 0; i--)
                {
                    int j = shuffle.Next(i + 1);
                    (_p[i], _p[j]) = (_p[j], _p[i]);
                }
                for (int i = 0; i < 256; i++) _p[256 + i] = _p[i];
            }

            // 0 to 1, as GenerateHeightMap has it before the height multiplier
            public float At(double x, double z)
            {
                double gx = (x + 0.5 * Chunk) / Spacing - Centre, gz = (z + 0.5 * Chunk) / Spacing - Centre;
                double sum = 0, amplitude = 1, frequency = 1, most = 0;
                for (int i = 0; i < 4; i++)
                {
                    sum += (Unit((gx + _x[i]) / Scale * frequency, (gz + _y[i]) / Scale * frequency) * 2 - 1) * amplitude;
                    most += amplitude;
                    amplitude *= 0.5;
                    frequency *= 2;
                }
                return (float)Math.Min(1, Math.Max(0, (sum + most) / (2 * most)));
            }

            private double Unit(double x, double y)
            {
                double fx = Math.Floor(x), fy = Math.Floor(y);
                int a = (int)fx & 255, b = (int)fy & 255;
                x -= fx;
                y -= fy;
                double u = Fade(x), v = Fade(y);
                int left = _p[a] + b, right = _p[a + 1] + b;
                double near = Lerp(u, Slope(_p[left], x, y), Slope(_p[right], x - 1, y));
                double far = Lerp(u, Slope(_p[left + 1], x, y - 1), Slope(_p[right + 1], x - 1, y - 1));
                return Math.Min(1, Math.Max(0, (Lerp(v, near, far) + 0.69) / (0.793 + 0.69)));
            }

            private static double Fade(double t) => t * t * t * (t * (t * 6 - 15) + 10);

            private static double Lerp(double t, double a, double b) => a + t * (b - a);

            private static double Slope(int hash, double x, double y)
            {
                hash &= 15;
                double u = hash < 8 ? x : y;
                double v = hash < 4 ? y : (hash == 12 || hash == 14 ? x : 0);
                return ((hash & 1) == 0 ? u : -u) + ((hash & 2) == 0 ? v : -v);
            }
        }
    }
}
