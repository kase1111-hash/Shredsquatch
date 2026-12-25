using System;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Cliff jumps are drops' big brothers: they take the drop cells whose drop roll failed, from
    /// the forest on, and must stay inside their cell, clear of the chutes and rideable.
    /// </summary>
    [TestFixture]
    public class CliffTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        // The base slope's fall over the 1 m these tests measure across, centred on z (CourseMap.Grade, exactly)
        private static double Fall(double z) => CourseMap.Drop(z + 0.5) - CourseMap.Drop(z - 0.5);

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        [Test]
        public void Cliffs_StayInsideTheirCell()
        {
            var s = DefaultSettings();
            int cliffs = 0;
            foreach (int seed in Seeds)
            {
                for (int i = -20; i <= 20; i++)
                {
                    for (int j = 0; j <= 40; j++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d) || !d.IsCliff) continue;
                        cliffs++;

                        double cellX = TerrainFeatures.DropCellX;
                        double cellZ = TerrainFeatures.DropCellZ;
                        double centreX = (i + 0.5) * cellX;
                        Assert.LessOrEqual(Math.Abs(d.LipX - centreX), TerrainFeatures.CliffSpreadX + 1e-9);
                        Assert.LessOrEqual(Math.Abs(d.LipX - centreX) + d.Core + d.Shoulder + 8, cellX * 0.5 + 1e-6, $"cell ({i}, {j}) across");
                        Assert.GreaterOrEqual(d.LipZ - d.RunUp - d.Table - 24, j * cellZ - 1e-6, $"cell ({i}, {j}) run-up");
                        Assert.LessOrEqual(d.LipZ + d.Landing + 24, (j + 1) * cellZ + 1e-6, $"cell ({i}, {j}) landing");
                        Assert.GreaterOrEqual(d.LipZ - d.RunUp - d.Table, TerrainFeatures.FullZ);
                    }
                }
            }
            Assert.Greater(cliffs, 30, "hardly any cliffs");
        }

        [Test]
        public void Cliffs_StartInTheForest_AndGrowInTheExtremeZone()
        {
            var s = DefaultSettings();
            int forest = 0, extreme = 0;
            foreach (int seed in Seeds)
            {
                for (int i = -20; i <= 20; i++)
                {
                    for (int j = 0; j <= 40; j++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d) || !d.IsCliff) continue;

                        double cellCentre = (j + 0.5) * TerrainFeatures.DropCellZ;
                        Assert.GreaterOrEqual(cellCentre, 2000.0, $"cliff in cell ({i}, {j}) before the forest");
                        Assert.GreaterOrEqual(d.LipZ, 2000.0, $"cliff lip in cell ({i}, {j}) before the forest");

                        Assert.AreEqual(TerrainFeatures.CliffCore, d.Core);
                        Assert.AreEqual(TerrainFeatures.CliffTable, d.Table);
                        if (cellCentre < 5000)
                        {
                            forest++;
                            Assert.AreEqual(10.0, d.Height);
                            Assert.AreEqual(90.0, d.RunUp);
                            Assert.AreEqual(40.0, d.Landing);
                            Assert.AreEqual(TerrainFeatures.CliffShoulder, d.Shoulder);
                        }
                        else
                        {
                            extreme++;
                            Assert.AreEqual(13.0, d.Height);
                            Assert.AreEqual(110.0, d.RunUp);
                            Assert.AreEqual(48.0, d.Landing);
                            Assert.AreEqual(TerrainFeatures.CliffShoulderExtreme, d.Shoulder);
                        }

                        // Bigger than any drop
                        Assert.Greater(d.Height, 7.0);
                        Assert.Greater(d.Core, TerrainFeatures.DropCore);
                    }
                }
            }
            Assert.Greater(forest, 5, "no forest cliffs");
            Assert.Greater(extreme, 5, "no extreme cliffs");
        }

        [Test]
        public void Cliffs_NeverShareACellWithADrop()
        {
            // With cliffs switched off every cell keeps exactly the drop it had: cliffs only fill
            // cells whose drop roll failed
            var on = DefaultSettings();
            var off = DefaultSettings();
            off.Cliffs = false;
            int cliffs = 0;
            foreach (int seed in Seeds)
            {
                for (int i = -20; i <= 20; i++)
                {
                    for (int j = 0; j <= 40; j++)
                    {
                        bool withCliffs = TerrainFeatures.TryGetDrop(seed, on, i, j, out DropFeature a);
                        bool without = TerrainFeatures.TryGetDrop(seed, off, i, j, out DropFeature b);
                        Assert.IsFalse(without && b.IsCliff, "a cliff with cliffs switched off");

                        if (withCliffs && a.IsCliff)
                        {
                            cliffs++;
                            Assert.IsFalse(without, $"cell ({i}, {j}) holds a drop and a cliff");
                        }
                        else
                        {
                            Assert.AreEqual(without, withCliffs, $"cell ({i}, {j}) drop changed by the cliffs");
                            if (without)
                            {
                                Assert.AreEqual(b.LipX, a.LipX);
                                Assert.AreEqual(b.LipZ, a.LipZ);
                                Assert.AreEqual(b.Height, a.Height);
                            }
                        }
                    }
                }
            }
            Assert.Greater(cliffs, 30);
        }

        [Test]
        public void Cliffs_KeepClearOfTheChutes()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int i = -20; i <= 20; i++)
                {
                    for (int j = 0; j <= 40; j++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d) || !d.IsCliff) continue;

                        // No chute floor anywhere on the cliff's footprint, run-up to runout
                        for (double u = -(d.RunUp + d.Table); u <= d.Landing + 16; u += 8)
                        {
                            for (double dx = -(d.Core + d.Shoulder); dx <= d.Core + d.Shoulder; dx += 4)
                            {
                                double x = d.LipX + dx;
                                double z = d.LipZ + u;
                                int lane = TerrainFeatures.LaneOf(x);
                                if (!TerrainFeatures.TryGetChute(seed, s, lane, out double jitter, out double phase)) continue;
                                double fromChute = Math.Abs(x - TerrainFeatures.ChuteCentre(lane, z, jitter, phase));
                                Assert.Greater(fromChute, TerrainFeatures.ChuteHalfWidth + 4, $"seed {seed} cliff ({i}, {j}) at ({x}, {z})");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void Cliffs_ShapeTheSlope_AndStayRideable()
        {
            // Close up over every cliff down to 12 km: the lip stands at full height, the slope
            // stays under the wall limit and the run-up never climbs more than the drop limit allows
            var s = DefaultSettings();
            int cliffs = 0;
            foreach (int seed in Seeds)
            {
                for (int i = -12; i <= 12; i++)
                {
                    for (int j = 6; j * TerrainFeatures.DropCellZ < 12000; j++)
                    {
                        if (TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d) && d.IsCliff)
                        {
                            cliffs++;
                            CheckRideable(seed, s, d);
                        }
                    }
                }
            }
            Assert.Greater(cliffs, 30);
        }

        private static void CheckRideable(int seed, TerrainFeatureSettings s, DropFeature d)
        {

            Assert.AreEqual(d.Height, TerrainFeatures.HeightOffset(seed, s, d.LipX, d.LipZ - 1), 0.05, "lip height");
            Assert.AreEqual(0.0, TerrainFeatures.HeightOffset(seed, s, d.LipX, d.LipZ + d.Landing + 1), 0.05, "landing foot");

            for (double u = -(d.RunUp + d.Table + 4); u <= d.Landing + 4; u += 2)
            {
                for (double dx = -(d.Core + d.Shoulder + 2); dx <= d.Core + d.Shoulder + 2; dx += 2)
                {
                    double x = d.LipX + dx;
                    double z = d.LipZ + u;

                    // The step itself is an edge under its cap, not a slope: CliffStepTests checks it
                    if (CliffStep.InStep(seed, in d, x, z, 0.5)) continue;

                    double gx = TerrainFeatures.HeightOffset(seed, s, x + 0.5, z) - TerrainFeatures.HeightOffset(seed, s, x - 0.5, z);
                    double gz = TerrainFeatures.HeightOffset(seed, s, x, z + 0.5) - TerrainFeatures.HeightOffset(seed, s, x, z - 0.5);
                    double downhillGz = gz - Fall(z);
                    Assert.Less(Math.Sqrt(gx * gx + downhillGz * downhillGz), 0.75, $"seed {seed} slope at ({x}, {z})");
                    Assert.Less(downhillGz, 0.06, $"seed {seed} uphill grade at ({x}, {z})");
                }
            }
        }

        [Test]
        public void Cliffs_ReserveTheirRunUpAndLanding()
        {
            var s = DefaultSettings();
            int seed = 2026;
            int cliffs = 0;
            for (int i = -12; i <= 12; i++)
            {
                for (int j = 6; j <= 27; j++)
                {
                    if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d) || !d.IsCliff) continue;
                    cliffs++;

                    for (double u = -(d.RunUp + d.Table) + 1; u < d.Landing + d.Runout; u += 7)
                    {
                        Assert.IsTrue(TerrainFeatures.IsReserved(seed, s, d.LipX, d.LipZ + u), $"cliff ({i}, {j}) at u {u}");
                        Assert.IsTrue(TerrainFeatures.BlocksPark(seed, s, d.LipX, d.LipZ + u), $"park line on cliff ({i}, {j}) at u {u}");
                    }
                }
            }
            Assert.Greater(cliffs, 3);
        }

        [Test]
        public void Landings_HoldTheLongestFlights_AndEndInArcs()
        {
            // A full-charge launch at the gold skis' top speed flies at most DropClearEnd past a
            // drop's lip and CliffClearEnd past a cliff's, straight down the fall line; off it,
            // less. The reserved fan reaches that far from the lip's ends at every angle up to 45
            // degrees, and no further. Only the drops and cliffs reserve ground here.
            var s = new TerrainFeatureSettings { Chutes = false, Glacier = false, Structures = false, Sections = false, BigRides = false, SnowTunnels = false };
            int inside = 0, outside = 0;
            foreach (int seed in Seeds)
            {
                for (int i = -8; i <= 8; i++)
                {
                    for (int j = 0; j <= 27; j++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d)) continue;
                        string what = $"seed {seed}: the {(d.IsCliff ? "cliff" : "drop")} of cell ({i}, {j})";
                        double end = d.Landing + d.Runout;
                        Assert.AreEqual(d.IsCliff ? TerrainFeatures.CliffClearEnd : TerrainFeatures.DropClearEnd, end, 1e-9, what);
                        Assert.LessOrEqual(d.Runout, TerrainFeatures.DropRunout, what);

                        double half = d.Core + d.Shoulder;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            for (double degrees = 0; degrees <= 44; degrees += 4)
                            {
                                double a = degrees * Math.PI / 180;
                                double x = d.LipX + side * (half + (end - 0.5) * Math.Sin(a));
                                double z = d.LipZ + (end - 0.5) * Math.Cos(a);
                                Assert.IsTrue(TerrainFeatures.IsReservedByTerrain(seed, s, x, z), $"{what} at {degrees} degrees, within reach");
                                inside++;

                                x = d.LipX + side * (half + (end + 0.5) * Math.Sin(a));
                                z = d.LipZ + (end + 0.5) * Math.Cos(a);
                                if (NearOtherDrop(seed, s, i, j, x, z)) continue;
                                Assert.IsFalse(TerrainFeatures.IsReservedByTerrain(seed, s, x, z), $"{what} at {degrees} degrees, out of reach");
                                outside++;
                            }
                        }
                    }
                }
            }
            Assert.Greater(inside, 2000);
            Assert.Greater(outside, 1000);
        }

        // True when (x, z) is within the run-up or the full 45-degree fan (square-ended) of a drop
        // other than cell (i, j)'s
        private static bool NearOtherDrop(int seed, TerrainFeatureSettings s, int i, int j, double x, double z)
        {
            for (int jj = j - 1; jj <= j + 1; jj++)
            {
                for (int ii = i - 2; ii <= i + 2; ii++)
                {
                    if ((ii == i && jj == j) || !TerrainFeatures.TryGetDrop(seed, s, ii, jj, out DropFeature f)) continue;
                    double u = z - f.LipZ;
                    if (u < -(f.RunUp + f.Table) || u > f.Landing + f.Runout) continue;
                    if (Math.Abs(x - f.LipX) < f.Core + f.Shoulder + Math.Max(0, u)) return true;
                }
            }
            return false;
        }

        [Test]
        public void Cliffs_AreDeterministic_AndSwitchOff()
        {
            var s = DefaultSettings();
            var off = DefaultSettings();
            off.Cliffs = false;
            var never = DefaultSettings();
            never.CliffChanceForest = 0f;
            never.CliffChanceExtreme = 0f;

            for (int i = -10; i <= 10; i++)
            {
                for (int j = 0; j <= 30; j++)
                {
                    bool a = TerrainFeatures.TryGetDrop(7, s, i, j, out DropFeature first);
                    bool b = TerrainFeatures.TryGetDrop(7, s, i, j, out DropFeature second);
                    Assert.AreEqual(a, b);
                    Assert.AreEqual(first.LipX, second.LipX);
                    Assert.AreEqual(first.LipZ, second.LipZ);
                    Assert.AreEqual(first.IsCliff, second.IsCliff);

                    if (TerrainFeatures.TryGetDrop(7, off, i, j, out DropFeature d)) Assert.IsFalse(d.IsCliff);
                    if (TerrainFeatures.TryGetDrop(7, never, i, j, out DropFeature e)) Assert.IsFalse(e.IsCliff);
                }
            }
        }
    }
}
