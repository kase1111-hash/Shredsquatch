using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Props;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// CourseMap: the course past the start as pure functions of world position. The sections and
    /// their cycle, the grade and its exact drop, the couloir's gullies, the tree line's lanes and
    /// trees, and the mogul field, checked against the decisions they come from.
    /// </summary>
    [TestFixture]
    public class CourseMapTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };

        private static readonly CourseSection[] HighCountry =
        {
            CourseSection.Town, CourseSection.Glacier, CourseSection.LightShow, CourseSection.Boulders, CourseSection.IceRiver,
            CourseSection.Lake, CourseSection.Couloir, CourseSection.TreeLine, CourseSection.Cliffs, CourseSection.TrickPark, CourseSection.Lodge,
            CourseSection.Resort, CourseSection.Moguls
        };

        // ---- Sections and the cycle ----------------------------------------------------------

        [Test]
        public void Cycle_IsTheThirteenSectionsInOrder()
        {
            Assert.AreEqual(GlacierLayout.StartZ, CourseMap.HighCountryZ, "the first cycle starts where the first town does");
            Assert.AreEqual(9000.0, CourseMap.HighCountryZ, "the town at 9 km");
            Assert.AreEqual(GlacierLayout.BandLength, CourseMap.GlacierLength, "the glacier section is one of the glacier's bands");

            var table = new (CourseSection section, double offset, double length)[]
            {
                (CourseSection.Town, 0, 1200), (CourseSection.Glacier, 1200, 1440), (CourseSection.LightShow, 2640, 1024),
                (CourseSection.Boulders, 3664, 1000), (CourseSection.IceRiver, 4664, 2304), (CourseSection.Lake, 6968, 1280),
                (CourseSection.Couloir, 8248, 1400), (CourseSection.TreeLine, 9648, 1400), (CourseSection.Cliffs, 11048, 1200),
                (CourseSection.TrickPark, 12248, 800), (CourseSection.Lodge, 13048, 720), (CourseSection.Resort, 13768, 768),
                (CourseSection.Moguls, 14536, 1200)
            };
            Assert.AreEqual(table.Length, CourseMap.SectionsPerCycle);
            for (int i = 0; i < table.Length; i++)
            {
                (CourseSection section, double offset, double length) = table[i];
                Assert.AreEqual(HighCountry[i], section);
                Assert.AreEqual(offset, CourseMap.OffsetOf(section), $"{section} begins");
                Assert.AreEqual(length, CourseMap.LengthOf(section), $"{section} length");
                Assert.AreEqual(i, CourseMap.OrderOf(section), $"{section} order");
                Assert.AreEqual(section, CourseMap.SectionInOrder(i));
            }
            Assert.AreEqual(15736.0, CourseMap.CycleLength);
            Assert.AreEqual(-1, CourseMap.OrderOf(CourseSection.Mountain));
            Assert.AreEqual(double.PositiveInfinity, CourseMap.LengthOf(CourseSection.Mountain));
        }

        [Test]
        public void Sections_KeepTheirNumbers()
        {
            // Append only: placements hash some of these, so a section's number never changes
            var numbers = new (CourseSection section, int number)[]
            {
                (CourseSection.Mountain, 0), (CourseSection.Glacier, 1), (CourseSection.Couloir, 2), (CourseSection.TreeLine, 3),
                (CourseSection.Moguls, 4), (CourseSection.Town, 5), (CourseSection.Boulders, 6), (CourseSection.Cliffs, 7),
                (CourseSection.TrickPark, 8), (CourseSection.Lodge, 9), (CourseSection.Lake, 10), (CourseSection.LightShow, 11),
                (CourseSection.Resort, 12), (CourseSection.IceRiver, 13)
            };
            foreach (var (section, number) in numbers) Assert.AreEqual(number, (int)section, section.ToString());
            Assert.AreEqual(numbers.Length, Enum.GetValues(typeof(CourseSection)).Length);
        }

        [Test]
        public void AnAlpineLodge_StandsJustPastAHundredKilometres()
        {
            // The run starts at z 0. Lodges: the first at 22,048 m, then one every cycle
            Assert.AreEqual(22048.0, CourseMap.SectionStart(CourseSection.Lodge, 0));
            int found = 0;
            for (int cycle = 0; cycle < 12; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Lodge, cycle);
                Assert.AreEqual(22048.0 + 15736.0 * cycle, start, 1e-9);
                if (start >= 100000 && CourseMap.SectionEnd(CourseSection.Lodge, cycle) <= 101500) found++;
            }
            Assert.AreEqual(1, found, "one lodge lies whole between 100 and 101.5 km");
            Assert.AreEqual(100728.0, CourseMap.SectionStart(CourseSection.Lodge, 5));
        }

        [Test]
        public void Flags_AreEachSectionsOwn()
        {
            const SectionFlags dressed = SectionFlags.NoScatter | SectionFlags.NoForest | SectionFlags.Treeless | SectionFlags.Banner;
            const SectionFlags walled = dressed | SectionFlags.NoCoins | SectionFlags.NoRollers | SectionFlags.OwnGround | SectionFlags.NoProps;
            var table = new (CourseSection section, SectionFlags flags)[]
            {
                (CourseSection.Mountain, SectionFlags.None),
                (CourseSection.Town, dressed | SectionFlags.NoCoins | SectionFlags.NoRollers | SectionFlags.NoProps | SectionFlags.Built),
                (CourseSection.Glacier, SectionFlags.None),
                (CourseSection.Boulders, dressed | SectionFlags.NoCoins | SectionFlags.NoRollers | SectionFlags.OwnGround),
                (CourseSection.IceRiver, walled),
                (CourseSection.Lake, walled),
                (CourseSection.Couloir, walled),
                (CourseSection.TreeLine, dressed | SectionFlags.NoCoins | SectionFlags.NoProps),
                (CourseSection.Cliffs, walled),
                (CourseSection.TrickPark, walled | SectionFlags.Built),
                (CourseSection.Lodge, walled | SectionFlags.Built),
                (CourseSection.Moguls, dressed | SectionFlags.NoRollers | SectionFlags.OwnGround),
                (CourseSection.LightShow, walled | SectionFlags.Built),
                (CourseSection.Resort, walled | SectionFlags.Built)
            };

            foreach (var (section, flags) in table)
            {
                foreach (SectionFlags flag in Enum.GetValues(typeof(SectionFlags)))
                {
                    if (flag == SectionFlags.None) continue;
                    bool expected = (flags & flag) != 0;
                    Assert.AreEqual(expected, CourseMap.HasFlag(section, flag), $"{section} {flag}");

                    double middle = section == CourseSection.Mountain ? 4000
                        : CourseMap.SectionStart(section, 2) + 0.5 * CourseMap.LengthOf(section);
                    Assert.AreEqual(expected, CourseMap.HasFlagAt(middle, flag), $"{section} {flag} by place");
                    Assert.AreEqual(expected, CourseMap.AnyHasFlag(middle - 50, middle + 50, flag), $"{section} {flag} round a place");
                }
                Assert.AreEqual(flags == (flags | walled), CourseMap.HasFlag(section, walled), $"{section}: several flags at once need all of them");
            }
        }

        [Test]
        public void AnyHasFlag_SeesASectionThatOnlyReachesIn()
        {
            double r0 = CourseMap.SectionStart(CourseSection.IceRiver, 0), m1 = CourseMap.SectionEnd(CourseSection.Moguls, 0);
            double s0 = CourseMap.SectionStart(CourseSection.LightShow, 0);
            Assert.IsFalse(CourseMap.AnyHasFlag(s0 - 300, s0 - 1, SectionFlags.OwnGround), "the glacier");
            Assert.IsTrue(CourseMap.AnyHasFlag(s0 - 300, s0 + 1, SectionFlags.OwnGround), "a metre of the light show");
            Assert.IsTrue(CourseMap.AnyHasFlag(m1 - 1, m1 + 255, SectionFlags.OwnGround), "the last metre of the moguls");
            Assert.IsFalse(CourseMap.AnyHasFlag(m1 + 1, m1 + 255, SectionFlags.OwnGround), "the next town");
            Assert.IsTrue(CourseMap.AnyHasFlag(8000, 9000, SectionFlags.Built), "the first town from the mountain");
            Assert.IsFalse(CourseMap.AnyHasFlag(8000, 8999, SectionFlags.Built), "the mountain");
            Assert.IsTrue(CourseMap.AnyHasFlag(0, 1e6, SectionFlags.Built));
            Assert.IsFalse(CourseMap.HasFlagAt(r0 - 1e-6, SectionFlags.NoProps), "the boulder field's last metre");
            Assert.IsTrue(CourseMap.HasFlagAt(r0, SectionFlags.NoProps), "the ice river's first");
        }

        [Test]
        public void SectionAt_FollowsTheTable()
        {
            var table = new (double z, CourseSection section, int cycle)[]
            {
                (-100, CourseSection.Mountain, -1), (0, CourseSection.Mountain, -1), (8999.999, CourseSection.Mountain, -1),
                (9000, CourseSection.Town, 0), (10199.999, CourseSection.Town, 0),
                (10200, CourseSection.Glacier, 0), (11639.999, CourseSection.Glacier, 0),
                (11640, CourseSection.LightShow, 0), (12663.999, CourseSection.LightShow, 0),
                (12664, CourseSection.Boulders, 0), (13663.999, CourseSection.Boulders, 0),
                (13664, CourseSection.IceRiver, 0), (15967.999, CourseSection.IceRiver, 0),
                (15968, CourseSection.Lake, 0), (17247.999, CourseSection.Lake, 0),
                (17248, CourseSection.Couloir, 0), (18647.999, CourseSection.Couloir, 0),
                (18648, CourseSection.TreeLine, 0), (20047.999, CourseSection.TreeLine, 0),
                (20048, CourseSection.Cliffs, 0), (21247.999, CourseSection.Cliffs, 0),
                (21248, CourseSection.TrickPark, 0), (22047.999, CourseSection.TrickPark, 0),
                (22048, CourseSection.Lodge, 0), (22767.999, CourseSection.Lodge, 0),
                (22768, CourseSection.Resort, 0), (23535.999, CourseSection.Resort, 0),
                (23536, CourseSection.Moguls, 0), (24735.999, CourseSection.Moguls, 0),
                (24736, CourseSection.Town, 1), (25936, CourseSection.Glacier, 1), (27376, CourseSection.LightShow, 1),
                (29400, CourseSection.IceRiver, 1), (31704, CourseSection.Lake, 1), (32984, CourseSection.Couloir, 1), (38504, CourseSection.Resort, 1),
                (9000 + 7 * 15736 + 10104, CourseSection.TreeLine, 7)
            };

            foreach (var row in table)
            {
                Assert.AreEqual(row.section, CourseMap.SectionAt(row.z), $"section at {row.z}");
                Assert.AreEqual(row.cycle, CourseMap.CycleOf(row.z), $"cycle at {row.z}");
                Assert.AreEqual(row.z >= 9000, CourseMap.InHighCountry(row.z), $"high country at {row.z}");
            }

            Assert.AreEqual(9000.0, CourseMap.CycleStart(0));
            Assert.AreEqual(24736.0, CourseMap.CycleStart(1));
        }

        [Test]
        public void Spans_TileTheHighCountry()
        {
            double z = CourseMap.HighCountryZ;
            for (int i = 0; i < HighCountry.Length * 30; i++)
            {
                CourseSection expected = HighCountry[i % HighCountry.Length];
                CourseSpan span = CourseMap.SpanAt(z);
                Assert.AreEqual(expected, span.Section, $"span {i}");
                Assert.AreEqual(i / HighCountry.Length, span.Cycle, $"span {i}");
                Assert.AreEqual(z, span.Start, $"span {i} starts where the last one ended");
                Assert.AreEqual(CourseMap.LengthOf(expected), span.Length, 1e-9, $"span {i}");
                Assert.AreEqual(span.Start, CourseMap.SectionStart(expected, span.Cycle));
                Assert.AreEqual(span.End, CourseMap.SectionEnd(expected, span.Cycle));
                Assert.IsTrue(span.Contains(span.Start) && !span.Contains(span.End));
                Assert.AreEqual(expected, CourseMap.SectionAt(span.End - 1e-6), $"span {i}'s last metre");
                z = span.End;
            }

            Assert.AreEqual(CourseMap.CycleStart(30), z);

            CourseSpan mountain = CourseMap.SpanAt(500);
            Assert.AreEqual(CourseSection.Mountain, mountain.Section);
            Assert.AreEqual(-1, mountain.Cycle);
            Assert.AreEqual(double.NegativeInfinity, mountain.Start);
            Assert.AreEqual(CourseMap.HighCountryZ, mountain.End);
        }

        [Test]
        public void TryGetSpan_FindsTheSpanAtOrAhead()
        {
            foreach (CourseSection section in HighCountry)
            {
                for (double z = -500; z < 42000; z += 37)
                {
                    Assert.IsTrue(CourseMap.TryGetSpan(section, z, out CourseSpan span), $"{section} from {z}");
                    Assert.AreEqual(section, span.Section);
                    Assert.Greater(span.End, z, $"{section} from {z}: not behind");
                    if (!span.Contains(z))
                    {
                        Assert.Greater(span.Start, z);
                        Assert.AreNotEqual(section, CourseMap.SectionAt(z), $"{section} from {z}: z is in one, so that one");
                        if (z < CourseMap.HighCountryZ) Assert.AreEqual(0, span.Cycle, "the first one");
                        else Assert.Less(span.Start - z, CourseMap.CycleLength, "the next one, not a later one");
                    }
                }
            }

            Assert.IsTrue(CourseMap.TryGetSpan(CourseSection.Mountain, 100, out CourseSpan m));
            Assert.AreEqual(CourseMap.HighCountryZ, m.End);
            Assert.IsFalse(CourseMap.TryGetSpan(CourseSection.Mountain, CourseMap.HighCountryZ, out _));
        }

        [Test]
        public void Reaches_SaysWhetherAStretchHasSomeOfASection()
        {
            foreach (CourseSection section in HighCountry)
            {
                for (double from = -500; from < CourseMap.CycleStart(2); from += 61)
                {
                    foreach (double length in new[] { 1.0, 256.0, 3000.0 })
                    {
                        // Both ends of a stretch and every place along it that could begin a section
                        double to = from + length;
                        bool any = CourseMap.SectionAt(from) == section || CourseMap.SectionAt(to - 1e-6) == section;
                        for (int cycle = 0; cycle < 3; cycle++)
                        {
                            double start = CourseMap.SectionStart(section, cycle);
                            any |= start >= from && start < to;
                        }
                        Assert.AreEqual(any, CourseMap.Reaches(section, from, to), $"{section} in {from} to {to}");
                    }
                }
                double at = CourseMap.SectionStart(section, 1), end = CourseMap.SectionEnd(section, 1);
                Assert.IsFalse(CourseMap.Reaches(section, at - 10, at), $"{section}: up to its first metre and no further");
                Assert.IsTrue(CourseMap.Reaches(section, at - 10, at + 1e-6), section.ToString());
                Assert.IsTrue(CourseMap.Reaches(section, end - 1e-6, end + 10), section.ToString());
                Assert.IsFalse(CourseMap.Reaches(section, end, end + 10), section.ToString());
                Assert.IsFalse(CourseMap.Reaches(section, at + 10, at + 10), $"{section}: nothing is in no stretch at all");
            }
        }

        [Test]
        public void Presence_RampsInAndOut()
        {
            foreach (int cycle in new[] { 0, 3 })
            {
                CheckRamps(CourseSection.Town, cycle, 150, 100);
                CheckRamps(CourseSection.LightShow, cycle, 100, 100);
                CheckRamps(CourseSection.Boulders, cycle, 80, 80);
                CheckRamps(CourseSection.IceRiver, cycle, 120, 120);
                CheckRamps(CourseSection.Couloir, cycle, 200, 160);
                CheckRamps(CourseSection.TreeLine, cycle, 120, 100);
                CheckRamps(CourseSection.Cliffs, cycle, 160, 160);
                CheckRamps(CourseSection.TrickPark, cycle, 100, 80);
                CheckRamps(CourseSection.Lodge, cycle, 100, 100);
                CheckRamps(CourseSection.Resort, cycle, 96, 96);
                CheckRamps(CourseSection.Moguls, cycle, 80, 80);

                double w0 = CourseMap.SectionStart(CourseSection.Town, cycle);
                double g0 = CourseMap.SectionStart(CourseSection.Glacier, cycle);
                for (double z = w0; z < g0; z += 1) Assert.AreEqual(0.0, CourseMap.RollerRoom(z), $"town {z}");
                double g1 = CourseMap.SectionEnd(CourseSection.Glacier, cycle);
                Assert.AreEqual(1.0, CourseMap.Presence(CourseSection.Glacier, g0));
                Assert.AreEqual(1.0, CourseMap.Presence(CourseSection.Glacier, g1 - 1e-6));
                Assert.AreEqual(0.0, CourseMap.Presence(CourseSection.Glacier, g1));
            }

            Assert.AreEqual(1.0, CourseMap.Presence(CourseSection.Mountain, 8999));
            Assert.AreEqual(0.0, CourseMap.Presence(CourseSection.Mountain, 9000));
            Assert.AreEqual(0.0, CourseMap.Presence(CourseSection.Glacier, 8999));
        }

        private static void CheckRamps(CourseSection section, int cycle, double entry, double exit)
        {
            double start = CourseMap.SectionStart(section, cycle);
            double end = CourseMap.SectionEnd(section, cycle);
            Assert.AreEqual(0.0, CourseMap.Presence(section, start - 1), $"{section} before");
            Assert.AreEqual(0.0, CourseMap.Presence(section, start), $"{section} at its start");
            Assert.AreEqual(0.5, CourseMap.Presence(section, start + 0.5 * entry), 1e-12, $"{section} half way in");
            Assert.AreEqual(1.0, CourseMap.Presence(section, start + entry), 1e-12, $"{section} in");
            Assert.AreEqual(1.0, CourseMap.Presence(section, 0.5 * (start + end)), $"{section} middle");
            Assert.AreEqual(0.5, CourseMap.Presence(section, end - 0.5 * exit), 1e-12, $"{section} half way out");
            Assert.Less(CourseMap.Presence(section, end - 1e-6), 1e-6, $"{section} at its end");
            Assert.AreEqual(0.0, CourseMap.Presence(section, end), $"{section} after");

            for (double v = 0; v < entry; v += 1)
            {
                Assert.LessOrEqual(CourseMap.Presence(section, start + v), CourseMap.Presence(section, start + v + 1) + 1e-15);
            }
            for (double v = end - exit; v < end - 1; v += 1)
            {
                Assert.GreaterOrEqual(CourseMap.Presence(section, v) + 1e-15, CourseMap.Presence(section, v + 1));
            }
        }

        [Test]
        public void Title_NamesEachSection()
        {
            Assert.AreEqual(PropLayout.GlacierWord, CourseMap.Title(CourseSection.Glacier));
            Assert.AreEqual("THE COULOIR", CourseMap.Title(CourseSection.Couloir));
            Assert.AreEqual("TREE LINE", CourseMap.Title(CourseSection.TreeLine));
            Assert.AreEqual("MOGULS", CourseMap.Title(CourseSection.Moguls));
            Assert.AreEqual("ALPINE LODGE", CourseMap.Title(CourseSection.Lodge));
            Assert.AreEqual("LIGHT SHOW", CourseMap.Title(CourseSection.LightShow));
            Assert.AreEqual("THE RESORT", CourseMap.Title(CourseSection.Resort));
            Assert.AreEqual("ICE RIVER", CourseMap.Title(CourseSection.IceRiver));
            Assert.AreEqual("", CourseMap.Title(CourseSection.Mountain));

            var titles = new HashSet<string>();
            foreach (CourseSection section in HighCountry)
            {
                string title = CourseMap.Title(section);
                Assert.That(title.Length, Is.InRange(1, 14), $"{section}: fits a sign");
                Assert.AreEqual(title.ToUpperInvariant(), title, $"{section}: in capitals, as signs are");
                Assert.IsTrue(titles.Add(title), $"{section}: its own title");
            }
        }

        // ---- Grade and drop ------------------------------------------------------------

        [Test]
        public void Grade_FollowsTheDecisions()
        {
            Assert.AreEqual(0.15, CourseMap.Grade(-50));
            Assert.AreEqual(0.15, CourseMap.Grade(0));
            Assert.AreEqual(0.15, CourseMap.Grade(600), "the bunny slope keeps today's grade");
            Assert.AreEqual(0.19, CourseMap.Grade(1050), 1e-12, "half way up the ease");
            Assert.AreEqual(0.23, CourseMap.Grade(1500), 1e-12, "the main grade from 1500 m");
            Assert.AreEqual(0.23, CourseMap.Grade(5000));
            foreach (int cycle in new[] { 0, 5 })
            {
                double c = CourseMap.CycleStart(cycle);
                Assert.AreEqual(0.20, CourseMap.Grade(c + CourseMap.TownOffset + 600), 1e-12, "town");
                Assert.AreEqual(0.23, CourseMap.Grade(c + CourseMap.GlacierOffset + 500), "glacier");
                Assert.AreEqual(0.16, CourseMap.Grade(c + CourseMap.LightShowOffset + 100), 1e-12, "the light show from the end of its entry");
                Assert.AreEqual(0.16, CourseMap.Grade(c + CourseMap.LightShowOffset + 924), 1e-12, "the light show to its exit");
                Assert.AreEqual(0.22, CourseMap.Grade(c + CourseMap.BouldersOffset + 500), 1e-12, "boulder field");
                Assert.AreEqual(0.20, CourseMap.Grade(c + CourseMap.IceRiverOffset + 120), 1e-12, "the ice river from the end of its entry");
                Assert.AreEqual(0.20, CourseMap.Grade(c + CourseMap.IceRiverOffset + 2184), 1e-12, "the ice river to its exit");
                Assert.AreEqual(0.04, CourseMap.Grade(c + CourseMap.LakeOffset + 120), 1e-12, "the frozen lake from the end of its entry");
                Assert.AreEqual(0.04, CourseMap.Grade(c + CourseMap.LakeOffset + 1160), 1e-12, "the frozen lake to its exit");
                Assert.AreEqual(0.42, CourseMap.Grade(c + CourseMap.CouloirOffset + 600), 1e-12, "couloir floor");
                Assert.AreEqual(0.23, CourseMap.Grade(c + CourseMap.TreeLineOffset + 700), 1e-12, "tree line");
                Assert.AreEqual(0.45, CourseMap.Grade(c + CourseMap.CliffsOffset + 600), 1e-12, "cliffs");
                Assert.AreEqual(0.20, CourseMap.Grade(c + CourseMap.TrickParkOffset + 400), 1e-12, "trick park");
                Assert.AreEqual(0.08, CourseMap.Grade(c + CourseMap.LodgeOffset + 100), 1e-12, "the lodge from the end of its entry");
                Assert.AreEqual(0.08, CourseMap.Grade(c + CourseMap.LodgeOffset + 619), 1e-12, "the lodge to its exit");
                Assert.AreEqual(0.15, CourseMap.Grade(c + CourseMap.ResortOffset + 96), 1e-12, "the resort from the end of its entry");
                Assert.AreEqual(0.15, CourseMap.Grade(c + CourseMap.ResortOffset + 672), 1e-12, "the resort to its exit");
                Assert.AreEqual(0.20, CourseMap.Grade(c + CourseMap.MogulsOffset + 600), 1e-12, "moguls");
            }

            double lowest = double.MaxValue, highest = double.MinValue;
            for (double z = -1000; z < 42000; z += 0.5)
            {
                double g = CourseMap.Grade(z);
                lowest = Math.Min(lowest, g);
                highest = Math.Max(highest, g);
            }
            Assert.AreEqual(0.04, lowest, 1e-12, "never gentler than the frozen lake, which still starts a stopped rider");
            Assert.That(highest, Is.InRange(0.45, 0.47), "the couloir's entry is the steepest base slope (0.458)");
            for (double z = -1000; z < CourseMap.SectionStart(CourseSection.TrickPark, 0); z += 0.5)
            {
                if (CourseMap.SectionAt(z) == CourseSection.Lake) continue;
                Assert.GreaterOrEqual(CourseMap.Grade(z), 0.15 - 1e-12, $"and but for the lake never gentler than the bunny slope down to the first trick park ({z})");
            }
        }

        [Test]
        public void Drop_IsTheIntegralOfGrade()
        {
            const double from = -500;
            const double step = 0.25;
            double sum = 0;
            double worst = 0;
            for (double z = from; z < 42000; z += step)
            {
                sum += step / 6 * (CourseMap.Grade(z) + 4 * CourseMap.Grade(z + 0.5 * step) + CourseMap.Grade(z + step));
                worst = Math.Max(worst, Math.Abs(sum - (CourseMap.Drop(z + step) - CourseMap.Drop(from))));
            }
            Assert.Less(worst, 1e-6, "Drop is the exact integral of Grade");
        }

        [Test]
        public void Drop_HitsItsMarks()
        {
            Assert.AreEqual(0.0, CourseMap.Drop(0));
            Assert.AreEqual(-75.0, CourseMap.Drop(-500), 1e-12);
            Assert.AreEqual(90.0, CourseMap.Drop(600), 1e-9);
            Assert.AreEqual(261.0, CourseMap.Drop(1500), 1e-9);
            Assert.AreEqual(1986.0, CourseMap.Drop(9000), 1e-9);
            Assert.AreEqual(5492.17, CourseMap.Drop(24736), 1e-6);
            for (int cycle = 0; cycle < 50; cycle++)
            {
                double fall = CourseMap.Drop(CourseMap.CycleStart(cycle + 1)) - CourseMap.Drop(CourseMap.CycleStart(cycle));
                Assert.AreEqual(3506.17, fall, 1e-6, $"cycle {cycle} drops the same as every other");
            }
        }

        [Test]
        public void Drop_IsContinuous_AndAlwaysFalls()
        {
            var lines = new List<double> { 0, 600, 1500, 9000 };
            for (int cycle = 0; cycle < 4; cycle++)
            {
                double c = CourseMap.CycleStart(cycle);
                var ramps = new (double start, double end, double entry, double exit)[]
                {
                    (0, 1200, 150, 100), (1200, 2640, 0, 0), (2640, 3664, 100, 100), (3664, 4664, 80, 80),
                    (4664, 6968, 120, 120), (6968, 8248, 120, 120), (8248, 9648, 200, 160), (9648, 11048, 120, 100),
                    (11048, 12248, 160, 160), (12248, 13048, 100, 80), (13048, 13768, 100, 100), (13768, 14536, 96, 96),
                    (14536, 15736, 80, 80)
                };
                foreach (var (start, end, entry, exit) in ramps)
                {
                    lines.AddRange(new[] { c + start, c + start + entry, c + end - exit });
                }
            }

            foreach (double z in lines)
            {
                Assert.Less(Math.Abs(CourseMap.Drop(z + 1e-7) - CourseMap.Drop(z - 1e-7)), 1e-6, $"no step in the snow at {z}");
                Assert.Less(Math.Abs(CourseMap.Grade(z + 1e-7) - CourseMap.Grade(z - 1e-7)), 1e-5, $"no kink in the slope at {z}");
            }

            for (double z = -100; z < 42000; z += 0.5)
            {
                Assert.Greater(CourseMap.Drop(z + 0.5), CourseMap.Drop(z), $"the slope falls at {z}");
            }
        }

        [Test]
        public void MountainGrade_StaysOnTheMainGradeInTheHighCountry()
        {
            for (double z = -200; z < 9000; z += 7)
            {
                Assert.AreEqual(CourseMap.Grade(z), CourseMap.MountainGrade(z), $"at {z}");
            }
            for (double z = 9000; z < 42000; z += 7)
            {
                Assert.AreEqual(0.23, CourseMap.MountainGrade(z), $"at {z}");
            }
        }

        // ---- Shapes ------------------------------------------------------------------

        [Test]
        public void SectionHeight_IsEachSectionsOwn_AndZeroOffThem()
        {
            foreach (int seed in Seeds)
            {
                for (double x = -1000; x < 1000; x += 53)
                {
                    for (double z = -100; z < 42000; z += 17)
                    {
                        double h = CourseMap.SectionHeight(seed, x, z);
                        CourseSpan span = CourseMap.SpanAt(z);
                        double v = z - span.Start;
                        switch (CourseMap.SectionAt(z))
                        {
                            case CourseSection.Couloir:
                                Assert.AreEqual(CourseMap.CouloirWall(seed, x, z), h, $"wall at ({x}, {z})");
                                Assert.AreEqual(0.0, CourseMap.MogulHeight(seed, x, z));
                                break;
                            case CourseSection.Moguls:
                                Assert.AreEqual(CourseMap.MogulHeight(seed, x, z), h, $"moguls at ({x}, {z})");
                                Assert.AreEqual(0.0, CourseMap.CouloirWall(seed, x, z));
                                break;
                            case CourseSection.Boulders:
                                Assert.AreEqual(CourseMap.BoulderHeight(seed, span.Cycle, x, v), h, 1e-9, $"boulder field at ({x}, {z})");
                                break;
                            case CourseSection.IceRiver:
                                Assert.AreEqual(IceRiverLayout.BedOffset(seed, span.Cycle, x, v), h, 1e-9, $"ice river at ({x}, {z})");
                                break;
                            case CourseSection.Lake:
                                Assert.AreEqual(CourseMap.LakePointHeight(x, v), h, $"lake at ({x}, {z})");
                                break;
                            case CourseSection.Cliffs:
                                Assert.AreEqual(CourseMap.CliffTerraceHeight(seed, span.Cycle, x, v), h, 1e-9, $"cliffs at ({x}, {z})");
                                break;
                            case CourseSection.TrickPark:
                                Assert.AreEqual(CourseMap.LodgeValley(x, z) + CourseMap.ParkBowlHeight(seed, span.Cycle, x, v), h, 1e-9, $"park at ({x}, {z})");
                                break;
                            case CourseSection.LightShow:
                                Assert.AreEqual(CourseMap.LightShowHeight(seed, span.Cycle, x, v), h, 1e-9, $"light show at ({x}, {z})");
                                break;
                            case CourseSection.Resort:
                                Assert.AreEqual(CourseMap.ResortHeight(seed, span.Cycle, x, v), h, 1e-9, $"resort at ({x}, {z})");
                                break;
                            case CourseSection.Lodge:
                                Assert.AreEqual(CourseMap.LodgeValley(x, z) + CourseMap.LodgeFloorHeight(seed, span.Cycle, x, v), h, 1e-9, $"lodge at ({x}, {z})");
                                break;
                            default:
                                Assert.AreEqual(0.0, h, $"nothing at ({x}, {z})");
                                break;
                        }
                    }
                }
            }
        }

        [Test]
        public void RollerRoom_ClearsTheSectionsWithTheirOwnGround()
        {
            for (double z = -100; z <= 8900; z += 10) Assert.AreEqual(1.0, CourseMap.RollerRoom(z), $"mountain {z}");
            for (int cycle = 0; cycle < 3; cycle++)
            {
                double w1 = CourseMap.SectionEnd(CourseSection.Town, cycle);
                double s0 = CourseMap.SectionStart(CourseSection.LightShow, cycle);
                double t0 = CourseMap.SectionStart(CourseSection.TreeLine, cycle);
                double t1 = CourseMap.SectionEnd(CourseSection.TreeLine, cycle);
                double next = CourseMap.CycleStart(cycle + 1);
                for (double z = CourseMap.CycleStart(cycle); z < w1; z += 1) Assert.AreEqual(0.0, CourseMap.RollerRoom(z), $"town {z}");
                for (double z = w1 + 100; z <= s0 - 100; z += 1) Assert.AreEqual(1.0, CourseMap.RollerRoom(z), $"glacier {z}");
                for (double z = s0; z < t0; z += 1) Assert.AreEqual(0.0, CourseMap.RollerRoom(z), $"light show to couloir {z}");
                for (double z = t0 + 100; z <= t1 - 100; z += 1) Assert.AreEqual(1.0, CourseMap.RollerRoom(z), $"tree line {z}");
                for (double z = t1; z < next; z += 1) Assert.AreEqual(0.0, CourseMap.RollerRoom(z), $"cliffs to moguls {z}");
            }

            for (double z = 8800; z < 42000; z += 0.05)
            {
                Assert.Less(Math.Abs(CourseMap.RollerRoom(z + 0.05) - CourseMap.RollerRoom(z)), 0.002, $"no step at {z}");
            }
        }

        // ---- Couloir ------------------------------------------------------------------

        // Every gully across [-3000, 3000) at z, by index
        private static SortedDictionary<int, CouloirGully> Gullies(int seed, double z)
        {
            var found = new SortedDictionary<int, CouloirGully>();
            for (double x = -3000; x < 3000; x += 2)
            {
                Assert.IsTrue(CourseMap.TryGetGully(seed, x, z, out CouloirGully g), $"every x is in a gully ({x}, {z})");
                found[g.Index] = g;
            }
            return found;
        }

        [Test]
        public void Couloir_GulliesAreSpacedAndSized()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 4; cycle++)
                {
                    foreach (double v in new[] { 300.0, 600.0, 900.0, 1200.0 })
                    {
                        double z = CourseMap.SectionStart(CourseSection.Couloir, cycle) + v;
                        var gullies = new List<CouloirGully>(Gullies(seed, z).Values);
                        Assert.Greater(gullies.Count, 35);
                        for (int i = 0; i < gullies.Count; i++)
                        {
                            CouloirGully g = gullies[i];
                            Assert.That(g.FloorRightX - g.FloorLeftX, Is.InRange(30.0, 40.0), "floors are 30-40 m wide");
                            Assert.That(g.LeftRidgeHeight, Is.InRange(35.0, 90.0), "ridges stand 35-90 m");
                            Assert.That(g.RightRidgeHeight, Is.InRange(35.0, 90.0), "ridges stand 35-90 m");
                            Assert.Less(g.LeftRidgeX, g.FloorLeftX);
                            Assert.Less(g.FloorLeftX, g.CentreX);
                            Assert.Less(g.CentreX, g.FloorRightX);
                            Assert.Less(g.FloorRightX, g.RightRidgeX);
                            if (i > 0)
                            {
                                CouloirGully left = gullies[i - 1];
                                Assert.AreEqual(g.Index - 1, left.Index, "neighbours are numbered in order");
                                Assert.That(g.CentreX - left.CentreX, Is.InRange(120.0, 160.0), "a gully every 120-160 m");
                                Assert.AreEqual(left.RightRidgeX, g.LeftRidgeX, 1e-9, "they share the ridge between them");
                                Assert.AreEqual(left.RightRidgeHeight, g.LeftRidgeHeight, 1e-9);
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void Couloir_WallsRiseFromTheFloorToTheRidge()
        {
            foreach (int seed in Seeds)
            {
                double z = CourseMap.SectionStart(CourseSection.Couloir, 1) + 640;
                foreach (CouloirGully g in Gullies(seed, z).Values)
                {
                    if (g.CentreX < -1000 || g.CentreX > 1000) continue;
                    for (double x = g.FloorLeftX + 0.01; x < g.FloorRightX; x += 0.5)
                    {
                        Assert.AreEqual(0.0, CourseMap.CouloirWall(seed, x, z), $"flat floor at {x}");
                        Assert.IsTrue(CourseMap.TryGetGully(seed, x, z, out CouloirGully on) && on.OnFloor && on.Index == g.Index);
                    }

                    double last = 0;
                    for (double x = g.FloorRightX; x < g.RightRidgeX; x += 0.5)
                    {
                        double h = CourseMap.CouloirWall(seed, x, z);
                        Assert.GreaterOrEqual(h, last - 1e-12, $"the wall only rises toward the ridge ({x})");
                        last = h;
                    }
                    Assert.Less(last, g.RightRidgeHeight - CourseMap.CouloirFinMin, "the ridge's fin of rock stands on top of the snow");
                }
            }
        }

        [Test]
        public void Couloir_FloorsAndLedgesAreSnow_TheStepsBetweenThemAreRock()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    double z = CourseMap.SectionStart(CourseSection.Couloir, cycle) + 500;
                    foreach (CouloirGully g in Gullies(seed, z).Values)
                    {
                        if (g.CentreX < -1500 || g.CentreX > 1500) continue;
                        double ledges = 0;
                        for (double x = g.FloorRightX; x < g.RightRidgeX - 0.25; x += 0.25)
                        {
                            double rock = CourseMap.CouloirRock(seed, x, z);
                            if (x < g.RockRightX) Assert.AreEqual(0.0, rock, $"the bank below the rock is snow ({x}, {z})");
                            if (rock >= 0.5) continue;

                            double slope = Math.Abs(CourseMap.CouloirWall(seed, x + 0.25, z) - CourseMap.CouloirWall(seed, x, z)) / 0.25;
                            Assert.Less(slope, 1.0, $"snow is under 45 degrees ({x}, {z}): carvable");
                            if (x > g.RockRightX)
                            {
                                Assert.GreaterOrEqual(slope, 0.4, $"a ledge tilts toward the gully ({x}, {z})");
                                ledges += 0.25;
                            }
                        }

                        Assert.Greater(ledges, 12.0, "ledges of snow over the first face");
                        Assert.AreEqual(1.0, CourseMap.CouloirRock(seed, g.RightRidgeX, z), "the ridge's crest is rock");
                        Assert.AreEqual(0.0, CourseMap.CouloirRock(seed, g.CentreX, z), "the floor is snow");
                    }
                }
            }
        }

        [Test]
        public void Couloir_FloorsAndSnowNeverClimb()
        {
            // The floors (with the grade) fall all the way down the couloir, the funnel and the exit included
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
                    for (double v = 0.5; v < CourseMap.CouloirLength; v += 2)
                    {
                        double z = start + v;
                        double fall = CourseMap.Drop(z + 0.5) - CourseMap.Drop(z - 0.5);
                        for (double x = -600; x < 600; x += 3)
                        {
                            if (CourseMap.CouloirWall(seed, x, z - 0.5) > 0 || CourseMap.CouloirWall(seed, x, z + 0.5) > 0) continue;
                            double climb = CourseMap.CouloirWall(seed, x, z + 0.5) - CourseMap.CouloirWall(seed, x, z - 0.5) - fall;
                            Assert.Less(climb, -0.05, $"seed {seed}: the snow climbs at ({x}, {z})");
                        }
                    }
                }
            }
        }

        [Test]
        public void Couloir_WallsRiseOverTheEntry_AndFallAwayAtTheExit()
        {
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Couloir, 0);
                double end = CourseMap.SectionEnd(CourseSection.Couloir, 0);
                double Highest(double z)
                {
                    double best = 0;
                    for (double x = -400; x < 400; x += 1) best = Math.Max(best, CourseMap.CouloirWall(seed, x, z));
                    return best;
                }

                Assert.AreEqual(0.0, Highest(start), "no walls where the couloir starts");
                Assert.AreEqual(0.0, Highest(start - 1), "nor before it");
                Assert.That(Highest(start + 100), Is.InRange(15.0, 60.0), "the first face and its ledge half way down the funnel");
                Assert.That(Highest(start + 300), Is.InRange(30.0, 75.0), "every ledge after the entry");
                Assert.That(Highest(end - 60), Is.InRange(12.0, 60.0), "the first face still at its full height as it draws back");
                Assert.Less(Highest(end - 1), 0.1, "the walls are gone where the tree line starts");
                Assert.AreEqual(0.0, Highest(end));
            }
        }

        [Test]
        public void NearestFloorX_IsOnAFloor()
        {
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Couloir, 0);
                for (double v = 210; v < CourseMap.CouloirLength - CourseMap.CouloirExit - 10; v += 41)
                {
                    double z = start + v;
                    for (double x = -700; x < 700; x += 1.7)
                    {
                        double floor = CourseMap.NearestFloorX(seed, x, z, 3);
                        Assert.IsTrue(CourseMap.TryGetGully(seed, floor, z, out CouloirGully g));
                        Assert.IsTrue(g.OnFloor, $"({x}, {z}) goes to the floor");
                        Assert.GreaterOrEqual(floor, g.FloorLeftX + 3 - 1e-9);
                        Assert.LessOrEqual(floor, g.FloorRightX - 3 + 1e-9);
                        Assert.LessOrEqual(Math.Abs(floor - x), 66.5, "the floor below, not a far one");
                        CourseMap.TryGetGully(seed, x, z, out CouloirGully here);
                        Assert.AreEqual(here.Index, g.Index, "the gully whose wall it is on");
                        if (here.OnFloor && x >= here.FloorLeftX + 3 && x <= here.FloorRightX - 3) Assert.AreEqual(x, floor, "already on the floor");
                    }
                }

                Assert.AreEqual(123.0, CourseMap.NearestFloorX(seed, 123, 5000, 3), "outside the couloir");
                Assert.AreEqual(123.0, CourseMap.NearestFloorX(seed, 123, CourseMap.SectionStart(CourseSection.TreeLine, 0) + 10, 3));
            }
        }

        [Test]
        public void GullyCentreX_FollowsTheGully()
        {
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Couloir, 2);
                for (double v = 0; v < CourseMap.CouloirLength; v += 50)
                {
                    double z = start + v;
                    for (double x = -500; x < 500; x += 23)
                    {
                        CourseMap.TryGetGully(seed, x, z, out CouloirGully g);
                        Assert.AreEqual(g.CentreX, CourseMap.GullyCentreX(seed, g.Cycle, g.Index, z), 1e-9);
                        double ahead = CourseMap.GullyCentreX(seed, g.Cycle, g.Index, z + 10);
                        Assert.LessOrEqual(Math.Abs(ahead - g.CentreX), 10 * 2 * Math.PI * CourseMap.CouloirSway / CourseMap.CouloirSwayWavelength + 1e-9,
                            "no bend is steeper than the swing's own");
                    }
                }
            }
        }

        // ---- Moguls -------------------------------------------------------------------

        [Test]
        public void Moguls_CrestsAndTroughsSitOnVertices()
        {
            // A 64 m x 48 m window of 4 m vertices holds 4 x 4 lattice cells: 16 crests and 32 troughs, at full height
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 6; cycle++)
                {
                    double z0 = CourseMap.SectionStart(CourseSection.Moguls, cycle) + 400;
                    int crests = 0, troughs = 0;
                    for (int i = 0; i < 16; i++)
                    {
                        for (int j = 0; j < 12; j++)
                        {
                            double shade = CourseMap.MogulShade(seed, -128 + 4 * i, z0 + 4 * j);
                            if (Math.Abs(shade - 1) < 1e-9) crests++;
                            if (Math.Abs(shade) < 1e-9) troughs++;
                        }
                    }
                    Assert.AreEqual(16, crests, $"seed {seed} cycle {cycle}: crests on vertices");
                    Assert.AreEqual(32, troughs, $"seed {seed} cycle {cycle}: troughs on vertices");
                }
            }
        }

        [Test]
        public void Moguls_StandTheirHeight_AroundThePlainSlope()
        {
            foreach (int seed in Seeds)
            {
                double z0 = CourseMap.SectionStart(CourseSection.Moguls, 1) + 200;
                double sum = 0;
                int count = 0;
                double lowest = double.MaxValue, highest = double.MinValue;
                for (double x = -240; x < 240; x += 1)
                {
                    for (double z = z0; z < z0 + 480; z += 1)
                    {
                        double h = CourseMap.MogulHeight(seed, x, z);
                        sum += h;
                        count++;
                        lowest = Math.Min(lowest, h);
                        highest = Math.Max(highest, h);
                    }
                }
                Assert.Less(Math.Abs(sum / count), 0.02, "the field neither lifts nor sinks the slope");
                Assert.That(highest - lowest, Is.InRange(1.2, 1.6), "trough to crest");
                Assert.That(-lowest, Is.InRange(1.2 * 5.0 / 27.0 - 1e-9, 1.6 * 5.0 / 27.0 + 1e-9), "the troughs' depth");
            }
        }

        [Test]
        public void Moguls_ClimbAndFall_AsDrawn()
        {
            // The 4 m triangles the terrain draws (and collides with): with the field's grade some uphill
            // faces climb, so the board slows on them, and nothing is steeper than the slope tests allow
            foreach (int seed in Seeds)
            {
                double z0 = CourseMap.SectionStart(CourseSection.Moguls, 0) + 200;
                int faces = 0, climbing = 0;
                double steepest = 0, biggestClimb = double.MinValue;
                for (int i = -40; i < 40; i++)
                {
                    for (int j = 0; j < 180; j++)
                    {
                        double x = 4 * i, z = z0 + 4 * j;
                        double h00 = Height(seed, x, z), h10 = Height(seed, x + 4, z);
                        double h01 = Height(seed, x, z + 4), h11 = Height(seed, x + 4, z + 4);

                        // TerrainSurface.PlanarHeight's two triangles: (0,0),(1,1),(1,0) and (0,0),(0,1),(1,1)
                        foreach (var (gx, gz) in new[] { ((h10 - h00) / 4, (h11 - h10) / 4), ((h11 - h01) / 4, (h01 - h00) / 4) })
                        {
                            faces++;
                            if (gz > 0) climbing++;
                            biggestClimb = Math.Max(biggestClimb, gz);
                            steepest = Math.Max(steepest, Math.Sqrt(gx * gx + gz * gz));
                        }
                    }
                }

                Assert.Greater(climbing, faces * 0.05, $"seed {seed}: uphill faces climb ({climbing} of {faces})");
                Assert.Greater(biggestClimb, 0.08, $"seed {seed}: the steepest climb");
                Assert.Less(biggestClimb, 0.15, $"seed {seed}: no wall to ride into");
                Assert.Less(steepest, 0.65, $"seed {seed}: under the 0.75 limit");
            }
        }

        private static double Height(int seed, double x, double z) => CourseMap.SectionHeight(seed, x, z) - CourseMap.Drop(z);

        [Test]
        public void Moguls_FadeInAndOut()
        {
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Moguls, 0);
                double end = CourseMap.SectionEnd(CourseSection.Moguls, 0);
                double Biggest(double z)
                {
                    double best = 0;
                    for (double x = -100; x < 100; x += 0.5) best = Math.Max(best, Math.Abs(CourseMap.MogulHeight(seed, x, z)));
                    return best;
                }

                Assert.AreEqual(0.0, Biggest(start));
                Assert.LessOrEqual(Biggest(start + 40), 0.5 * 1.6 * (1 - 5.0 / 27.0) + 1e-9, "half size half way in");
                Assert.Less(Biggest(end - 1e-3), 1e-6);
                Assert.AreEqual(0.0, Biggest(end));
            }
        }

        // ---- Tree line ------------------------------------------------------------------

        private static List<CourseMapTreeKey> Keys(List<TreeLineTree> trees)
        {
            var keys = new List<CourseMapTreeKey>();
            foreach (TreeLineTree t in trees) keys.Add(new CourseMapTreeKey(t));
            keys.Sort();
            return keys;
        }

        [Test]
        public void TreeLine_TreesAreFixed_AndTileThePlane()
        {
            foreach (int seed in Seeds)
            {
                double z0 = CourseMap.SectionStart(CourseSection.TreeLine, 1) - 100;
                var whole = new List<TreeLineTree>();
                var again = new List<TreeLineTree>();
                int n = CourseMap.TreesInRect(seed, -300, z0, 300, z0 + 700, whole);
                CourseMap.TreesInRect(seed, -300, z0, 300, z0 + 700, again);
                Assert.AreEqual(n, whole.Count);
                Assert.Greater(n, 1000);
                for (int i = 0; i < n; i++)
                {
                    Assert.AreEqual(whole[i].X, again[i].X);
                    Assert.AreEqual(whole[i].Z, again[i].Z);
                    Assert.AreEqual(whole[i].Height, again[i].Height);
                }

                var parts = new List<TreeLineTree>();
                double[] xs = { -300, -77.3, 0, 151.9, 300 };
                double[] zs = { z0, z0 + 213.7, z0 + 456.1, z0 + 700 };
                for (int a = 0; a + 1 < xs.Length; a++)
                {
                    for (int b = 0; b + 1 < zs.Length; b++)
                    {
                        CourseMap.TreesInRect(seed, xs[a], zs[b], xs[a + 1], zs[b + 1], parts);
                    }
                }
                CollectionAssert.AreEqual(Keys(whole), Keys(parts), "each tree in exactly one of the rectangles");
            }
        }

        [Test]
        public void TreeLine_TreesKeepToTheirPlan()
        {
            var trees = new List<TreeLineTree>();
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.TreeLine, cycle);
                    trees.Clear();
                    CourseMap.TreesInRect(seed, -400, start - 50, 400, start + CourseMap.TreeLineLength + 50, trees);
                    foreach (TreeLineTree t in trees)
                    {
                        double v = t.Z - start;
                        Assert.That(v, Is.InRange(0.0, CourseMap.TreeLineLength), "only in the tree line");
                        for (int k = 1; k < 7; k++) Assert.GreaterOrEqual(Math.Abs(v - 200 * k), 8.0, "the clearings stay open");

                        Assert.IsTrue(CourseMap.TryGetLane(seed, t.X, t.Z, out TreeLineLane lane));
                        Assert.That(t.Variant, Is.InRange(0, 7));
                        Assert.That(t.Yaw, Is.InRange(0.0, 360.0));
                        switch (t.Role)
                        {
                            case TreeLineRole.Edge:
                                Assert.That(t.Height, Is.InRange(22.0, 28.0));
                                Assert.That(t.Lean, Is.InRange(0.0, 16.0));
                                Assert.AreEqual(TreeLineLaneKind.Tunnel, lane.Kind, "edge trees line tunnels");
                                Assert.Greater((lane.CentreX - t.X) * t.LeanSide, 0, "edge trees lean over their corridor");
                                double top = t.X + t.LeanSide * t.Height * Math.Sin(t.Lean * Math.PI / 180);
                                Assert.Less(Math.Abs(top - lane.CentreX), 1.75, "the tops nearly meet over the corridor");
                                Assert.AreEqual(1.0f, t.Keep);
                                break;
                            case TreeLineRole.Backing:
                                Assert.That(t.Height, Is.InRange(20.0, 28.0));
                                Assert.AreEqual(0.0, t.Lean);
                                Assert.AreEqual(TreeLineLaneKind.Tunnel, lane.Kind);
                                break;
                            case TreeLineRole.Filler:
                                Assert.That(t.Height, Is.InRange(18.0, 28.0));
                                Assert.AreEqual(TreeLineLaneKind.Tunnel, lane.Kind);
                                break;
                            case TreeLineRole.Glade:
                                Assert.That(t.Height, Is.InRange(18.0, 26.0));
                                Assert.AreEqual(TreeLineLaneKind.Glade, lane.Kind);
                                break;
                        }

                        if (lane.Kind == TreeLineLaneKind.Tunnel)
                        {
                            Assert.GreaterOrEqual(Math.Abs(t.X - lane.CentreX), lane.HalfWidth + 1.0, "no trunk in a tunnel's corridor");
                            Assert.That(2 * lane.HalfWidth, Is.InRange(8.0, 12.0), "corridors 8-12 m wide");
                        }
                    }
                }
            }
        }

        [Test]
        public void TreeLine_EveryClearLineRunsOpen()
        {
            // From any point of a segment, the clear line TryGetLane gives runs down to the segment's end with no
            // trunk within 2 m: the forest is lanes, never a wall across the fall line
            var near = new List<TreeLineTree>();
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.TreeLine, 0);
                for (int segment = 0; segment < 7; segment++)
                {
                    double top = start + 200 * segment + 10;
                    double bottom = start + 200 * (segment + 1) - 10;
                    for (double x = -300; x < 300; x += 7.1)
                    {
                        Assert.IsTrue(CourseMap.TryGetLane(seed, x, top, out TreeLineLane lane));
                        double offset = lane.ClearX - lane.CentreX;
                        Assert.LessOrEqual(Math.Abs(lane.ClearX - x), 24.5, "a clear line within half a module");
                        for (double z = top; z < bottom; z += 2)
                        {
                            CourseMap.TryGetLane(seed, lane.CentreX, z, out TreeLineLane here);
                            double clearX = here.CentreX + offset;
                            double gap = CourseMap.NearestTree(seed, clearX, z, 3, near);
                            Assert.GreaterOrEqual(gap, 2.0, $"seed {seed}: a trunk on the clear line at ({clearX}, {z})");
                        }
                    }
                }
            }
        }

        [Test]
        public void TreeLine_LanesMixTunnelsAndGlades()
        {
            int tunnels = 0, glades = 0;
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 4; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.TreeLine, cycle);
                    for (int segment = 0; segment < 7; segment++)
                    {
                        double z = start + 200 * segment + 100;
                        for (double x = -2400; x < 2400; x += 48)
                        {
                            CourseMap.TryGetLane(seed, x, z, out TreeLineLane lane);
                            if (lane.Kind == TreeLineLaneKind.Tunnel) tunnels++;
                            if (lane.Kind == TreeLineLaneKind.Glade) glades++;
                        }
                    }
                }
            }
            double share = tunnels / (double)(tunnels + glades);
            Assert.That(share, Is.InRange(0.42, 0.58), "about half the lanes are tunnels");

            Assert.IsTrue(CourseMap.TryGetLane(42, 0, CourseMap.SectionStart(CourseSection.TreeLine, 0) + 200, out TreeLineLane clearing));
            Assert.AreEqual(TreeLineLaneKind.Clearing, clearing.Kind);
            Assert.IsFalse(CourseMap.TryGetLane(42, 0, CourseMap.SectionStart(CourseSection.TreeLine, 0) - 1, out _));
            Assert.AreEqual(7.0, CourseMap.NearestClearX(42, 7, 5000), "outside the tree line");
        }

        [Test]
        public void TreeLine_ChunksStayWithinTheirCount()
        {
            var trees = new List<TreeLineTree>();
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.TreeLine, cycle);
                    for (double z = start + 128; z + 256 <= start + CourseMap.TreeLineLength; z += 256)
                    {
                        for (double x = -640; x < 640; x += 256)
                        {
                            trees.Clear();
                            int n = CourseMap.TreesInRect(seed, x, z, x + 256, z + 256, trees);
                            // A snow tunnel takes the trees of one lane in the chunk
                            var tunnels = new List<SnowTunnel>();
                            SnowTunnelLayout.InRect(seed, new TerrainFeatureSettings(), x, z, x + 256, z + 256, tunnels);
                            Assert.That(n, Is.InRange(tunnels.Count > 0 ? 450 : 600, 1000), $"trees in the chunk at ({x}, {z})");
                        }
                    }
                }

                trees.Clear();
                Assert.AreEqual(0, CourseMap.TreesInRect(seed, -128, 5000, 128, 5256, trees), "none on the mountain");
                Assert.AreEqual(0, CourseMap.TreesInRect(seed, -128, CourseMap.SectionStart(CourseSection.Moguls, 0) + 20, 128,
                    CourseMap.SectionStart(CourseSection.Moguls, 0) + 276, trees), "none in the moguls");
            }
        }

        // ---- Salts -------------------------------------------------------------------

        [Test]
        public void Salts_AreUnique_AndKeepOffTheOthers()
        {
            var ours = new List<int>();
            foreach (FieldInfo field in typeof(CourseMap).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.IsLiteral && field.FieldType == typeof(int) && field.Name.StartsWith("Salt", StringComparison.Ordinal))
                {
                    ours.Add((int)field.GetRawConstantValue());
                }
            }
            Assert.AreEqual(21, ours.Count);

            var others = new List<int>();
            foreach (Type type in new[] { typeof(TerrainFeatures), typeof(RunLayout), typeof(GlacierLayout), typeof(GlacierMesh), typeof(StructureLayout) })
            {
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    if (field.IsLiteral && field.FieldType == typeof(int) && field.Name.StartsWith("Salt", StringComparison.Ordinal))
                    {
                        others.Add((int)field.GetRawConstantValue());
                    }
                }
            }

            foreach (int salt in ours)
            {
                Assert.That(salt, Is.InRange(141, 159).Or.InRange(310, 319), "CourseMap's blocks (the couloir's walls have their own)");
                Assert.AreEqual(1, ours.FindAll(other => other == salt).Count, $"salt {salt} is used more than once");
                Assert.IsFalse(others.Contains(salt), $"salt {salt} is another layout's");
            }
        }

        // Sorts trees by position for set comparisons
        private readonly struct CourseMapTreeKey : IComparable<CourseMapTreeKey>, IEquatable<CourseMapTreeKey>
        {
            private readonly double _x;
            private readonly double _z;

            public CourseMapTreeKey(TreeLineTree t)
            {
                _x = t.X;
                _z = t.Z;
            }

            public int CompareTo(CourseMapTreeKey other)
            {
                int c = _x.CompareTo(other._x);
                return c != 0 ? c : _z.CompareTo(other._z);
            }

            public bool Equals(CourseMapTreeKey other) => _x.Equals(other._x) && _z.Equals(other._z);

            public override bool Equals(object obj) => obj is CourseMapTreeKey other && Equals(other);

            public override int GetHashCode() => _x.GetHashCode() * 31 + _z.GetHashCode();

            public override string ToString() => $"({_x}, {_z})";
        }
    }
}
