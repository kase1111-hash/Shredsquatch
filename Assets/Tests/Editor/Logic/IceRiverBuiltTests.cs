using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What is built in and on the ice river: the frozen walls stand before the snow's and leave the room of a street between them, the logs
    /// down through the holes, how light the tunnel is, the coins over the bed, and who has ridden all of it.
    /// </summary>
    [TestFixture]
    public class IceRiverBuiltTests
    {
        private static readonly int[] Seeds = { 1, 42, 777, 2026 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        private static IEnumerable<(int seed, int cycle, int lane)> Rivers()
        {
            foreach (int seed in Seeds)
                for (int cycle = 0; cycle < 2; cycle++)
                    for (int lane = -1; lane <= 1; lane++) yield return (seed, cycle, lane);
        }

        [Test]
        public void TheLine_IsSmooth_AndNeverFarFromTheMiddle()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                double last = IceRiverLayout.LineX(seed, cycle, lane, 0), slope = 0;
                for (double v = 1; v < CourseMap.IceRiverLength; v++)
                {
                    double here = IceRiverLayout.LineX(seed, cycle, lane, v);
                    Assert.LessOrEqual(Math.Abs(here - IceRiverLayout.CentreX(seed, cycle, lane, (float)v)), 2.6, $"at {v}");
                    Assert.Less(Math.Abs(here - last), 0.3, "it only sways");
                    Assert.Less(Math.Abs(here - last - slope), 0.02, "without a kink");
                    slope = here - last;
                    last = here;
                }
            }
        }

        [Test]
        public void TheFrozenWalls_StandBeforeTheSnowsWalls_AndLeaveAStreetsWidth()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                foreach (int side in new[] { -1, 1 })
                {
                    for (double v = IceRiverLayout.SheetFrom + 12; v <= 1980; v += 3)
                    {
                        double line = IceRiverLayout.LineX(seed, cycle, lane, v), low = double.NegativeInfinity;
                        for (int k = 0; k < IceRiverLayout.WallPoints; k++)
                        {
                            IceRiverLayout.WallAt(seed, cycle, lane, side, k, v, out double u, out double height);
                            Assert.Greater(height, low, "from the floor up");
                            low = height;
                            Assert.Greater(side * u, v < 280 ? 16.5 : 20.5, $"point {k} at {v:F0}: room to dodge");
                            if (k == 0) Assert.Less(height, IceRiverLayout.BedOffset(seed, cycle, line + u, v), "its foot is under the snow of the floor");
                            else Assert.Greater(height, IceRiverLayout.BedOffset(seed, cycle, line + u, v) + 0.05, $"point {k} at {v:F0}: seen, not behind the snow");
                        }
                        Assert.Greater(low, -IceRiverLayout.SheetThick - 0.5, "up to the ice");
                    }

                    // The bend is ridden: nowhere steeper than a tunnel's bank may be
                    for (int k = 0; k < IceRiverLayout.WallRidden; k++)
                    {
                        IceRiverLayout.WallAt(seed, cycle, lane, side, k, 900, out double u, out double height);
                        IceRiverLayout.WallAt(seed, cycle, lane, side, k + 1, 900, out double far, out double high);
                        Assert.Less((high - height) / Math.Abs(far - u), 0.839, "40 degrees");
                    }
                }
            }
        }

        [Test]
        public void EveryLogDown_LeadsFromTheIceThroughAHoleWithNoOtherLog_OntoTheBed()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                int slides = IceRiverLayout.Slides(seed, cycle, lane);
                Assert.That(slides, Is.InRange(1, 3));
                for (int i = 0; i < slides; i++)
                {
                    RiverSlide slide = IceRiverLayout.Slide(seed, cycle, lane, i);
                    RiverHole h = IceRiverLayout.Hole(seed, cycle, lane, slide.Hole);
                    string what = $"log down {i} of {seed} {cycle} {lane}";
                    Assert.AreEqual(i, h.Slide, what);
                    Assert.AreEqual(-1, h.Log, what);
                    Assert.IsTrue(IceRiverLayout.OnSheet(seed, cycle, lane, slide.TopU, slide.TopV), what + ": from the ice");
                    Assert.That(slide.HeightAt(slide.TopV), Is.InRange(0.1f, 0.3f), what);
                    Assert.That(slide.FootHeight + IceRiverLayout.DepthAt(slide.FootV), Is.InRange(0.1, 0.35), what + ": down to the bed");
                    double foot = slide.X - IceRiverLayout.LineX(seed, cycle, lane, slide.FootV);
                    Assert.LessOrEqual(Math.Abs(foot), 18.01, what + ": not on the wall's bend");
                    // Under the ice with a rider's height to spare by the lower lip
                    Assert.Less(slide.HeightAt(h.V + h.HalfLong) + 2.2, -IceRiverLayout.SheetThick - 0.4, what + ": head under the ice");
                    for (float v = h.V - h.HalfLong; v <= h.V + h.HalfLong; v++)
                        Assert.Less(Math.Abs(slide.X - IceRiverLayout.CentreX(seed, cycle, lane, v) - h.U), h.HalfWide - 1.9, what + ": clear of its sides, though the river moves over by a cell on the way");
                }
                for (int i = 0; i < IceRiverLayout.Logs(seed, cycle, lane); i++)
                {
                    RiverLog log = IceRiverLayout.Log(seed, cycle, lane, i);
                    if (Math.Abs(IceRiverLayout.Hole(seed, cycle, lane, log.Hole).U) > IceRiverLayout.Cell)
                        Assert.LessOrEqual(Math.Abs(log.X - IceRiverLayout.LineX(seed, cycle, lane, log.FootV)), 18.01);
                }
            }
        }

        [Test]
        public void TheShade_LiftsUnderTheHoles_AndAtBothEnds()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                RiverHole h = IceRiverLayout.Hole(seed, cycle, lane, 2), next = IceRiverLayout.Hole(seed, cycle, lane, 3);
                Assert.Less(IceRiverLayout.ShadeAt(seed, cycle, lane, h.V), 0.5f);
                Assert.Greater(IceRiverLayout.ShadeAt(seed, cycle, lane, (h.V + next.V) * 0.5), 0.95f);
                Assert.Less(IceRiverLayout.ShadeAt(seed, cycle, lane, IceRiverLayout.SheetFrom + 2), 0.3f);
                Assert.Less(IceRiverLayout.ShadeAt(seed, cycle, lane, IceRiverLayout.SheetTo - 13), 0.3f);
                float last = IceRiverLayout.ShadeAt(seed, cycle, lane, IceRiverLayout.SheetFrom);
                for (double v = IceRiverLayout.SheetFrom; v < IceRiverLayout.SheetTo; v++)
                {
                    float shade = IceRiverLayout.ShadeAt(seed, cycle, lane, v);
                    Assert.That(shade, Is.InRange(0.2f, 1f));
                    Assert.Less(Math.Abs(shade - last), 0.05f, "it never flips");
                    last = shade;
                }
            }
        }

        [Test]
        public void TheBedsSnow_IsInTheShadeUnderTheIce_AndNowhereElse()
        {
            double start = IceRiverLayout.Start(0);
            float middle = IceRiverLayout.CentreX(42, 0, 0, 900f);
            Assert.AreEqual(1.0, IceRiverLayout.BedShade(42, On, middle, start + 900));
            Assert.AreEqual(1.0, IceRiverLayout.BedShade(42, On, middle + 28, start + 900), "to the foot of the wall");
            Assert.AreEqual(0.0, IceRiverLayout.BedShade(42, On, middle + 32, start + 900), "not on the bank");
            Assert.AreEqual(0.0, IceRiverLayout.BedShade(42, On, 0, start + 120), "nor on the ramp");
            Assert.AreEqual(0.0, IceRiverLayout.BedShade(42, On, 0, start + 2040), "nor past the foot");
            Assert.AreEqual(0.0, IceRiverLayout.BedShade(42, On, 0, 3000));
        }

        [Test]
        public void TheCoinsAbove_LieOnTheIceAndTheLogsAndInTheHoles_EachInOneChunk()
        {
            foreach (int seed in Seeds)
            {
                double start = IceRiverLayout.Start(0), end = start + CourseMap.IceRiverLength;
                var all = new List<RiverCoin>();
                IceRiverLayout.CoinsAbove(seed, -256, start, 256, end, all);
                Assert.That(all.Count, Is.InRange(80, 140));
                foreach (RiverCoin c in all)
                {
                    float v = (float)(c.Z - start), u = (float)(c.X - IceRiverLayout.CentreX(seed, 0, 0, v));
                    string what = $"seed {seed}: ({u}, {v}) at {c.Over}";
                    Assert.That(c.Over, Is.InRange(-12f, 0.4f), what);
                    Assert.Greater(c.Over, -IceRiverLayout.DepthAt(v), what + ": over the snow");
                    if (c.Over == 0f) Assert.IsTrue(IceRiverLayout.OnSheet(seed, 0, 0, u, v), what + ": on the ice");
                    if (c.Over < 0f && c.Over > -IceRiverLayout.SheetThick - 0.5) Assert.GreaterOrEqual(IceRiverLayout.HoleAt(seed, 0, 0, u, v), 0, what + ": in the air of a hole, never in the ice");
                }

                int split = 0;
                for (double z = start - 32; z < end; z += 256)
                {
                    foreach (double x in new[] { -384.0, -128.0, 128.0 })
                    {
                        var part = new List<RiverCoin>();
                        IceRiverLayout.CoinsAbove(seed, x, z, x + 256, z + 256, part);
                        split += part.Count;
                    }
                }
                Assert.AreEqual(all.Count, split, "none twice and none lost");
            }
        }

        [Test]
        public void TheWholeTunnel_IsRiddenOnlyFromItsHeadToItsFoot_UnderTheIce()
        {
            // over: up on the ice between these two places; from: where the rider is first seen
            int Rides(double from, double overFrom, double overTo, double step)
            {
                var ride = new IceRiverRide();
                int done = 0;
                for (double v = from; v < 2200; v += step)
                {
                    RiverLevel level = v < IceRiverLayout.SheetFrom || v > IceRiverLayout.SheetTo ? RiverLevel.None : v >= overFrom && v < overTo ? RiverLevel.Top : RiverLevel.Under;
                    if (ride.Step(v, level)) done++;
                }
                return done;
            }
            Assert.AreEqual(1, Rides(0, -1, -1, 0.7), "all of it, and told once");
            Assert.AreEqual(1, Rides(0, -1, -1, 20), "however seldom anybody looks");
            Assert.AreEqual(0, Rides(0, 900, 960, 0.7), "up a log and down through the next hole");
            Assert.AreEqual(0, Rides(0, 0, 3000, 0.7), "on top");
            Assert.AreEqual(0, Rides(0, 0, 600, 0.7), "down through a hole");
            Assert.AreEqual(0, Rides(700, -1, -1, 0.7), "put down in the middle");

            var again = new IceRiverRide();
            Assert.IsFalse(again.Step(230, RiverLevel.Under));
            Assert.IsFalse(again.Step(1990, RiverLevel.Under), "nobody rides that far between two looks");
        }
    }
}
