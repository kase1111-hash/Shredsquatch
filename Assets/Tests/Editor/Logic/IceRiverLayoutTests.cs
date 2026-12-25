using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ice river: the valley and the bed in the snow, the ice over it with its holes and logs, and who is on
    /// top of it and who under it. Checked over many rivers against what a rider needs of it.
    /// </summary>
    [TestFixture]
    public class IceRiverLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 777, 2026 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        private const double Rider = 2.2;       // a standing rider's height, with some room

        private static IEnumerable<(int seed, int cycle, int lane)> Rivers()
        {
            foreach (int seed in Seeds)
                for (int cycle = 0; cycle < 3; cycle++)
                    for (int lane = -2; lane <= 2; lane++) yield return (seed, cycle, lane);
        }

        // Height of the snow in the section over some fixed level, as drawn without its noise (which is settled here)
        private static double Snow(int seed, int cycle, double x, double v)
        {
            return -CourseMap.Drop(IceRiverLayout.Start(cycle) + v) + IceRiverLayout.BedOffset(seed, cycle, x, v);
        }

        [Test]
        public void APlace_IsInItsLanesRiver_AndNowhereOutsideTheSection()
        {
            double start = IceRiverLayout.Start(1);
            Assert.AreEqual(CourseMap.SectionStart(CourseSection.IceRiver, 1), start);
            Assert.IsTrue(IceRiverLayout.TryAt(42, On, 530f, start + 700, out RiverPlace p));
            Assert.AreEqual(1, p.Cycle);
            Assert.AreEqual(1, p.Lane);
            Assert.AreEqual(700f, p.V, 0.01f);
            Assert.AreEqual(530f, p.CentreX + p.U, 0.01f);
            Assert.AreEqual(IceRiverLayout.CentreX(42, 1, 1, 700f), p.CentreX);

            Assert.IsFalse(IceRiverLayout.TryAt(42, On, 0f, start - 1, out _), "the boulder field");
            Assert.IsFalse(IceRiverLayout.TryAt(42, On, 0f, start + CourseMap.IceRiverLength, out _), "the lake");
            Assert.IsFalse(IceRiverLayout.TryAt(42, On, 0f, 4000, out _), "the mountain");
            Assert.IsFalse(IceRiverLayout.TryAt(42, On, float.NaN, start + 700, out _));
            Assert.IsFalse(IceRiverLayout.TryAt(42, new TerrainFeatureSettings { Sections = false }, 0f, start + 700, out _));
            Assert.IsFalse(IceRiverLayout.TryAt(42, null, 0f, start + 700, out _));
        }

        [Test]
        public void TheMiddle_Sways_ByWholeCells_AndIsStillForTheGauntlet()
        {
            double widest = 0;
            foreach (var (seed, cycle, lane) in Rivers())
            {
                double middle = lane * IceRiverLayout.LanePitch;
                float last = IceRiverLayout.CentreX(seed, cycle, lane, 0f);
                for (float v = 0; v <= CourseMap.IceRiverLength; v += IceRiverLayout.Cell)
                {
                    float x = IceRiverLayout.CentreX(seed, cycle, lane, v);
                    Assert.AreEqual(0.0, x % IceRiverLayout.Cell, 1e-4, "on the snow's grid");
                    Assert.LessOrEqual(Math.Abs(x - last), IceRiverLayout.Cell, $"river {seed} {cycle} {lane}: one cell a row at the most, at {v}");
                    Assert.LessOrEqual(Math.Abs(x - middle), IceRiverLayout.Sway + 1e-3);
                    if (v <= IceRiverLayout.MouthTo || v >= IceRiverLayout.SheetTo) Assert.AreEqual(middle, x, 1e-3, "on the lane at the head and the foot");
                    if (v >= 1160 && v <= 1520) Assert.AreEqual(IceRiverLayout.CentreX(seed, cycle, lane, 1300f), x, "straight past the gauntlet");
                    widest = Math.Max(widest, Math.Abs(x - middle));
                    last = x;
                }
                Assert.AreEqual(0.5f * (IceRiverLayout.CentreX(seed, cycle, lane, 800f) + IceRiverLayout.CentreX(seed, cycle, lane, 804f)),
                    IceRiverLayout.CentreX(seed, cycle, lane, 802f), 1e-3f, "straight from row to row, as the snow is drawn");
            }
            Assert.AreEqual(IceRiverLayout.Sway, widest, 0.01, "some of them swing right out");
        }

        [Test]
        public void TheGround_IsPlainAtBothEnds_AndJoinsFromLaneToLane()
        {
            foreach (int seed in Seeds)
            {
                for (double x = -700; x <= 700; x += 3)
                {
                    Assert.AreEqual(0.0, CourseMap.IceRiverHeight(seed, 1, x, 0));
                    Assert.AreEqual(0.0, CourseMap.IceRiverHeight(seed, 1, x, CourseMap.IceRiverLength));
                }
                for (double v = 0; v < CourseMap.IceRiverLength; v += 7)
                {
                    foreach (double border in new[] { -256.0, 256.0, 768.0 })
                    {
                        Assert.AreEqual(IceRiverLayout.BedOffset(seed, 1, border - 1e-6, v), IceRiverLayout.BedOffset(seed, 1, border, v), 1e-6, $"between two rivers at {v}");
                    }
                }
            }
        }

        [Test]
        public void TheValley_LeadsToTheRiver()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                for (double v = 260; v <= 2040; v += 20)
                {
                    double middle = IceRiverLayout.CentreX(seed, cycle, lane, (float)v);
                    foreach (int side in new[] { -1, 1 })
                    {
                        double last = IceRiverLayout.BedOffset(seed, cycle, middle + side * IceRiverLayout.BankHalf, v);
                        Assert.That(last, Is.InRange(0.0, 0.19), "the bank is level with the top of the ice");
                        for (double u = 40; u <= 200; u += 8)
                        {
                            double h = IceRiverLayout.BedOffset(seed, cycle, middle + side * u, v);
                            Assert.Greater(h, last, $"the ground rises away from the river ({u} at {v})");
                            Assert.Less((h - last) / 8, 0.12, "gently");
                            last = h;
                        }
                        Assert.AreEqual(IceRiverLayout.ValleyRise, last, 0.1);
                    }
                }
            }
        }

        [Test]
        public void EveryWayDown_AlwaysFalls()
        {
            // The bed from the ramp to the foot, the ice, and the banks: whoever has stopped starts again
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (double v = 0; v < CourseMap.IceRiverLength; v += 4)
                    {
                        foreach (double u in new[] { -250.0, -120, -48, -12, 0, 12, 48, 120, 250 })
                        {
                            // Along the river: the banks as the valley runs, the bed as it lies
                            double fall = (CourseMap.Drop(IceRiverLayout.Start(cycle) + v + 4) - CourseMap.Drop(IceRiverLayout.Start(cycle) + v)
                                + IceRiverLayout.Shape(u, v) - IceRiverLayout.Shape(u, v + 4)) / 4;
                            Assert.GreaterOrEqual(fall, 0.04 - 1e-9, $"across {u} at {v}");
                            Assert.Less(fall, 0.42, $"across {u} at {v}: no steeper than the couloir");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheSides_AreSlopesToRideOrWalls_NeverAStepBetween()
        {
            // From one of the snow's vertices to the next across the slope
            int between = 0, rivers = 0;
            foreach (var (seed, cycle, lane) in Rivers())
            {
                rivers++;
                double middle = lane * IceRiverLayout.LanePitch;
                for (double v = 0; v < CourseMap.IceRiverLength; v += 4)
                {
                    // But for the few rows where the one becomes the other
                    double depth = IceRiverLayout.DepthAt(v);
                    if (depth > IceRiverLayout.GentleDepth && depth < IceRiverLayout.SheerDepth)
                    {
                        between++;
                        continue;
                    }

                    double last = IceRiverLayout.BedOffset(seed, cycle, middle - 72, v);
                    for (double x = middle - 68; x <= middle + 72; x += 4)
                    {
                        double h = IceRiverLayout.BedOffset(seed, cycle, x, v), step = Math.Abs(h - last);
                        Assert.IsFalse(step > 0.95 * IceRiverLayout.Cell && step < 7, $"river {seed} {cycle} {lane}: a step of {step:F1} m at {v}");
                        last = h;
                    }
                }
            }
            Assert.LessOrEqual(between, 13 * rivers, "at the head and the foot together");
        }

        [Test]
        public void TheTunnel_IsAsWideAndHighAsAStreet_FromTheHeadToTheFoot()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                double start = IceRiverLayout.Start(cycle);
                for (float v = 220; v < 1980; v += 4)
                {
                    float middle = IceRiverLayout.CentreX(seed, cycle, lane, v);
                    double half = v < IceRiverLayout.MouthTo ? IceRiverLayout.MouthBedHalf : IceRiverLayout.BedHalf;
                    for (float u = -27f; u <= 27f; u += 6f)
                    {
                        if (Math.Abs(u) > half) continue;
                        if (IceRiverLayout.HoleAt(seed, cycle, lane, u, v) >= 0) continue;
                        Assert.IsTrue(IceRiverLayout.TryCeiling(seed, On, middle + u, start + v, out float room), $"ice over ({u}, {v})");
                        Assert.AreEqual(IceRiverLayout.Depth - IceRiverLayout.SheetThick, room, 0.01, $"room at ({u}, {v})");
                    }
                }
            }
        }

        [Test]
        public void TheHead_OffersBothWays()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                double start = IceRiverLayout.Start(cycle);
                float middle = lane * (float)IceRiverLayout.LanePitch;

                // Under it: the ramp goes in with headroom to spare
                for (float u = -18f; u <= 18f; u += 6f)
                {
                    Assert.IsTrue(IceRiverLayout.TryCeiling(seed, On, middle + u, start + IceRiverLayout.SheetFrom, out float room));
                    Assert.Greater(room, 4 * Rider, $"under the front edge at {u}");
                    Assert.IsFalse(IceRiverLayout.TryTop(seed, On, middle + u, start + IceRiverLayout.SheetFrom - 1, out _), "and none before it");
                }

                // Over it: the shoulders either side of the ramp are level to its front edge, and it lies on them there
                foreach (float u in new[] { -33f, -30f, 30f, 33f })
                {
                    for (float v = 140; v < IceRiverLayout.MouthTo; v += 4)
                    {
                        double h = IceRiverLayout.BedOffset(seed, cycle, middle + u, v);
                        Assert.That(h, Is.InRange(-1e-9, 0.35), $"the shoulder at ({u}, {v})");
                    }
                }

                // From a shoulder on to the ice: solid from the first metre as far in as the hole-free start goes
                for (float v = IceRiverLayout.SheetFrom; v < 300; v += 4)
                {
                    for (float u = -26f; u <= 26f; u += 4f) Assert.IsTrue(IceRiverLayout.OnSheet(seed, cycle, lane, u, v), $"({u}, {v})");
                }
            }
        }

        [Test]
        public void TheIce_IsLevelWithTheBanks_AndLiesInTheirEdges()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                double start = IceRiverLayout.Start(cycle);
                for (float v = IceRiverLayout.SheetFrom; v < 1980; v += 11)
                {
                    float middle = IceRiverLayout.CentreX(seed, cycle, lane, v);
                    for (float u = -40; u <= 40; u += 1)
                    {
                        float x = middle + u;
                        double bed = IceRiverLayout.BedOffset(seed, cycle, x, v);
                        bool ice = IceRiverLayout.TryTop(seed, On, x, start + v, out float rise);
                        if (ice) Assert.AreEqual(0.0, bed + rise, 0.02, $"the top is the plain slope ({u}, {v})");
                        else Assert.AreEqual(0f, rise);
                        if (Math.Abs(u) > IceRiverLayout.SheetHalf) Assert.IsFalse(ice);
                        if (Math.Abs(u) == IceRiverLayout.SheetHalf) Assert.GreaterOrEqual(bed, -1e-6, "its edge is in the bank's snow, never in the air");
                    }
                }
            }
        }

        [Test]
        public void TheFoot_IsABrokenEdge_WithTheBedStillDeepUnderIt()
        {
            var ends = new HashSet<float>();
            foreach (var (seed, cycle, lane) in Rivers())
            {
                for (float u = -33f; u <= 33f; u += 4f)
                {
                    float end = IceRiverLayout.SheetEnd(seed, cycle, lane, u);
                    Assert.That(end, Is.InRange(IceRiverLayout.SheetTo - IceRiverLayout.BreakCells * IceRiverLayout.Cell, IceRiverLayout.SheetTo));
                    Assert.AreEqual(0f, end % IceRiverLayout.Cell, "whole cells");
                    Assert.IsTrue(IceRiverLayout.OnSheet(seed, cycle, lane, u, end - 0.5f));
                    Assert.IsFalse(IceRiverLayout.OnSheet(seed, cycle, lane, u, end));
                    Assert.Greater(IceRiverLayout.DepthAt(end), IceRiverLayout.SheetThick + 4 * Rider, "out from under it at full height");
                    ends.Add(end);
                }
            }
            Assert.AreEqual(IceRiverLayout.BreakCells + 1, ends.Count, "ragged");
            Assert.AreEqual(0.0, IceRiverLayout.DepthAt(IceRiverLayout.RiseTo));
        }

        [Test]
        public void TheHoles_AreWholeCells_LeftAndRightInTurn_AndNoneByTheGauntlet()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                int count = IceRiverLayout.Holes(seed, cycle, lane);
                Assert.AreEqual(IceRiverLayout.HoleCount, count);
                float side = 0, bottom = IceRiverLayout.SheetFrom + 40;
                for (int i = 0; i < count; i++)
                {
                    RiverHole h = IceRiverLayout.Hole(seed, cycle, lane, i);
                    string what = $"hole {i} of {seed} {cycle} {lane}";
                    Assert.That(2 * h.HalfWide, Is.InRange(12f, 16f), what);
                    Assert.That(2 * h.HalfLong, Is.InRange(20f, 28f), what);
                    Assert.AreEqual(0f, 2 * h.HalfLong % IceRiverLayout.Cell, what);
                    Assert.AreEqual(0f, (h.V - h.HalfLong) % IceRiverLayout.Cell, what + ": its lips on rows of the snow's grid");
                    Assert.AreEqual(0f, (h.U - h.HalfWide) % IceRiverLayout.Cell, 1e-3f, what + ": its sides on the grid");
                    Assert.LessOrEqual(Math.Abs(h.U), 18f, what);
                    Assert.Less(Math.Abs(h.U) + h.HalfWide, IceRiverLayout.BedHalf, what + ": nobody falls on a wall");
                    if (i > 0) Assert.Less(side * h.U, 0f, what + ": on the other side");
                    side = h.U;
                    Assert.Greater(h.V - h.HalfLong, bottom + 70, what + ": room to choose again");
                    bottom = h.V + h.HalfLong;
                    Assert.IsTrue(bottom <= IceRiverLayout.NoHolesFrom || h.V - h.HalfLong >= IceRiverLayout.NoHolesTo, what);
                    Assert.Less(bottom, IceRiverLayout.SheetTo - 60, what);
                    Assert.AreEqual(i, IceRiverLayout.HoleAt(seed, cycle, lane, h.U, h.V));
                    Assert.IsFalse(IceRiverLayout.OnSheet(seed, cycle, lane, h.U, h.V));
                    Assert.IsTrue(IceRiverLayout.OnSheet(seed, cycle, lane, h.U, h.V + h.HalfLong + 1), what + ": ice below its lip");

                    // A way past it at speed
                    Assert.Greater(IceRiverLayout.BankHalf + Math.Abs(h.U) - h.HalfWide, 24f, what);
                }
            }
        }

        [Test]
        public void EveryLog_LeadsFromTheBedUpThroughItsHole_OnToTheIce()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                int logs = IceRiverLayout.Logs(seed, cycle, lane);
                Assert.That(logs, Is.InRange(4, 5), "every second hole");
                double start = IceRiverLayout.Start(cycle);
                for (int i = 0; i < logs; i++)
                {
                    RiverLog log = IceRiverLayout.Log(seed, cycle, lane, i);
                    RiverHole h = IceRiverLayout.Hole(seed, cycle, lane, log.Hole);
                    string what = $"log {i} of {seed} {cycle} {lane}";
                    Assert.AreEqual(i, h.Log, what);
                    Assert.That(log.TipV - log.FootV, Is.InRange(45f, 70f), what);
                    Assert.That(log.HeightAt(h.V + h.HalfLong), Is.InRange(0.08f, 0.3f), what + ": just over the lower lip");
                    Assert.That(log.TipHeight, Is.InRange(0.1f, 0.3f), what);
                    Assert.Greater(log.TipV, h.V + h.HalfLong, what);

                    // Its foot on the bed, to be met on the flat
                    double foot = log.FootHeight + IceRiverLayout.DepthAt(log.FootV);
                    Assert.That(foot, Is.InRange(0.2, 0.6), what);
                    Assert.Less(Math.Abs(log.FootU) + 6, IceRiverLayout.BedHalf, what);
                    Assert.AreEqual(log.X, IceRiverLayout.CentreX(seed, cycle, lane, log.FootV) + log.FootU, 1e-2f);
                    Assert.AreEqual(log.X, IceRiverLayout.CentreX(seed, cycle, lane, log.TipV) + log.TipU, 1e-2f);

                    // It never climbs, however little it falls
                    for (float v = log.FootV; v < log.TipV - 2; v += 2)
                    {
                        double fall = CourseMap.Drop(start + v + 2) - CourseMap.Drop(start + v) - (log.HeightAt(v + 2) - log.HeightAt(v));
                        Assert.That(fall / 2, Is.InRange(-0.02, 0.05), what + ": nearly level");
                    }

                    // Whoever rides it goes under the hole's upper lip and out between its sides
                    float lip = h.V - h.HalfLong;
                    Assert.Less(log.HeightAt(lip) + Rider, -IceRiverLayout.SheetThick, what + ": head under the ice");
                    for (float v = lip; v <= h.V + h.HalfLong; v += 1)
                    {
                        // The hole is a rectangle in lane coordinates: its sides move with the river
                        double u = log.X - IceRiverLayout.CentreX(seed, cycle, lane, v);
                        Assert.Less(Math.Abs(u - h.U), h.HalfWide - 2.5, what + ": clear of its sides");
                    }
                }
                for (int i = 0; i < IceRiverLayout.Holes(seed, cycle, lane); i++)
                {
                    int log = IceRiverLayout.Hole(seed, cycle, lane, i).Log;
                    if (log >= 0) Assert.AreEqual(i, IceRiverLayout.Log(seed, cycle, lane, log).Hole);
                }
            }
        }

        [Test]
        public void TheLevel_IsUnderOrOnTop_ByTheIceOverAPlace()
        {
            const int seed = 42;
            double start = IceRiverLayout.Start(0);
            float middle = IceRiverLayout.CentreX(seed, 0, 0, 1300f);
            double z = start + 1300;

            // The snow is at any height the caller measures from
            foreach (float ground in new[] { -3000f, 0f, 512f })
            {
                Assert.AreEqual(RiverLevel.Under, IceRiverLayout.LevelAt(seed, On, middle, ground, z, ground), "on the bed");
                Assert.AreEqual(RiverLevel.Under, IceRiverLayout.LevelAt(seed, On, middle, ground + 8f, z, ground), "jumping in the tunnel");
                Assert.AreEqual(RiverLevel.Top, IceRiverLayout.LevelAt(seed, On, middle, ground + 12f, z, ground), "on the ice");
                Assert.AreEqual(RiverLevel.Top, IceRiverLayout.LevelAt(seed, On, middle, ground + 20f, z, ground), "in the air over it");
                Assert.AreEqual(RiverLevel.None, IceRiverLayout.LevelAt(seed, On, middle + 60f, ground, z, ground), "on the bank");
                Assert.AreEqual(RiverLevel.None, IceRiverLayout.LevelAt(seed, On, middle, ground, start + 100, ground), "on the ramp");
                Assert.AreEqual(RiverLevel.None, IceRiverLayout.LevelAt(seed, On, middle, ground, start + 2100, ground), "past the foot");
                Assert.AreEqual(RiverLevel.None, IceRiverLayout.LevelAt(seed, On, middle, ground, 4000, ground), "on the mountain");
            }

            RiverHole h = IceRiverLayout.Hole(seed, 0, 0, 0);
            float x = IceRiverLayout.CentreX(seed, 0, 0, h.V) + h.U;
            Assert.AreEqual(RiverLevel.Top, IceRiverLayout.LevelAt(seed, On, x, 12f, start + h.V, 0f), "over a hole");
            Assert.AreEqual(RiverLevel.Under, IceRiverLayout.LevelAt(seed, On, x, 6f, start + h.V, 0f), "fallen through it");
        }

        [Test]
        public void ARider_IsStoodUp_OffTheWallsAndTheLogs()
        {
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(0);
                int moved = 0;
                for (double v = 1; v < CourseMap.IceRiverLength; v += 9)
                {
                    for (double x = -120; x <= 120; x += 1.5)
                    {
                        double open = IceRiverLayout.NearestOpenX(seed, x, start + v);
                        if (!IceRiverLayout.BlocksRider(seed, On, x, start + v))
                        {
                            Assert.AreEqual(x, open);
                            continue;
                        }
                        moved++;
                        Assert.IsFalse(IceRiverLayout.BlocksRider(seed, On, open, start + v), $"from ({x}, {v}) to {open}");
                        Assert.Less(Math.Abs(open - x), 14);       // round a log, or a piece of clear ice (ClearIceLayout)
                    }
                }
                Assert.Greater(moved, 500);
                Assert.IsFalse(IceRiverLayout.BlocksRider(seed, On, IceRiverLayout.CentreX(seed, 0, 0, 1300f), start + 1300), "the bed is open snow");
                Assert.AreEqual(5.0, IceRiverLayout.NearestOpenX(seed, 5, 3000));
            }
        }

        [Test]
        public void TheRiver_IsKeptFree_AndItsSectionOfParkLines()
        {
            double start = IceRiverLayout.Start(0);
            Assert.IsTrue(TerrainFeatures.IsReserved(42, On, IceRiverLayout.CentreX(42, 0, 0, 900f) + 38, start + 900), "the ice's edge");
            Assert.IsFalse(IceRiverLayout.IsReserved(42, On, IceRiverLayout.CentreX(42, 0, 0, 900f) + 60, start + 900), "the valley's side");
            Assert.IsTrue(TerrainFeatures.BlocksPark(42, On, 200, start + 900));
            Assert.IsTrue(SectionLayouts.Blocks(42, On, IceRiverLayout.CentreX(42, 0, 0, 900f), start + 900), "no pickups in the river");
            var off = new TerrainFeatureSettings { Sections = false };
            Assert.IsFalse(IceRiverLayout.IsReserved(42, off, 0, start + 900) || IceRiverLayout.BlocksPark(42, off, 0, start + 900)
                || IceRiverLayout.Blocks(42, off, 0, start + 900) || IceRiverLayout.BlocksRider(42, off, 0, start + 900));
        }

        [Test]
        public void TheCoins_LieOnTheBed_ClearOfWallsAndLogs_EachInOneChunk()
        {
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(0), end = start + CourseMap.IceRiverLength;
                var all = new List<TerrainFeatures.TrailCoin>();
                IceRiverLayout.CoinsInRect(seed, -256, start, 256, end, all);
                Assert.That(all.Count, Is.InRange(35, 60));
                foreach (TerrainFeatures.TrailCoin c in all)
                {
                    Assert.IsFalse(IceRiverLayout.BlocksRider(seed, On, c.X, c.Z), $"seed {seed}: a coin in the way at ({c.X}, {c.Z - start})");
                    double v = c.Z - start;
                    if (v > 90) Assert.Less(IceRiverLayout.BedOffset(seed, 0, c.X, v), -1, "down the ramp and on the bed");
                }

                int split = 0;
                for (double z = start; z < end; z += 256)
                {
                    foreach (double x in new[] { -256.0, 0.0 })
                    {
                        var part = new List<TerrainFeatures.TrailCoin>();
                        IceRiverLayout.CoinsInRect(seed, x, z, x + 256, z + 256, part);
                        split += part.Count;
                    }
                }
                Assert.AreEqual(all.Count, split, "none twice and none lost");
            }
        }

        [Test]
        public void ARiver_IsTheSame_OnAnyThread_InAnyOrder()
        {
            const int points = 4000;
            var alone = new double[points];
            double Ask(int k)
            {
                int seed = Seeds[k % Seeds.Length], lane = k % 41 - 20;
                double v = 220 + k * 7.3 % 1700;
                RiverHole h = IceRiverLayout.Hole(seed, k % 5, lane, k % 9);
                return IceRiverLayout.BedOffset(seed, k % 5, lane * 512.0 + k % 60 - 30, v) + h.U * 3 + h.V + IceRiverLayout.CentreX(seed, k % 5, lane, (float)v);
            }
            for (int k = 0; k < points; k++) alone[k] = Ask(k);
            var together = new double[points];
            Parallel.For(0, points, k => together[points - 1 - k] = Ask(points - 1 - k));
            CollectionAssert.AreEqual(alone, together);
        }
    }
}
