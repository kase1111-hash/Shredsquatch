using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The moraine (MoraineLayout): a bank all the way across the slope below each glacier, high enough to see and low enough to ride over at any speed,
    /// that never climbs, with the rollers stopped for it and nothing solid in it.
    /// </summary>
    [TestFixture]
    public class MoraineTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 99, 1234 };
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        private static double End(int seed, int band) => GlacierLayout.FieldEnd(seed, band);

        [Test]
        public void ItIsAsHighAsItSays_ItsCrestWanders_AndOutsideItsBandThereIsNone()
        {
            foreach (int seed in Seeds)
            {
                for (int band = 0; band < 2; band++)
                {
                    double end = End(seed, band), low = 9, high = 0, up = double.MaxValue, down = 0;
                    for (double x = -1500; x < 1500; x += 5)
                    {
                        double crest = MoraineLayout.Crest(seed, band, x), rise = MoraineLayout.RiseAt(seed, S, x, crest);
                        Assert.AreEqual(MoraineLayout.Height(seed, band, x), rise, 1e-9);
                        low = Math.Min(low, rise);
                        high = Math.Max(high, rise);
                        up = Math.Min(up, crest - end);
                        down = Math.Max(down, crest - end);
                        foreach (double v in new[] { -200, 0, MoraineLayout.From, MoraineLayout.To, 90, 300 }) Assert.AreEqual(0, MoraineLayout.RiseAt(seed, S, x, end + v), 1e-9, "at " + v + " m below the ice");
                        Assert.AreEqual(0, MoraineLayout.Stoniness(seed, S, x, end + MoraineLayout.To + 1));
                        Assert.That(MoraineLayout.Stoniness(seed, S, x, crest), Is.InRange(0.4, 1.0));
                    }
                    Assert.That(low, Is.InRange(MoraineLayout.Least - 1e-9, 1.3));
                    Assert.That(high, Is.InRange(2.3, MoraineLayout.Most + 1e-9));
                    Assert.Greater(down - up, 5, "it is not a straight line");
                    Assert.GreaterOrEqual(up - MoraineLayout.Above, MoraineLayout.From - 1e-9);
                    Assert.LessOrEqual(down + MoraineLayout.Below, MoraineLayout.To + 1e-9);
                }
            }
        }

        [Test]
        public void TheSlope_NeverClimbs_NorDropsAway()
        {
            foreach (int seed in Seeds)
            {
                for (int band = 0; band < 2; band++)
                {
                    double end = End(seed, band), least = 1, most = 0;
                    for (double x = -800; x < 800; x += 6)
                    {
                        for (double z = Math.Floor((end + MoraineLayout.From) / 4) * 4; z < end + MoraineLayout.To; z += 4)
                        {
                            double fall = (TerrainFeatures.HeightOffset(seed, S, x, z) - TerrainFeatures.HeightOffset(seed, S, x, z + 4) + CourseMap.Drop(z + 4) - CourseMap.Drop(z)) / 4;
                            least = Math.Min(least, fall);
                            most = Math.Max(most, fall);
                        }
                    }
                    TestContext.WriteLine($"seed {seed}, lap {band}: falls by {least:F3} to {most:F3} a metre");
                    Assert.GreaterOrEqual(least, 0.01, "seed " + seed);
                    Assert.LessOrEqual(most, 0.58, "seed " + seed);
                }
            }
        }

        [Test]
        public void TheRollers_StopForIt_AndComeBack()
        {
            foreach (int seed in Seeds)
            {
                double end = End(seed, 0), last = MoraineLayout.RollerRoom(seed, S, end - 60);
                for (double v = MoraineLayout.From; v <= MoraineLayout.To; v++) Assert.AreEqual(0, MoraineLayout.RollerRoom(seed, S, end + v), 1e-9);
                Assert.AreEqual(1, MoraineLayout.RollerRoom(seed, S, end + 120));
                Assert.AreEqual(1, MoraineLayout.RollerRoom(seed, S, end - 40));
                Assert.AreEqual(1, MoraineLayout.RollerRoom(seed, S, 500));
                for (double v = -60; v < 140; v += 0.5)
                {
                    double here = MoraineLayout.RollerRoom(seed, S, end + v);
                    Assert.LessOrEqual(Math.Abs(here - last), 0.5 * 1.5 / MoraineLayout.RollersEase + 1e-9, "no step");
                    last = here;
                }
            }
        }

        [Test]
        public void NothingSolidStandsInIt_AndTheNextSectionsSignsAreClearOfIt()
        {
            foreach (int seed in Seeds)
            {
                double end = End(seed, 0), from = end + MoraineLayout.From, to = end + MoraineLayout.To;
                Assert.IsTrue(MoraineLayout.IsReserved(seed, S, 333, 0.5 * (from + to)));
                Assert.IsTrue(TerrainFeatures.IsReserved(seed, S, -271, 0.5 * (from + to)));
                Assert.IsFalse(MoraineLayout.IsReserved(seed, S, 0, to + 1));

                var crags = new List<Crag>();
                CragLayout.InRect(seed, S, -1200, from - 200, 1200, to + 50, crags);
                foreach (Crag c in crags) Assert.IsTrue(c.Z > to || c.Z + c.Down < from, $"seed {seed}: a crag at ({c.X:F0}, {c.Z:F0})");
                var great = new List<GreatRock>();
                GreatRockLayout.InRect(seed, S, -1200, from - 200, 1200, to + 50, great);
                foreach (GreatRock r in great) Assert.IsTrue(r.Shape.Z > to || r.Shape.Z + r.Shape.Down < from, $"seed {seed}: the {r.Kind}");

                // LIGHT SHOW's boards stand across the slope here (PropLayout)
                double signs = Math.Max(CourseMap.SectionStart(CourseSection.LightShow, 0) - 60, end + 16) - 8;
                Assert.GreaterOrEqual(signs - to, 8, "seed " + seed);
            }
        }

        [Test]
        public void SwitchedOff_ThereIsNone()
        {
            double z = MoraineLayout.Crest(42, 0, 0);
            foreach (TerrainFeatureSettings off in new[] { new TerrainFeatureSettings { Moraine = false }, new TerrainFeatureSettings { Glacier = false }, new TerrainFeatureSettings { Enabled = false }, null })
            {
                Assert.AreEqual(0, MoraineLayout.RiseAt(42, off, 0, z));
                Assert.AreEqual(1, MoraineLayout.RollerRoom(42, off, z));
                Assert.AreEqual(0, MoraineLayout.Stoniness(42, off, 0, z));
                Assert.IsFalse(MoraineLayout.IsReserved(42, off, 0, z));
            }
        }
    }
}
