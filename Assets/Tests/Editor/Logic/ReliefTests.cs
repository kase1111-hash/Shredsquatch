using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Relief, the third terrain style (TerrainFeatures.Relief.cs): spurs, gullies and knolls on
    /// the ground the rollers leave, kept off every run, chute, drop and cliff, the spawn and the
    /// glacier, gentle enough to leave the climb its headroom, and added last so that with relief
    /// off every other feature is exactly what it was.
    /// </summary>
    [TestFixture]
    public class ReliefTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        // The base slope's fall over the 1 m these tests measure across, centred on z (CourseMap.Grade, exactly)
        private static double Fall(double z) => CourseMap.Drop(z + 0.5) - CourseMap.Drop(z - 0.5);

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

        [Test]
        public void Relief_StaysOffRunsChutesAndDrops()
        {
            var s = DefaultSettings();
            int onRun = 0, onChute = 0, onDrop = 0;
            foreach (int seed in Seeds)
            {
                // The snow of every run, over its whole length
                for (int track = -5; track <= 4; track++)
                {
                    for (double z = 0; z < 9000; z += 5)
                    {
                        RunKind kind = RunLayout.KindAt(seed, s, RunLayout.BaseX(track), z, out _, out double centre);
                        if (kind == RunKind.None) continue;

                        double half = kind == RunKind.TreeRun ? RunLayout.TreeRunHalfWidth : RunLayout.HalfWidth;
                        for (double dx = -half; dx <= half; dx += 1)
                        {
                            double x = centre + dx;
                            if (!RunLayout.IsOnRun(seed, s, x, z)) continue;
                            onRun++;
                            double relief = TerrainFeatures.Relief(seed, s, x, z);
                            if (relief != 0) Assert.Fail($"seed {seed}: relief {relief} on a {kind} run at ({x}, {z})");
                        }
                    }
                }

                // The floor of every chute lane whose chute is on, whatever the chute's presence
                for (int lane = -4; lane <= 4; lane++)
                {
                    if (!TerrainFeatures.TryGetChute(seed, s, lane, out double jitter, out double phase)) continue;
                    for (double z = 0; z < 9000; z += 5)
                    {
                        double centre = TerrainFeatures.ChuteCentre(lane, z, jitter, phase);
                        for (double d = -15.75; d < TerrainFeatures.ChuteHalfWidth; d += 1.5)
                        {
                            onChute++;
                            double relief = TerrainFeatures.Relief(seed, s, centre + d, z);
                            if (relief != 0) Assert.Fail($"seed {seed}: relief {relief} on chute lane {lane}'s floor at ({centre + d}, {z})");
                        }
                    }
                }

                // Every drop's and cliff's footprint: run-up to runout, the landing fanning out at 45
                // degrees (IsReserved leaves the fan's far corners, out of reach, but the relief keeps off them)
                for (int i = -5; i <= 4; i++)
                {
                    for (int j = 0; j <= 30; j++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature f)) continue;
                        for (double u = -(f.RunUp + f.Table); u <= f.Landing + f.Runout; u += 3)
                        {
                            double half = f.Core + f.Shoulder + Math.Max(0, u);
                            for (double dx = -half + 0.5; dx < half; dx += 3)
                            {
                                double x = f.LipX + dx, z = f.LipZ + u;
                                onDrop++;
                                double relief = TerrainFeatures.Relief(seed, s, x, z);
                                if (relief != 0)
                                {
                                    Assert.Fail($"seed {seed}: relief {relief} on the {(f.IsCliff ? "cliff" : "drop")} of cell ({i}, {j}) at ({x}, {z})");
                                }
                            }
                        }
                    }
                }
            }
            Assert.Greater(onRun, 50000, "hardly any run snow checked");
            Assert.Greater(onChute, 50000, "hardly any chute floor checked");
            Assert.Greater(onDrop, 50000, "hardly any drop or cliff footprint checked");
        }

        [Test]
        public void Relief_AndRollersNeverOverlap()
        {
            var s = DefaultSettings();
            int rolling = 0;
            foreach (int seed in Seeds)
            {
                for (double x = -1200; x < 1200; x += 10)
                {
                    for (double z = 0; z < 12000; z += 10)
                    {
                        if (TerrainFeatures.RollerWeight(seed, x, z) <= 0) continue;
                        rolling++;
                        double relief = TerrainFeatures.Relief(seed, s, x, z);
                        if (relief != 0) Assert.Fail($"seed {seed}: relief {relief} among the rollers at ({x}, {z})");
                    }
                }
            }
            Assert.Greater(rolling, 100000, "hardly any roller ground checked");
        }

        [Test]
        public void Relief_SwitchesOff()
        {
            var on = DefaultSettings();
            var off = DefaultSettings();
            off.Relief = false;
            var disabled = DefaultSettings();
            disabled.Enabled = false;

            int raised = 0;
            foreach (int seed in Seeds)
            {
                for (int i = 0; i < 30000; i++)
                {
                    double x = (TerrainFeatures.U01(7, i, seed, 1) - 0.5) * 2400;
                    double z = TerrainFeatures.U01(7, i, seed, 2) * 12000;

                    Assert.AreEqual(0.0, TerrainFeatures.Relief(seed, off, x, z), $"relief off, at ({x}, {z})");
                    Assert.AreEqual(0.0, TerrainFeatures.ReliefWeight(seed, off, x, z), $"relief off, at ({x}, {z})");
                    Assert.AreEqual(0.0, TerrainFeatures.Relief(seed, disabled, x, z), $"features off, at ({x}, {z})");

                    // Relief is added last: with it off, every other feature is exactly what it was, and
                    // with it on the height is that plus the relief, bit for bit
                    double relief = TerrainFeatures.Relief(seed, on, x, z);
                    double without = TerrainFeatures.HeightOffset(seed, off, x, z);
                    double with = TerrainFeatures.HeightOffset(seed, on, x, z);
                    Assert.AreEqual(Bits(without + relief), Bits(with), $"seed {seed} at ({x}, {z})");
                    if (relief == 0) Assert.AreEqual(Bits(without), Bits(with), $"seed {seed} at ({x}, {z})");
                    else raised++;
                }
            }
            Assert.Greater(raised, 10000, "hardly any relief to switch off");
        }

        [Test]
        public void Relief_IsZeroBeforeItsStart_AndOnTheGlacier()
        {
            var s = DefaultSettings();
            var off = DefaultSettings();
            off.Relief = false;
            foreach (int seed in Seeds)
            {
                for (double x = -1500; x <= 1500; x += 7)
                {
                    // The spawn's ground, the onboarding park line at chunk (0, 1) among it, is today's
                    for (double z = -300; z <= TerrainFeatures.ReliefStartZ; z += 3)
                    {
                        double relief = TerrainFeatures.Relief(seed, s, x, z);
                        if (relief != 0) Assert.Fail($"seed {seed}: relief {relief} before its start at ({x}, {z})");
                        long with = Bits(TerrainFeatures.HeightOffset(seed, s, x, z));
                        if (with != Bits(TerrainFeatures.HeightOffset(seed, off, x, z))) Assert.Fail($"seed {seed}: height changed at ({x}, {z})");
                    }

                    // Nothing where the chutes have filled in above the town, nor from there to the end of the lap
                    for (double z = 8900; z < CourseMap.CycleStart(1); z += 11)
                    {
                        double relief = TerrainFeatures.Relief(seed, s, x, z);
                        if (relief != 0) Assert.Fail($"seed {seed}: relief {relief} down the course at ({x}, {z})");
                    }
                }
            }
        }

        [Test]
        public void Relief_ShowsUp()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                // The masks leave it room on most of the slope (the brief's weight), and it stands on a
                // good share of the ground once the rollers have taken theirs
                long n = 0, room = 0, weight = 0;
                for (double x = -1200; x < 1200; x += 10)
                {
                    for (double z = 1000; z < 8500; z += 20)
                    {
                        n++;
                        if (TerrainFeatures.ReliefRoom(seed, s, x, z) > 0.05) room++;
                        if (TerrainFeatures.ReliefWeight(seed, s, x, z) > 0.05) weight++;
                    }
                }
                Assert.GreaterOrEqual((double)room / n, 0.40, $"seed {seed}: share of the ground with room for relief");
                Assert.GreaterOrEqual((double)weight / n, 0.15, $"seed {seed}: share of the ground carrying relief");

                // Somewhere in every 2 km, a crest stands 6 m over a gully within one spur spacing of it
                const int columns = 300;          // x every 8 m from -1,200
                const int window = 22;            // 176 m
                var rows = new List<double>();    // the best peak-to-peak of each row, rows every 50 m from 1 km
                var row = new double[columns];
                for (double z = 1000; z < 8500; z += 50)
                {
                    for (int c = 0; c < columns; c++) row[c] = TerrainFeatures.Relief(seed, s, -1200 + 8 * c, z);
                    double best = 0;
                    for (int c = 0; c + window < columns; c++)
                    {
                        double low = row[c], high = row[c];
                        for (int k = 1; k <= window; k++)
                        {
                            low = Math.Min(low, row[c + k]);
                            high = Math.Max(high, row[c + k]);
                        }
                        best = Math.Max(best, high - low);
                    }
                    rows.Add(best);
                }

                for (int first = 0; first + 40 <= rows.Count; first += 5)
                {
                    double best = 0;
                    for (int r = first; r < first + 40; r++) best = Math.Max(best, rows[r]);
                    Assert.GreaterOrEqual(best, 6.0, $"seed {seed}: peak-to-peak from {1000 + 50 * first} m over the next 2 km");
                }
            }
        }

        [Test]
        public void Relief_LeavesHeadroom()
        {
            // The Slopes_StayRideable grid with the relief alone (no structures): the climb keeps about
            // 0.015 of the 0.06 limit for the base noise, which the tests cannot see. The hills have a limit
            // of their own (HillLayoutTests)
            var s = DefaultSettings();
            s.Structures = false;
            s.Hills = false;
            foreach (int seed in Seeds)
            {
                for (double x = -1200; x < 1200; x += 10)
                {
                    for (double z = 0; z < 12000; z += 10)
                    {
                        if (CourseMap.CouloirWall(seed, x, z) > 0) continue;   // steep by design: CourseMapTests
                        if (GlacierLayout.NearCrevasse(seed, s, x, z, 0.6)) continue;     // over a hole there is no snow to ride
                        // A drop's own step is an edge under its cap, not a slope: CliffStepTests checks it
                        if (CliffStep.InStep(seed, s, x, z, 0.5)) continue;
                        if (CanyonLayout.TryAt(seed, s, x, z, 1, out _)) continue;     // steps behind its rock: CanyonShapeTests

                        double gx = TerrainFeatures.HeightOffset(seed, s, x + 0.5, z) - TerrainFeatures.HeightOffset(seed, s, x - 0.5, z);
                        double gz = TerrainFeatures.HeightOffset(seed, s, x, z + 0.5) - TerrainFeatures.HeightOffset(seed, s, x, z - 0.5);
                        double downhillGz = gz - Fall(z);
                        double slope = Math.Sqrt(gx * gx + downhillGz * downhillGz);
                        if (downhillGz > 0.045) Assert.Fail($"seed {seed}: climb {downhillGz} at ({x}, {z})");
                        if (slope >= 0.75) Assert.Fail($"seed {seed}: slope {slope} at ({x}, {z})");
                    }
                }
            }
        }

        [Test]
        public void Relief_LeavesHeadroom_UnderAKeepEdge()
        {
            // A cabin or lodge (StructureLayout.ReliefKeep) ramps the relief out over 96 m along the
            // slope. Put such a ramp (a smoothstep) anywhere, either way round, at any point of it:
            // the climb stays under the limit
            const double keepAlong = 96;
            var s = DefaultSettings();
            s.Structures = false;
            var off = DefaultSettings();
            off.Structures = false;
            off.Relief = false;
            s.Hills = off.Hills = false;
            foreach (int seed in Seeds)
            {
                for (double x = -1200; x < 1200; x += 10)
                {
                    for (double z = 0; z < 12000; z += 10)
                    {
                        double above = TerrainFeatures.Relief(seed, s, x, z - 0.5);
                        double below = TerrainFeatures.Relief(seed, s, x, z + 0.5);
                        if (above == 0 && below == 0) continue;

                        double features = TerrainFeatures.HeightOffset(seed, off, x, z + 0.5) - TerrainFeatures.HeightOffset(seed, off, x, z - 0.5);
                        double relief = 0.5 * (above + below);
                        double steepest = double.MinValue;
                        for (int k = 0; k <= 20; k++)
                        {
                            double t = k / 20.0;
                            double keep = t * t * (3 - 2 * t);
                            double ramp = 6 * t * (1 - t) / keepAlong;
                            steepest = Math.Max(steepest, keep * (below - above) + ramp * Math.Abs(relief));
                        }

                        double climb = features + steepest - Fall(z);
                        if (climb >= 0.06) Assert.Fail($"seed {seed}: climb {climb} under a keep edge at ({x}, {z})");
                    }
                }
            }
        }

        [Test]
        public void Relief_IsContinuous()
        {
            // No steps where a mask hands over: chute lanes (x = 144 + 288k), run tracks (x = 288k),
            // run segments (z = 384k), drop cells (x = 224i, z = 320j), the start and the chutes'
            // fill-in above the glacier
            var s = DefaultSettings();
            const double delta = 1e-7;
            int checks = 0;
            foreach (int seed in Seeds)
            {
                for (double z = 520; z < 8900; z += 3)
                {
                    for (int k = -5; k <= 5; k++)
                    {
                        checks += Across(seed, s, TerrainFeatures.LanePitch * k + TerrainFeatures.LanePitch * 0.5, z, delta);
                        checks += Across(seed, s, RunLayout.TrackPitch * k, z, delta);
                        checks += Across(seed, s, TerrainFeatures.DropCellX * k, z, delta);
                    }
                }

                var lines = new List<double> { TerrainFeatures.ReliefStartZ, TerrainFeatures.ReliefFullZ, 8600, 8900 };
                for (int k = 2; k * RunLayout.SegmentLength < 8900; k++) lines.Add(k * RunLayout.SegmentLength);
                for (int j = 2; j * TerrainFeatures.DropCellZ < 8900; j++) lines.Add(j * TerrainFeatures.DropCellZ);
                foreach (double z in lines)
                {
                    for (double x = -1200; x < 1200; x += 1.5)
                    {
                        double before = TerrainFeatures.Relief(seed, s, x, z - delta);
                        double after = TerrainFeatures.Relief(seed, s, x, z + delta);
                        checks++;
                        if (Math.Abs(after - before) > 1e-5) Assert.Fail($"seed {seed}: relief steps {after - before} at ({x}, {z})");
                    }
                }
            }
            Assert.Greater(checks, 300000);
        }

        private static int Across(int seed, TerrainFeatureSettings s, double x, double z, double delta)
        {
            double left = TerrainFeatures.Relief(seed, s, x - delta, z);
            double right = TerrainFeatures.Relief(seed, s, x + delta, z);
            if (Math.Abs(right - left) > 1e-5) Assert.Fail($"seed {seed}: relief steps {right - left} across x = {x} at z = {z}");
            return 1;
        }

        [Test]
        public void ReliefDropKeep_SeesEveryDropThatReachesIt()
        {
            // ReliefDropKeep skips the drop rows that cannot reach the point; it must give exactly the
            // least keep of all nine cells around it
            var s = DefaultSettings();
            int kept = 0;
            foreach (int seed in Seeds)
            {
                for (double x = -1200; x < 1200; x += 11)
                {
                    for (double z = 1500; z < 9000; z += 7)
                    {
                        int i = (int)Math.Floor(x / TerrainFeatures.DropCellX);
                        int j = (int)Math.Floor(z / TerrainFeatures.DropCellZ);
                        double expected = 1;
                        for (int ii = i - 1; ii <= i + 1; ii++)
                        {
                            for (int jj = j - 1; jj <= j + 1; jj++)
                            {
                                if (TerrainFeatures.TryGetDrop(seed, s, ii, jj, out DropFeature f))
                                {
                                    expected = Math.Min(expected, TerrainFeatures.ReliefDropKeepOf(in f, x, z));
                                }
                            }
                        }

                        double actual = TerrainFeatures.ReliefDropKeep(seed, s, x, z);
                        if (actual != expected) Assert.Fail($"seed {seed}: drop keep {actual}, not {expected}, at ({x}, {z})");
                        if (expected < 1) kept++;
                    }
                }
            }
            Assert.Greater(kept, 50000, "hardly any ground near a drop or cliff checked");
        }

        [Test]
        public void ReliefWeight_IsStyleTimesRoom()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int i = 0; i < 20000; i++)
                {
                    double x = (TerrainFeatures.U01(11, i, seed, 1) - 0.5) * 2400;
                    double z = TerrainFeatures.U01(11, i, seed, 2) * 12000;
                    double style = TerrainFeatures.ReliefStyle(seed, s, x, z);
                    double room = TerrainFeatures.ReliefRoom(seed, s, x, z);
                    double weight = TerrainFeatures.ReliefWeight(seed, s, x, z);
                    Assert.That(style, Is.InRange(0.0, 1.0));
                    Assert.That(room, Is.InRange(0.0, 1.0));
                    Assert.AreEqual(style * room, weight, 1e-12, $"seed {seed} at ({x}, {z})");
                    Assert.LessOrEqual(Math.Abs(TerrainFeatures.Relief(seed, s, x, z)),
                        TerrainFeatures.ReliefSpurHeight + TerrainFeatures.ReliefKnollHeight + 1e-9);
                }
            }
        }

        [Test]
        public void Salts_AreUniqueAndInTheirBlock()
        {
            int[] relief = { TerrainFeatures.SaltReliefSpur, TerrainFeatures.SaltReliefWander, TerrainFeatures.SaltReliefKnoll };
            var salts = new List<int>();
            foreach (Type type in new[] { typeof(TerrainFeatures), typeof(RunLayout), typeof(GlacierLayout), typeof(GlacierMesh), typeof(StructureLayout) })
            {
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    if (field.IsLiteral && field.FieldType == typeof(int) && field.Name.StartsWith("Salt", StringComparison.Ordinal))
                    {
                        salts.Add((int)field.GetRawConstantValue());
                    }
                }
            }

            foreach (int salt in relief)
            {
                Assert.That(salt, Is.InRange(0xB1, 0xB3), "the relief's block");
                Assert.AreEqual(1, salts.FindAll(other => other == salt).Count, $"salt {salt} is used more than once");
            }
        }
    }
}
