using System;
using NUnit.Framework;
using Shredsquatch.Lifts;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A lift line seated on the snow: the cables' parabola, the towers raised just enough to keep
    /// the chairs clear of a bump, waiting for unloaded snow, the carriers round the loop and the
    /// grind points along each span.
    /// </summary>
    [TestFixture]
    public class LiftPathTests
    {
        // A chairlift at x 100, side +1: supports every 60 m from z 1000
        private static LiftLine Chair(int supports = 6, double spacing = 60)
        {
            var z = new double[supports];
            for (int i = 0; i < supports; i++) z[i] = 1000 + spacing * i;
            return new LiftLine(LiftKind.Chairlift, 0, 2, 1, 100, z, new int[0], 0.25, 1);
        }

        private static LiftLine Gondola()
        {
            var z = new double[9];
            for (int i = 0; i < z.Length; i++) z[i] = 2000 + 110 * i;
            return new LiftLine(LiftKind.Gondola, 0, 0, -1, 130, z, new int[0], 0.5, 2);
        }

        // The snow falls 0.25 m a metre downhill
        private static bool Slope(double x, double z, out double y)
        {
            y = -0.25 * z;
            return true;
        }

        private static LiftPath Seated(LiftLine line, GroundSampler ground)
        {
            var path = new LiftPath(line);
            while (!path.Complete) Assert.IsTrue(path.SeatNext(ground));
            return path;
        }

        [Test]
        public void Parabola_MeetsTheSeats_AndSags()
        {
            LiftLine line = Chair();
            LiftPath path = Seated(line, Slope);
            Assert.AreEqual(LiftPath.ChairTerminalSeat, path.Height(0), 1e-9);
            Assert.That(path.Height(line.SupportZ.Count - 1), Is.InRange(LiftPath.ChairTerminalSeat, LiftPath.ChairSeatMax));
            for (int i = 1; i < line.SupportZ.Count - 1; i++) Assert.That(path.Height(i), Is.InRange(LiftPath.ChairSeat - 1e-9, LiftPath.ChairSeatMax + 1e-9));

            for (int j = 0; j < line.Spans; j++)
            {
                double za = line.SupportZ[j], zb = line.SupportZ[j + 1];
                Assert.AreEqual(path.SeatY(j), path.CableY(za), 1e-9);
                Assert.AreEqual(path.SeatY(j + 1), path.CableY(zb), 1e-9);
                double mid = 0.5 * (path.SeatY(j) + path.SeatY(j + 1)) - path.CableY(0.5 * (za + zb));
                Assert.AreEqual(LiftPath.ChairSagRatio * (zb - za), mid, 1e-9);
                Assert.AreEqual(mid, path.Sag(j), 1e-9);
                Assert.AreEqual(path.CableY(za + 7, true), path.CableY(za + 7, false));
            }
            Assert.IsNaN(path.CableY(line.TopZ - 1));
            Assert.IsNaN(path.CableY(line.BottomZ + 1));
            Assert.AreEqual(-1, path.SpanAt(line.BottomZ + 1));
            Assert.AreEqual(2, path.SpanAt(line.SupportZ[2] + 1));
        }

        [Test]
        public void SeatNext_RaisesOnlyTheLowerEnd_ToKeepClearance()
        {
            LiftLine line = Chair();

            // A 4 m bump near the middle of span 2 (between supports 2 and 3), its peak on a sample
            GroundSampler bump = (double x, double z, out double y) =>
            {
                y = -0.25 * z + 4 * Math.Max(0, 1 - Math.Abs(z - 1152) / 12);
                return true;
            };
            LiftPath flat = Seated(line, Slope);
            LiftPath raised = Seated(line, bump);

            for (int i = 0; i <= 2; i++) Assert.AreEqual(flat.SeatY(i), raised.SeatY(i), 1e-9, "the upper end stays");
            Assert.AreEqual(LiftPath.ChairSeat, flat.Height(3), 1e-9);
            Assert.Greater(raised.Height(3), flat.Height(3) + 0.5, "the lower end rises");
            Assert.LessOrEqual(raised.Height(3), LiftPath.ChairSeatMax + 1e-9);

            for (double z = line.SupportZ[2]; z <= line.SupportZ[3]; z += 1)
            {
                bump(line.UpCableX, z, out double snow);
                Assert.GreaterOrEqual(raised.CableY(z) - snow, LiftPath.ChairMinClear - 0.05, $"z {z}");
            }

            // A bump too tall to clear: the tower stops at its tallest
            GroundSampler wall = (double x, double z, out double y) =>
            {
                y = -0.25 * z + 30 * Math.Max(0, 1 - Math.Abs(z - 1152) / 12);
                return true;
            };
            LiftPath tallest = Seated(line, wall);
            Assert.AreEqual(LiftPath.ChairSeatMax, tallest.Height(3), 1e-9);
        }

        [Test]
        public void SeatNext_WaitsForSnow()
        {
            LiftLine line = Chair();
            var path = new LiftPath(line);
            GroundSampler none = (double x, double z, out double y) =>
            {
                y = 0;
                return false;
            };
            Assert.IsFalse(path.SeatNext(none));
            Assert.AreEqual(0, path.SeatedCount);
            Assert.IsFalse(path.SeatNext(null));

            // Snow loaded only above z 1130: supports 0-2 seat, support 3 waits
            GroundSampler upper = (double x, double z, out double y) =>
            {
                y = -0.25 * z;
                return z <= 1130;
            };
            while (path.SeatNext(upper)) { }
            Assert.AreEqual(3, path.SeatedCount);
            Assert.IsFalse(path.Complete);
            Assert.AreEqual(0, path.FillSpanPoints(2, true, 0.06, new double[3 * LiftPath.MaxSpanPoints]));
            Assert.Greater(path.FillSpanPoints(1, true, 0.06, new double[3 * LiftPath.MaxSpanPoints]), 1);

            while (path.SeatNext(Slope)) { }
            Assert.IsTrue(path.Complete);
            Assert.IsFalse(path.SeatNext(Slope));
        }

        [Test]
        public void SkipTo_StartsTheLineAtATower_WhenItsTopIsOutOfReach()
        {
            LiftLine line = Chair();
            GroundSampler lower = (double x, double z, out double y) =>
            {
                y = -0.25 * z;
                return z >= line.SupportZ[2] - 1;
            };
            var path = new LiftPath(line);
            Assert.IsFalse(path.SeatNext(lower), "the top has no snow");
            Assert.IsFalse(path.SkipTo(line.SupportZ.Count - 1), "never at the bottom terminal");
            Assert.IsTrue(path.SkipTo(2));
            Assert.AreEqual(0, path.SeatedCount);

            while (path.SeatNext(lower)) { }
            Assert.IsTrue(path.Complete);
            Assert.AreEqual(2, path.First);
            Assert.AreEqual(line.SupportZ.Count - 2, path.SeatedCount);
            Assert.AreEqual(LiftPath.ChairSeat, path.Height(2), 1e-9, "it starts at a tower's height");

            Assert.IsNaN(path.CableY(line.SupportZ[2] - 1), "no cable above the first tower");
            Assert.AreEqual(path.SeatY(2), path.CableY(line.SupportZ[2]), 1e-9);
            Assert.AreEqual(3, path.SpanAt(line.SupportZ[3] + 1));
            var points = new double[3 * LiftPath.MaxSpanPoints];
            Assert.AreEqual(0, path.FillSpanPoints(1, true, 0.06, points));
            Assert.Greater(path.FillSpanPoints(2, true, 0.06, points), 1);
            Assert.AreEqual(line.SupportZ[2], points[2], 1e-9, "the grind line starts at the first tower");
            Assert.IsFalse(path.SkipTo(3), "too late once it is seated");
        }

        [Test]
        public void Carriers_GoDownTheDownCable_AndUpTheUpCable()
        {
            foreach (LiftLine line in new[] { Chair(), Gondola() })
            {
                var path = new LiftPath(line);
                double length = line.BottomZ - line.TopZ;
                Assert.AreEqual(2 * length + 2 * Math.PI * line.Gauge, path.LoopLength, 1e-9);
                Assert.AreEqual(Math.Max(1, (int)Math.Round(path.LoopLength / line.CarrierSpacing)), path.CarrierCount);
                Assert.AreEqual(path.LoopLength / path.CarrierCount, path.CarrierGap, 1e-9);

                Assert.IsTrue(path.CarrierAt(10, out double z, out bool up));
                Assert.AreEqual(line.TopZ + 10, z, 1e-9);
                Assert.IsFalse(up);
                Assert.IsFalse(path.CarrierAt(length + 1, out z, out _), "round the bottom wheel");
                Assert.AreEqual(line.BottomZ, z);
                Assert.IsTrue(path.CarrierAt(length + Math.PI * line.Gauge + 10, out z, out up));
                Assert.AreEqual(line.BottomZ - 10, z, 1e-9);
                Assert.IsTrue(up);
                Assert.IsFalse(path.CarrierAt(path.LoopLength - 1, out _, out _), "round the top wheel");

                // They move at the line's speed and stay their gap apart
                for (int k = 0; k < path.CarrierCount; k++)
                {
                    double s0 = path.CarrierS(k, 3.0), s1 = path.CarrierS(k, 3.5);
                    double moved = (s1 - s0 + path.LoopLength) % path.LoopLength;
                    Assert.AreEqual(line.CarrierSpeed * 0.5, moved, 1e-6);
                    double gap = (path.CarrierS((k + 1) % path.CarrierCount, 3.0) - s0 + path.LoopLength) % path.LoopLength;
                    Assert.AreEqual(path.CarrierGap, gap, 1e-6);
                    Assert.That(s0, Is.InRange(0.0, path.LoopLength));
                }
            }
        }

        [Test]
        public void GrindPoints_FollowTheCable_AndExtendWithoutMovingTheFirstOnes()
        {
            foreach (LiftLine line in new[] { Chair(8, 90), Gondola() })
            {
                var path = new LiftPath(line);
                var xyz = new double[3 * LiftPath.MaxSpanPoints];
                var first = new double[3 * LiftPath.MaxSpanPoints];
                Assert.IsTrue(path.SeatNext(Slope));
                Assert.IsTrue(path.SeatNext(Slope));
                int firstCount = path.FillSpanPoints(0, true, 0.06, first);
                Assert.Greater(firstCount, 1);
                while (path.SeatNext(Slope)) { }

                double sag = path.SagRatio;
                double lastZ = double.NegativeInfinity;
                for (int j = 0; j < line.Spans; j++)
                {
                    int count = path.FillSpanPoints(j, j % 2 == 0, 0.06, xyz);
                    Assert.That(count, Is.InRange(2, LiftPath.MaxSpanPoints));
                    double cableX = j % 2 == 0 ? line.UpCableX : line.DownCableX;
                    double za = line.SupportZ[j] + (j == 0 ? LiftPath.TopGap : 0);
                    double zb = line.SupportZ[j + 1] - (j + 1 == line.Spans ? LiftPath.BottomGap : 0);
                    Assert.AreEqual(za, xyz[2], 1e-9);
                    Assert.AreEqual(zb, xyz[3 * (count - 1) + 2], 1e-9);
                    Assert.GreaterOrEqual(xyz[2], lastZ - 1e-9, "the spans chain end to start");
                    lastZ = xyz[3 * (count - 1) + 2];

                    for (int k = 0; k < count; k++)
                    {
                        Assert.AreEqual(cableX, xyz[3 * k], 1e-9);
                        Assert.AreEqual(path.CableY(xyz[3 * k + 2]) + 0.06, xyz[3 * k + 1], 1e-9);
                        if (k == 0) continue;

                        // Each straight piece: at most 15 m and within 8 cm of the cable
                        double piece = xyz[3 * k + 2] - xyz[3 * (k - 1) + 2];
                        Assert.Greater(piece, 0);
                        Assert.LessOrEqual(piece, LiftPath.MaxPieceLength + 1e-9);
                        double midZ = xyz[3 * k + 2] - piece / 2;
                        double chord = 0.5 * (xyz[3 * k + 1] + xyz[3 * (k - 1) + 1]);
                        Assert.LessOrEqual(Math.Abs(chord - (path.CableY(midZ) + 0.06)), LiftPath.MaxChordError, $"span {j} piece {k}");
                    }
                    Assert.Greater(sag, 0);
                }

                // Seating the rest moved nothing of the first span
                int again = path.FillSpanPoints(0, true, 0.06, xyz);
                Assert.AreEqual(firstCount, again);
                for (int i = 0; i < 3 * again; i++) Assert.AreEqual(first[i], xyz[i], 1e-12);
            }
        }

        [Test]
        public void Gondolas_HangHigher()
        {
            LiftPath path = Seated(Gondola(), Slope);
            Assert.AreEqual(LiftPath.GondolaTerminalSeat, path.Height(0), 1e-9);
            for (int i = 1; i < path.SupportCount - 1; i++) Assert.GreaterOrEqual(path.Height(i), LiftPath.GondolaSeat - 1e-9);
            Assert.AreEqual(LiftPath.GondolaSagRatio, path.SagRatio);
            Assert.IsTrue(path.IsTerminal(0));
            Assert.IsTrue(path.IsTerminal(path.SupportCount - 1));
            Assert.IsFalse(path.IsTerminal(1));
        }
    }
}
