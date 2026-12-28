using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The small and medium hills of the open ground (HillLayout): there are enough of them to be noticed, they lift a rider
    /// and hide what is behind them, they never throw him off or stop him, and there is nothing of them on the ground that
    /// has a shape or a use of its own.
    /// </summary>
    [TestFixture]
    public class HillLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();
        private static readonly TerrainFeatureSettings Off = new TerrainFeatureSettings { Hills = false };

        private static double Fall(double z) => CourseMap.Drop(z + 0.5) - CourseMap.Drop(z - 0.5);

        private static List<HillLayout.Hill> Hills(int seed, double minX, double minZ, double maxX, double maxZ)
        {
            var hills = new List<HillLayout.Hill>();
            HillLayout.InRect(seed, On, minX, minZ, maxX, maxZ, hills);
            return hills;
        }

        // A corner of the snow's 4 m grid, without the base noise
        private static double Vertex(int seed, TerrainFeatureSettings s, double x, double z) => TerrainFeatures.HeightOffset(seed, s, x, z) - CourseMap.Drop(z);

        #region What they are

        [Test]
        public void TheyReachAGoodShareOfTheOpenGround()
        {
            foreach (int seed in Seeds)
            {
                long open = 0, raised = 0, high = 0;
                for (double x = -2000; x < 2000; x += 10)
                {
                    for (double z = 1000; z < 8500; z += 10)
                    {
                        if (TerrainFeatures.RollerWeight(seed, x, z) > 0.05 || TerrainFeatures.IsReservedByTerrain(seed, On, x, z)) continue;
                        open++;
                        double up = HillLayout.HeightAt(seed, On, x, z);
                        if (up > 0.5) raised++;
                        if (up > 2) high++;
                    }
                }
                Assert.That((double)raised / open, Is.InRange(0.33, 0.5), $"seed {seed}: the share of the open ground that is on a hill");
                Assert.Greater((double)high / open, 0.14, $"seed {seed}: and high up on one");
            }
        }

        [Test]
        public void TheMediumOnesAreAsHighAsAHouse_AndTheSmallOnesAsHighAsATable()
        {
            foreach (int seed in Seeds)
            {
                int medium = 0, tall = 0, small = 0;
                foreach (HillLayout.Hill h in Hills(seed, -2000, 1600, 2000, 8500))
                {
                    string where = $"seed {seed}: the hill at ({h.X:F0}, {h.Z:F0})";
                    double length = 2 * h.Along;
                    Assert.GreaterOrEqual(h.Across, h.Along, where + " lies across the slope");
                    if (h.Medium)
                    {
                        medium++;
                        if (h.Height >= 4) tall++;
                        Assert.That(length, Is.InRange(70.0, 100.0), where);
                        Assert.That(h.Height, Is.InRange(1.2, HillLayout.MediumTop), where);
                    }
                    else
                    {
                        small++;
                        Assert.That(length, Is.InRange(30.0, 50.0), where);
                        Assert.That(h.Height, Is.InRange(0.25, HillLayout.SmallTop), where);
                    }
                }
                Assert.Greater(medium, 700, $"seed {seed}: medium hills on 4 km of slope");
                Assert.Greater(tall, 0.6 * medium, $"seed {seed}: of them, 4 m high and more");
                Assert.Greater(small, 2000, $"seed {seed}: small ones");
            }
        }

        [Test]
        public void ARiderRisesAndSinks_AndLosesSightOfWhatLiesBehind()
        {
            // Straight down the slope in many lines: how often a piece of the snow 28 to 140 m ahead lies a metre or more
            // under what an eye 2.6 m over the board can see, and how far the snow bends up and down over 96 m
            foreach (int seed in Seeds)
            {
                var looks = new List<(double X, double Z)>();
                for (double x = -1000; x <= 1000; x += 80)
                {
                    for (double z = 1600; z < 8300; z += 12)
                    {
                        if (TerrainFeatures.RollerWeight(seed, x, z) <= 0.05 && HillLayout.HeightAt(seed, On, x, z) >= 0.5) looks.Add((x, z));
                    }
                }

                // One set of settings after the other: the layouts keep one at a time
                int[] hidden = new int[2];
                double[] bend = new double[2];
                for (int k = 0; k < 2; k++)
                {
                    TerrainFeatureSettings s = k == 0 ? Off : On;
                    foreach ((double x, double z) in looks)
                    {
                        double here = Vertex(seed, s, x, z), eye = here + 2.6, highest = double.MinValue;
                        bool behind = false;
                        for (double u = 8; u <= 140; u += 4)
                        {
                            double look = (Vertex(seed, s, x, z + u) - eye) / u;
                            if (look > highest) highest = look;
                            else if (u >= 28 && (highest - look) * u > 1) behind = true;
                        }
                        if (behind) hidden[k]++;
                        double d = here - 0.5 * (Vertex(seed, s, x, z - 48) + Vertex(seed, s, x, z + 48));
                        bend[k] += d * d;
                    }
                }
                Assert.Greater(looks.Count, 2000, $"seed {seed}: looks from a hill");
                Assert.Greater((double)hidden[1] / looks.Count, 0.45, $"seed {seed}: from a hill, some of the snow ahead is out of sight");
                Assert.Greater(hidden[1], 1.8 * hidden[0], $"seed {seed}: far more often than without the hills");
                Assert.Greater(Math.Sqrt(bend[1] / looks.Count), 1.6, $"seed {seed}: metres the snow bends up and down over 96 m");
            }
        }

        #endregion

        #region What they must not do

        [Test]
        public void NoneClimbsFasterThanARiderMakesLightOf()
        {
            // With everything else the slope is shaped by, on a finer grid than Slopes_StayRideable: 0.10 up is the limit,
            // and next to none of the ground comes near it
            foreach (int seed in new[] { 1, 42, 2026, 7 })
            {
                int points = 0, steep = 0;
                for (double x = -1200; x < 1200; x += 9)
                {
                    for (double z = 500; z < 9000; z += 7)
                    {
                        if (HillLayout.HeightAt(seed, On, x, z) <= 0) continue;
                        if (CliffStep.InStep(seed, On, x, z, 0.5)) continue;
                        double climb = TerrainFeatures.HeightOffset(seed, On, x, z + 0.5) - TerrainFeatures.HeightOffset(seed, On, x, z - 0.5) - Fall(z);
                        points++;
                        if (climb > 0.05) steep++;
                        if (climb >= 0.10) Assert.Fail($"seed {seed}: climbs {climb:F3} at ({x}, {z})");
                    }
                }
                Assert.Greater(points, 20000, $"seed {seed}");
                Assert.Less((double)steep / points, 0.001, $"seed {seed}: the share of the hills that climbs by more than 0.05");
            }
        }

        [Test]
        public void NoneThrowsARiderOff_BelowTopSpeed()
        {
            // CrestPop as SnowboardPhysics asks it, over the drawn snow, down every hill: without the rollers and the rest, so
            // that what throws him would be a hill
            var hillsOnly = new TerrainFeatureSettings { Rollers = false, Relief = false };
            const float gravity = 20f;
            foreach (int seed in Seeds)
            {
                int crests = 0;
                foreach (HillLayout.Hill h in Hills(seed, -1200, 1000, 1200, 8500))
                {
                    double x = Math.Round(h.X / 4) * 4;
                    for (double z = Math.Floor((h.Z - h.ReachZ) / 4) * 4; z < h.Z + h.ReachZ; z += 4)
                    {
                        double before = Vertex(seed, hillsOnly, x, z - 4), here = Vertex(seed, hillsOnly, x, z), ahead = Vertex(seed, hillsOnly, x, z + 4);
                        float motion = (float)(here - before) / 4f, face = (float)(ahead - here) / 4f;
                        if (!CrestPop.Crossed(motion, face)) continue;
                        crests++;
                        foreach (float kmh in new[] { 60f, 80f, 100f, 130f })
                        {
                            if (CrestPop.Fast(kmh) && CrestPop.Lifts(0f, CrestPop.PathRise(motion, kmh / 3.6f, gravity), (float)(ahead - here)))
                            {
                                if (CliffStep.InStep(seed, hillsOnly, x, z, 8)) continue;
                                Assert.Fail($"seed {seed}: thrown off at ({x}, {z}) at {kmh} km/h");
                            }
                        }
                    }
                }
                Assert.Greater(crests, 1000, $"seed {seed}: crests ridden over");
            }
        }

        [Test]
        public void ThereIsNothingOfThem_OnTheStart_AndInTheSectionsWithTheirOwnGround()
        {
            foreach (int seed in Seeds)
            {
                for (double x = -1500; x <= 1500; x += 13)
                {
                    for (double z = -300; z <= HillLayout.StartZ; z += 9) Assert.AreEqual(0.0, HillLayout.HeightAt(seed, On, x, z), $"seed {seed} at ({x}, {z})");
                }

                int hilly = 0;
                for (double z = CourseMap.HighCountryZ; z < CourseMap.CycleStart(3); z += 17)
                {
                    bool none = CourseMap.HasFlagAt(z, SectionFlags.NoRollers);
                    for (double x = -900; x <= 900; x += 31)
                    {
                        double up = HillLayout.HeightAt(seed, On, x, z);
                        if (none && up != 0) Assert.Fail($"seed {seed}: {up} m of hill in the {CourseMap.SectionAt(z)} at ({x}, {z})");
                        if (!none && up > 1) hilly++;
                    }
                }
                Assert.Greater(hilly, 200, $"seed {seed}: the glacier and the tree line have hills");
            }
        }

        [Test]
        public void ThereIsNothingOfThem_OnChutes_Drops_Rides_AndCabins()
        {
            int floors = 0, drops = 0, rides = 0, cabins = 0;
            foreach (int seed in Seeds)
            {
                for (int lane = -5; lane <= 5; lane++)
                {
                    if (!TerrainFeatures.TryGetChute(seed, On, lane, out double jitter, out double phase)) continue;
                    for (double z = 520; z < 9000; z += 5)
                    {
                        if (TerrainFeatures.ChutePresence(seed, On, lane, z) <= 0.05) continue;
                        double centre = TerrainFeatures.ChuteCentre(lane, z, jitter, phase);
                        for (double d = -16; d <= 16; d += 4)
                        {
                            floors++;
                            Assert.AreEqual(0.0, HillLayout.HeightAt(seed, On, centre + d, z), $"seed {seed}: in the chute of lane {lane} at z {z}");
                        }
                    }
                }

                for (int i = -6; i <= 5; i++)
                {
                    for (int j = 1; j <= 28; j++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, On, i, j, out DropFeature f)) continue;
                        double half = f.Core + f.Shoulder;
                        for (double u = -(f.RunUp + f.Table + 16); u <= f.Landing + 16; u += 4)
                        {
                            for (double a = -half; a <= half; a += 4)
                            {
                                drops++;
                                Assert.AreEqual(0.0, HillLayout.HeightAt(seed, On, f.LipX + a, f.LipZ + u), $"seed {seed}: the drop of cell ({i}, {j}), {a} m across and {u} m past its lip");
                            }
                        }
                    }
                }

                for (double x = -1500; x <= 1500; x += 9)
                {
                    for (double z = 520; z < 9000; z += 9)
                    {
                        double up = HillLayout.HeightAt(seed, On, x, z);
                        if (BigRideLayout.GroundKeep(seed, On, x, z) <= 0)
                        {
                            rides++;
                            if (up != 0) Assert.Fail($"seed {seed}: {up} m of hill on a canyon's or a mine shaft's strip at ({x}, {z})");
                        }
                        if (StructureLayout.ReliefKeep(seed, On, x, z) <= 0)
                        {
                            cabins++;
                            if (up != 0) Assert.Fail($"seed {seed}: {up} m of hill on a cabin's or a lodge's ground at ({x}, {z})");
                        }
                    }
                }
            }
            Assert.Greater(floors, 20000, "chute floors");
            Assert.Greater(drops, 20000, "drops");
            Assert.Greater(rides, 3000, "strips");
            Assert.Greater(cabins, 1000, "cabins and lodges");
        }

        #endregion

        #region How they are kept

        [Test]
        public void TheSnowIsWhatItWas_AndTheHillsOnTop()
        {
            var noRelief = new TerrainFeatureSettings { Relief = false };
            const int points = 20000;
            var up = new double[points];
            var with = new double[points];
            foreach (int seed in Seeds)
            {
                double X(int i) => (TerrainFeatures.U01(5, i, seed, 1) - 0.5) * 3000;
                double Z(int i) => TerrainFeatures.U01(5, i, seed, 2) * 25000;

                // One set of settings after the other: the layouts keep one at a time
                int raised = 0;
                for (int i = 0; i < points; i++)
                {
                    up[i] = HillLayout.HeightAt(seed, On, X(i), Z(i));
                    with[i] = TerrainFeatures.HeightOffset(seed, On, X(i), Z(i));
                    if (up[i] > 0) raised++;
                }
                for (int i = 0; i < points; i++)
                {
                    Assert.AreEqual(0.0, HillLayout.HeightAt(seed, Off, X(i), Z(i)), "switched off");
                    Assert.AreEqual(TerrainFeatures.HeightOffset(seed, Off, X(i), Z(i)) + up[i], with[i], 1e-9, $"seed {seed} at ({X(i)}, {Z(i)})");
                }
                for (int i = 0; i < points; i++)
                {
                    Assert.AreEqual(up[i], HillLayout.HeightAt(seed, noRelief, X(i), Z(i)), $"seed {seed} at ({X(i)}, {Z(i)}): the hills are the same without the spurs and knolls");
                }
                Assert.Greater(raised, 1000, $"seed {seed}");
            }
            Assert.AreEqual(0.0, HillLayout.HeightAt(42, null, 100, 2000));
            Assert.AreEqual(0.0, HillLayout.HeightAt(42, new TerrainFeatureSettings { Enabled = false }, 100, 2000));
        }

        [Test]
        public void EveryHillThatReachesAPlaceIsThere()
        {
            // The tiles must hold every hill whose foot reaches into them: the sum over all the hills about is the same
            foreach (int seed in Seeds)
            {
                List<HillLayout.Hill> all = Hills(seed, -900, 1700, 900, 4300);
                Assert.Greater(all.Count, 100, $"seed {seed}");
                for (double x = -700; x <= 700; x += 11.3)
                {
                    for (double z = 1900; z <= 4100; z += 9.7)
                    {
                        double medium = 1, small = 1;
                        foreach (HillLayout.Hill h in all)
                        {
                            if (Math.Abs(h.X - x) > 90 || Math.Abs(h.Z - z) > 70) continue;
                            if (h.Medium) medium *= 1 - h.At(x, z) / HillLayout.MediumTop;
                            else small *= 1 - h.At(x, z) / HillLayout.SmallTop;
                        }
                        double sum = HillLayout.MediumTop * (1 - medium) + HillLayout.SmallTop * (1 - small);
                        if (Math.Abs(sum - HillLayout.HeightAt(seed, On, x, z)) > 1e-9) Assert.Fail($"seed {seed}: a hill is missing at ({x}, {z})");
                    }
                }
            }
        }

        [Test]
        public void TheyHaveNoStep()
        {
            const double delta = 1e-6;
            foreach (int seed in Seeds)
            {
                for (double x = -1024; x <= 1024; x += 64)
                {
                    for (double z = 512; z < 9000; z += 3.7)
                    {
                        double across = HillLayout.HeightAt(seed, On, x + delta, z) - HillLayout.HeightAt(seed, On, x - delta, z);
                        double along = HillLayout.HeightAt(seed, On, z - 4000, 64 * Math.Round(z / 64) + delta) - HillLayout.HeightAt(seed, On, z - 4000, 64 * Math.Round(z / 64) - delta);
                        if (Math.Abs(across) > 1e-5 || Math.Abs(along) > 1e-5) Assert.Fail($"seed {seed}: a step at x {x} or z {z}");
                    }
                }
            }
        }

        [Test]
        public void TheSameWhateverWasAskedBefore_AndOnAnyThread()
        {
            var first = new double[6000];
            for (int i = 0; i < first.Length; i++) first[i] = At(i);
            for (double z = 0; z < 40000; z += 60) HillLayout.HeightAt(42, On, 0, z);      // the whole table used again
            Parallel.For(0, 4 * first.Length, i =>
            {
                int k = (int)((i * 7919L) % first.Length);
                if (At(k) != first[k]) throw new InvalidOperationException("another height at " + k);
            });
            for (int i = 0; i < first.Length; i++) Assert.AreEqual(first[i], At(i));

            double At(int i) => HillLayout.HeightAt(42, On, (TerrainFeatures.U01(3, i, 0, 1) - 0.5) * 1500, 600 + TerrainFeatures.U01(3, i, 0, 2) * 5000);
        }

        [Test]
        public void ASettingChangedInPlaceIsSeen()
        {
            var s = new TerrainFeatureSettings();
            HillLayout.Hill hill = Hills(42, -800, 2000, 800, 4000).Find(h => h.Medium);
            Assert.IsNotNull(hill);
            Assert.Greater(HillLayout.HeightAt(42, s, hill.X, hill.Z), 1);
            s.Hills = false;
            Assert.AreEqual(0.0, HillLayout.HeightAt(42, s, hill.X, hill.Z));
            s.Hills = true;
            s.Chutes = s.Drops = s.Rollers = s.BigRides = s.Structures = false;
            int more = 0;
            for (double x = -800; x <= 800; x += 20) for (double z = 2000; z <= 4000; z += 20) if (HillLayout.HeightAt(42, s, x, z) > 0.5 && HillLayout.HeightAt(42, On, x, z) == 0) more++;
            Assert.Greater(more, 500, "with nothing in their way there are more hills");
        }

        #endregion
    }
}
