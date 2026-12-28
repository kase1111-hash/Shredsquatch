using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The way of a dogsled race, ridden from river to river on a score of mountains: nothing solid, no thin ice, no crevasse and no car's lane
    /// comes near any of the sleds on it, it never turns harder than a sled can, and one lap runs on into the next.
    /// </summary>
    [TestFixture]
    public class DogRaceLineTests
    {
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        /// <summary>What a sled keeps from everything (m).</summary>
        private const double Clear = 1.5;

        private static string At(int seed, int lane, double x, double z)
        {
            CourseSpan at = CourseMap.SpanAt(z);
            return $"seed {seed}, {at.Section} of cycle {at.Cycle} at {z - at.Start:0}, {x - lane * CourseMap.LodgeLanePitch:0.0} off the lane's middle";
        }

        [Test]
        public void WholeLaps_OnManyMountains_AreClear_ForEverySled_AndBendGently()
        {
            var faults = new StringBuilder();
            var trees = new List<TreeLineTree>();
            int found = 0, sharp = 0, steep = 0, looked = 0, wide = 0, laps = 0;
            for (int k = 0; k < 21; k++)
            {
                int seed = 42 + k * 1013, cycle = k % 4, lane = k % 5 - 2;
                DogRaceWay way = new DogRaceWay(seed, Settings, cycle, lane).Finish();
                Assert.AreEqual(0, way.Stuck, "seed " + seed + ": " + way.Describe());
                laps++;
                var ground = new DogRaceGround(seed, Settings, way.Middle);
                int strip = DogRaceGround.StripOf(way.StartZ) - 2;
                double last = double.NaN, was = 0;
                for (int i = 0; i < DogRaceWay.Count - 1; i++)
                {
                    double z = way.StartZ + (i + 0.5) * DogRaceWay.Step, middle = way.X(z, 0, out double slope);
                    while (strip < DogRaceGround.StripOf(z + 30)) ground.Gather(++strip);
                    looked++;
                    if (Math.Abs(slope) > 0.5) steep++;
                    Assert.Less(Math.Abs(slope), 0.8, "too far across the hill: " + At(seed, lane, middle, z));
                    if (!double.IsNaN(last))
                    {
                        Assert.Less(Math.Abs(middle - last), 0.8 * DogRaceWay.Step, "a jump: " + At(seed, lane, middle, z));
                        double bend = Math.Abs(slope - was) / DogRaceWay.Step;
                        if (bend > 0.0165) sharp++;
                        Assert.Less(bend, 0.06, "a kink: " + At(seed, lane, middle, z));
                    }
                    last = middle;
                    was = slope;

                    // Every sled, as far as it is beside the others at all
                    double before = double.NaN;
                    for (int column = DogRaceWay.FirstColumn; column <= DogRaceWay.LastColumn; column++)
                    {
                        double x = way.X(z, column, out _);
                        if (column == 1 && x - middle > DogRaceWay.Beside - 0.2) wide++;
                        if (x == before) continue;
                        before = x;
                        if (!ground.Blocked(x, z, Clear) && !Spoils(seed, x, z, trees)) continue;
                        if (++found < 12) faults.AppendLine("column " + column + ": " + At(seed, lane, x, z));
                    }
                }
            }
            Assert.AreEqual(0, found, faults.ToString());

            // Nearly all of it can be ridden flat out side by side
            Assert.Less(sharp, looked * 0.006, "of " + looked + " places in " + laps + " laps");
            Assert.Less(steep, looked * 0.01);
            Assert.Greater(wide, looked * 0.7);
        }

        /// <summary>A long rail is a wall to a team: the rows of fallen trees between the trunks, the fences over the moguls, the fins and ropes on the ice.</summary>
        [Test]
        public void NoSled_RunsThroughALongRail()
        {
            var rails = new List<RailLineSpec>();
            var faults = new StringBuilder();
            int looked = 0, found = 0;
            for (int k = 0; k < 8; k++)
            {
                int seed = 42 + k * 1013, cycle = k % 4, lane = k % 3 - 1;
                DogRaceWay way = new DogRaceWay(seed, Settings, cycle, lane).Finish();
                rails.Clear();
                RailLineLayout.LinesInRect(seed, Settings, way.Middle - 200, way.StartZ, way.Middle + 200, way.StartZ + DogRaceWay.Count * DogRaceWay.Step, rails);
                foreach (RailLineSpec rail in rails)
                {
                    if (rail.High || rail.Tops != null) continue;
                    for (int i = 0; i + 1 < rail.X.Length; i++)
                    {
                        // The sections built from layouts of their own answer for their own rails
                        CourseSection section = CourseMap.SectionAt(rail.Z[i]);
                        if (section != CourseSection.TreeLine && section != CourseSection.Glacier && section != CourseSection.Moguls && section != CourseSection.Boulders) break;
                        if (i == 0) looked++;
                        for (double t = 0; t <= 1; t += 0.02)
                        {
                            double x = rail.X[i] + (rail.X[i + 1] - rail.X[i]) * t, z = rail.Z[i] + (rail.Z[i + 1] - rail.Z[i]) * t;
                            if (z >= way.StartZ + (DogRaceWay.Count - 2) * DogRaceWay.Step) continue;
                            for (int column = DogRaceWay.FirstColumn; column <= DogRaceWay.LastColumn; column++)
                            {
                                if (Math.Abs(way.X(z, column, out _) - x) < 1.8 && ++found < 12) faults.AppendLine("column " + column + ": " + At(seed, lane, x, z));
                            }
                        }
                    }
                }
            }
            Assert.Greater(looked, 40);
            Assert.AreEqual(0, found, faults.ToString());
        }

        // The layouts' own answers, asked without the race's ground between: thin ice, water, crevasses, walls, trunks and cars
        private static bool Spoils(int seed, double x, double z, List<TreeLineTree> trees)
        {
            CourseSpan at = CourseMap.SpanAt(z);
            double v = z - at.Start;
            switch (at.Section)
            {
                case CourseSection.IceRiver:
                    double off = Math.Abs(x - IceRiverLayout.LineX(seed, at.Cycle, IceRiverLayout.LaneOf(x), v));
                    return IceRiverLayout.BlocksRider(seed, Settings, x, z) || v > 60 && v < 2170 && (off < 44 + Clear || off > 57 - Clear);
                case CourseSection.Lake: return LakeLayout.ThinAt(seed, x - Clear, z) || LakeLayout.ThinAt(seed, x + Clear, z) || LakeLayout.Blocks(seed, Settings, x, z);
                case CourseSection.Couloir: return CourseMap.CouloirWall(seed, x, z) > 1.2 || SnowTunnelHood.HeightAt(seed, x - Clear, z) > 0.4 || SnowTunnelHood.HeightAt(seed, x + Clear, z) > 0.4;
                case CourseSection.TreeLine: return CourseMap.NearestTree(seed, x, z, 4, trees) < 0.3 + Clear;
                case CourseSection.TrickPark: return TrickParkLayout.BlocksRider(seed, Settings, x, z);
                case CourseSection.Lodge: return LodgeLayout.BlocksRider(seed, Settings, x, z);
                case CourseSection.Resort: return ResortLayout.BlocksStone(seed, Settings, x, z, Clear) || v > ResortLayout.StreetFrom && v < ResortLayout.StreetTo && Math.Abs(x - ResortLayout.StreetX(ResortLayout.StreetOf(x))) < ResortLayout.LaneOuter + Clear;
                case CourseSection.Town: return TownLayout.InTrafficLane(seed, x, z, Clear) || TownAlley.Blocks(seed, x, z, Clear);
                case CourseSection.Glacier: return GlacierLayout.NearCrevasse(seed, Settings, x, z, Clear);
                case CourseSection.LightShow: return LightShowLayout.BlocksRider(seed, Settings, x, z);
                default: return CragLayout.Blocks(seed, Settings, x, z, Clear);
            }
        }

        [Test]
        public void OneLap_RunsOnIntoTheNext_AndEverySledWithIt()
        {
            for (int cycle = -1; cycle < 3; cycle++)
            {
                double seam = DogRaceWay.SeamZ(cycle + 1);
                Assert.AreEqual(CourseSection.IceRiver, CourseMap.SectionAt(seam));
                for (int column = -1; column <= 2; column++)
                {
                    Assert.IsTrue(DogRaceLine.TryAt(42, Settings, 0, seam - 1e-4, column, out double x0, out double s0));
                    Assert.IsTrue(DogRaceLine.TryAt(42, Settings, 0, seam + 1e-4, column, out double x1, out double s1));
                    Assert.AreEqual(x0, x1, 0.01, "cycle " + cycle);
                    Assert.AreEqual(s0, s1, 0.02, "cycle " + cycle);
                }
            }
        }

        [Test]
        public void ItRunsDownTheRiversBank_OnTheRacesOwnShoulder()
        {
            for (int cycle = 0; cycle < 3; cycle++)
            {
                int side = DogRaceLine.BankSide(42, cycle, 1);
                Assert.AreEqual(1, Math.Abs(side));
                double start = IceRiverLayout.Start(cycle);
                for (double v = 24; v < 2170; v += 7)
                {
                    double u = side * (DogRaceLine.X(42, Settings, cycle, 1, start + v) - IceRiverLayout.LineX(42, cycle, 1, v));
                    Assert.AreEqual(50, u, 1.2, "cycle " + cycle + " at " + v);
                }
                Assert.AreEqual(3.6, DogRaceLine.Beside(42, Settings, 1, start + 900, 1), 0.05);
                Assert.AreEqual(-3.6, DogRaceLine.Beside(42, Settings, 1, start + 900, -1), 0.05);
            }
        }

        [Test]
        public void ThereIsNoWay_AboveTheFirstRiver_OrWithTheSectionsOff()
        {
            double first = IceRiverLayout.Start(0);
            Assert.IsFalse(DogRaceLine.TryHeading(42, Settings, 0, 0, first - 200, out double degrees));
            Assert.AreEqual(0, degrees);
            Assert.AreEqual(512, DogRaceLine.X(42, Settings, 0, 1, 2000), "the lane's middle");
            Assert.IsFalse(DogRaceLine.TryAt(42, new TerrainFeatureSettings { Sections = false }, 0, first + 100, 0, out _, out _));
            Assert.IsFalse(DogRaceLine.TryAt(42, null, 0, first + 100, 0, out _, out _));
            Assert.IsFalse(DogRaceLine.TryAt(42, Settings, 0, double.NaN, 0, out _, out _));
            Assert.IsTrue(DogRaceLine.TryHeading(42, Settings, 0, 0, first + 5000, out degrees));
            Assert.Less(Math.Abs(degrees), 40);
        }

        [Test]
        public void ItIsTheSame_WhoeverAsksFirst_AndMadeInStepsOrAtOnce()
        {
            double z = DogRaceRules.LapZ(1) - 3000;
            double here = DogRaceLine.XAt(7, Settings, 0, z), ahead = DogRaceLine.XAt(7, Settings, 0, z + 9000);
            // Enough others for the first to be forgotten
            for (int seed = 100; seed < 104; seed++) DogRaceWay.SideOf(seed, 1, 0);
            var again = new DogRaceWay(7, Settings, 0, 0);
            int steps = 0;
            while (!again.Ready)
            {
                again.Advance();
                Assert.Less(++steps, 2000);
            }
            Assert.Greater(steps, 100, "small ones");
            Assert.AreEqual(here, again.X(z, 0, out _), 1e-9);
            Assert.AreNotEqual(here, ahead);
        }

        [Test]
        public void Asking_AllocatesNothing_OnceALapIsWorkedOut()
        {
            double start = IceRiverLayout.Start(0) + 20;
            int steps = 0;
            while (!DogRaceLine.Prepare(42, Settings, 0, start)) Assert.Less(++steps, 5000);
            Assert.IsTrue(DogRaceLine.Prepare(42, Settings, 0, start), "nothing left to do");
            double sum = 0;
            for (int turn = 0; turn < 2; turn++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (double z = start; z < start + 12000; z += 11)
                {
                    sum += DogRaceLine.X(42, Settings, 0, 0, z, 1) + DogRaceLine.SafeKmh(42, Settings, 0, z) + DogRaceLine.Beside(42, Settings, 0, z, 2);
                    DogRaceLine.TryHeading(42, Settings, 0, 0, z, out double degrees);
                    sum += degrees;
                }
                long used = GC.GetAllocatedBytesForCurrentThread() - before;
                if (turn == 1) Assert.AreEqual(0, used);
            }
            Assert.AreNotEqual(0, sum);
        }

        [Test]
        public void ASled_IsAskedToSlowDown_OnlyWhereItWinds()
        {
            double start = IceRiverLayout.Start(0) + 60, slowest = 200;
            int slow = 0, all = 0;
            for (double z = start; z < start + 15000; z += 5)
            {
                double kmh = DogRaceLine.SafeKmh(42, Settings, 0, z);
                Assert.LessOrEqual(kmh, DogRaceLine.TopKmh);
                slowest = Math.Min(slowest, kmh);
                all++;
                if (kmh < DogRaceLine.TopKmh - 1) slow++;
            }
            Assert.Greater(slowest, 38);
            Assert.Less(slow, all * 0.03);
        }

        [Test]
        public void TheStrewnTrees_KeepOff_WhereNoLayoutKnowsOfThem_AndNowhereElse()
        {
            double glacier = CourseMap.SectionStart(CourseSection.Glacier, 1), end = GlacierLayout.FieldEnd(42, GlacierLayout.BandOf(glacier + 10));
            double x = DogRaceLine.XAt(42, Settings, 0, end + 40);
            Assert.IsTrue(DogRaceLine.KeepsClear(42, Settings, x, end + 40));
            Assert.IsTrue(DogRaceLine.KeepsClear(42, Settings, x + 2.5, end + 40));
            Assert.IsFalse(DogRaceLine.KeepsClear(42, Settings, x + 40, end + 40));
            Assert.IsFalse(DogRaceLine.KeepsClear(42, Settings, DogRaceLine.XAt(42, Settings, 0, glacier + 300), glacier + 300), "nothing is strewn over the ice");
            Assert.IsFalse(DogRaceLine.KeepsClear(42, Settings, 0, 5000));
        }
    }
}
