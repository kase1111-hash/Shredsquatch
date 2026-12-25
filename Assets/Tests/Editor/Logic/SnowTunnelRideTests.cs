using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests
{
    /// <summary>A board in a snow tunnel, ridden through on paper: up the bank and back down, whatever it came in like.</summary>
    public class SnowTunnelRideTests
    {
        private const double Step = 1 / 60.0;
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        private struct Ride
        {
            public double Widest, WidestLate, AtWall, Seconds;
            public bool Out;
        }

        // The board goes where it points, laid onto what is under it (SnowboardPhysics); the wall stops it where a rider's
        // body meets it. stick: degrees a second, + to the right, for the first second in there
        private static Ride Through(SnowTunnel t, double kmh, double across, double turned, double stick = 0)
        {
            double speed = kmh / 3.6, z = t.StartZ + 2, x = t.CentreX(z) + across, heading = turned + Math.Atan(t.Drift(z)) * 180 / Math.PI;
            double edge = t.Shape.BankU - 0.35;
            var ride = new Ride();
            for (; ride.Seconds < 90 && z < t.EndZ; ride.Seconds += Step)
            {
                const double E = 0.1;
                double px = x, pz = z;
                double Height(double u, double w) => -CourseMap.Drop(w) + t.Shape.BankRise(t.Across(u, w));
                double sx = (Height(px + E, pz) - Height(px - E, pz)) / (2 * E), sz = (Height(px, pz + E) - Height(px, pz - E)) / (2 * E), length = Math.Sqrt(1 + sx * sx + sz * sz);
                double nx = -sx / length, ny = 1 / length, nz = -sz / length;
                bool held = stick != 0 && ride.Seconds < 1;
                if (held) heading += stick * Step;
                if (Math.Abs(t.Across(x, z)) > t.Shape.Flat)
                {
                    heading += SnowTunnelRide.Turn((float)heading, (float)nx, (float)ny, (float)nz, (float)t.Drift(z), 1f, (float)speed, 20f, held, (float)Step);
                }

                double r = heading * Math.PI / 180, fx = Math.Sin(r), fz = Math.Cos(r), into = fx * nx + fz * nz;
                double gx = fx - nx * into, gy = -ny * into, gz = fz - nz * into, g = Math.Sqrt(gx * gx + gy * gy + gz * gz);
                x += gx / g * speed * Step;
                z += gz / g * speed * Step;
                double at = t.Across(x, z);
                if (Math.Abs(at) > edge)
                {
                    ride.AtWall += Step;
                    at = Math.Sign(at) * edge;
                    x = t.CentreX(z) + at * SnowTunnel.Widen(t.Drift(z));
                }
                ride.Widest = Math.Max(ride.Widest, Math.Abs(at));
                if (z > t.EndZ - 150) ride.WidestLate = Math.Max(ride.WidestLate, Math.Abs(at));
            }
            ride.Out = z >= t.EndZ;
            return ride;
        }

        private static SnowTunnel One(CourseSection section)
        {
            var found = new List<SnowTunnel>();
            SnowTunnelLayout.InRect(42, S, -900, CourseMap.SectionStart(section, 0), 900, CourseMap.SectionEnd(section, 0), found);
            return found.OrderBy(t => Math.Abs(t.CentreX(t.StartZ))).First();
        }

        [Test]
        public void AnyWayIn_ItComesOut_AndSoonComesOffTheWall([Values(CourseSection.Glacier, CourseSection.Couloir, CourseSection.TreeLine)] CourseSection section, [Values(60, 95, 130)] int kmh)
        {
            SnowTunnel t = One(section);
            foreach (double across in new[] { -4.5, 0, 2, 5 })
            {
                foreach (double turned in new[] { -35.0, -12, 0, 12, 35 })
                {
                    Ride ride = Through(t, kmh, across, turned);
                    string how = $"{section} {kmh} km/h {across} m off, turned {turned}";
                    Assert.That(ride.Out, how);
                    Assert.That(ride.Seconds, Is.LessThan(1.18 * (t.EndZ - t.StartZ) / (kmh / 3.6) + 1), how);
                    Assert.That(ride.AtWall, Is.LessThan(3), how);
                }
            }
        }

        [Test]
        public void TheSwingsGetSmaller([Values(60, 95, 130)] int kmh)
        {
            foreach (CourseSection section in new[] { CourseSection.Glacier, CourseSection.TreeLine })
            {
                SnowTunnel t = One(section);
                Ride ride = Through(t, kmh, 0, 30);
                Assert.That(ride.Widest, Is.GreaterThan(0.8 * t.Shape.BankU), "up the bank");
                Assert.That(ride.WidestLate, Is.LessThan(0.75 * t.Shape.BankU), "and down again");
            }
        }

        [Test]
        public void TheStickIsStronger()
        {
            // Whoever holds it over gets up to the wall at any speed
            foreach (int kmh in new[] { 60, 95, 130 })
            {
                SnowTunnel t = One(CourseSection.Glacier);
                Assert.That(Through(t, kmh, 0, 0, 60).Widest, Is.GreaterThan(t.Shape.BankU - 0.5));
                Assert.That(Through(t, kmh, 0, 0, -60).Widest, Is.GreaterThan(t.Shape.BankU - 0.5));
            }
            Assert.That(SnowTunnelRide.MostTurn, Is.LessThan(100));
        }

        [Test]
        public void ItTurnsTowardTheMiddle_OnBothSidesAlike_AndNotOnTheFlat()
        {
            foreach (float speed in new[] { 0f, 5f, 20f, 40f })
            {
                // The bank on the right leans to the left
                float right = SnowTunnelRide.Turn(10f, -0.6f, 0.8f, 0f, 0f, 1f, speed, 20f, false, 0.02f), left = SnowTunnelRide.Turn(-10f, 0.6f, 0.8f, 0f, 0f, 1f, speed, 20f, false, 0.02f);
                Assert.That(right, Is.LessThan(0));
                Assert.That(left, Is.EqualTo(-right).Within(1e-4));
                Assert.That(right, Is.GreaterThanOrEqualTo(-SnowTunnelRide.MostTurn * 0.02f - 1e-4f));
            }

            // The hill's own fall is no bank, whichever way the tunnel leads down it
            Assert.That(SnowTunnelRide.Turn(5f, 0f, 0.95f, 0.31f, 0f, 1f, 20f, 20f, false, 0.02f), Is.EqualTo(0));

            // Not while riding back up the tunnel, nor out of nonsense
            Assert.That(SnowTunnelRide.Turn(180f, -0.6f, 0.8f, 0f, 0f, 1f, 20f, 20f, false, 0.02f), Is.EqualTo(0));
            Assert.That(SnowTunnelRide.Turn(5f, -0.6f, 0.8f, 0f, 0f, 0f, 20f, 20f, false, 0.02f), Is.EqualTo(0));
            Assert.That(SnowTunnelRide.Turn(5f, -0.6f, 0.8f, 0f, 0f, 1f, 20f, 20f, false, 0f), Is.EqualTo(0));

            // Slanting down steeply the board is held back a little, but not one that is steered
            Assert.That(SnowTunnelRide.Turn(-40f, -0.6f, 0.8f, 0f, 0f, 1f, 20f, 20f, false, 0.02f), Is.GreaterThan(0));
            Assert.That(SnowTunnelRide.Turn(-40f, -0.6f, 0.8f, 0f, 0f, 1f, 20f, 20f, true, 0.02f), Is.EqualTo(0));
        }
    }
}
