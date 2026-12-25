using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The chase at a snow tunnel, played out frame by frame as SasquatchAI plays it, with the tunnel's hump and hollow from its shape: the Sasquatch goes in
    /// after a rider who is in it, up on it after one who is up there and by it after one who goes by, and never through its walls or its roof.
    /// </summary>
    [TestFixture]
    public class SnowTunnelChaseTests
    {
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();
        private const double Dt = 1 / 60.0, Catch = 3;

        private static IEnumerable<SnowTunnel> Tunnels()
        {
            foreach (int seed in new[] { 1, 42, 777 })
            {
                foreach (CourseSection section in new[] { CourseSection.Glacier, CourseSection.Couloir, CourseSection.TreeLine })
                {
                    var found = new List<SnowTunnel>();
                    SnowTunnelLayout.InRect(seed, S, -900, CourseMap.SectionStart(section, 0), 900, CourseMap.SectionEnd(section, 0), found);
                    foreach (SnowTunnel t in found.Take(2)) yield return t;
                }
            }
        }

        private static double X(in SnowTunnel t, double u, double z) => t.CentreX(z) + u * SnowTunnel.Widen(t.Drift(z));

        // The top of the snow heaped over it, over the slope: 0 between its ridges and in a hole
        private static double Hump(in SnowTunnel t, double x, double z)
        {
            if (z <= t.TopZ || z >= t.FootZ) return 0;
            double u = Math.Abs(t.Across(x, z)), side = t.SideHeight(z);
            if (z >= t.StartZ && z <= t.EndZ)
            {
                SnowTunnelHole hole = t.NearestHole(z, out double away);
                double s = away / hole.HalfLong;
                return s < 1 && u < hole.HalfWide * Math.Sqrt(1 - s * s) ? 0 : t.Shape.HumpAt(u);
            }
            SnowTunnelShape.Point(t.Shape.InnerU, t.Shape.InnerY, t.Shape.InnerAt(side), out double inner, out _);
            return u < inner ? 0 : Math.Min(side, t.Shape.HumpAt(u));
        }

        // Under the roof, as the boxes of the tunnel tell it (SnowTunnelRoom)
        private static bool Under(in SnowTunnel t, double x, double up, double z)
        {
            double u = Math.Abs(t.Across(x, z));
            return z >= t.StartZ - 1 && z <= t.EndZ + 1 && u < t.Shape.Half && up < Math.Max(2.5, t.Shape.HumpAt(u) - 0.3);
        }

        // What SasquatchAI does with the rules, without the engine
        private sealed class Beast
        {
            public SnowTunnel T;
            public double X, Z, Up, Dt = SnowTunnelChaseTests.Dt;
            public bool In;
            private readonly SasquatchLeap _leap = new SasquatchLeap();
            private double _mound;

            // SasquatchAI.FloorOnTheTerrain, and RideLevels.TryMound
            private double Floor(double x, double z)
            {
                double from = Up + SasquatchLeap.Climb;
                if (double.IsNaN(_mound) || Under(in T, x, from, z)) return 0;
                double hump = Hump(in T, x, z);
                return hump <= from + _mound && hump >= from - 4 ? hump : 0;
            }

            public void Step(double riderX, double riderZ, double riderUp, double pace)
            {
                bool riderIn = Under(in T, riderX, riderUp, riderZ);
                In = Under(in T, X, Up, Z);
                bool near = riderZ > T.StartZ - 24 && riderZ < T.EndZ + 24;
                _mound = In || Z < T.StartZ - 24 || Z > T.EndZ + 24 ? double.NaN : SasquatchLeap.MoundReach((float)Up, near ? (float)riderUp : 0f, riderIn);

                double toX = riderX, toZ = riderZ;
                bool beside = Up <= SasquatchLeap.Step && SnowTunnelLayout.IsBeside(T.Seed, S, X, Z);
                if (riderIn && !beside && riderZ - Z >= GullyChase.Close && Z + GullyChase.Ahead > T.StartZ && Z + GullyChase.Ahead < T.EndZ)
                {
                    toZ = Z + GullyChase.Ahead;
                    toX = T.CentreX(toZ);
                }
                else if (!GullyChase.TrySteer(T.Seed, S, X, Z, In, riderX, riderZ, riderIn, out toX, out toZ))
                {
                    SnowTunnelLayout.TryWayRound(T.Seed, S, X, Z, In, riderX, riderZ, riderIn, out toX, out toZ);
                }
                double dx = toX - X, dz = toZ - Z, length = Math.Sqrt(dx * dx + dz * dz);
                if (length < 0.01) { dx = 0; dz = 1; length = 1; }
                dx /= length;
                dz /= length;
                double x = X + dx * pace * Dt, z = Z + dz * pace * Dt;
                Up = _leap.Tick((float)Dt, (float)Up, (float)Floor(X, Z), (float)Floor(x, z), (float)Floor(X + dx * SasquatchLeap.Look, Z + dz * SasquatchLeap.Look), (float)(pace * Dt));
                Check(x, z);
                X = x;
                Z = z;
            }

            // Its feet are on the snow, on the hump or in the hollow, and from one to the other only by the ends and the holes
            private void Check(double x, double z)
            {
                if (z < T.StartZ || z > T.EndZ) return;
                double u = Math.Abs(T.Across(x, z)), hump = Hump(in T, x, z);
                string at = $"{T.Place} {T.Seed} at {u:F1} across, {z - T.StartZ:F1} in, {Up:F1} up, the hump {hump:F1}";
                bool under = Under(in T, x, Up, z);
                if (under) Assert.Less(u, T.Shape.Half - 0.2, at + ": in its wall");
                else Assert.Greater(Up, hump - 1, at + ": in its side");
                T.NearestHole(z, out double away);
                if (under != In && Z > T.StartZ + 1 && Z < T.EndZ - 1) Assert.Less(away, SnowTunnel.HoleLong * 1.15 + 1, at + ": through the roof");
            }

            public double Off(double x, double z, double up) => Math.Sqrt((x - X) * (x - X) + (z - Z) * (z - Z) + (up - Up) * (up - Up));
        }

        [Test]
        public void ARiderOnTop_IsFollowedUp_AndCaught([Values(-60.0, -25.0)] double from, [Values(-9.0, 0.0, 6.0)] double beastU, [Values(0.0, 7.0, 16.0)] double speed)
        {
            foreach (SnowTunnel t in Tunnels())
            {
                foreach (double u in new[] { -5.0, 0, 4, 8.5 })
                {
                    // They ride down the hump, or stand on it, and keep off its holes
                    double riderZ = t.StartZ + 60, start = t.TopZ + from;
                    var beast = new Beast { T = t, Z = start, X = X(in t, beastU, start) };
                    bool caught = false;
                    for (int i = 0; i < 60 * 60 && !caught && riderZ < t.EndZ - 5; i++, riderZ += speed * Dt)
                    {
                        double x = X(in t, u, riderZ), up = t.Shape.HumpAt(u);
                        beast.Step(x, riderZ, up, Math.Max(20, speed + 12));
                        Assert.IsFalse(beast.In, $"{t.Place} {t.Seed}: in under them at {beast.Z - t.StartZ:F0}");
                        caught = beast.Off(x, riderZ, up) <= Catch;
                    }
                    Assert.IsTrue(caught, $"{t.Place} {t.Seed}: the rider {u} across at {riderZ - t.StartZ:F0}, it {t.Across(beast.X, beast.Z):F1} at {beast.Z - t.StartZ:F0}, {beast.Up:F1} up");
                }
            }
        }

        [Test]
        public void FromBesideIt_ItGetsUpToARiderOnTop([Values(-14.0, 14.0)] double beastU, [Values(-60.0, -8.0, 0.0, 9.0)] double gap)
        {
            foreach (SnowTunnel t in Tunnels())
            {
                foreach (double u in new[] { -4.5, 0, 9 })
                {
                    foreach (double at in new[] { 12.0, 100, 250, t.EndZ - t.StartZ - 12 })
                    {
                        double riderZ = t.StartZ + at, z = Math.Max(t.StartZ, Math.Min(t.EndZ, riderZ + gap)), x = X(in t, u, riderZ), up = Hump(in t, x, riderZ);
                        if (up == 0) continue;      // a hole
                        var beast = new Beast { T = t, Z = z, X = X(in t, beastU, z) };
                        bool caught = false;
                        for (int i = 0; i < 60 * 12 && !caught; i++)
                        {
                            beast.Step(x, riderZ, up, 22);
                            caught = beast.Off(x, riderZ, up) <= Catch;
                        }
                        Assert.IsTrue(caught, $"{t.Place} {t.Seed}: the rider {u} across at {at:F0}, it {t.Across(beast.X, beast.Z):F1} at {beast.Z - t.StartZ:F0}, {beast.Up:F1} up");
                    }
                }
            }
        }

        [Test]
        public void ARiderWhoGoesByIt_IsFollowedByIt_AndNotThroughIt([Values(-14.0, 14.0)] double u, [Values(120.0, 40.0, 15.0)] double gap, [Values(-13.0, 0.0, 4.0)] double beastU, [Values(9.0, 24.0)] double speed)
        {
            foreach (SnowTunnel t in Tunnels())
            {
                double riderZ = t.TopZ - 10, start = riderZ - gap;
                var beast = new Beast { T = t, Z = start, X = X(in t, beastU, start) };
                bool caught = false;
                for (; riderZ < t.FootZ + 60 && !caught; riderZ += speed * Dt)
                {
                    double x = X(in t, u, riderZ);
                    beast.Step(x, riderZ, 0, speed + 6);
                    Assert.IsFalse(beast.In, $"{t.Place} {t.Seed}: in it at {beast.Z - t.StartZ:F0}");
                    if (t.Place == SnowTunnelPlace.Couloir) Assert.IsTrue(CourseMap.TryGetGully(t.Seed, beast.X, beast.Z, out CouloirGully g) && g.OnFloor, $"{t.Seed}: on the rock at {beast.Z - t.StartZ:F0}");
                    caught = beast.Off(x, riderZ, 0) <= Catch;
                }
                if (gap < 100) Assert.IsTrue(caught, $"{t.Place} {t.Seed}: it {t.Across(beast.X, beast.Z):F1} at {beast.Z - t.StartZ:F0}");
            }
        }

        [Test]
        public void InIt_WithTheRiderBesideItOrOnIt_ItComesOutAtTheEnd([Values(-14.0, 0.0, 14.0)] double u, [Values(-30.0, 0.0, 60.0)] double ahead)
        {
            foreach (SnowTunnel t in Tunnels())
            {
                // Then it comes back up to them, unless StuckWatch has put it back before that
                double z = t.StartZ + 340, riderZ = z + ahead, x = X(in t, u, riderZ), up = Hump(in t, x, riderZ);
                var beast = new Beast { T = t, Z = z, X = t.CentreX(z) };
                bool caught = false;
                for (int i = 0; i < 60 * 40 && !caught; i++)
                {
                    beast.Step(x, riderZ, up, 22);
                    caught = beast.Off(x, riderZ, up) <= Catch;
                }
                Assert.IsTrue(caught, $"{t.Place} {t.Seed}: it {t.Across(beast.X, beast.Z):F1} at {beast.Z - t.StartZ:F0}, {beast.Up:F1} up");
            }
        }

        [Test]
        public void AtFewFramesASecond_ItStillGetsUp_AndNotInThroughTheFlank([Values(-14.0, 14.0)] double beastU, [Values(15, 20, 30)] int frames, [Values(22.0, 29.0)] double pace)
        {
            foreach (SnowTunnel t in Tunnels())
            {
                for (double at = 40; at < t.EndZ - t.StartZ - 90; at += 13)
                {
                    double z = t.StartZ + at, riderZ = z + 17;
                    var beast = new Beast { T = t, Z = z, X = X(in t, beastU, z), Dt = 1.0 / frames };
                    bool caught = false;
                    for (int i = 0; i < frames * 10 && !caught; i++, riderZ += 5 * beast.Dt)
                    {
                        double u = Math.Sign(beastU) * 6, x = X(in t, u, riderZ), up = t.Shape.HumpAt(u);
                        beast.Step(x, riderZ, up, pace);
                        Assert.IsFalse(beast.In, $"{t.Place} {t.Seed}: in it at {beast.Z - t.StartZ:F0}");
                        caught = beast.Off(x, riderZ, up) <= Catch;
                    }
                    Assert.IsTrue(caught, $"{t.Place} {t.Seed}: it {t.Across(beast.X, beast.Z):F1} at {beast.Z - t.StartZ:F0}, {beast.Up:F1} up");
                }
            }
        }

        [Test]
        public void ARiderOnItsFoot_IsReached([Values(0.4, 1.2, 1.9)] double up, [Values(-14.0, 14.0)] double beastU, [Values(-40.0, 0.0, 15.0)] double gap)
        {
            // Low on the flank too there is no spot where nobody can get at them
            foreach (SnowTunnel t in Tunnels())
            {
                SnowTunnelShape.Point(t.Shape.OuterU, t.Shape.OuterY, t.Shape.OuterAt(up), out double u, out _);
                double riderZ = t.StartZ + 200, x = X(in t, Math.Sign(beastU) * u, riderZ), z = riderZ + gap;
                var beast = new Beast { T = t, Z = z, X = X(in t, beastU, z) };
                bool caught = false;
                for (int i = 0; i < 60 * 8 && !caught; i++)
                {
                    beast.Step(x, riderZ, up, 22);
                    caught = beast.Off(x, riderZ, up) <= Catch;
                }
                Assert.IsTrue(caught, $"{t.Place} {t.Seed}: it {t.Across(beast.X, beast.Z):F1} at {beast.Z - t.StartZ:F0}");
            }
        }

        [Test]
        public void BothInIt_WithTheRiderFarBehind_ItComesBackRoundTheBends([Values(60.0, 180.0, 300.0)] double behind)
        {
            foreach (SnowTunnel t in Tunnels())
            {
                double z = t.EndZ - 30, riderZ = z - behind, x = X(in t, 2, riderZ);
                var beast = new Beast { T = t, Z = z, X = t.CentreX(z) };
                bool caught = false;
                for (int i = 0; i < 60 * 20 && !caught; i++)
                {
                    beast.Step(x, riderZ, 0, 22);
                    Assert.IsTrue(beast.In, $"{t.Place} {t.Seed}: out of it at {beast.Z - t.StartZ:F0}");
                    caught = beast.Off(x, riderZ, 0) <= Catch;
                }
                Assert.IsTrue(caught, $"{t.Place} {t.Seed}: it {t.Across(beast.X, beast.Z):F1} at {beast.Z - t.StartZ:F0}");
            }
        }

        [Test]
        public void OutsideIt_WithTheRiderIn_ItComesInByAnEnd([Values(-14.0, 0.0, 14.0)] double u, [Values(-30.0, 60.0)] double ahead)
        {
            // Beside it, or on top past its last hole: the rider has dropped through one
            foreach (SnowTunnel t in Tunnels())
            {
                double z = u == 0 ? t.EndZ - 20 : t.StartZ + 340, riderZ = u == 0 ? z - 60 : z + ahead, x = t.CentreX(riderZ);
                var beast = new Beast { T = t, Z = z, X = X(in t, u, z), Up = Hump(in t, X(in t, u, z), z) };
                bool caught = false;
                for (int i = 0; i < 60 * 40 && !caught; i++)
                {
                    beast.Step(x, riderZ, 0, 22);
                    caught = beast.Off(x, riderZ, 0) <= Catch;
                }
                Assert.IsTrue(caught, $"{t.Place} {t.Seed}: it {t.Across(beast.X, beast.Z):F1} at {beast.Z - t.StartZ:F0}, {beast.Up:F1} up");
            }
        }

        [Test]
        public void TheHumpIsLookedFor_ForWhoIsOnIt_AndAfterARiderWhoIs()
        {
            Assert.IsNaN(SasquatchLeap.MoundReach(0f, 0f, false), "both on the snow: past it");
            Assert.IsNaN(SasquatchLeap.MoundReach(0f, 1.5f, true), "the rider on the bank inside: in at the mouth");
            Assert.Greater(SasquatchLeap.MoundReach(0f, 7f, false), 8.5f, "up to its top");
            Assert.Greater(SasquatchLeap.MoundReach(0f, 1f, false), 8.5f, "after a rider low on its flank too");
            Assert.Greater(SasquatchLeap.MoundReach(0f, 13f, false), 8.5f, "and one in a jump over it");
            Assert.Greater(SasquatchLeap.MoundReach(6f, 0f, true), 0f, "up there it stays up there");
            Assert.Greater(SasquatchLeap.MoundReach(1f, 0f, false), 0f, "down to the foot");
        }

        [Test]
        public void ItsFlanks_AreFloorEverywhere()
        {
            // RideLevels takes for a wall whose normal points up by less than half: the hump across the steepest slope it stands on is far from that
            foreach (SnowTunnel t in Tunnels())
            {
                double steep = 0;
                for (int k = 1; k < SnowTunnelShape.OuterPoints; k++) steep = Math.Max(steep, (t.Shape.OuterY[k] - t.Shape.OuterY[k - 1]) / (t.Shape.OuterU[k - 1] - t.Shape.OuterU[k]));
                for (double z = t.TopZ; z < t.FootZ; z += 4)
                {
                    double grade = CourseMap.Grade(z);
                    Assert.Greater(1 / Math.Sqrt(1 + steep * steep + grade * grade), 0.6, $"{t.Place} at {z - t.StartZ:F0}");
                }
            }
        }

        [Test]
        public void ARiderInIt_IsFollowedIn([Values(-60.0, -25.0)] double from, [Values(-9.0, 0.0, 13.0)] double beastU, [Values(-5.0, 0.0, 4.0)] double u)
        {
            foreach (SnowTunnel t in Tunnels())
            {
                double riderZ = t.TopZ + 5, start = riderZ + from;
                var beast = new Beast { T = t, Z = start, X = X(in t, beastU, start) };
                bool caught = false;
                for (; riderZ < t.EndZ && !caught; riderZ += 16 * Dt)
                {
                    double x = X(in t, u, riderZ), up = Math.Min(t.SideHeight(riderZ), t.Shape.BankRise(u));
                    beast.Step(x, riderZ, up, 22);
                    caught = beast.Off(x, riderZ, up) <= Catch;
                }
                Assert.IsTrue(caught, $"{t.Place} {t.Seed}: it {t.Across(beast.X, beast.Z):F1} at {beast.Z - t.StartZ:F0}, {beast.Up:F1} up");
            }
        }
    }
}
