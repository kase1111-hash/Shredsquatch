using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the couloir's scree lies (ScreeLayout): at the foot of the walls, on the side it is meant to be, clear of rails, ramps, landings and tunnels,
    /// and the same whoever asks.
    /// </summary>
    [TestFixture]
    public class ScreeLayoutTests
    {
        private static readonly int[] Seeds = { 42, 7, 1234, 1, 99 };
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        private static double Start(int cycle) => CourseMap.SectionStart(CourseSection.Couloir, cycle);

        private static List<ScreeLayout.Fan> Fans(int seed, int cycle)
        {
            var found = new List<ScreeLayout.Fan>();
            ScreeLayout.InRect(seed, S, -900, Start(cycle), 900, Start(cycle) + CourseMap.CouloirLength, found);
            return found;
        }

        [Test]
        public void MostGullies_HaveTheirThree_NowAtOneWallAndNowAtTheOther()
        {
            int fans = 0, gullies = 0;
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    var own = new HashSet<int>();
                    foreach (ScreeLayout.Fan fan in Fans(seed, cycle))
                    {
                        fans++;
                        own.Add(fan.Gully);
                        double v = fan.Z - Start(cycle);
                        Assert.AreEqual(v > 600 && v < 800 ? -1 : 1, fan.Side, "the first and the last at the right wall");
                        Assert.IsTrue(v >= 224 && v <= 431 || v >= 669 && v <= 741 || v >= 1119 && v <= 1241, v + " m down: a tunnel may come out there");

                        // Its middle is where the wall's rock begins, on that side of its gully
                        Assert.IsTrue(CourseMap.TryGetGully(seed, fan.X - fan.Side * 3, fan.Z, out CouloirGully gully));
                        Assert.AreEqual(fan.Gully, gully.Index);
                        Assert.AreEqual(ScreeLayout.FootX(seed, cycle, fan.Gully, fan.Side, v), fan.X, 1e-9);
                        Assert.Greater(CourseMap.CouloirWall(seed, fan.X + fan.Side * 10, fan.Z), 6, "rock behind it");
                        Assert.Less(CourseMap.CouloirWall(seed, fan.X - fan.Side * 5, fan.Z), 1.5, "and the floor before it");
                    }
                    gullies += own.Count;
                }
            }
            TestContext.WriteLine(fans + " fans in " + gullies + " gullies");
            Assert.Greater(fans, 1.8 * gullies, "few are left out");
        }

        [Test]
        public void EveryFan_IsClearOfRampsLandingsRailsAndTunnels()
        {
            foreach (int seed in Seeds)
            {
                foreach (ScreeLayout.Fan fan in Fans(seed, 0))
                {
                    for (double a = -ScreeLayout.HalfLong; a <= ScreeLayout.HalfLong; a += 1.5)
                    {
                        for (double o = 0; o <= ScreeLayout.Out; o += 1.5)
                        {
                            double x = fan.X - fan.Side * o, z = fan.Z + a;
                            string where = $"seed {seed} at ({x:F0}, {z:F0})";
                            Assert.IsFalse(JumpGapLips.IsReserved(seed, S, x, z), where);
                            Assert.IsFalse(RailLineLayout.IsReserved(seed, S, x, z), where);
                            Assert.IsFalse(SnowTunnelThrough.InSlot(seed, x, z), where);
                        }
                    }
                }
            }
        }

        [Test]
        public void TheGravel_IsThickAtItsHeart_ThinAtItsEdge_AndNowhereElse()
        {
            foreach (int seed in Seeds)
            {
                foreach (ScreeLayout.Fan fan in Fans(seed, 0))
                {
                    Assert.AreEqual(1, ScreeLayout.Share(seed, S, fan.X - fan.Side * 1.0, fan.Z), 1e-9);
                    Assert.Less(ScreeLayout.Share(seed, S, fan.X - fan.Side * 8.5, fan.Z), 0.1);
                    Assert.AreEqual(0, ScreeLayout.Share(seed, S, fan.X - fan.Side * 9.1, fan.Z));
                    Assert.AreEqual(0, ScreeLayout.Share(seed, S, fan.X, fan.Z + 9.1));
                    Assert.AreEqual(0, ScreeLayout.Share(seed, S, fan.X, fan.Z - 9.1));
                    double last = ScreeLayout.Share(seed, in fan, fan.X, fan.Z - 9);
                    for (double a = -9; a <= 9; a += 0.25)
                    {
                        double here = ScreeLayout.Share(seed, in fan, ScreeLayout.FootX(seed, 0, fan.Gully, fan.Side, fan.Z + a - Start(0)) - fan.Side * 2, fan.Z + a);
                        Assert.Less(Math.Abs(here - last), 0.12, "it fades");
                        last = here;
                    }
                }
                Assert.AreEqual(0, ScreeLayout.Share(seed, S, 0, 5000));
            }
        }

        [Test]
        public void TheSameFans_AskedForInOneGoOrChunkByChunk_AndNoneWithoutSections()
        {
            foreach (int seed in Seeds)
            {
                var all = new List<ScreeLayout.Fan>();
                var parts = new List<ScreeLayout.Fan>();
                double from = Start(0) - 40, to = from + 6 * 256;
                ScreeLayout.InRect(seed, S, -768, from, 768, to, all);
                for (int i = -3; i < 3; i++) for (double z = from; z < to; z += 256) ScreeLayout.InRect(seed, S, i * 256, z, i * 256 + 256, z + 256, parts);
                Assert.AreEqual(all.Count, parts.Count);
                foreach (ScreeLayout.Fan fan in all) Assert.AreEqual(1, parts.FindAll(p => p.X == fan.X && p.Z == fan.Z).Count);

                all.Clear();
                ScreeLayout.InRect(seed, new TerrainFeatureSettings { Sections = false }, -768, from, 768, to, all);
                ScreeLayout.InRect(seed, null, -768, from, 768, to, all);
                Assert.IsEmpty(all);
            }
        }
    }
}
