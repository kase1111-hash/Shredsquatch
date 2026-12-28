using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// TerrainFeatures is pure math over world XZ, so these run without a scene.
    /// </summary>
    [TestFixture]
    public class TerrainFeaturesTests
    {
        // The base slope's fall over the 1 m these tests measure across, centred on z (CourseMap.Grade, exactly)
        private static double Fall(double z) => CourseMap.Drop(z + 0.5) - CourseMap.Drop(z - 0.5);

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        [Test]
        public void HeightOffset_IsZeroNearSpawn()
        {
            var s = DefaultSettings();
            for (double x = -2000; x <= 2000; x += 25)
            {
                for (double z = -500; z <= 319; z += 7)
                {
                    Assert.AreEqual(0.0, TerrainFeatures.HeightOffset(42, s, x, z), $"height at ({x}, {z})");
                    Assert.AreEqual(AFrameLayout.IsReserved(42, s, x, z) || SnowBeltLayout.IsReserved(42, s, x, z) || SummitLayout.IsReserved(42, s, x, z), TerrainFeatures.IsReserved(42, s, x, z),
                        $"reserved at ({x}, {z}), and not by an A-frame, the belt at the start or the huts beside it");
                    Assert.AreEqual(AFrameLayout.BlocksPark(42, s, x, z) || SnowBeltLayout.BlocksPark(42, s, x, z) || SummitLayout.BlocksPark(42, s, x, z), TerrainFeatures.BlocksPark(42, s, x, z),
                        $"blocks park at ({x}, {z}), and not by an A-frame, the belt at the start or the huts beside it");
                }
            }
        }

        [Test]
        public void HeightOffset_IsDeterministic()
        {
            var s = DefaultSettings();
            for (int i = 0; i < 1000; i++)
            {
                double x = (TerrainFeatures.U01(7, i, 0, 1) - 0.5) * 4000;
                double z = TerrainFeatures.U01(7, i, 0, 2) * 9000;
                double a = TerrainFeatures.HeightOffset(42, s, x, z);
                double b = TerrainFeatures.HeightOffset(42, s, x, z);
                Assert.AreEqual(BitConverter.DoubleToInt64Bits(a), BitConverter.DoubleToInt64Bits(b), $"at ({x}, {z})");
            }
        }

        [Test]
        public void Disabled_GivesZero()
        {
            var s = DefaultSettings();
            s.Enabled = false;
            for (double z = 0; z < 12000; z += 37)
            {
                for (double x = -1000; x < 1000; x += 41)
                {
                    Assert.AreEqual(0.0, TerrainFeatures.HeightOffset(42, s, x, z));
                    Assert.IsFalse(TerrainFeatures.IsReserved(42, s, x, z));
                    Assert.IsFalse(TerrainFeatures.BlocksPark(42, s, x, z));
                }
            }
        }

        [Test]
        public void Slopes_StayRideable()
        {
            // The rider's CharacterController treats anything over 45 degrees as a wall;
            // features (on top of the base grade) must stay well under that and never climb much.
            var s = DefaultSettings();
            int[] seeds = { 1, 42, 2026 };
            foreach (int seed in seeds)
            {
                for (double x = -1200; x < 1200; x += 10)
                {
                    for (double z = 0; z < 12000; z += 10)
                    {
                        // The couloir's walls are steep by design: CourseMapTests checks them
                        if (CourseMap.CouloirWall(seed, x, z) > 0) continue;
                        // A drop's own step is an edge under its cap, not a slope: CliffStepTests checks it
                        if (CliffStep.InStep(seed, s, x, z, 0.5)) continue;
                        // A canyon's sides are steps behind its rock: CanyonShapeTests checks it, on the snow that is drawn
                        if (CanyonLayout.TryAt(seed, s, x, z, 1, out _)) continue;
                        // Over a crevasse there is no snow to ride
                        if (GlacierLayout.NearCrevasse(seed, s, x, z, 0.6)) continue;

                        double gx = (TerrainFeatures.HeightOffset(seed, s, x + 0.5, z) - TerrainFeatures.HeightOffset(seed, s, x - 0.5, z));
                        double gz = (TerrainFeatures.HeightOffset(seed, s, x, z + 0.5) - TerrainFeatures.HeightOffset(seed, s, x, z - 0.5));
                        double downhillGz = gz - Fall(z);
                        double slope = Math.Sqrt(gx * gx + downhillGz * downhillGz);
                        Assert.Less(slope, 0.75, $"seed {seed} slope at ({x}, {z})");
                        Assert.Less(downhillGz, 0.06, $"seed {seed} uphill grade at ({x}, {z})");
                    }
                }
            }
        }

        [Test]
        public void Drops_StayInsideTheirCell()
        {
            var s = DefaultSettings();
            int found = 0;
            for (int i = -20; i <= 20; i++)
            {
                for (int j = 0; j <= 40; j++)
                {
                    if (!TerrainFeatures.TryGetDrop(42, s, i, j, out DropFeature d)) continue;
                    found++;
                    double cellX = TerrainFeatures.DropCellX;
                    double cellZ = TerrainFeatures.DropCellZ;
                    double half = d.Core + d.Shoulder;
                    Assert.Greater(d.Core, 0.0);
                    Assert.Greater(d.Shoulder, 0.0);
                    Assert.GreaterOrEqual(d.LipX - half, i * cellX + 8 - 1e-6);
                    Assert.LessOrEqual(d.LipX + half, (i + 1) * cellX - 8 + 1e-6);
                    Assert.GreaterOrEqual(d.LipZ - (d.RunUp + d.Table + 16), j * cellZ + 8 - 1e-6);
                    Assert.LessOrEqual(d.LipZ + d.Landing + 16, (j + 1) * cellZ - 8 + 1e-6);
                }
            }
            Assert.Greater(found, 0, "no drops generated at all");
        }

        [Test]
        public void Chutes_StayInsideTheirLane()
        {
            var s = DefaultSettings();
            for (int lane = -50; lane <= 50; lane++)
            {
                TerrainFeatures.TryGetChute(42, s, lane, out double jitter, out double phase);
                for (double z = 0; z < 8000; z += 50)
                {
                    double centre = TerrainFeatures.ChuteCentre(lane, z, jitter, phase);
                    Assert.LessOrEqual(Math.Abs(centre - lane * TerrainFeatures.LanePitch), 100.0, $"lane {lane} at z {z}");
                }
            }
        }

        [Test]
        public void Sections_AddTheCourseShapes()
        {
            // The couloir's walls and the moguls are CourseMap.SectionHeight added to the other
            // features as they are, less what the tunnels through the ridges cut out of them; where the rollers have their full room nothing else changes
            var on = DefaultSettings();
            on.Hills = false;       // the hills keep off these shapes, so they are others without them: HillLayoutTests
            var off = DefaultSettings();
            off.Hills = false;
            off.Sections = false;
            var flatOn = DefaultSettings();
            flatOn.Hills = false;
            flatOn.Rollers = false;
            var flatOff = DefaultSettings();
            flatOff.Hills = false;
            flatOff.Rollers = false;
            flatOff.Sections = false;

            int walls = 0, bumps = 0;
            foreach (int seed in new[] { 1, 42 })
            {
                for (double x = -1000; x <= 1000; x += 37)
                {
                    for (double z = 9000; z <= CourseMap.CycleStart(1); z += 37)
                    {
                        double section = CourseMap.SectionHeight(seed, x, z) - SnowTunnelThrough.CutAt(seed, on, x, z) + MoraineLayout.RiseAt(seed, on, x, z);
                        double alone = TerrainFeatures.HeightOffset(seed, flatOn, x, z) - TerrainFeatures.HeightOffset(seed, flatOff, x, z);
                        Assert.AreEqual(section, alone, 1e-9, $"seed {seed} at ({x}, {z})");

                        if (CourseMap.RollerRoom(z) >= 1 && MoraineLayout.RollerRoom(seed, on, z) >= 1)
                        {
                            double withRollers = TerrainFeatures.HeightOffset(seed, on, x, z) - TerrainFeatures.HeightOffset(seed, off, x, z);
                            Assert.AreEqual(section, withRollers, 1e-9, $"seed {seed} at ({x}, {z}), the rollers on");
                        }

                        CourseSection where = CourseMap.SectionAt(z);
                        if (where == CourseSection.Couloir && section > 1) walls++;
                        if (where == CourseSection.Moguls && Math.Abs(section) > 0.1) bumps++;
                    }
                }
            }
            Assert.Greater(walls, 500, "couloir walls");
            Assert.Greater(bumps, 500, "moguls");
        }

        [Test]
        public void Rollers_StayOutOfTheSectionsWithTheirOwnGround()
        {
            // With the rollers and the hills the only features, every section that shapes its own ground holds
            // its own shapes alone: no roller and no hill rides on a wall, a lip, a floor or a bump
            var s = DefaultSettings();
            s.Chutes = false;
            s.Drops = false;
            s.Cliffs = false;
            s.Relief = false;
            int fields = 0;
            foreach (int seed in new[] { 1, 42 })
            {
                for (int cycle = 0; cycle <= 2; cycle++)
                {
                    foreach (CourseSection section in System.Enum.GetValues(typeof(CourseSection)))
                    {
                        if (!CourseMap.HasFlag(section, SectionFlags.OwnGround)) continue;
                        double start = CourseMap.SectionStart(section, cycle);
                        double end = CourseMap.SectionEnd(section, cycle);
                        for (double z = start; z < end; z += 23)
                        {
                            for (double x = -1500; x <= 1500; x += 29)
                            {
                                double rest = TerrainFeatures.HeightOffset(seed, s, x, z) + SnowTunnelThrough.CutAt(seed, s, x, z) - CourseMap.SectionHeight(seed, x, z);
                                if (rest != 0) Assert.Fail($"seed {seed}: {rest} m of roller or hill at ({x}, {z}) in the {section}");
                                if (TerrainFeatures.RollerWeight(seed, x, z) > 0.5) fields++;
                            }
                        }
                    }
                }
            }
            Assert.Greater(fields, 1000, "the roller fields reach over these sections");
        }

        [Test]
        public void Rollers_GrowWithTheGrade()
        {
            var s = DefaultSettings();
            var unscaled = DefaultSettings();
            unscaled.RollerGrowth = false;
            double full = CourseMap.MainGrade / CourseMap.BunnyGrade;
            Assert.AreEqual(1.5333, full, 1e-4, "the rollers grow as the grade does");

            int open = 0, kept = 0;
            var structures = new List<Structure>();
            foreach (int seed in new[] { 1, 42, 2026 })
            {
                for (double x = -1200; x <= 1200; x += 40)
                {
                    for (double z = -200; z <= CourseMap.CycleStart(1); z += 20)
                    {
                        double growth = TerrainFeatures.RollerGrowth(seed, s, x, z);
                        if (TerrainFeatures.RollerGrowth(seed, unscaled, x, z) != 1) Assert.Fail($"seed {seed}: grown though switched off at ({x}, {z})");
                        if (z <= CourseMap.BunnyEndZ && growth != 1) Assert.Fail($"seed {seed}: grown on the bunny slope at ({x}, {z})");
                        if (growth < 1 || growth > CourseMap.MountainGrade(z) / CourseMap.BunnyGrade + 1e-12)
                        {
                            Assert.Fail($"seed {seed}: growth {growth} at ({x}, {z})");
                        }
                        if (z >= CourseMap.MainGradeZ && z <= StructureLayout.CabinEndZ && growth == full) open++;
                    }
                }

                // Not at all on the drops and cliffs, nor at the cabins and lodges
                for (int i = -6; i <= 5; i++)
                {
                    for (int j = 0; (j + 1) * TerrainFeatures.DropCellZ <= StructureLayout.CabinEndZ; j++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d)) continue;
                        Assert.AreEqual(1.0, TerrainFeatures.RollerGrowth(seed, s, d.LipX, d.LipZ), $"seed {seed}: at the lip of the drop in cell ({i}, {j})");
                        Assert.AreEqual(1.0, TerrainFeatures.RollerGrowth(seed, s, d.LipX, d.LipZ + d.Landing), $"seed {seed}: on the landing of the drop in cell ({i}, {j})");
                        kept++;
                    }
                }
                structures.Clear();
                StructureLayout.StructuresInRect(seed, s, -1200, 0, 1200, StructureLayout.CabinEndZ, structures);
                foreach (Structure st in structures)
                {
                    Assert.AreEqual(1.0, TerrainFeatures.RollerGrowth(seed, s, st.X, st.Z), $"seed {seed}: at the {st.Kind} at ({st.X}, {st.Z})");
                    kept++;
                }

                // Continuous: down and across the slope, a quarter metre at a time (the keeps ease
                // over 48 m or more, so it changes by about 0.017 per metre at most)
                const double step = 0.25, limit = 0.05 * step;
                for (double x = -1100; x <= 1100; x += 200)
                {
                    double previous = TerrainFeatures.RollerGrowth(seed, s, x, 0);
                    for (double z = step; z <= 9000; z += step)
                    {
                        double growth = TerrainFeatures.RollerGrowth(seed, s, x, z);
                        if (Math.Abs(growth - previous) > limit) Assert.Fail($"seed {seed}: growth steps {growth - previous} at ({x}, {z})");
                        previous = growth;
                    }
                }
                for (double z = 2100; z <= 8700; z += 600)
                {
                    double previous = TerrainFeatures.RollerGrowth(seed, s, -1200, z);
                    for (double x = -1200 + step; x <= 1200; x += step)
                    {
                        double growth = TerrainFeatures.RollerGrowth(seed, s, x, z);
                        if (Math.Abs(growth - previous) > limit) Assert.Fail($"seed {seed}: growth steps {growth - previous} at ({x}, {z})");
                        previous = growth;
                    }
                }
            }
            Assert.Greater(open, 5000, "full growth on the open main slope");
            Assert.Greater(kept, 30, "drops, cliffs, cabins and lodges");
        }

        [Test]
        public void RollerBacks_StillClimb()
        {
            // At their old size the rollers' backs would all fall away on the 0.23 slope; grown with
            // the grade, some still climb, so a roller still lifts the rider a little
            var s = DefaultSettings();
            var climbs = new List<double>();
            int climbing = 0;
            foreach (int seed in new[] { 1, 42, 2026 })
            {
                for (double x = -1200; x <= 1200; x += 10)
                {
                    for (double z = 2000; z <= 8800; z += 10)
                    {
                        if (TerrainFeatures.RollerWeight(seed, x, z) < 0.9) continue;
                        double climb = TerrainFeatures.HeightOffset(seed, s, x, z + 0.5) - TerrainFeatures.HeightOffset(seed, s, x, z - 0.5) - Fall(z);
                        climbs.Add(climb);
                        if (climb > 0) climbing++;
                    }
                }
            }

            Assert.Greater(climbs.Count, 10000, "points on the rollers");
            climbs.Sort();
            double share = (double)climbing / climbs.Count;
            double p99 = climbs[(int)(0.99 * (climbs.Count - 1))];
            Assert.GreaterOrEqual(share, 0.015, "share of the rollers' points that climb");
            Assert.GreaterOrEqual(p99, 0.015, "the 99th percentile climb");
        }
    }
}
