using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The engine-free cores of Avalanche Mode (AvalancheSim) and Storm Mode (WindModel).
    /// </summary>
    [TestFixture]
    public class GameModeSimTests
    {
        private const float Dt = 1f / 60f;

        private static AvalancheRider Rider(float x, float z, float speed = 25f, float altitude = 0f, bool vulnerable = true, float lateral = 0f)
        {
            return new AvalancheRider { X = x, Z = z, Speed = speed, LateralSpeed = lateral, Altitude = altitude, Vulnerable = vulnerable };
        }

        /// <summary>Ride straight down at constant speed and collect what the avalanche does.</summary>
        private static List<BoulderEvent> RideStraight(AvalancheSim sim, float seconds, float speed, float distanceKm,
            Func<AvalancheSim, float, float> steer = null, float altitude = 0f, bool vulnerable = true)
        {
            var events = new List<BoulderEvent>();
            float x = 0f;
            float z = 0f;
            for (float t = 0f; t < seconds; t += Dt)
            {
                if (steer != null) x = steer(sim, x);
                z += speed * Dt;
                sim.Step(Dt, Rider(x, z, speed, altitude, vulnerable), distanceKm);
                events.AddRange(sim.Events);
            }
            return events;
        }

        #region Avalanche

        [Test]
        public void Avalanche_HoldsOffUntilItsStartDistance()
        {
            var sim = new AvalancheSim(1);
            RideStraight(sim, 60f, 25f, AvalancheSim.StartDistanceKm - 0.01f);
            Assert.AreEqual(0, sim.Boulders.Count);

            RideStraight(sim, AvalancheSim.FirstWaveDelay + 0.5f, 25f, AvalancheSim.StartDistanceKm);
            Assert.Greater(sim.Boulders.Count, 0);
        }

        [Test]
        public void Avalanche_IsDeterministicForASeed()
        {
            var a = new AvalancheSim(99);
            var b = new AvalancheSim(99);
            var c = new AvalancheSim(100);
            bool differs = false;

            float z = 0f;
            for (int i = 0; i < 60 * 40; i++)
            {
                z += 25f * Dt;
                AvalancheRider rider = Rider(0f, z);
                a.Step(Dt, rider, 3f);
                b.Step(Dt, rider, 3f);
                c.Step(Dt, rider, 3f);

                Assert.AreEqual(a.Boulders.Count, b.Boulders.Count);
                for (int k = 0; k < a.Boulders.Count; k++)
                {
                    Assert.AreEqual(a.Boulders[k].X, b.Boulders[k].X);
                    Assert.AreEqual(a.Boulders[k].Z, b.Boulders[k].Z);
                    Assert.AreEqual(a.Boulders[k].Radius, b.Boulders[k].Radius);
                }

                if (a.Boulders.Count != c.Boulders.Count
                    || (a.Boulders.Count > 0 && a.Boulders[0].X != c.Boulders[0].X))
                {
                    differs = true;
                }
            }

            Assert.IsTrue(differs, "a different seed gives a different avalanche");
        }

        [Test]
        public void Avalanche_ResetReplaysTheSameRun()
        {
            var sim = new AvalancheSim(5);
            List<BoulderEvent> first = RideStraight(sim, 60f, 25f, 5f);
            sim.Reset();
            Assert.AreEqual(0, sim.Boulders.Count);
            List<BoulderEvent> second = RideStraight(sim, 60f, 25f, 5f);

            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].Outcome, second[i].Outcome);
                Assert.AreEqual(first[i].Side, second[i].Side);
            }
        }

        [Test]
        public void Avalanche_ABoulderThatMeetsRock_BreaksThereAndNeverReachesTheRider()
        {
            // Rock right across the way: 40 m above the rider, then 40 m below
            foreach (float at in new[] { -40f, 40f })
            {
                var sim = new AvalancheSim(5);
                var open = new AvalancheSim(5);
                var broken = new HashSet<int>();
                int sent = 0, events = 0, openEvents = 0;
                sim.Blocked = (x, z, radius) =>
                {
                    Assert.That(radius, Is.InRange(AvalancheSim.MinRadius, AvalancheSim.MaxRadius));
                    return z > at && z < at + 20f;
                };

                for (float t = 0f; t < 60f; t += Dt)
                {
                    sim.Step(Dt, Rider(0f, 0f, 0f), 5f);
                    open.Step(Dt, Rider(0f, 0f, 0f), 5f);
                    sent += sim.Spawned.Count;
                    events += sim.Events.Count;
                    openEvents += open.Events.Count;
                    foreach (Boulder b in sim.Boulders) Assert.That(b.Z, Is.LessThanOrEqualTo(at), "rolled on through the rock");
                    foreach (Boulder b in sim.Broken)
                    {
                        Assert.That(b.Z, Is.InRange(at, at + 1f), "breaks where it meets the rock");
                        Assert.That(broken.Add(b.Id), "each breaks once");
                    }
                }

                Assert.That(sent, Is.GreaterThan(3));
                Assert.That(broken.Count, Is.InRange(sent - sim.Boulders.Count, sent));
                Assert.That(openEvents, Is.GreaterThan(0), "without the rock some reach the rider");
                Assert.That(events, at < 0f ? Is.Zero : Is.EqualTo(openEvents), "sheltered below the rock, and only there");
                sim.Clear();
                Assert.That(sim.Broken, Is.Empty);
            }
        }

        [Test]
        public void Avalanche_BouldersComeFromBehindAndOvertake()
        {
            foreach (float speed in new[] { 0f, 14f, 25f, 33f })
            {
                var sim = new AvalancheSim(3);
                float z = 0f;
                var seen = new HashSet<int>();
                var passed = new HashSet<int>();

                for (float t = 0f; t < 40f; t += Dt)
                {
                    z += speed * Dt;
                    sim.Step(Dt, Rider(200f, z, speed), 2f);   // far off to the side: never hit

                    foreach (int id in sim.Spawned) seen.Add(id);
                    foreach (Boulder b in sim.Boulders)
                    {
                        Assert.GreaterOrEqual(b.Speed, AvalancheSim.MinSpeed, $"rider at {speed} m/s");
                        Assert.GreaterOrEqual(b.Speed, speed + AvalancheSim.MinClosingSpeed - 0.01f, $"rider at {speed} m/s");
                        Assert.GreaterOrEqual(b.Radius, AvalancheSim.MinRadius);
                        Assert.LessOrEqual(b.Radius, AvalancheSim.MaxRadius);
                        if (b.Age < Dt * 1.5f) Assert.Less(b.Z, z - AvalancheSim.SpawnBehind + 1f, "spawns behind the rider");
                        if (b.Z > z) passed.Add(b.Id);
                    }
                }

                Assert.Greater(seen.Count, 2, $"rider at {speed} m/s");
                Assert.Greater(passed.Count, 1, $"boulders overtake a rider at {speed} m/s");
            }
        }

        [Test]
        public void Avalanche_StandingInALaneGetsHitExactlyOncePerBoulder()
        {
            var sim = new AvalancheSim(11);
            var hits = new Dictionary<int, int>();
            float z = 0f;
            float x = 0f;
            int target = -1;

            for (float t = 0f; t < 30f; t += Dt)
            {
                z += 20f * Dt;

                // Lock onto the first boulder and sit dead in its path
                if (target < 0 && sim.Boulders.Count > 0) target = sim.Boulders[0].Id;
                foreach (Boulder b in sim.Boulders)
                {
                    if (b.Id == target) x = b.X;
                }

                sim.Step(Dt, Rider(x, z, 20f), 1f);
                foreach (BoulderEvent e in sim.Events)
                {
                    if (e.Outcome != BoulderOutcome.Hit) continue;
                    hits.TryGetValue(e.Id, out int n);
                    hits[e.Id] = n + 1;
                }
            }

            Assert.IsTrue(hits.ContainsKey(target), "the boulder the rider stood in front of hit them");
            foreach (KeyValuePair<int, int> pair in hits)
            {
                Assert.AreEqual(1, pair.Value, $"boulder {pair.Key}");
            }
        }

        [Test]
        public void Avalanche_SteppingOutOfTheLaneAvoidsTheHit()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var sim = new AvalancheSim(seed);

                // A rider doing what the warnings ask: get out of the way of whatever arrives next
                foreach (float speed in new[] { 8f, 25f, 33f })
                {
                    sim.Reset();
                    List<BoulderEvent> events = RideStraight(sim, 90f, speed, 9f, (s, x) => SafestSpot(s, x));
                    foreach (BoulderEvent e in events)
                    {
                        Assert.AreNotEqual(BoulderOutcome.Hit, e.Outcome, $"seed {seed} at {speed} m/s");
                    }
                }
            }
        }

        /// <summary>
        /// Steer toward the nearest spot clear of the boulders that arrive next. Later waves are
        /// dealt with once the first has gone by, the way a rider reacting to the warnings would.
        /// </summary>
        private static float SafestSpot(AvalancheSim sim, float x)
        {
            const float lateralSpeed = 5f;     // m/s: an unhurried carve

            // Every unresolved boulder is still behind the rider; the furthest downhill arrives first
            float front = float.MinValue;
            foreach (Boulder b in sim.Boulders)
            {
                if (!b.Resolved) front = Math.Max(front, b.Z);
            }

            float best = x;
            float bestCost = float.MaxValue;

            for (float candidate = x - 30f; candidate <= x + 30f; candidate += 0.25f)
            {
                bool clear = true;
                foreach (Boulder b in sim.Boulders)
                {
                    // Only the wave at the front matters yet (its boulders are within ~12 m of each other)
                    if (b.Resolved || b.Z < front - 20f) continue;
                    if (Math.Abs(b.X - candidate) < b.Radius + AvalancheSim.RiderRadius + 0.75f) clear = false;
                }
                if (!clear) continue;

                // Dead centre in a lane both ways out cost the same; always break the tie to the
                // right, or rounding makes the rider dither in place until the boulder arrives
                float cost = Math.Abs(candidate - x) - (candidate > x ? 0.3f : 0f);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = candidate;
                }
            }

            float step = lateralSpeed * Dt;
            return Math.Abs(best - x) <= step ? best : x + Math.Sign(best - x) * step;
        }

        [Test]
        public void Avalanche_WavesAlwaysLeaveAGapToStandIn()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var sim = new AvalancheSim(seed);
                float z = 0f;
                for (float t = 0f; t < 60f; t += Dt)
                {
                    z += 25f * Dt;
                    sim.Step(Dt, Rider(0f, z), 12f);   // full difficulty
                    if (sim.Spawned.Count < 2) continue;

                    var wave = new List<Boulder>();
                    foreach (Boulder b in sim.Boulders)
                    {
                        if (b.Age < Dt * 1.5f) wave.Add(b);
                    }
                    wave.Sort((p, q) => p.X.CompareTo(q.X));

                    Assert.LessOrEqual(wave.Count, AvalancheSim.MaxWaveSize);
                    for (int i = 1; i < wave.Count; i++)
                    {
                        float gap = wave[i].X - wave[i].Radius - (wave[i - 1].X + wave[i - 1].Radius);
                        Assert.GreaterOrEqual(gap, AvalancheSim.MinGap - 0.001f, $"seed {seed}");
                    }
                }
            }
        }

        [Test]
        public void Avalanche_AnInvincibleRiderIsNotHit_AndAHighOneHopsIt()
        {
            var sim = new AvalancheSim(11);
            List<BoulderEvent> invincible = RideStraight(sim, 40f, 20f, 1f, (s, x) => InFrontOfFirst(s, x), 0f, false);
            Assert.AreEqual(0, invincible.Count, "no events for a rider who cannot be hit");

            sim.Reset();
            List<BoulderEvent> airborne = RideStraight(sim, 40f, 20f, 1f, (s, x) => InFrontOfFirst(s, x), 6f);
            Assert.Greater(airborne.Count, 0);
            foreach (BoulderEvent e in airborne)
            {
                Assert.AreNotEqual(BoulderOutcome.Hit, e.Outcome);
            }
            Assert.IsTrue(airborne.Exists(e => e.Outcome == BoulderOutcome.Hopped));
        }

        private static float InFrontOfFirst(AvalancheSim sim, float x)
        {
            foreach (Boulder b in sim.Boulders)
            {
                if (!b.Resolved) return b.X;
            }
            return x;
        }

        [Test]
        public void Avalanche_ANearMissIsReportedWithItsSide()
        {
            var sim = new AvalancheSim(11);
            // Ride just outside the first unresolved boulder's lane, on its right
            List<BoulderEvent> events = RideStraight(sim, 40f, 20f, 1f, (s, x) =>
            {
                foreach (Boulder b in s.Boulders)
                {
                    if (!b.Resolved) return b.X + b.Radius + AvalancheSim.RiderRadius + 1f;
                }
                return x;
            });

            Assert.IsTrue(events.Exists(e => e.Outcome == BoulderOutcome.NearMiss));
            foreach (BoulderEvent e in events)
            {
                Assert.AreNotEqual(BoulderOutcome.Hit, e.Outcome);
                if (e.Outcome == BoulderOutcome.NearMiss && e.Side > 0f)
                {
                    Assert.Fail("the boulder passed on the rider's left, so Side must be -1");
                }
            }
        }

        [Test]
        public void Avalanche_GetsBusierWithDistanceAndCleansUpAfterItself()
        {
            Assert.AreEqual(AvalancheSim.MaxInterval, AvalancheSim.WaveInterval(0f), 0.001f);
            Assert.AreEqual(AvalancheSim.MinInterval, AvalancheSim.WaveInterval(50f), 0.001f);
            Assert.Greater(AvalancheSim.WaveInterval(1f), AvalancheSim.WaveInterval(6f));
            Assert.AreEqual(0f, AvalancheSim.Difficulty(AvalancheSim.StartDistanceKm), 0.0001f);
            Assert.AreEqual(1f, AvalancheSim.Difficulty(AvalancheSim.FullDifficultyKm), 0.0001f);

            // Ten minutes at full difficulty: the boulder list never piles up
            var sim = new AvalancheSim(7);
            float z = 0f;
            int max = 0;
            for (float t = 0f; t < 600f; t += Dt)
            {
                z += 25f * Dt;
                sim.Step(Dt, Rider(0f, z), 20f);
                max = Math.Max(max, sim.Boulders.Count);
            }
            Assert.LessOrEqual(max, 3 * AvalancheSim.MaxWaveSize, "old boulders are removed");
        }

        [Test]
        public void Avalanche_APassedBoulderIsNeverCaughtUp()
        {
            // Crawling when the wave goes by, flat out straight after (a tuck, a nitro): the rocks
            // must keep pulling away and leave by distance. They used to keep the speed they
            // passed at, so the rider rode through them or watched them vanish in plain view.
            var sim = new AvalancheSim(5);
            float z = 0f;
            float speed = 10f;
            bool passed = false;

            for (float t = 0f; t < 120f; t += Dt)
            {
                if (passed) speed = Math.Min(45f, speed + 12f * Dt);
                z += speed * Dt;
                sim.Step(Dt, Rider(0f, z, speed, 0f, false), 6f);

                foreach (Boulder b in sim.Boulders)
                {
                    if (!b.Resolved) continue;
                    passed = true;

                    float reach = b.Radius + AvalancheSim.RiderRadius;
                    Assert.GreaterOrEqual(b.Z, z - reach - 0.01f, "a passed boulder never drops back behind the rider");
                    Assert.GreaterOrEqual(b.Speed, speed + AvalancheSim.MinClosingSpeed - 0.01f, "it keeps pulling away");
                    Assert.Less(b.Age, AvalancheSim.MaxAge - 5f, "it leaves by distance long before it would time out");
                }
            }

            Assert.IsTrue(passed, "no wave passed in two minutes");
        }

        [Test]
        public void Avalanche_ABoulderOnlyHitsWhenItTouches()
        {
            // Just inside the edge of a boulder's path: the hit comes when the two circles meet,
            // not when the rock's leading edge draws level with the rider most of a radius early
            var sim = new AvalancheSim(3);
            float x = 0f;
            float z = 0f;
            int target = -1;
            bool hit = false;

            for (float t = 0f; t < 60f && !hit; t += Dt)
            {
                z += 25f * Dt;

                if (target < 0 && sim.Boulders.Count > 0)
                {
                    Boulder first = sim.Boulders[0];
                    target = first.Id;
                    x = first.X - (first.Radius + AvalancheSim.RiderRadius - 0.1f);
                }

                sim.Step(Dt, Rider(x, z), 1f);

                foreach (BoulderEvent e in sim.Events)
                {
                    if (e.Id != target) continue;
                    Assert.AreEqual(BoulderOutcome.Hit, e.Outcome);
                    Assert.AreEqual(1f, e.Side, "the rock is on the rider's right");

                    foreach (Boulder b in sim.Boulders)
                    {
                        if (b.Id != target) continue;
                        float reach = b.Radius + AvalancheSim.RiderRadius;
                        float dx = b.X - x;
                        float dz = b.Z - z;
                        float step = (b.Speed - 25f) * Dt;   // how far it closed during the step

                        // Its centre is within the stretch of its path where the circles overlap
                        double overlap = Math.Sqrt(reach * reach - dx * dx);
                        Assert.LessOrEqual(Math.Abs(dz), overlap + step + 0.001, "the circles were touching");
                    }
                    hit = true;
                }
            }

            Assert.IsTrue(hit, "the boulder never arrived");
        }

        [Test]
        public void Avalanche_ABoulderJustOutsideItsReachMisses()
        {
            var sim = new AvalancheSim(3);
            float x = 0f;
            float z = 0f;
            int target = -1;
            BoulderOutcome? outcome = null;

            for (float t = 0f; t < 60f && outcome == null; t += Dt)
            {
                z += 25f * Dt;

                if (target < 0 && sim.Boulders.Count > 0)
                {
                    Boulder first = sim.Boulders[0];
                    target = first.Id;
                    x = first.X - (first.Radius + AvalancheSim.RiderRadius + 0.1f);
                }

                sim.Step(Dt, Rider(x, z), 1f);

                foreach (BoulderEvent e in sim.Events)
                {
                    if (e.Id == target) outcome = e.Outcome;
                }
            }

            Assert.AreEqual(BoulderOutcome.NearMiss, outcome, "ten centimetres clear is a close call, not a hit");
        }

        [Test]
        public void Avalanche_ARiderPutBackUphillIsNotChasedByRocksAlreadyAhead()
        {
            // A recovery teleport can drop the rider behind a wave that had not reached them yet.
            // Those boulders are ahead now: they must stop counting as a threat, silently.
            var sim = new AvalancheSim(11);
            float z = 0f;
            bool wave = false;

            for (float t = 0f; t < 60f && !wave; t += Dt)
            {
                z += 25f * Dt;
                sim.Step(Dt, Rider(0f, z), 3f);

                foreach (Boulder b in sim.Boulders)
                {
                    if (!b.Resolved && b.Z > z - 20f) wave = true;
                }
            }
            Assert.IsTrue(wave, "no wave got within 20 m");

            z -= 60f;
            sim.Step(Dt, Rider(0f, z), 3f);

            Assert.AreEqual(0, sim.Events.Count, "nothing is scored or hit by a teleport");
            int ahead = 0;
            foreach (Boulder b in sim.Boulders)
            {
                if (b.Z <= z + b.Radius + AvalancheSim.RiderRadius) continue;
                ahead++;
                Assert.IsTrue(b.Resolved, "a boulder ahead of the rider is no longer pending");
            }
            Assert.Greater(ahead, 0);
        }

        #endregion

        #region Storm

        [Test]
        public void Wind_WarnsBeforeEveryGust()
        {
            var wind = new WindModel(4);
            GustPhase previous = wind.Phase;
            float warningTime = 0f;
            int gusts = 0;

            for (float t = 0f; t < 300f; t += Dt)
            {
                wind.Step(Dt, 5f);

                if (wind.Phase == GustPhase.Warning) warningTime += Dt;
                if (wind.Phase == GustPhase.Blowing && previous != GustPhase.Blowing)
                {
                    Assert.AreEqual(GustPhase.Warning, previous, "a gust only ever follows its warning");
                    Assert.AreEqual(WindModel.WarningTime, warningTime, 2f * Dt);
                    Assert.IsTrue(wind.GustStarted);
                    warningTime = 0f;
                    gusts++;
                }
                if (wind.Phase == GustPhase.Warning && previous == GustPhase.Calm) Assert.IsTrue(wind.WarningStarted);

                // No push until the gust actually blows
                if (wind.Phase != GustPhase.Blowing) Assert.AreEqual(0f, wind.Push(false, false));

                previous = wind.Phase;
            }

            // Calm 3.5-8 s + warning 1.2 s + gust 2.2-3.6 s per cycle
            Assert.Greater(gusts, 300f / (WindModel.MaxCalm + WindModel.WarningTime + WindModel.MaxGust) - 2);
            Assert.Less(gusts, 300f / (WindModel.MinCalm + WindModel.WarningTime + WindModel.MinGust) + 2);
        }

        [Test]
        public void Wind_PushBuildsAndFadesWithoutJolts()
        {
            var wind = new WindModel(8);
            float previous = 0f;
            float strongest = 0f;

            for (float t = 0f; t < 300f; t += Dt)
            {
                wind.Step(Dt, 4f);
                float push = wind.Push(false, false);

                Assert.Less(Math.Abs(push - previous), 0.35f, $"push jumps at {t:F2} s");
                Assert.LessOrEqual(Math.Abs(push), WindModel.PeakPush(4f) + 0.001f);
                Assert.GreaterOrEqual(wind.Strength, 0f);
                Assert.LessOrEqual(wind.Strength, 1f);

                strongest = Math.Max(strongest, Math.Abs(push));
                previous = push;
            }

            Assert.Greater(strongest, 0.75f * WindModel.PeakPush(4f), "gusts reach close to their peak");
        }

        [Test]
        public void Wind_BlowsBothWaysAndHarderFurtherDown()
        {
            var wind = new WindModel(2);
            bool left = false;
            bool right = false;
            for (float t = 0f; t < 600f; t += Dt)
            {
                wind.Step(Dt, 2f);
                float push = wind.Push(false, false);
                if (push < -1f) left = true;
                if (push > 1f) right = true;
            }
            Assert.IsTrue(left && right, "gusts come from both sides");

            Assert.AreEqual(WindModel.BasePush, WindModel.PeakPush(0f), 0.001f);
            Assert.AreEqual(WindModel.MaxPush, WindModel.PeakPush(WindModel.FullStrengthKm), 0.001f);
            Assert.AreEqual(WindModel.MaxPush, WindModel.PeakPush(100f), 0.001f);
            Assert.Greater(WindModel.PeakPush(6f), WindModel.PeakPush(1f));
        }

        [Test]
        public void Wind_TuckingResistsAndAirtimeDoesNot()
        {
            var wind = new WindModel(6);
            for (float t = 0f; t < 120f; t += Dt)
            {
                wind.Step(Dt, 5f);
                if (wind.Phase != GustPhase.Blowing || wind.Strength < 0.5f) continue;

                float standing = Math.Abs(wind.Push(false, false));
                float tucked = Math.Abs(wind.Push(true, false));
                float airborne = Math.Abs(wind.Push(false, true));
                float tuckedInAir = Math.Abs(wind.Push(true, true));

                Assert.AreEqual(standing * WindModel.TuckFactor, tucked, 0.001f);
                Assert.AreEqual(standing * WindModel.AirFactor, airborne, 0.001f);
                Assert.AreEqual(airborne, tuckedInAir, 0.001f, "tucking does not help in the air");

                // The snowfall leans the way the rider is pushed
                Assert.AreEqual(Math.Sign(wind.Push(false, false)), Math.Sign(wind.SnowDrift));
                return;
            }

            Assert.Fail("no gust blew in two minutes");
        }

        [Test]
        public void Wind_IsDeterministicAndStartsCalm()
        {
            var a = new WindModel(21);
            var b = new WindModel(21);
            Assert.AreEqual(GustPhase.Calm, a.Phase);

            for (float t = 0f; t < 120f; t += Dt)
            {
                a.Step(Dt, 3f);
                b.Step(Dt, 3f);
                Assert.AreEqual(a.Phase, b.Phase);
                Assert.AreEqual(a.Push(false, false), b.Push(false, false));

                // The run opens with a grace period
                if (t < WindModel.MaxCalm - 0.1f) Assert.AreEqual(GustPhase.Calm, a.Phase);
            }

            a.Reset();
            Assert.AreEqual(GustPhase.Calm, a.Phase);
            Assert.AreEqual(0f, a.Push(false, false));
        }

        [Test]
        public void Wind_ExposureDependsOnWhatTheRiderIsDoing()
        {
            Assert.AreEqual(1f, WindModel.TargetExposure(false, false));
            Assert.AreEqual(WindModel.TuckFactor, WindModel.TargetExposure(true, false));
            Assert.AreEqual(WindModel.AirFactor, WindModel.TargetExposure(false, true));
            Assert.AreEqual(WindModel.AirFactor, WindModel.TargetExposure(true, true), "tucking does not help in the air");

            // On a rail the push is held under the speed the rider can correct at, and a rider
            // lying in the snow is barely moved, whatever else is true of them
            Assert.AreEqual(WindModel.RailFactor, WindModel.TargetExposure(false, true, false, true));
            Assert.AreEqual(WindModel.DownFactor, WindModel.TargetExposure(true, true, true, true));
            Assert.Less(WindModel.RailFactor, WindModel.TuckFactor);
            Assert.Less(WindModel.DownFactor, WindModel.RailFactor);
        }

        [Test]
        public void Wind_ChangingStanceIsEasedNotStepped()
        {
            // Tucked through the gust, then off a kicker at its peak: the exposure more than
            // doubles, and the push has to follow over a few frames rather than in one
            var wind = new WindModel(6);
            bool airborne = false;
            float last = 0f;
            float lastStrength = 0f;
            int framesToSettle = 0;

            for (float t = 0f; t < 120f; t += Dt)
            {
                if (!airborne && wind.Phase == GustPhase.Blowing && wind.Strength > 0.95f) airborne = true;

                wind.Step(Dt, 8f, WindModel.TargetExposure(!airborne, airborne));
                float push = Math.Abs(wind.Push());

                if (!airborne)
                {
                    Assert.AreEqual(Math.Abs(wind.Push(true, false)), push, 0.001f, "settled in the tuck");
                }
                else
                {
                    // Per frame: the exposure may move by its rate, and the gust itself a little
                    float gust = WindModel.MaxPush * WindModel.AirFactor * Math.Abs(wind.Strength - lastStrength);
                    Assert.LessOrEqual(Math.Abs(push - last), WindModel.MaxPush * WindModel.ExposureRate * Dt + gust + 0.001f);

                    framesToSettle++;
                    if (Math.Abs(wind.Exposure - WindModel.AirFactor) < 0.0001f) break;
                    Assert.Less(framesToSettle, 60, "it settles well inside a second");
                }

                last = push;
                lastStrength = wind.Strength;
            }

            Assert.IsTrue(airborne, "no gust peaked in two minutes");
            Assert.AreEqual(WindModel.AirFactor, wind.Exposure, 0.0001f);
            Assert.Greater(framesToSettle, 5, "and not in a single frame");

            wind.Reset();
            Assert.AreEqual(1f, wind.Exposure);
        }

        #endregion
    }
}
