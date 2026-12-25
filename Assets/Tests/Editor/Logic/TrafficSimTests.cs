using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Hollypine's traffic (TrafficSim): cars, vans and plows in their lanes on the streets near the
    /// rider, and how they meet the rider: a hit when the rider is low while their footprints
    /// overlap, a hop when the rider stays above the roof, a close call when one passes close, a
    /// horn before a car arrives, and the warning that comes well before a hit.
    /// </summary>
    [TestFixture]
    public class TrafficSimTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Town0 = 9000;
        private const float Dt = 1f / 60f;

        private static AvalancheRider Rider(double x, double z, float speed, float altitude = 0f, bool vulnerable = true)
        {
            return new AvalancheRider { X = (float)x, Z = (float)z, Speed = speed, Altitude = altitude, Vulnerable = vulnerable };
        }

        // The run's clock: every test begins on street 0's green, with none to cross it for eleven seconds
        private double _clock;

        [SetUp]
        public void SetUp() => _clock = 0;

        private void Step(TrafficSim sim, float dt, AvalancheRider rider) => sim.Step(dt, _clock += dt, rider);

        private static int OnTheHill(TrafficSim sim) => sim.Vehicles.Count(v => v.Axis == 0);

        private struct Tally
        {
            public int Hits, Calls, Horns, Hops, MaxActive, MaxCross, Warned;
            /// <summary>What the roads across did.</summary>
            public int Across;
            public double Minutes, Lead;
        }

        // A rider straight down a line dx off street 1's centre, never jumping or steering, over
        // the whole first town, for each seed (the design probe's run), whatever the lights say
        private Tally Ride(double dx, float speed, float fog)
        {
            var t = new Tally();
            foreach (int seed in Seeds)
            {
                var sim = new TrafficSim(seed * 7 + 3, seed) { Fog = fog };
                double x = TownLayout.StreetCentreX(seed, 0, 1) + dx;
                double z = Town0;
                var warnedAt = new Dictionary<int, double>();
                double time = 0;
                while (z < Town0 + 1140)
                {
                    AvalancheRider r = Rider(x, z, speed);
                    Step(sim, Dt, r);
                    int id = sim.Warning(r, out _, out _);
                    if (id > 0 && !warnedAt.ContainsKey(id)) warnedAt[id] = time;
                    foreach (VehicleEvent e in sim.Events)
                    {
                        if (sim.Vehicles.Any(v => v.Id == e.Id && v.Axis == 1))
                        {
                            t.Across++;
                            continue;
                        }
                        if (e.Outcome == VehicleOutcome.Hit)
                        {
                            t.Hits++;
                            if (warnedAt.TryGetValue(e.Id, out double w))
                            {
                                t.Warned++;
                                t.Lead += time - w;
                            }
                        }
                        if (e.Outcome == VehicleOutcome.CloseCall) t.Calls++;
                        if (e.Outcome == VehicleOutcome.Horn) t.Horns++;
                        if (e.Outcome == VehicleOutcome.Hopped) t.Hops++;
                    }
                    t.MaxActive = Math.Max(t.MaxActive, OnTheHill(sim));
                    t.MaxCross = Math.Max(t.MaxCross, sim.Vehicles.Count - OnTheHill(sim));
                    z += speed * Dt;
                    time += Dt;
                }
                t.Minutes += time / 60;
            }
            return t;
        }

        private static string Ids(TrafficSim sim) => string.Join(";", sim.Vehicles.Select(v => v.Id + ":" + v.Kind + ":" + v.X.ToString("F3") + "," + v.Z.ToString("F3")));

        [Test]
        public void Deterministic_ForASeed()
        {
            var a = new TrafficSim(17, 42) { Fog = 120 };
            var b = new TrafficSim(17, 42) { Fog = 120 };
            double x = TownLayout.StreetCentreX(42, 0, 0) + 9;
            for (int i = 0; i < 1800; i++)
            {
                AvalancheRider r = Rider(x, Town0 + i * 0.3, 18f);
                a.Step(Dt, 40 + i * Dt, r);
                b.Step(Dt, 40 + i * Dt, r);
                Assert.AreEqual(Ids(a), Ids(b));
            }
            Assert.Greater(a.Vehicles.Count, 0);

            a.Reset();
            Assert.AreEqual(0, a.Vehicles.Count);
        }

        [Test]
        public void NoTraffic_OutsideTheTown_OrOffTheLiveStreets()
        {
            var sim = new TrafficSim(3, 42) { Fog = 120 };
            for (int i = 0; i < 1200; i++) Step(sim, Dt, Rider(0, 6000 + i * 0.3, 18f));
            Assert.AreEqual(0, sim.Vehicles.Count, "none on the mountain");
            for (int i = 0; i < 1200; i++) Step(sim, Dt, Rider(0, 11000 + i * 0.3, 18f));
            Assert.AreEqual(0, sim.Vehicles.Count, "none on the glacier");

            sim.Reset();
            double rx = TownLayout.StreetCentreX(42, 0, 2) + 48;
            for (int i = 0; i < 3000; i++)
            {
                Step(sim, Dt, Rider(rx, Town0 + 200 + i * 0.25, 15f));
                foreach (TownVehicle v in sim.Vehicles.Where(v => v.Axis == 0))
                {
                    double cx = TownLayout.StreetCentreX(42, 0, v.Street);
                    Assert.LessOrEqual(Math.Abs(cx - rx), sim.Plan.LiveReach + 1e-3, "only the streets near the rider");
                }
            }
        }

        [Test]
        public void Vehicles_StayInTheirLanes_AndPlowsGoDownhill()
        {
            int plows = 0;
            foreach (int seed in Seeds)
            {
                var sim = new TrafficSim(seed, seed) { Fog = 200 };
                double x = TownLayout.StreetCentreX(seed, 0, 0) + 48;    // two live streets
                for (int i = 0; i < 4000; i++)
                {
                    Step(sim, Dt, Rider(x, Town0 + i * 0.28, 16.8f));
                    var perStreet = new Dictionary<int, int>();
                    foreach (TownVehicle v in sim.Vehicles.Where(v => v.Axis == 0))
                    {
                        Assert.AreEqual(TownLayout.LaneCentreX(seed, v.Cycle, v.Street, v.Lane), v.X, 1e-3);
                        Assert.GreaterOrEqual(v.VZ * v.Lane, 0f, "downhill lane +x, uphill lane -x");
                        Assert.AreEqual(v.Lane, v.Heading, "and it points that way when it stands, too");
                        if (v.Kind != VehicleKind.Plow) continue;
                        plows++;
                        Assert.AreEqual(1, v.Lane, "plows push downhill, where they do not wait at a red light");
                        perStreet.TryGetValue(v.Street, out int n);
                        perStreet[v.Street] = n + 1;
                    }
                    Assert.IsTrue(perStreet.Values.All(n => n <= 1), "at most one plow a street");
                }
            }
            Assert.Greater(plows, 0, "plows come");
        }

        [Test]
        public void MaxActive_IsKept()
        {
            foreach (float fog in new[] { 80f, 200f })
            {
                Tally t = Ride(48, 22f, fog);
                Assert.LessOrEqual(t.MaxActive, StreetPlans.Town.Rates.MaxHill);
                Assert.Greater(t.MaxActive, 2);
                Assert.LessOrEqual(t.MaxCross, StreetPlans.Town.Rates.MaxCross);
                Assert.Greater(t.MaxCross, 2);
            }
        }

        [Test]
        public void HeadOn_Grounded_IsAHit_Once()
        {
            var sim = new TrafficSim(1, 42);
            double lane = TownLayout.LaneCentreX(42, 0, 0, -1);
            sim.Launch(0, 0, -1, VehicleKind.Car, (float)(Town0 + 330), 10f);
            int hits = 0;
            for (int i = 0; i < 150; i++)
            {
                Step(sim, Dt, Rider(lane, Town0 + 300 + i * 18f * Dt, 18f));
                hits += sim.Events.Count(e => e.Outcome == VehicleOutcome.Hit);
                foreach (VehicleEvent e in sim.Events.Where(e => e.Outcome == VehicleOutcome.Hit)) Assert.AreEqual(28f, e.ClosingSpeed, 0.01f);
            }
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void AboveTheRoof_ThroughTheOverlap_IsAHop()
        {
            var sim = new TrafficSim(1, 42);
            double lane = TownLayout.LaneCentreX(42, 0, 0, -1);
            sim.Launch(0, 0, -1, VehicleKind.Car, (float)(Town0 + 330), 10f);
            var outcomes = new List<VehicleOutcome>();
            for (int i = 0; i < 150; i++)
            {
                Step(sim, Dt, Rider(lane, Town0 + 300 + i * 18f * Dt, 18f, altitude: 1.6f));
                outcomes.AddRange(sim.Events.Select(e => e.Outcome));
            }
            CollectionAssert.AreEquivalent(new[] { VehicleOutcome.Horn, VehicleOutcome.Hopped }, outcomes);

            // A plow needs a bigger jump: 1.6 m is not over its 2.6 m cab
            sim.Reset();
            sim.Launch(0, 0, 1, VehicleKind.Plow, (float)(Town0 + 330), 6f);
            double down = TownLayout.LaneCentreX(42, 0, 0, 1);
            outcomes.Clear();
            for (int i = 0; i < 300; i++)
            {
                Step(sim, Dt, Rider(down, Town0 + 300 + i * 18f * Dt, 18f, altitude: 1.6f));
                outcomes.AddRange(sim.Events.Select(e => e.Outcome));
            }
            CollectionAssert.AreEqual(new[] { VehicleOutcome.Hit }, outcomes);
        }

        [Test]
        public void DippingMidOverlap_IsAHit()
        {
            var sim = new TrafficSim(1, 42);
            double lane = TownLayout.LaneCentreX(42, 0, 0, 1);
            sim.Launch(0, 0, 1, VehicleKind.Plow, (float)(Town0 + 320), 6f);
            var outcomes = new List<VehicleOutcome>();
            float z = (float)(Town0 + 300);
            for (int i = 0; i < 400; i++)
            {
                // High over the plow's tail, then down onto it
                float gap = (float)(sim.Vehicles.Count > 0 ? sim.Vehicles[0].Z - z : 100);
                float altitude = gap > 0f ? 3.5f : 0.5f;
                Step(sim, Dt, Rider(lane, z, 12f, altitude));
                outcomes.AddRange(sim.Events.Select(e => e.Outcome));
                z += 12f * Dt;
            }
            CollectionAssert.AreEqual(new[] { VehicleOutcome.Hit }, outcomes, "nobody passes through a body");
        }

        [Test]
        public void Passing1mOff_IsACloseCall_3mOffIsNothing()
        {
            foreach (double off in new[] { 1.0, 3.0 })
            {
                var sim = new TrafficSim(1, 42);
                double lane = TownLayout.LaneCentreX(42, 0, 0, -1);
                sim.Launch(0, 0, -1, VehicleKind.Car, (float)(Town0 + 330), 10f);
                double x = lane - (TrafficSim.CarHalfWidth + TrafficSim.RiderRadius + off);
                var outcomes = new List<VehicleOutcome>();
                for (int i = 0; i < 150; i++)
                {
                    Step(sim, Dt, Rider(x, Town0 + 300 + i * 18f * Dt, 18f));
                    outcomes.AddRange(sim.Events.Select(e => e.Outcome));
                }
                if (off < TrafficSim.CloseCallMargin) CollectionAssert.AreEqual(new[] { VehicleOutcome.CloseCall }, outcomes);
                else CollectionAssert.IsEmpty(outcomes);
            }
        }

        [Test]
        public void EveryClosePass_IsCounted_WhateverTheFrames()
        {
            // Far from the origin a position is only good to a millimetre, and the rider never moves quite
            // as their speed says: a car may draw level between one step's end and the next one's start
            float x = (float)TownLayout.LaneCentreX(42, 0, 0, -1) + TrafficSim.CarHalfWidth + TrafficSim.RiderRadius + 1f;
            float z = (float)(Town0 + 400);
            foreach (float strayed in new[] { 0f, 0.02f, -0.02f })
            {
                int missed = 0, twice = 0;
                for (int run = 0; run < 1500; run++)
                {
                    var sim = new TrafficSim(1, 42);
                    int id = sim.Launch(0, 0, -1, VehicleKind.Car, z + 6f + run * 0.0137f % 1f, 10f);
                    float dt = 0.008f + run % 23 * 0.0011f;
                    int calls = 0;
                    for (float t = 0f; t < 1.5f; t += dt)
                    {
                        float shake = (int)(t / dt) % 2 == 0 ? strayed : 0f;
                        Step(sim, dt, Rider(x, z + shake, 0f));
                        calls += sim.Events.Count(e => e.Id == id && e.Outcome == VehicleOutcome.CloseCall);
                    }
                    if (calls == 0) missed++;
                    if (calls > 1) twice++;
                }
                Assert.AreEqual(0, missed, $"passes missed of 1500, the rider {strayed} m off their line");
                Assert.AreEqual(0, twice, "and none pays twice");
            }
        }

        [Test]
        public void NotVulnerable_IsNeverHit()
        {
            var sim = new TrafficSim(1, 42);
            double lane = TownLayout.LaneCentreX(42, 0, 0, -1);
            sim.Launch(0, 0, -1, VehicleKind.Van, (float)(Town0 + 330), 10f);
            for (int i = 0; i < 300; i++)
            {
                Step(sim, Dt, Rider(lane, Town0 + 300 + i * 18f * Dt, 18f, vulnerable: false));
                Assert.IsFalse(sim.Events.Any(e => e.Outcome == VehicleOutcome.Hit || e.Outcome == VehicleOutcome.CloseCall));
            }
        }

        [Test]
        public void Horn_ComesBeforeContact_ForCarsNotPlows()
        {
            var sim = new TrafficSim(1, 42);
            double lane = TownLayout.LaneCentreX(42, 0, 0, -1);
            sim.Launch(0, 0, -1, VehicleKind.Car, (float)(Town0 + 360), 10f);
            int horn = -1, hit = -1;
            for (int i = 0; i < 400; i++)
            {
                Step(sim, Dt, Rider(lane, Town0 + 300 + i * 18f * Dt, 18f));
                foreach (VehicleEvent e in sim.Events)
                {
                    if (e.Outcome == VehicleOutcome.Horn) horn = i;
                    if (e.Outcome == VehicleOutcome.Hit) hit = i;
                }
            }
            Assert.GreaterOrEqual(horn, 0);
            Assert.Greater(hit, horn);
            Assert.AreEqual(TrafficSim.HornTime, (hit - horn) * Dt, 0.15f, "the horn sounds about HornTime ahead");

            // A plow never honks
            sim.Reset();
            sim.Launch(0, 0, 1, VehicleKind.Plow, (float)(Town0 + 360), 6f);
            double down = TownLayout.LaneCentreX(42, 0, 0, 1);
            for (int i = 0; i < 600; i++)
            {
                Step(sim, Dt, Rider(down, Town0 + 300 + i * 18f * Dt, 18f));
                Assert.IsFalse(sim.Events.Any(e => e.Outcome == VehicleOutcome.Horn));
            }
        }

        [Test]
        public void Warning_LeadsAHit_ByAtLeast1s()
        {
            Tally t = Ride(TownLayout.LaneCentre, 22f, 120f);
            Assert.Greater(t.Hits, 0);
            Assert.AreEqual(t.Hits, t.Warned, "every hit was warned of");
            Assert.GreaterOrEqual(t.Lead / t.Warned, 1.4, "mean warning lead (s)");

            Tally up = Ride(-TownLayout.LaneCentre, 22f, 120f);
            Assert.GreaterOrEqual(up.Lead / up.Warned, 1.4);
        }

        [Test]
        public void Encounters_StayInTheirBands()
        {
            Tally up = Ride(-TownLayout.LaneCentre, 22f, 120f);
            Assert.That(up.Hits / up.Minutes, Is.InRange(6.0, 14.0), "the wrong way up a lane at 79 km/h: hits a minute");

            Tally centre = Ride(0, 14f, 120f);
            Assert.That(centre.Calls / centre.Minutes, Is.InRange(4.0, 12.0), "threading the centre line at 50 km/h: close calls a minute");

            foreach (double dx in new[] { 9.0, 48.0 })
            {
                Tally safe = Ride(dx, 22f, 120f);
                Assert.AreEqual(0, safe.Hits + safe.Calls + safe.Horns, "the sidewalks and back lanes are safe lines, but for what crosses them");
            }
        }

        [Test]
        public void Launch_IsNotCappedAndNearestDistanceMeasuresFootprints()
        {
            var sim = new TrafficSim(1, 42);
            for (int i = 0; i < StreetPlans.Town.Rates.MaxHill + 2; i++) sim.Launch(0, i, 1, VehicleKind.Car, (float)(Town0 + 400 + i), 10f);
            Assert.AreEqual(StreetPlans.Town.Rates.MaxHill + 2, sim.Vehicles.Count);

            TownVehicle v = sim.Vehicles[0];
            Assert.AreEqual(0f, sim.NearestDistance(v.X, v.Z));
            Assert.AreEqual(3f, sim.NearestDistance(v.X - v.HalfWidth - 3f, v.Z), 1e-4f);
            sim.Reset();
            Assert.AreEqual(float.PositiveInfinity, sim.NearestDistance(0, 0));
        }

        [Test]
        public void CrossingClear_LooksBothWays_AsFarAsACarComesInTheTime()
        {
            var sim = new TrafficSim(1, 42);
            float cx = (float)TownLayout.StreetCentreX(42, 0, 0), z = (float)(Town0 + 400);
            Assert.IsTrue(sim.CrossingClear(cx, z, 8f), "an empty street");

            sim.Launch(0, 0, -1, VehicleKind.Car, z + 60f, 10f);
            Assert.IsFalse(sim.CrossingClear(cx, z, 8f), "one on its way up");
            Assert.IsTrue(sim.CrossingClear(cx, z, 4f), "time enough before it comes");
            Assert.IsTrue(sim.CrossingClear(cx, z + 90f, 8f), "gone by there");
            Assert.IsTrue(sim.CrossingClear(cx + (float)TownLayout.StreetSpacing, z, 8f), "the next street over");

            sim.Reset();
            sim.Launch(0, 0, 1, VehicleKind.Plow, z - 40f, 6f);
            Assert.IsFalse(sim.CrossingClear(cx, z, 8f), "a plow on its way down");
            Assert.IsFalse(sim.CrossingClear(cx, z - 40f, 0f), "and one standing right there");
            Assert.IsTrue(sim.CrossingClear(cx, z - 55f, 8f));
        }
    }
}
