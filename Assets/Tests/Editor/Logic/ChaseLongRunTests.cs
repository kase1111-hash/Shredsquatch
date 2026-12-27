using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Whole runs to 100 km, ridden by models of four riders against the real chase (ChaseRules,
    /// ChaseCycle), the real board (BoardSpeed) and the real wipeouts (WipeoutRules): a hundred
    /// kilometres can be done, needs skill, and a rider who falls a lot is caught well before.
    /// Hard hunts from close all the way and takes the second of two close falls, on Extreme nearly every
    /// fall past the start is the end, Easy lets nearly everybody through. Each run is the same every time (its seed), and they take some ten seconds together.
    /// </summary>
    [TestFixture]
    public class ChaseLongRunTests
    {
        private const float Dt = 1f / 30f;
        private const float KmhToMs = 1f / 3.6f;
        private const double EndKm = 100.9;     // a little past the goal
        private const int Seeds = 30;

        private delegate double Slope(double z);

        private sealed class Rider
        {
            public double[] FallAt = Array.Empty<double>();     // km, besides those by the clock
            public double Tuck = 1.0;       // the share of the time in a tuck
            public double Weave;            // degrees off the fall line
            public double FallEvery;        // seconds, 0 for never
            public double StompEvery;
            public double HitEvery;         // seconds in reach before a snowball stuns it, 0 for never
            public double PowerupEvery;
            public bool GoldSkis;           // from 14.5 km
        }

        private static readonly Rider Flawless = new Rider();

        private static readonly Rider Expert = new Rider
            { Tuck = 0.97, Weave = 8, FallEvery = 600, StompEvery = 25, HitEvery = 4, PowerupEvery = 90, GoldSkis = true };

        private static readonly Rider Good = new Rider
            { Tuck = 0.93, Weave = 10, FallEvery = 300, StompEvery = 40, HitEvery = 7, PowerupEvery = 120, GoldSkis = true };

        private static readonly Rider Average = new Rider
            { Tuck = 0.85, Weave = 15, FallEvery = 120, StompEvery = 90, HitEvery = 12, PowerupEvery = 200 };

        [Test]
        public void AFlawlessRider_Gets100Km()
        {
            foreach (Slope slope in Slopes()) Assert.Greater(Ride(Flawless, 1, slope), 100.0);
        }

        [Test]
        public void AnExpert_NearlyAlwaysGets100Km_AndAGoodRiderMoreOftenThanNot()
        {
            foreach (Slope slope in Slopes())
            {
                Assert.GreaterOrEqual(Share(Expert, slope), 0.85);
                Assert.That(Share(Good, slope), Is.InRange(0.5, 0.97));
            }
        }

        [Test]
        public void AnAverageRider_IsCaughtOnTheWay()
        {
            foreach (Slope slope in Slopes())
            {
                var km = new double[Seeds];
                for (int i = 0; i < Seeds; i++) km[i] = Ride(Average, i + 1, slope);
                Array.Sort(km);
                Assert.Less(km[Seeds - 2], 100.0, "hardly ever all the way");
                Assert.That(km[Seeds / 2], Is.InRange(12.0, 40.0), "half of the runs end about 20 km");
            }
        }

        [Test]
        public void OnHard_ItIsCloseAllTheWay_AndCanStillBeBeaten()
        {
            foreach (Slope slope in Slopes())
            {
                Assert.Greater(Ride(Flawless, 1, slope, ChaseTuning.Hard), 100.0);
                Assert.That(Share(Expert, slope, ChaseTuning.Hard), Is.InRange(0.7, 0.99));
                Assert.Less(Share(Good, slope, ChaseTuning.Hard), 0.5, "more often than not on Normal");
                Assert.Less(MedianKm(Average, slope, ChaseTuning.Hard), MedianKm(Average, slope));

                double near = MedianGap(Expert, slope, ChaseTuning.Hard);
                Assert.That(near, Is.InRange(120.0, 240.0));
                Assert.Less(near, 0.6 * MedianGap(Expert, slope, ChaseTuning.Normal));
            }
        }

        [Test]
        public void OnHard_OneFallIsSurvived_AndASecondCloseBehindItIsTheEnd()
        {
            // Not on a lodge's flat, where the ride goes indoors: this model has no lodges. Nor on a frozen lake's (94.6 to
            // 95.9 km), where getting under way again takes longest
            foreach (double km in new[] { 8.0, 15.0, 30.0, 45.0, 58.0, 75.0, 88.0, 93.0 })
            {
                var once = new Rider { FallAt = new[] { km } };
                var twice = new Rider { FallAt = new[] { km, km + 0.3 } };
                Assert.Greater(Ride(once, 3, CourseMap.Grade, ChaseTuning.Hard), 100.0, "a fall at " + km);
                if (km > 40.0) Assert.Less(Ride(twice, 3, CourseMap.Grade, ChaseTuning.Hard), km + 5.0, "two at " + km);
            }
        }

        [Test]
        public void OnExtreme_ItIsClearlyWorseThanHard_AndAPerfectRunCanStillBeRidden()
        {
            foreach (Slope slope in Slopes())
            {
                Assert.Greater(Ride(Flawless, 1, slope, ChaseTuning.Extreme), 100.0);
                double expert = Share(Expert, slope, ChaseTuning.Extreme);
                Assert.That(expert, Is.InRange(0.05, 0.6));
                Assert.Less(expert, Share(Expert, slope, ChaseTuning.Hard) - 0.25);
                Assert.Less(Share(Good, slope, ChaseTuning.Extreme), 0.15);

                // Not absurd at its start: half of those who fall every other minute still see their tenth kilometre, or nearly
                double average = MedianKm(Average, slope, ChaseTuning.Extreme);
                Assert.Less(average, 0.9 * MedianKm(Average, slope, ChaseTuning.Hard));
                Assert.Greater(average, 8.0);
                Assert.Less(MedianGap(Expert, slope, ChaseTuning.Extreme), 0.8 * MedianGap(Expert, slope, ChaseTuning.Hard));
            }
        }

        [Test]
        public void OnExtreme_AFallInTheFirstTenKilometresIsRiddenAway_AndALateOneIsTheEnd()
        {
            foreach (double km in new[] { 4.0, 5.0, 6.0, 7.0, 8.0, 9.0 })
            {
                Assert.Greater(Ride(new Rider { FallAt = new[] { km } }, 3, CourseMap.Grade, ChaseTuning.Extreme), 100.0, "a fall at " + km);
            }
            foreach (double km in new[] { 30.0, 45.0, 60.0, 75.0, 95.0 })
            {
                Assert.Less(Ride(new Rider { FallAt = new[] { km } }, 3, CourseMap.Grade, ChaseTuning.Extreme), 100.0, "a fall at " + km);
            }
        }

        [Test]
        public void OnEasy_AGoodRiderIsHardlyEverCaught()
        {
            foreach (Slope slope in Slopes())
            {
                Assert.GreaterOrEqual(Share(Good, slope, ChaseTuning.Easy), 0.9);
                Assert.Greater(MedianKm(Average, slope, ChaseTuning.Easy), 1.4 * MedianKm(Average, slope));
            }
        }

        /// <summary>The course's own grades, and a harder one: 0.42 and 0.45 drops between the rest, and flats of 0.08 and, on the frozen lake, 0.04.</summary>
        private static Slope[] Slopes()
        {
            return new Slope[] { CourseMap.Grade, SteepCourse };
        }

        private static readonly double[] Lengths = { 1200, 1440, 1024, 1000, 2304, 1280, 1400, 1400, 1200, 800, 720, 768, 1200 };
        private static readonly double[] Grades = { 0.20, 0.23, 0.16, 0.22, 0.20, 0.04, 0.42, 0.23, 0.45, 0.20, 0.08, 0.15, 0.20 };

        private static double SteepCourse(double z)
        {
            if (z < 9000.0) return CourseMap.Grade(z);
            double along = (z - 9000.0) % CourseMap.CycleLength;
            int i = 0;
            while (along >= Lengths[i])
            {
                along -= Lengths[i];
                i++;
            }
            double ease = Math.Min(Math.Min(1.0, along / 150.0), Math.Min(1.0, (Lengths[i] - along) / 120.0));
            ease = ease * ease * (3.0 - 2.0 * ease);
            return 0.23 + (Grades[i] - 0.23) * ease;
        }

        /// <summary>On the frozen lake's ice, where the board keeps its speed on the flat and the Sasquatch slips: both courses have it in the same place.</summary>
        private static bool OnLakeIce(double z)
        {
            double v = z - CourseMap.SectionStart(CourseSection.Lake, Math.Max(0, CourseMap.CycleOf(z)));
            return v >= LakeLayout.IceFrom && v < LakeLayout.IceTo;
        }

        private static double Share(Rider rider, Slope slope, ChaseTuning tuning = null)
        {
            int done = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                if (Ride(rider, seed, slope, tuning) > 100.0) done++;
            }
            return done / (double)Seeds;
        }

        private static double MedianKm(Rider rider, Slope slope, ChaseTuning tuning = null)
        {
            var km = new double[Seeds];
            for (int i = 0; i < Seeds; i++) km[i] = Ride(rider, i + 1, slope, tuning);
            Array.Sort(km);
            return km[Seeds / 2];
        }

        /// <summary>The gap (m) there is more of the hunt spent inside than beyond.</summary>
        private static double MedianGap(Rider rider, Slope slope, ChaseTuning tuning)
        {
            var gaps = new List<float>();
            for (int seed = 1; seed <= 3; seed++) Ride(rider, seed, slope, tuning, gaps);
            gaps.Sort();
            return gaps[gaps.Count / 2];
        }

        /// <summary>One run: how far it got (km), the end of the course or where it was caught. Notes the gap of every hunting frame.</summary>
        private static double Ride(Rider who, int seed, Slope slope, ChaseTuning tuning = null, List<float> gaps = null)
        {
            tuning ??= ChaseTuning.Normal;
            int falls = 0;
            var rng = new Random(seed);
            double Next(double every) => every <= 0.0 ? 1e18 : -Math.Log(1.0 - rng.NextDouble()) * every;

            var cycle = new ChaseCycle(seed, tuning);
            cycle.Begin();
            double rider = tuning.SpawnKm * 1000.0;    // where the first Sasquatch comes
            double sasquatch = rider - cycle.StartGap;
            float chase = ChaseRules.Pace(tuning.SpawnKm, 0, cycle.StartGap, false, 0.23f, tuning);

            float speed = 30f;
            float held = 120f * KmhToMs;
            double cosWeave = Math.Cos(who.Weave * Math.PI / 180.0);
            double t = 0.0;
            double fall = Next(who.FallEvery), stomp = Next(who.StompEvery), powerup = Next(who.PowerupEvery);
            double tuckFor = 0.0, throwing = 0.0;
            float downFor = 0f, sinceStomp = 9f, nitro = 0f, repellent = 0f, stunned = 0f, immune = 0f;
            bool tucked = true, gold = false;
            double hunted = 0.0;

            while (rider < EndKm * 1000.0)
            {
                t += Dt;
                float km = (float)(rider / 1000.0);
                float grade = (float)(slope(rider) * cosWeave);
                if (who.GoldSkis && rider > 14500.0) gold = true;

                bool down = downFor > 0f;
                double from = rider;
                if (down)
                {
                    downFor -= Dt;
                    if (downFor <= 0f) speed = WipeoutRules.RestartKmh * KmhToMs;
                }
                else
                {
                    tuckFor -= Dt;
                    if (tuckFor <= 0.0)
                    {
                        tucked = rng.NextDouble() < who.Tuck;
                        tuckFor = 2.0 + 4.0 * rng.NextDouble();
                    }
                    sinceStomp += Dt;
                    if (t > stomp)
                    {
                        sinceStomp = 0f;
                        speed += 6f * KmhToMs;
                        stomp = t + Next(who.StompEvery);
                    }
                    if (t > powerup)
                    {
                        if (rng.NextDouble() < 0.5)
                        {
                            nitro = 5f;
                            speed += 50f * KmhToMs;
                        }
                        else
                        {
                            repellent = Constants.Powerup.RepellentDuration;
                        }
                        powerup = t + Next(who.PowerupEvery);
                    }

                    float scale = (sinceStomp < 1.5f ? 1.08f : 1f) * (gold ? SpeedPerks.GoldSkisScale : 1f)
                        * (nitro > 0f ? SpeedPerks.NitroScaleAt(nitro) : 1f);
                    nitro -= Dt;
                    held = BoardSpeed.HoldTop(held, BoardSpeed.Top(120f * KmhToMs, grade, scale), Dt);
                    speed = BoardSpeed.Step(speed, BoardSpeed.SlopeAngle(grade), 15f, tucked, 1.5f, false, 0.5f, false,
                        held, gold ? SpeedPerks.GoldSkisScale : 1f, Dt, IceGrip.Grip(OnLakeIce(rider) ? 1f : 0f));
                    rider += speed / (1f + grade * grade) * cosWeave * Dt;

                    bool planned = falls < who.FallAt.Length && km >= who.FallAt[falls];
                    if (planned) falls++;
                    if (t > fall || planned)
                    {
                        downFor = WipeoutRules.LockedSeconds(speed / KmhToMs);
                        fall = t + downFor + Next(who.FallEvery);
                    }
                }
                repellent -= Dt;

                if (cycle.Phase != ChasePhase.Hunting)
                {
                    if (cycle.Tick(Dt, 0f, down) == ChaseMoment.Respawned)
                    {
                        sasquatch = rider - cycle.StartGap;
                        chase = ChaseRules.Pace(km, cycle.Generation, cycle.StartGap, false, grade, tuning);
                        hunted = 0.0;
                    }
                    continue;
                }

                float gap = (float)(rider - sasquatch);
                gaps?.Add(gap);
                float target = ChaseRules.Pace(km, cycle.Generation, gap, down, (float)slope(sasquatch), tuning);
                if (OnLakeIce(sasquatch)) target *= ChaseRules.IceScale;
                hunted += Dt;
                float onLeash = ChaseRules.Leashed(target, gap, (float)((rider - from) / Dt), down, false, (float)hunted, tuning);
                bool leashed = onLeash < target;
                target = onLeash;
                if (repellent > 0f) target *= 0.5f;

                // A snowball stuns it for a moment, and not again for a few seconds
                stunned -= Dt;
                immune -= Dt;
                if (who.HitEvery > 0.0 && gap < 120f && !down && immune <= 0f && stunned <= 0f)
                {
                    throwing += Dt;
                    if (throwing >= who.HitEvery)
                    {
                        throwing = 0.0;
                        stunned = tuning.StunSeconds;
                        immune = stunned + tuning.StunRest;
                        chase *= 0.2f;
                    }
                }
                if (stunned > 0f) chase += (0f - chase) * Math.Min(1f, 8f * Dt);
                else chase += (target - chase) * Math.Min(1f, 2f * Dt);
                sasquatch += chase * Dt;

                gap = (float)(rider - sasquatch);
                if (gap <= 3f && stunned <= 0f) return rider / 1000.0;
                cycle.Tick(Dt, gap, down, leashed);
            }
            return rider / 1000.0;
        }
    }
}
