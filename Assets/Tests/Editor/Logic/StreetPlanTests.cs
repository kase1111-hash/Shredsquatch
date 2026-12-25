using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The places with streets (StreetPlan), their signals and what drives there: every plan of StreetPlans.All,
    /// and one of this test's own with other measures and two lanes each way, goes through the same checks. The
    /// rule a rider can rely on: while the hill street is shown green or yellow, nothing crosses it.
    /// </summary>
    [TestFixture]
    public class StreetPlanTests
    {
        private const int Seed = 42;
        private const float Dt = 1f / 60f;

        // Somewhere else, to show what a plan can change: farther streets and crossings, a longer turn, two lanes each way
        private sealed class WidePlan : StreetPlan
        {
            private static readonly StreetSignalTiming Turn = new StreetSignalTiming(9, 3, 2, 6, 3, 2);
            private static readonly StreetRates Busy = new StreetRates { MaxHill = 12, UpGapMin = 40f, UpGapMax = 90f, DownGapMin = 50f, DownGapMax = 120f };

            public override int Dice => 77;
            public override bool TryGet(double z, out int cycle)
            {
                cycle = 0;
                return z >= 32000 && z < 32000 + RoadEnd;
            }
            public override double Start(int cycle) => 32000;     // halfway between two towns: near neither
            public override double RoadEnd => 1000;
            public override double CentreX(int seed, int cycle, int street) => 17 + street * StreetSpacing;
            public override double StreetSpacing => 120;
            public override double LaneWidth => 3.6;
            public override int LanesEachWay => 2;
            public override int Crossings => 4;
            public override double CrossingV(int crossing) => 120 + 200 * crossing;
            public override StreetSignalTiming Signals => Turn;
            public override StreetRates Rates => Busy;
            public override StreetCrossing Crossing => new StreetCrossing
            {
                StopDown = 1, StopUp = 16, RoadFrom = 3, RoadTo = 11, LanePlusX = 5, LaneMinusX = 9, PostAbove = 2, PostBelow = 12, PostD = 9.5
            };
        }

        private static readonly StreetPlan Wide = new WidePlan();

        private static IEnumerable<StreetPlan> Plans => StreetPlans.All.Concat(new[] { Wide });

        private static TrafficSim SimOn(StreetPlan plan, int seed, float fog = 160f) => new TrafficSim(seed, Seed, new[] { plan }) { Fog = fog };

        private static AvalancheRider Rider(double x, double z, float speed) => new AvalancheRider { X = (float)x, Z = (float)z, Speed = speed, Vulnerable = true };

        [Test]
        public void WhatCrosses_IsThereBeforeTheRiderIs()
        {
            // Hollypine's first road lies far enough into the town to be out of sight from above it
            foreach (StreetPlan plan in Plans.Where(p => p.CrossingV(0) < 130))
            {
                int seen = 0;
                for (int seed = 1; seed <= 12; seed++)
                {
                    TrafficSim sim = SimOn(plan, seed);
                    double x = plan.CentreX(Seed, 0, 0), clock = seed * 3.7;
                    for (double v = -140; v < 0; v += 0.5)
                    {
                        sim.Step(Dt, clock += Dt, Rider(x, plan.Start(0) + v, 30f));
                        Assert.IsFalse(sim.Vehicles.Any(c => c.Axis == 0), "nothing drives the hill streets before the rider is on them");
                    }
                    if (sim.Vehicles.Any(c => c.Axis == 1)) seen++;
                }
                Assert.Greater(seen, 8, plan.GetType().Name + ": cars on its first road across, seen from above");
            }
        }

        [Test]
        public void ThePlans_KeepTheirPromises()
        {
            Assert.AreEqual(Plans.Count(), Plans.Select(p => p.Dice).Distinct().Count(), "each its own dice");
            foreach (StreetPlan plan in Plans)
            {
                StreetCrossing c = plan.Crossing;
                Assert.IsTrue(c.StopDown < c.RoadFrom && c.RoadFrom < c.LanePlusX && c.LanePlusX < c.LaneMinusX && c.LaneMinusX < c.RoadTo && c.RoadTo < c.StopUp, "down a crossing in order");
                Assert.Greater(c.PostD, plan.LaneOuter + 0.5, "the posts stand beside the lanes");
                Assert.IsTrue(c.PostAbove < c.RoadFrom && c.PostBelow > c.RoadTo, "and beside the road across");
                Assert.Greater(c.LaneMinusX - c.LanePlusX, 2 * TrafficSim.VanHalfWidth + 0.5, "two cars pass each other on it");
                for (int i = 1; i < plan.Crossings; i++) Assert.Greater(plan.CrossingV(i) - plan.CrossingV(i - 1), 60, "crossings well apart");
                Assert.IsTrue(plan.CrossingV(0) >= 0 && plan.CrossingV(plan.Crossings - 1) + c.StopUp <= plan.RoadEnd);

                double pace = CrossTraffic.Speed(plan), half = plan.Signals.Period / 2;
                Assert.That(pace, Is.InRange(7.0, 13.0), "a pace for a town street");
                Assert.AreEqual(plan.StreetSpacing, pace * half, 1e-9, "one street on in half a turn");
                Assert.Greater(plan.Rates.CrossGap, 2 * TrafficSim.VanHalfLength + 4);

                double start = plan.Start(0);
                Assert.IsTrue(plan.TryGet(start + 1, out int cycle) && cycle == 0);
                Assert.IsFalse(plan.TryGet(start - 1, out _));
                for (int k = -3; k <= 3; k++) Assert.AreEqual(k, plan.NearestStreet(Seed, 0, plan.CentreX(Seed, 0, k) + 0.45 * plan.StreetSpacing));
                Assert.AreEqual(plan.LaneWidth / 2, plan.LaneOffset(1), 1e-9);
                Assert.AreEqual(-plan.LaneOffset(plan.LanesEachWay), plan.LaneOffset(-plan.LanesEachWay), 1e-9);
                Assert.AreEqual(plan.LaneOuter, plan.LaneOffset(plan.LanesEachWay) + plan.LaneWidth / 2, 1e-9);
            }
        }

        [Test]
        public void HollypinesPlan_IsItsLayout()
        {
            StreetPlan plan = StreetPlans.Town;
            for (int k = -3; k <= 3; k++)
            {
                Assert.AreEqual(TownLayout.StreetCentreX(Seed, 0, k), plan.CentreX(Seed, 0, k));
                foreach (int lane in new[] { -1, 1 }) Assert.AreEqual(TownLayout.LaneCentreX(Seed, 0, k, lane), plan.CentreX(Seed, 0, k) + plan.LaneOffset(lane), 1e-9);
            }
            Assert.AreEqual(60, plan.LiveReach);
            Assert.AreEqual(20, plan.Signals.Period);
            Assert.AreEqual(9.6, CrossTraffic.Speed(plan), 1e-9);

            var settings = new TerrainFeatureSettings();
            Assert.IsTrue(StreetPlans.TryAt(settings, TownLayout.TownStart(0) + 300, out StreetPlan at, out _));
            Assert.AreSame(plan, at);
            Assert.IsFalse(StreetPlans.TryAt(settings, TownLayout.TownStart(0) - 300, out _, out _));
            Assert.IsFalse(StreetPlans.TryNear(settings, StreetPlans.Town.Start(0) - StreetPlans.Approach - 1, out _, out _));
            Assert.IsTrue(StreetPlans.TryNear(settings, StreetPlans.Town.Start(0) - StreetPlans.Approach + 1, out at, out _));
            Assert.AreSame(StreetPlans.Town, at);
            settings.Sections = false;
            Assert.IsFalse(StreetPlans.TryAt(settings, TownLayout.TownStart(0) + 300, out _, out _), "no streets on a mountain built without them");

            // No two places on one stretch of the course
            for (double z = 0; z < 60000; z += 25)
            {
                Assert.LessOrEqual(StreetPlans.All.Count(p => p.TryGet(z, out _)), 1);
            }
        }

        [Test]
        public void TheRoadsAcross_AreKnownToWhoeverPutsARiderDown()
        {
            foreach (StreetPlan plan in Plans)
            {
                double road = plan.Start(0) + plan.CrossingV(1) + plan.Crossing.LanePlusX;
                Assert.AreEqual(1, plan.CrossRoadAt(0, road, 0));
                Assert.AreEqual(1, plan.CrossRoadAt(0, plan.Start(0) + plan.CrossingV(1) + plan.Crossing.RoadTo + 0.9, 1));
                Assert.AreEqual(-1, plan.CrossRoadAt(0, plan.Start(0) + plan.CrossingV(1) + plan.Crossing.RoadTo + 0.9, 0));
                Assert.AreEqual(-1, plan.CrossRoadAt(0, plan.Start(0) + plan.CrossingV(1) + 50, 1));
            }
            var settings = new TerrainFeatureSettings();
            for (double z = TownLayout.TownStart(0); z < TownLayout.TownStart(0) + 1200; z += 0.5)
            {
                Assert.AreEqual(TownLayout.InCrossRoad(z, 1), StreetPlans.OnCrossRoad(settings, z, 1), "at " + z);
            }
        }

        [Test]
        public void TheLights_TakeTheirTurns()
        {
            foreach (StreetPlan plan in Plans)
            {
                StreetSignalTiming t = plan.Signals;
                Assert.Greater(t.HillGreen, 5);
                Assert.IsTrue(t.HillYellow >= 2 && t.CrossYellow >= 2 && t.AllRed >= 1 && t.LastRed >= 1);
                for (double phase = 0; phase < t.Period; phase += 0.01)
                {
                    StreetLight hill = t.Hill(phase), cross = t.Cross(phase);
                    Assert.IsTrue(hill == StreetLight.Red || cross == StreetLight.Red, "one of them is always red");
                    Assert.AreEqual(cross == StreetLight.Green, t.ToCrossGreen(phase) == 0);
                    Assert.AreEqual(hill == StreetLight.Green, t.ToHillGreen(phase) == 0);
                    double wait = t.ToCrossGreen(phase);
                    if (wait > 0) Assert.AreEqual(StreetLight.Green, t.Cross((phase + wait + 1e-6) % t.Period));
                }

                // From the run's clock alone, and as good after hours of it; the next street half a turn on
                foreach (double clock in new[] { 0.0, 3.3, 12.0, 7213.7, 1e6 + 0.25 })
                {
                    for (int k = -2; k <= 2; k++)
                    {
                        double phase = plan.Phase(clock, k, 1);
                        Assert.IsTrue(phase >= 0 && phase < t.Period);
                        Assert.AreEqual(phase, plan.Phase(clock + t.Period, k, 1), 1e-6);
                        double next = (plan.Phase(clock, k + 1, 1) - phase + t.Period) % t.Period;
                        Assert.AreEqual(t.Period / 2, next, 1e-6);
                    }
                }
            }
        }

        [Test]
        public void TheHeads_StandOnTheFarSide_AndFaceThoseTheyAreFor()
        {
            foreach (StreetPlan plan in Plans)
            {
                StreetCrossing c = plan.Crossing;
                double cx = plan.CentreX(Seed, 0, 1), top = plan.Start(0) + plan.CrossingV(2), middle = top + (c.RoadFrom + c.RoadTo) / 2;
                var posts = new HashSet<string>();
                for (int way = 0; way < StreetSignalHead.Count; way++)
                {
                    StreetSignalHead head = plan.Head(Seed, 0, 1, 2, way);
                    posts.Add(head.PostX + "," + head.Z);
                    Assert.AreEqual(1, Math.Abs(head.FaceX) + Math.Abs(head.FaceZ));
                    double fromX = way == StreetSignalHead.ToPlusX ? -60 : way == StreetSignalHead.ToMinusX ? 60 : 0;
                    double fromZ = way == StreetSignalHead.Down ? -60 : way == StreetSignalHead.Up ? 60 : 0;
                    Assert.Greater((cx + fromX - head.PostX) * head.FaceX + (middle + fromZ - head.Z) * head.FaceZ, 40, "way " + way + " is faced");
                    Assert.Greater((head.PostX - cx) * fromX * -1 + (head.Z - middle) * fromZ * -1, 0, "way " + way + " looks across the crossing");
                    // On their right: right of a way (dx, dz) down this mountain's axes is (dz, -dx)
                    Assert.Greater((head.PostX - cx) * -fromZ + (head.Z - middle) * fromX, 0, "way " + way + " has it on the right");
                    if (head.ForHill) Assert.Less(Math.Abs(head.HeadX - cx), Math.Abs(head.PostX - cx), "the arm reaches over the street");
                    else Assert.Less(Math.Abs(head.HeadZ - middle), Math.Abs(head.Z - middle), "the arm reaches over the road across");
                    Assert.AreEqual(way < 2, head.ForHill);
                }
                Assert.AreEqual(4, posts.Count, "a post each");

                // The riders' own, from anywhere in the lanes: none of the others is in front of it
                StreetSignalHead own = plan.Head(Seed, 0, 1, 2, StreetSignalHead.Down);
                for (double away = 20; away <= 100; away += 10)
                {
                    for (double x = -plan.LaneOuter; x <= plan.LaneOuter; x += 0.5)
                    {
                        double Across(StreetSignalHead h, double edge) => (h.HeadX + edge - cx - x) / (h.HeadZ - (top - away));
                        const double Wide = StreetSignalHead.HeadWidth / 2, Deep = StreetSignalHead.HeadDeep / 2;
                        StreetSignalHead right = plan.Head(Seed, 0, 1, 2, StreetSignalHead.ToPlusX), left = plan.Head(Seed, 0, 1, 2, StreetSignalHead.Up);
                        Assert.Less(Across(own, Wide), Across(right, -Deep), "at " + away + " m, " + x);
                        Assert.Greater(Across(own, -Wide), Across(left, Wide), "at " + away + " m, " + x);
                    }
                }
            }
            Assert.Greater(StreetSignalHead.LampHeight(StreetLight.Red), StreetSignalHead.LampHeight(StreetLight.Yellow));
            Assert.Greater(StreetSignalHead.LampHeight(StreetLight.Yellow), StreetSignalHead.LampHeight(StreetLight.Green));
        }

        // The hill street's green and yellow are a promise: nobody is on its road across, from post to post
        [Test]
        public void HillGreen_MeansNoCrossCar()
        {
            var found = new CrossCar[32];
            foreach (StreetPlan plan in Plans)
            {
                int met = 0;
                double wide = plan.Crossing.PostD + 2.5;
                for (double clock = 0; clock < 40 * plan.Signals.Period; clock += 0.1)
                {
                    int street = (int)(clock / 100) - 3;
                    double cx = plan.CentreX(Seed, 0, street), z = plan.Start(0) + plan.CrossingV(1);
                    int count = CrossTraffic.Near(plan, Seed, 0, clock, cx, z, 5, 15, 60, 32, found);
                    for (int i = 0; i < count; i++)
                    {
                        if (Math.Abs(found[i].X - cx) > wide + CrossTraffic.HalfLongest) continue;
                        met++;
                        double phase = plan.Phase(clock, street, found[i].Crossing);
                        Assert.AreEqual(StreetLight.Red, plan.Signals.Hill(phase), $"a car {found[i].X - cx:0.0} m from the street's middle at {phase:0.0} s");
                        // And its own light is never red: green as it comes to its line, at the worst yellow as it leaves
                        if (Math.Abs(found[i].X - cx) < plan.LaneOuter) Assert.AreNotEqual(StreetLight.Red, plan.Signals.Cross(phase));
                    }
                }
                Assert.Greater(met, 100, "they do cross");
            }
        }

        [Test]
        public void WhatCrosses_IsAWave_BothWays_FromTheClockAlone()
        {
            var a = new CrossCar[32];
            var b = new CrossCar[32];
            foreach (StreetPlan plan in Plans)
            {
                double x = plan.CentreX(Seed, 0, 0), z = plan.Start(0) + plan.CrossingV(1);
                int plus = 0, minus = 0, vans = 0, all = 0;
                var paints = new HashSet<int>();
                for (double clock = 1000; clock < 1000 + 60 * plan.Signals.Period; clock += 1)
                {
                    int n = CrossTraffic.Near(plan, Seed, 0, clock, x, z, 5, 15, 90, 32, a);
                    int m = CrossTraffic.Near(plan, Seed, 0, clock + 0.5, x, z, 5, 15, 120, 32, b);
                    for (int i = 0; i < n; i++)
                    {
                        CrossCar car = a[i];
                        Assert.AreEqual(CrossTraffic.XAt(plan, Seed, 0, clock, car.Crossing, car.Way, car.Pair, car.Place), car.X, 1e-3);
                        CrossCar later = b.Take(m).Single(o => o.Crossing == car.Crossing && o.Way == car.Way && o.Pair == car.Pair && o.Place == car.Place);
                        Assert.AreEqual(car.X + car.Way * CrossTraffic.Speed(plan) * 0.5, later.X, 0.01, "it drives on at one pace, across a turn of the lights as well");
                        if (i > 0) Assert.LessOrEqual(a[i - 1].Score, car.Score, "nearest first");
                        if (car.Way > 0) plus++;
                        else minus++;
                        all++;
                        if (CrossTraffic.KindOf(plan, Seed, 0, car, 6, out int paint, out _) == VehicleKind.Van) vans++;
                        Assert.That(paint, Is.InRange(0, 5));
                        paints.Add(paint);
                    }
                }
                Assert.IsTrue(plus > 100 && minus > 100, "both ways");
                Assert.That((double)vans / all, Is.InRange(0.08, 0.45));
                Assert.AreEqual(6, paints.Count);
            }
        }

        // An hour of nobody in the way: every car obeys the lights, none touches another, all of them get on
        [Test]
        public void HillTraffic_StopsAtRed_Queues_AndStartsAgain()
        {
            foreach (StreetPlan plan in Plans)
            {
                TrafficSim sim = null;
                StreetCrossing c = plan.Crossing;
                double start = plan.Start(0), x = plan.CentreX(Seed, 0, 0) + 0.5 * plan.StreetSpacing;
                var last = new Dictionary<int, TownVehicle>();
                var stoodFor = new Dictionary<int, double>();
                int stops = 0, queued = 0, starts = 0, crossed = 0, braking = 0;
                double longest = 0;
                const int passes = 12, steps = 60 * 100;
                for (int i = 0; i < passes * steps; i++)
                {
                    double clock = 300 + i * Dt;
                    // The rider goes down between two streets at one pace or another, again and again
                    int pass = i / steps;
                    float pace = 2 + pass % 4 * 2;
                    if (i % steps == 0)
                    {
                        sim = SimOn(plan, 5 + pass);
                        last.Clear();
                        stoodFor.Clear();
                    }
                    sim.Step(Dt, clock, Rider(x, start + 100 + i % steps * Dt * pace, pace));
                    TownVehicle[] hill = sim.Vehicles.Where(v => v.Axis == 0).ToArray();
                    foreach (TownVehicle v in hill)
                    {
                        double nose = v.Z - start + v.Heading * v.HalfLength, tail = v.Z - start - v.Heading * v.HalfLength;
                        if (last.TryGetValue(v.Id, out TownVehicle was))
                        {
                            float speed = Math.Abs(v.VZ), before = Math.Abs(was.VZ);
                            Assert.LessOrEqual(speed, before + TrafficSim.CarPull * Dt + 1e-3f, "pulls away gently");
                            Assert.LessOrEqual(before - speed, 9.5f * Dt + 1e-3f, "and never stops dead");
                            Assert.GreaterOrEqual(v.VZ * v.Heading, 0f);
                            if (speed < 0.3f && before >= 0.3f) stops++;
                            if (speed >= 0.3f && before < 0.3f) starts++;
                            if (speed < 0.3f && v.Braking) braking++;
                            stoodFor.TryGetValue(v.Id, out double stood);
                            stoodFor[v.Id] = stood = speed < 0.3f ? stood + Dt : 0;
                            longest = Math.Max(longest, stood);

                            double noseWas = was.Z - start + was.Heading * was.HalfLength;
                            for (int k = 0; k < plan.Crossings; k++)
                            {
                                double line = plan.CrossingV(k) + (v.Heading > 0 ? c.StopDown : c.StopUp);
                                if ((noseWas - line) * v.Heading >= 0 || (nose - line) * v.Heading < 0) continue;
                                crossed++;
                                Assert.AreNotEqual(StreetLight.Red, plan.Signals.Hill(plan.Phase(clock, v.Street, k)), "over the line on red");
                            }
                        }
                        // Nobody is left standing on the road across when that has green
                        for (int k = 0; k < plan.Crossings; k++)
                        {
                            double from = plan.CrossingV(k) + c.RoadFrom, to = plan.CrossingV(k) + c.RoadTo;
                            if (Math.Max(nose, tail) <= from || Math.Min(nose, tail) >= to) continue;
                            Assert.AreEqual(StreetLight.Red, plan.Signals.Cross(plan.Phase(clock, v.Street, k)), "in the way of what crosses");
                        }
                        foreach (TownVehicle o in hill)
                        {
                            if (o.Id <= v.Id || o.Street != v.Street || o.Lane != v.Lane) continue;
                            float apart = Math.Abs(o.Z - v.Z) - o.HalfLength - v.HalfLength;
                            Assert.Greater(apart, 0.8f, "bumper to bumper");
                            if (apart < 3.5f && Math.Abs(o.VZ) < 0.3f && Math.Abs(v.VZ) < 0.3f) queued++;
                        }
                        last[v.Id] = v;
                    }
                }
                Assert.Greater(crossed, 100, "they get over the crossings");
                Assert.Greater(stops, 40, "they stop at the lights");
                Assert.Greater(starts, 40, "and start again");
                Assert.Greater(queued, 60, "one behind another");
                Assert.Greater(braking, 100, "their brake lights on");
                Assert.Less(longest, 3 * plan.Signals.Period, "none waits for ever");
            }
        }

        [Test]
        public void NoCrossCar_EverMeetsAHillCar()
        {
            foreach (StreetPlan plan in Plans)
            {
                var sim = SimOn(plan, 11);
                double start = plan.Start(0), x = plan.CentreX(Seed, 0, 1) + 4;
                int across = 0;
                for (int i = 0; i < 60 * 600; i++)
                {
                    sim.Step(Dt, 50 + i * Dt, Rider(x, start + 60 + (i * 0.1) % (plan.RoadEnd - 200), 6f));
                    TownVehicle[] all = sim.Vehicles.ToArray();
                    foreach (TownVehicle a in all.Where(v => v.Axis == 1))
                    {
                        across++;
                        Assert.AreEqual(a.Heading, Math.Sign(a.VX));
                        Assert.AreNotEqual(VehicleKind.Plow, a.Kind);
                        foreach (TownVehicle b in all.Where(v => v.Id != a.Id))
                        {
                            bool meet = Math.Abs(a.X - b.X) < a.HalfX + b.HalfX && Math.Abs(a.Z - b.Z) < a.HalfZ + b.HalfZ;
                            Assert.IsFalse(meet, "two vehicles in one place");
                        }
                    }
                }
                Assert.Greater(across, 1000);
            }
        }

        [Test]
        public void ThePausedClock_HoldsWhatCrosses_AndAKeptRunTakesItUpWhereItWas()
        {
            StreetPlan plan = StreetPlans.Town;
            double x = plan.CentreX(Seed, 0, 0), z = plan.Start(0) + plan.CrossingV(1) - 20;
            var first = SimOn(plan, 3);
            var second = SimOn(plan, 3);
            for (int i = 0; i < 700; i++) first.Step(Dt, 100 + i * Dt, Rider(x, z, 0f));
            double now = 100 + 699 * Dt;
            second.Step(Dt, now, Rider(x, z, 0f));
            string Across(TrafficSim sim) => string.Join(";", sim.Vehicles.Where(v => v.Axis == 1).Select(v => $"{v.Crossing} {v.Lane} {v.Street} {v.Place} {v.Kind} {v.Paint} {v.X:0.00} {v.Z:0.00}").OrderBy(s => s));
            Assert.IsNotEmpty(Across(first));
            Assert.AreEqual(Across(first), Across(second), "the same cars in the same places in a run just taken up");
        }

        [Test]
        public void RiderAndCrossCar_HitHopCloseCallAndHorn()
        {
            StreetPlan plan = StreetPlans.Town;
            // A rider down a line that meets the first car of some pair in the middle of its lane
            double roadZ = CrossTraffic.ZAt(plan, 0, 1, 1), speed = 18, meet = 200;
            int pair = 0;
            while (!CrossTraffic.Exists(plan, Seed, 0, 1, 1, pair, 0)) pair++;
            double at = CrossTraffic.XAt(plan, Seed, 0, meet, 1, 1, pair, 0);
            float halfLength = CrossTraffic.KindOf(plan, Seed, 0, new CrossCar { Crossing = 1, Way = 1, Pair = pair }, 6, out _, out _) == VehicleKind.Van ? 2.5f : 2.2f;

            List<VehicleOutcome> Meet(double dx, float altitude, out double hornLead)
            {
                var sim = SimOn(plan, 9);
                var outcomes = new List<VehicleOutcome>();
                double horn = double.NaN;
                hornLead = double.NaN;
                for (double clock = meet - 3; clock < meet + 1.5; clock += Dt)
                {
                    AvalancheRider r = Rider(at + dx, roadZ + (clock - Dt - meet) * speed, (float)speed);
                    r.Altitude = altitude;
                    sim.Step(Dt, clock, r);
                    foreach (VehicleEvent e in sim.Events)
                    {
                        TownVehicle v = sim.Vehicles.First(o => o.Id == e.Id);
                        if (v.Axis != 1 || v.Street != pair || v.Lane != 1 || v.Place != 0) continue;
                        outcomes.Add(e.Outcome);
                        if (e.Outcome == VehicleOutcome.Horn) horn = clock;
                        else if (double.IsNaN(hornLead)) hornLead = clock - horn;
                        if (e.Outcome == VehicleOutcome.Hit) Assert.AreEqual(Math.Sqrt(speed * speed + 9.6 * 9.6), e.ClosingSpeed, 0.05, "it comes from the side");
                    }
                }
                return outcomes;
            }

            CollectionAssert.AreEqual(new[] { VehicleOutcome.Horn, VehicleOutcome.Hit }, Meet(0, 0f, out double lead));
            Assert.Greater(lead, 1.2, "the horn comes in good time");
            CollectionAssert.AreEqual(new[] { VehicleOutcome.Horn, VehicleOutcome.Hopped }, Meet(0, 2.4f, out _));

            // Just before its nose and just behind its tail are close; ten metres off is nothing
            foreach (int end in new[] { -1, 1 })
            {
                CollectionAssert.Contains(Meet(end * (halfLength + 2.2), 0f, out _), VehicleOutcome.CloseCall, end < 0 ? "behind it" : "before it");
                CollectionAssert.IsEmpty(Meet(end * 13, 0f, out _));
            }
        }

        // Whatever line a rider takes, blind to the lights, at 100 km/h: no car that crosses hits them unheard
        [Test]
        public void NothingCrosses_WithoutASound_At100KmH()
        {
            const float speed = 100f / 3.6f;
            foreach (StreetPlan plan in Plans)
            {
                int hits = 0;
                double least = 99;
                for (int run = 0; run < 150; run++)
                {
                    var sim = SimOn(plan, run);
                    double x = plan.CentreX(Seed, 0, 0) + run * 7.3 % plan.StreetSpacing, clock = run * 3.7, z = plan.Start(0);
                    var heard = new List<double>();
                    for (; z < plan.Start(0) + plan.RoadEnd; z += speed * Dt, clock += Dt)
                    {
                        sim.Step(Dt, clock, Rider(x, z, speed));
                        foreach (VehicleEvent e in sim.Events)
                        {
                            if (!sim.Vehicles.Any(v => v.Id == e.Id && v.Axis == 1)) continue;
                            if (e.Outcome == VehicleOutcome.Horn) heard.Add(clock);
                            if (e.Outcome != VehicleOutcome.Hit) continue;
                            hits++;
                            // Its own, or that of the one before it when they come together
                            double lead = heard.Where(h => clock - h < 3).Select(h => clock - h).DefaultIfEmpty(0).Max();
                            least = Math.Min(least, lead);
                        }
                    }
                }
                Assert.Greater(hits, 5, "a rider blind to the lights is hit now and then");
                Assert.GreaterOrEqual(least, 1.0, "s of warning at the least");
            }
        }

        [Test]
        public void OneFleet_ChangesItsPlanWithThePlace()
        {
            var sim = new TrafficSim(5, Seed, new[] { StreetPlans.Town, Wide }) { Fog = 160f };
            double clock = 0;
            double town = StreetPlans.Town.Start(0);
            for (int i = 0; i < 1500; i++) sim.Step(Dt, clock += Dt, Rider(20, town + 200 + i * 0.2, 12f));
            Assert.AreSame(StreetPlans.Town, sim.Plan);
            Assert.IsTrue(sim.Vehicles.Any(v => v.Axis == 0) && sim.Vehicles.Any(v => v.Axis == 1));

            for (int i = 0; i < 1500; i++)
            {
                sim.Step(Dt, clock += Dt, Rider(20, 32000 + 200 + i * 0.2, 12f));
                Assert.AreSame(Wide, sim.Plan);
                foreach (TownVehicle v in sim.Vehicles)
                {
                    Assert.IsTrue(Wide.TryGet(v.Z, out _), "none is left over from the other place");
                    if (v.Axis == 0) Assert.AreEqual(Wide.CentreX(Seed, 0, v.Street) + Wide.LaneOffset(v.Lane), v.X, 0.01);
                }
            }
            CollectionAssert.AreEquivalent(new[] { -2, -1, 1, 2 }, LanesDriven(), "all four lanes of the other place's streets");
        }

        private static int[] LanesDriven()
        {
            var sim = SimOn(Wide, 21);
            var lanes = new HashSet<int>();
            for (int i = 0; i < 6000; i++)
            {
                sim.Step(Dt, i * Dt, Rider(20, 32000 + 100 + i * 0.1, 6f));
                foreach (TownVehicle v in sim.Vehicles.Where(v => v.Axis == 0)) lanes.Add(v.Lane);
            }
            return lanes.ToArray();
        }

        [Test]
        public void ThePhone_HasFewerThatCross()
        {
            StreetPlan plan = StreetPlans.Town;
            int most = 0;
            var sim = SimOn(plan, 2);
            sim.Light = true;
            for (int i = 0; i < 6000; i++)
            {
                sim.Step(Dt, i * Dt, Rider(plan.CentreX(Seed, 0, 0), plan.Start(0) + 100 + i * 0.1, 6f));
                most = Math.Max(most, sim.Vehicles.Count(v => v.Axis == 1));
            }
            Assert.AreEqual(plan.Rates.LightMaxCross, most);
        }

        [Test]
        public void SomebodyCrossing_TrustsARedLight()
        {
            StreetPlan plan = StreetPlans.Town;
            float cx = (float)plan.CentreX(Seed, 0, 0);
            float walk = (float)(plan.Start(0) + plan.CrossingV(2) + (TownLayout.CrosswalkFrom + TownLayout.CrosswalkTo) / 2);
            var sim = SimOn(plan, 4, 60f);
            int clearOnRed = 0, red = 0, before = 0, wrong = 0;
            for (int i = 0; i < 60 * 400; i++)
            {
                double clock = i * Dt;
                sim.Step(Dt, clock, Rider(cx + 9, walk - 40, 0f));
                double phase = plan.Phase(clock, 0, 2);
                if (plan.Signals.Hill(phase) != StreetLight.Red || plan.Signals.ToHillGreen(phase) < 6) continue;
                red++;
                bool clear = sim.CrossingClear(cx, walk, 6f);
                if (clear) clearOnRed++;
                if (sim.Vehicles.Any(v => v.Axis == 0 && Math.Abs(v.VZ) < 0.3f && v.Heading < 0 && v.Z > walk && v.Z < walk + 12 && Math.Abs(v.X - cx) < 5)) before += clear ? 1 : 0;
                if (clear && sim.Vehicles.Any(v => v.Axis == 0 && Math.Abs(v.X - cx) < 5 && Math.Abs(v.Z - walk) < v.HalfLength + 0.9f)) wrong++;
            }
            Assert.Greater(clearOnRed, red * 0.7, "with the hill street held they may go");
            Assert.Greater(before, 0, "in front of one that waits");
            Assert.AreEqual(0, wrong);
        }
    }
}
