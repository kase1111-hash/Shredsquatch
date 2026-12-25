using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A mine shaft (MineShaft, MineShaftShape, MineShaftArt): narrow and high enough for a rider, two rails right through it, walls that
    /// hurt, zones under its roof only, a hillock that can be ridden over, and models that stay out of the way.
    /// </summary>
    [TestFixture]
    public class MineShaftTests
    {
        private static readonly (double grade, double wave, double cross)[] Slopes =
        {
            (0.12, 0.0, 0.0), (0.18, 0.9, 0.06), (0.24, 0.7, -0.1), (0.3, 1.0, 0.1), (0.36, 0.6, -0.05)
        };

        private const double OriginX = 0, OriginZ = 3072;

        private static MineShaft Shaft(int slope, int side = 1)
        {
            var ride = new BigRide { X = 12, Z = 3116, Kind = BigRideKind.MineShaft, Side = side, Id = 77 + slope };
            return new MineShaft(in ride, TwinRailRulesTests.Slope(Slopes[slope].grade, Slopes[slope].wave, Slopes[slope].cross), OriginX, OriginZ);
        }

        private static IEnumerable<MineShaft> Shafts() => Enumerable.Range(0, Slopes.Length).Select(i => Shaft(i, i % 2 == 0 ? 1 : -1));

        private static void Local(MineShaft shaft, Vec3 at, out double u, out double v)
        {
            u = at.X + OriginX - shaft.Ride.X;
            v = at.Z + OriginZ - shaft.Ride.Z;
        }

        #region Its place

        [Test]
        public void ItLiesInItsStrip_AndItsPartsFollowEachOther()
        {
            Assert.Greater(MineShaftShape.From, 0);
            Assert.Less(MineShaftShape.To, BigRideLayout.ShaftLength);
            Assert.LessOrEqual(MineShaftShape.Foot, BigRideLayout.ShaftStripHalf);
            Assert.GreaterOrEqual(MineShaftShape.RailFrom, MineShaftShape.From);
            Assert.Less(MineShaftShape.RailFrom, MineShaftShape.Portal - 8, "ridden onto in the open");
            Assert.Greater(MineShaftShape.RailTo, MineShaftShape.Exit + 8, "and off in the open");

            double at = MineShaftShape.From;
            for (int part = 0; part < MineShaft.Parts; part++)
            {
                MineShaft.PartOf(part, out MineShaftPart kind, out double from, out double to);
                Assert.AreEqual(at, from);
                Assert.LessOrEqual(to - from, 128, "no longer than half a chunk");
                Assert.AreEqual(part == 0 ? MineShaftPart.Entry : part == MineShaft.Parts - 1 ? MineShaftPart.Exit : MineShaftPart.Tunnel, kind);
                at = to;
            }
            Assert.AreEqual(MineShaftShape.To, at);
        }

        [Test]
        public void TheSameRideOnTheSameSnow_IsTheSameShaft()
        {
            var a = new List<MineBox>();
            var b = new List<MineBox>();
            for (int part = 0; part < MineShaft.Parts; part++)
            {
                Shaft(2).AddSolids(part, a);
                Shaft(2).AddSolids(part, b);
            }
            Assert.IsTrue(a.Zip(b, (p, q) => p.Middle.X == q.Middle.X && p.Middle.Y == q.Middle.Y && p.Middle.Z == q.Middle.Z && p.Lean == q.Lean).All(same => same));
            ArtModel m = MineShaftArt.Inner(Shaft(2), 1, false), n = MineShaftArt.Inner(Shaft(2), 1, false);
            Assert.AreEqual(m.TriangleCount, n.TriangleCount);
            Assert.IsTrue(m.Parts[0].Vertices.Zip(n.Parts[0].Vertices, (p, q) => p.X == q.X && p.Y == q.Y && p.Z == q.Z).All(same => same));
        }

        #endregion

        #region Room to ride

        [Test]
        public void ARiderOnARail_HasRoomOverhead_AndToEitherSide()
        {
            foreach (MineShaft shaft in Shafts())
            {
                for (double v = MineShaftShape.Portal; v <= MineShaftShape.Exit; v += 0.5)
                {
                    for (double u = -MineShaftShape.HalfInside; u <= MineShaftShape.HalfInside; u += 0.65)
                    {
                        double over = shaft.Roof(v) - shaft.Snow(u, v);
                        Assert.Greater(over, 3.5, "room between floor and roof, for a chaser too");
                        Assert.Less(over, 5.2, "and it is small");
                    }
                    double rail = shaft.Snow(MineShaftShape.RailAcross, v) + MineShaftShape.RailHeight;
                    Assert.Greater(shaft.Roof(v) - rail, 1.9 + TwinRailRules.HopRise, "a hop across under the roof");
                }
            }
            Assert.Greater(MineShaftShape.HalfInside - MineShaftShape.RailAcross, GrindLineRules.CaptureHalfWidth + 0.38, "a board's width of slip before the wall");
            Assert.Greater(2 * MineShaftShape.RailAcross, 2 * GrindLineRules.CaptureHalfWidth, "one rail does not catch who is on the other");
        }

        [Test]
        public void TheTwoRails_RunSideBySide_PieceByPiece_AsOneGroup()
        {
            foreach (MineShaft shaft in Shafts())
            {
                RailLineSpec left = shaft.Rail(-1, false), right = shaft.Rail(1, false);
                Assert.AreNotEqual(0, left.LineGroup);
                Assert.AreEqual(left.LineGroup, right.LineGroup);
                RailLinePlan a = RailLinePlan.Make(left), b = RailLinePlan.Make(right);
                CollectionAssert.AreEqual(a.Pieces, b.Pieces, "the piece beside a piece is the one of the same number");
                Assert.AreEqual(a.Count, b.Count);
                Assert.Greater(a.Pieces.Length, 4);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(a.Z[i], b.Z[i], 1e-6);
                    Assert.AreEqual(2 * MineShaftShape.RailAcross, b.X[i] - a.X[i], 1e-6);
                    if (i == 0 || i >= a.Count - 1) continue;
                    double over = a.Y[i] - shaft.Snow(-MineShaftShape.RailAcross, a.Z[i] - shaft.Ride.Z);
                    if (a.Z[i] > shaft.Ride.Z + MineShaftShape.Portal) Assert.That(over, Is.InRange(0.15, 0.9), "low enough to hop onto");
                }
            }
        }

        [Test]
        public void LeadCoins_RunOntoOneRail()
        {
            var s = new TerrainFeatureSettings();
            var rides = new List<BigRide>();
            BigRideLayout.InRect(42, s, -1500, 0, 1500, 9000, rides);
            foreach (BigRide ride in rides.Where(r => r.Kind == BigRideKind.MineShaft))
            {
                var coins = new List<TerrainFeatures.TrailCoin>();
                BigRideLayout.CoinsInRect(42, s, ride.X - 16, ride.Z, ride.X + 16, ride.Z + BigRideLayout.ShaftLength, coins);
                Assert.Greater(coins.Count, 3);
                Assert.IsTrue(coins.All(c => Math.Abs(c.X - ride.X - ride.Side * MineShaftShape.RailAcross) < 1e-9 && c.Z < ride.Z + MineShaftShape.RailFrom));
            }
        }

        #endregion

        #region Walls and roof

        private static bool Inside(in MineBox box, Vec3 at, double grow)
        {
            // Undo the turn about the vertical, then the lean along the length (Unity's Euler(lean, yaw, 0))
            Vec3 d = at - box.Middle;
            double yaw = box.Yaw * Math.PI / 180, lean = box.Lean * Math.PI / 180;
            double x = d.X * Math.Cos(yaw) - d.Z * Math.Sin(yaw), z = d.X * Math.Sin(yaw) + d.Z * Math.Cos(yaw);
            double y = d.Y * Math.Cos(lean) + z * Math.Sin(lean), along = -d.Y * Math.Sin(lean) + z * Math.Cos(lean);
            return Math.Abs(x) < box.Size.X * 0.5 + grow && Math.Abs(y) < box.Size.Y * 0.5 + grow && Math.Abs(along) < box.Size.Z * 0.5 + grow;
        }

        private static List<MineBox> Solids(MineShaft shaft)
        {
            var boxes = new List<MineBox>();
            for (int part = 0; part < MineShaft.Parts; part++) shaft.AddSolids(part, boxes);
            return boxes;
        }

        [Test]
        public void TheTunnel_IsShutOnEverySide_ButItsEnds_AndEmptyWithin()
        {
            foreach (MineShaft shaft in Shafts())
            {
                List<MineBox> boxes = Solids(shaft);
                for (double v = MineShaftShape.Portal + 0.3; v < MineShaftShape.Exit; v += 0.7)
                {
                    double roof = shaft.Roof(v);
                    foreach (double wall in new[] { -MineShaftShape.HalfInside - 0.25, MineShaftShape.HalfInside + 0.25 })
                    {
                        for (double y = shaft.Snow(wall, v) - 0.3; y < roof; y += 0.4) Assert.IsTrue(boxes.Any(b => Inside(in b, shaft.At(wall, y, v), 0)), $"a hole in the wall at {v}");
                    }
                    for (double u = -2.5; u <= 2.5; u += 0.5) Assert.IsTrue(boxes.Any(b => Inside(in b, shaft.At(u, roof + 0.2, v), 0)), $"a hole in the roof at {v}");
                    for (double u = -2.5; u <= 2.5; u += 0.5)
                    {
                        for (double y = shaft.Snow(u, v) + 0.05; y < roof - 0.12; y += 0.5) Assert.IsFalse(boxes.Any(b => Inside(in b, shaft.At(u, y, v), 0)), $"something stands at {u}, {v}");
                    }
                }
            }
        }

        [Test]
        public void WhoFallsOutward_OrSteersIn_AtSpeed_IsWrecked_AndASlowOneScrapes()
        {
            foreach (MineShaft shaft in Shafts())
            {
                List<MineBox> boxes = Solids(shaft);
                Assert.IsTrue(boxes.Where(b => b.CrashKmh > 0f).All(b => b.CrashKmh == MineShaftShape.CrashKmh && !b.Overhead));
                for (double v = MineShaftShape.Portal + 1; v < MineShaftShape.Exit; v += 5)
                {
                    Vec3 wall = shaft.At(MineShaftShape.HalfInside + 0.1, shaft.Snow(MineShaftShape.HalfInside, v) + 1, v);
                    Assert.IsTrue(boxes.Any(b => b.CrashKmh > 0f && Inside(in b, wall, 0)));
                }
            }

            float limit = WallRules.Limit(WallRules.CrashKmh, MineShaftShape.CrashKmh);
            double In(double kmh, double degrees) => kmh * Math.Sin(degrees * Math.PI / 180);
            Assert.IsTrue(WallRules.Crashes((float)In(80, 15), limit));
            Assert.IsTrue(WallRules.Crashes((float)In(40, 15), limit));
            Assert.IsFalse(WallRules.Crashes((float)In(25, 15), limit), "going slow, they scrape along");
            Assert.IsFalse(WallRules.Crashes((float)In(80, 15), WallRules.CrashKmh), "a wall anywhere else would have let them");

            // An outward slip at grinding speed (SnowboardPhysics.SlipOff: the board turned out by SlipTurn, SlipSpeed of the speed kept)
            Assert.IsTrue(WallRules.Crashes((float)In(75 * GrindFallRules.SlipSpeed, GrindFallRules.SlipTurn), limit));
        }

        [Test]
        public void InTheCuttings_TheWallsFunnel_AndNothingElseIsInTheWay()
        {
            Assert.AreEqual(MineShaftShape.HalfInside, MineShaftShape.Inner(MineShaftShape.Portal), 1e-9);
            for (double v = MineShaftShape.From; v < MineShaftShape.Portal; v += 1) Assert.GreaterOrEqual(MineShaftShape.Inner(v), MineShaftShape.Inner(v + 1));
            foreach (MineShaft shaft in Shafts())
            {
                List<MineBox> boxes = Solids(shaft);
                for (double v = 0; v < BigRideLayout.ShaftLength; v += 0.8)
                {
                    if (v > MineShaftShape.Portal && v < MineShaftShape.Exit) continue;
                    double free = MineShaftShape.Inner(v) - 2.1;
                    for (double u = -free; u <= free; u += 0.5)
                    {
                        for (double over = 0.1; over < 2.4; over += 0.7) Assert.IsFalse(boxes.Any(b => Inside(in b, shaft.At(u, shaft.Snow(u, v) + over, v), 0.05)), $"something stands at {u}, {v}");
                    }
                }
            }
        }

        #endregion

        #region The hillock

        [Test]
        public void TheHillock_CanBeRiddenOver_FromAnySide()
        {
            const double most = 0.9;     // the steepest it stands over its own snow (about 42 degrees), at its sides
            for (double v = MineShaftShape.From; v < MineShaftShape.To; v += 0.5)
            {
                for (double u = 0; u < MineShaftShape.Foot + 1; u += 0.25)
                {
                    if (MineShaftShape.Open(u, v)) continue;
                    double here = MineShaftShape.Cover(u, v);
                    Assert.That(here, Is.InRange(0.0, MineShaftShape.Height));
                    Assert.Less(Math.Abs(MineShaftShape.Cover(u + 0.1, v) - here) / 0.1, most, $"across at {u}, {v}");
                    Assert.Less(Math.Abs(MineShaftShape.Cover(u, v + 0.1) - here) / 0.1, 0.35, $"along at {u}, {v}");
                }
            }

            foreach (MineShaft shaft in Shafts())
            {
                for (double v = MineShaftShape.Portal; v <= MineShaftShape.Exit; v += 1)
                {
                    for (double u = -2.8; u <= 2.8; u += 0.7) Assert.Greater(shaft.Mound(u, v), shaft.Roof(v) + 0.4, $"the roof stands out of the snow at {u}, {v}");
                }
            }
        }

        [Test]
        public void ItsSkin_FacesUp_AndHasNoCrackBetweenItsParts()
        {
            foreach (MineShaft shaft in Shafts())
            {
                var before = new List<Vec3>();
                for (int part = 0; part < MineShaft.Parts; part++)
                {
                    var skin = new List<Vec3>();
                    shaft.AddMound(part, skin);
                    Assert.AreEqual(0, skin.Count % 3);
                    Assert.Greater(skin.Count, 100);
                    for (int i = 0; i < skin.Count; i += 3) Assert.Greater(Vec3.Cross(skin[i + 1] - skin[i], skin[i + 2] - skin[i]).Y, 0f, "a face to stand on");

                    // Along the seam the two have the same points, but for the one over the tunnel's middle
                    if (part > 0)
                    {
                        MineShaft.PartOf(part, out _, out double from, out _);
                        List<Vec3> Seam(List<Vec3> points) => points.Where(p => { Local(shaft, p, out double u, out double v); return Math.Abs(v - from) < 0.01 && Math.Abs(u) > 0.1; }).ToList();
                        List<Vec3> mine = Seam(skin), theirs = Seam(before);
                        Assert.Greater(theirs.Count, 10);
                        foreach (Vec3 p in theirs) Assert.IsTrue(mine.Any(q => (p - q).Length < 1e-3f), "a crack");
                    }
                    before = skin;
                }
            }
        }

        #endregion

        #region Zones

        [Test]
        public void ZonesHoldWhoIsInTheTunnel_AndNobodyOnTop()
        {
            foreach (MineShaft shaft in Shafts())
            {
                var zones = new List<MineZone>();
                for (int part = 0; part < MineShaft.Parts; part++) shaft.AddZones(part, zones);
                Assert.IsTrue(zones.All(z => z.Size.Z <= 32f), "end to end, 32 m or less each");

                int Holding(double u, double y, double v)
                {
                    Vec3 at = shaft.At(u, y, v);
                    return zones.Count(z => RoofLine.Holds(at.X - z.Middle.X, at.Y - z.Middle.Y, at.Z - z.Middle.Z, z.Size.X * 0.5f, z.Size.Y * 0.5f, z.Size.Z * 0.5f, z.Fall));
                }

                for (double v = 0; v < BigRideLayout.ShaftLength; v += 1)
                {
                    bool under = v > MineShaftShape.Portal + 0.5 && v < MineShaftShape.Exit - 0.5, clear = v < MineShaftShape.Portal - 0.5 || v > MineShaftShape.Exit + 0.5;
                    for (double u = -2.2; u <= 2.2; u += 1.1)
                    {
                        if (under) Assert.Greater(Holding(u, shaft.Snow(u, v) + 0.9, v), 0, $"nobody knows they are in it at {u}, {v}");
                        if (clear) Assert.AreEqual(0, Holding(u, shaft.Snow(u, v) + 0.9, v), $"not in it yet at {u}, {v}");
                        if (!MineShaftShape.Open(u, v)) Assert.AreEqual(0, Holding(u, shaft.Mound(u, v) + 0.1, v), $"on top of it at {u}, {v}");
                    }
                }

                foreach (MineZone zone in zones)
                {
                    Local(shaft, zone.Middle, out _, out double v);
                    for (double d = -zone.Size.Z * 0.5; d <= zone.Size.Z * 0.5; d += 1)
                    {
                        if (v + d < MineShaftShape.Portal || v + d > MineShaftShape.Exit) continue;
                        Assert.LessOrEqual(zone.CeilingY - zone.Fall * d, shaft.Roof(v + d) + 0.03, "the view goes through the roof");
                    }
                }
            }
        }

        #endregion

        #region Models

        private static IEnumerable<ArtModel> Models(MineShaft shaft, bool light)
        {
            for (int part = 0; part < MineShaft.Parts; part++)
            {
                yield return MineShaftArt.Outer(shaft, part, light);
                ArtModel inner = MineShaftArt.Inner(shaft, part, light);
                if (inner != null) yield return inner;
            }
        }

        [Test]
        public void TheModels_AreWithinTheirTriangles_AndLighterOnAPhone()
        {
            Assert.IsTrue(PropArt.CanWrite(MineShaftArt.Words));
            foreach (MineShaft shaft in Shafts())
            {
                for (int part = 0; part < MineShaft.Parts; part++)
                {
                    MineShaft.PartOf(part, out MineShaftPart kind, out _, out _);
                    ArtModel outer = MineShaftArt.Outer(shaft, part, false), inner = MineShaftArt.Inner(shaft, part, false);
                    Assert.That(outer.TriangleCount, Is.InRange(300, MineShaftArt.MostOuter));
                    Assert.LessOrEqual(outer.Parts.Count, 12, "a draw call each");
                    Assert.LessOrEqual(MineShaftArt.Outer(shaft, part, true).TriangleCount, outer.TriangleCount);
                    Assert.IsTrue(outer.Parts.Any(p => p.Name == GroundScatter.SnowPart));

                    Assert.AreEqual(kind == MineShaftPart.Tunnel, inner != null);
                    if (inner == null) continue;
                    Assert.That(inner.TriangleCount, Is.InRange(1500, MineShaftArt.MostInner));
                    Assert.LessOrEqual(inner.Parts.Count, 10);
                    Assert.Less(MineShaftArt.Inner(shaft, part, true).TriangleCount, 0.75 * inner.TriangleCount);
                }
                foreach (ArtModel model in Models(shaft, false)) Assert.IsTrue(model.Parts.All(p => p.Vertices.All(q => !float.IsNaN(q.X + q.Y + q.Z))), model.Name);
            }
        }

        [Test]
        public void NothingDrawn_IsInTheWayOfARider()
        {
            foreach (MineShaft shaft in Shafts())
            {
                foreach (ArtModel model in Models(shaft, false))
                {
                    foreach (ArtPart part in model.Parts)
                    {
                        foreach (Vec3 p in part.Vertices)
                        {
                            Local(shaft, p, out double u, out double v);
                            double over = p.Y - shaft.Snow(u, v);
                            if (v < MineShaftShape.Portal - 0.7 || v > MineShaftShape.Exit + 0.7 || over < 0.35) continue;
                            if (Math.Abs(u) < MineShaftShape.RailAcross + 0.75) Assert.Greater(over, 2.75, $"{model.Name}, {part.Name} at {u}, {v}");
                        }
                    }
                }
            }
        }

        [Test]
        public void ItIsLitInside_ByLanternsAndCrystals()
        {
            MineShaft shaft = Shaft(1);
            for (int part = 1; part < MineShaft.Parts - 1; part++)
            {
                ArtModel inner = MineShaftArt.Inner(shaft, part, false);
                foreach (string name in new[] { "MineLamp", "MineLitWood", "MineLitRock", "MineTeal", "MineViolet" })
                {
                    ArtPart lit = inner.Parts.Single(p => p.Name == name);
                    Assert.Greater(lit.Emission.R + lit.Emission.G + lit.Emission.B, 0.3f, name);
                }
            }
        }

        #endregion
    }
}
