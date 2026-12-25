using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When a course section's banner is due (CourseBanner): once per section per cycle for every
    /// section but the glacier, from where the section is a quarter there until
    /// 400 m in (a banner the HUD could not show stays due until then), never on the mountain or
    /// the glacier, never again once a banner further down has been shown; the lines under them
    /// are short.
    /// </summary>
    [TestFixture]
    public class CourseBannerTests
    {
        private const double SweepTo = CourseMap.HighCountryZ + 3 * CourseMap.CycleLength - 20;

        private static readonly CourseSection[] Announced =
        {
            CourseSection.Town, CourseSection.LightShow, CourseSection.Boulders, CourseSection.IceRiver, CourseSection.Lake, CourseSection.Couloir, CourseSection.TreeLine,
            CourseSection.Cliffs, CourseSection.TrickPark, CourseSection.Lodge, CourseSection.Resort, CourseSection.Moguls
        };

        // The first whole metre of a section where it is a quarter there
        private static double FirstDue(CourseSection section, int cycle)
        {
            double start = CourseMap.SectionStart(section, cycle);
            for (double z = Math.Ceiling(start); ; z += 1)
            {
                if (CourseMap.Presence(section, z) >= CourseBanner.AnnounceAt) return z;
            }
        }

        [Test]
        public void ARiderSeesEachSectionsBanner_Once_AQuarterIn()
        {
            int last = -1;
            var shown = new Dictionary<int, double>();
            for (double z = 0; z <= SweepTo; z += 1)
            {
                if (!CourseBanner.TryGetDue(z, last, out CourseSection section, out int key)) continue;

                string at = $"{section} at z {z}";
                Assert.Contains(section, Announced, at);
                Assert.AreEqual(CourseBanner.Key(section, CourseMap.CycleOf(z)), key, at);
                Assert.IsFalse(shown.ContainsKey(key), at + " twice");
                Assert.GreaterOrEqual(CourseMap.Presence(section, z), CourseBanner.AnnounceAt, at);
                shown[key] = z;
                last = key;
            }

            // Three whole cycles, a banner for each of their eleven announced sections, at its first due metre
            Assert.AreEqual(3 * Announced.Length, shown.Count);
            for (int cycle = 0; cycle < 3; cycle++)
            {
                foreach (CourseSection section in Announced)
                {
                    int key = CourseBanner.Key(section, cycle);
                    Assert.IsTrue(shown.ContainsKey(key), $"{section} of cycle {cycle}");
                    Assert.AreEqual(FirstDue(section, cycle), shown[key], $"{section} of cycle {cycle}");
                }
            }

            // About as far in as the ramps put a quarter: 39 m into the lake, 67 into the couloir, 41 into the tree line, 27 into the moguls
            Assert.AreEqual(40, shown[CourseBanner.Key(CourseSection.Lake, 0)] - CourseMap.SectionStart(CourseSection.Lake, 0), 2);
            Assert.AreEqual(67, shown[CourseBanner.Key(CourseSection.Couloir, 0)] - CourseMap.SectionStart(CourseSection.Couloir, 0), 2);
            Assert.AreEqual(41, shown[CourseBanner.Key(CourseSection.TreeLine, 0)] - CourseMap.SectionStart(CourseSection.TreeLine, 0), 2);
            Assert.AreEqual(27, shown[CourseBanner.Key(CourseSection.Moguls, 0)] - CourseMap.SectionStart(CourseSection.Moguls, 0), 2);
        }

        [Test]
        public void ABannerNotShown_StaysDue_Until400mIn()
        {
            int due = 0;
            for (double z = 0; z <= SweepTo; z += 1)
            {
                CourseSpan span = CourseMap.SpanAt(z);
                bool announced = Array.IndexOf(Announced, span.Section) >= 0;
                bool expected = announced
                    && CourseMap.Presence(span.Section, z) >= CourseBanner.AnnounceAt
                    && z - span.Start < CourseBanner.GiveUpAfter;

                Assert.AreEqual(expected, CourseBanner.TryGetDue(z, -1, out CourseSection section, out int key), $"z {z} ({span.Section})");
                Assert.AreEqual(span.Section, section, $"z {z}");
                Assert.AreEqual(announced ? CourseBanner.Key(span.Section, span.Cycle) : -1, key, $"z {z}");
                if (expected) due++;
            }
            Assert.Greater(due, 3 * Announced.Length * 300);
        }

        [Test]
        public void NoBanner_OnTheMountainOrTheGlacier_OrBackUpTheSlope()
        {
            Assert.IsFalse(CourseBanner.TryGetDue(500, -1, out CourseSection section, out int key));
            Assert.AreEqual(CourseSection.Mountain, section);
            Assert.AreEqual(-1, key);
            Assert.IsFalse(CourseBanner.TryGetDue(CourseMap.SectionStart(CourseSection.Glacier, 0) + 300, -1, out section, out key));
            Assert.AreEqual(CourseSection.Glacier, section);
            Assert.AreEqual(-1, key);

            // Keys grow down the course: a rider put back after the next cycle's couloir banner sees no older one again
            int couloirAgain = CourseBanner.Key(CourseSection.Couloir, 1);
            Assert.Less(CourseBanner.Key(CourseSection.Couloir, 0), CourseBanner.Key(CourseSection.TreeLine, 0));
            Assert.Less(CourseBanner.Key(CourseSection.TreeLine, 0), CourseBanner.Key(CourseSection.Moguls, 0));
            Assert.Less(CourseBanner.Key(CourseSection.Moguls, 0), couloirAgain);
            int before = -1;
            for (int cycle = 0; cycle < 12; cycle++)
            {
                for (int order = 0; order < CourseMap.SectionsPerCycle; order++)
                {
                    int next = CourseBanner.Key(CourseMap.SectionInOrder(order), cycle);
                    Assert.Greater(next, before, $"the {CourseMap.SectionInOrder(order)} of cycle {cycle} after the one before it");
                    before = next;
                }
            }
            double moguls = CourseMap.SectionStart(CourseSection.Moguls, 0) + 100;
            Assert.IsTrue(CourseBanner.TryGetDue(moguls, -1, out _, out _));
            Assert.IsFalse(CourseBanner.TryGetDue(moguls, couloirAgain, out _, out _));
        }

        [Test]
        public void Lines_AreShort_AndOnlyForTheAnnouncedSections()
        {
            foreach (CourseSection section in Enum.GetValues(typeof(CourseSection)))
            {
                string line = CourseBanner.Subtitle(section);
                Assert.IsNotNull(line, section.ToString());
                if (Array.IndexOf(Announced, section) >= 0)
                {
                    Assert.That(line.Length, Is.InRange(1, 40), section.ToString());
                    Assert.IsNotEmpty(CourseMap.Title(section), section.ToString());
                }
                else
                {
                    Assert.IsEmpty(line, section.ToString());
                }
            }
            Assert.Greater(CourseBanner.Seconds, 1f);
        }
    }
}
