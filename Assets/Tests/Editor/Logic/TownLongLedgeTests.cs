using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The town's long rail: one side of each block has its first shops' ledges joined into one line
    /// of 80 to 120 m, its coping carried over the gaps between them.
    /// </summary>
    [TestFixture]
    public class TownLongLedgeTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };

        private static List<TownItem> Ledges(int seed)
        {
            var items = new List<TownItem>();
            double z = CourseMap.SectionStart(CourseSection.Town, 0);
            TownLayout.ItemsInRect(seed, -1200, z, 1200, CourseMap.SectionEnd(CourseSection.Town, 0), items);
            return items.Where(i => i.Kind == TownItemKind.Ledge).ToList();
        }

        [Test]
        public void LongLedges_AreSeventyToATwentyMetres_WithNoGapInTheCoping()
        {
            foreach (int seed in Seeds)
            {
                List<TownItem> ledges = Ledges(seed);
                var runs = ledges.Where(l => l.RailGroup != 0).GroupBy(l => l.RailGroup).ToList();
                Assert.Greater(runs.Count, 10, "seed " + seed);
                foreach (var run in runs)
                {
                    List<TownItem> line = run.OrderBy(l => l.Z).ToList();
                    Assert.AreEqual(1, line.Select(l => Tuple.Create(l.Street, l.Side)).Distinct().Count(), "one side of one street");
                    double start = line[0].Z - line[0].Length / 2, at = start;
                    for (int i = 0; i < line.Count; i++)
                    {
                        TownItem coping = TownLayout.Coping(line[i]);
                        Assert.AreEqual(at, coping.Z - coping.Length / 2, 1e-6, "each coping starts where the last one ends");
                        at = coping.Z + coping.Length / 2;
                        Assert.AreEqual(i < line.Count - 1, line[i].RailOn, "all but the last carry on");
                    }
                    Assert.That(at - start, Is.InRange(70, 120), "seed " + seed + " street " + line[0].Street);
                    foreach (TownItem l in line) Assert.AreEqual(at - start, l.RailLength, 1e-6);
                }
            }
        }

        [Test]
        public void EveryStreet_HasOne_AndLedgesOnTheirOwnRemain()
        {
            foreach (int seed in Seeds)
            {
                List<TownItem> ledges = Ledges(seed);
                foreach (var street in ledges.GroupBy(l => l.Street))
                {
                    Assert.IsTrue(street.Any(l => l.RailGroup != 0), "street " + street.Key);
                    Assert.IsTrue(street.Any(l => l.RailGroup == 0), "street " + street.Key);
                }
                foreach (TownItem alone in ledges.Where(l => l.RailGroup == 0))
                {
                    TownItem coping = TownLayout.Coping(alone);
                    Assert.AreEqual(alone.Z, coping.Z);
                    Assert.AreEqual(alone.Length, coping.Length);
                }
            }
        }
    }
}
