using System;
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
    /// Each run is the same every time (its seed), and they take a few seconds together.
    /// </summary>
    [TestFixture]
    public class ChaseLongRunTests
    {
        private const float Dt = 1f / 30f;
        private const float KmhToMs = 1f / 3.6f;
        private const double StartZ = 5000.0;   // where the first Sasquatch comes
        private const double EndKm = 100.9;     // past the lodge
        private const int Seeds = 30;

        private delegate double Slope(double z);

        private sealed class Rider
        {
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

        /// <summary>The course's own grades, and a harder one: 0.42 and 0.45 drops between the rest, and flats of 0.08.</summary>
        private static Slope[] Slopes()
        {
            return new Slope[] { CourseMap.Grade, SteepCourse };
        }

        private static readonly double[] Lengths = { 1200, 1440, 1000, 1400, 1400, 1200, 800, 720, 1200 };
        private static readonly double[] Grades = { 0.20, 0.23, 0.22, 0.42, 0.23, 0.45, 0.20, 0.08, 0.20 };

        private static double SteepCourse(double z)
        {
            if (z < 9000.0) return CourseMap.Grade(z);
            double along = (z - 9000.0) % 10360.0;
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

        private static double Share(Rider rider, Slope slope)
        {
            int done = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                if (Ride(rider, seed, slope) > 100.0) done++;
            }
            return done / (double)Seeds;
        }

        /// <summary>One run: how far it got (km), the end of the course or where it was caught.</summary>
        private static double Ride(Rider who, int seed, Slope slope)
        {
            var rng = new Random(seed);
            double Next(double every) => every <= 0.0 ? 1e18 : -Math.Log(1.0 - rng.NextDouble()) * every;

            var cycle = new ChaseCycle(seed);
            cycle.Begin();
            double rider = StartZ;
            double sasquatch = StartZ - cycle.StartGap;
            float chase = ChaseRules.Pace(5f, 0, cycle.StartGap, false, 0.23f);

            float speed = 30f;
            float held = 120f * KmhToMs;
            double cosWeave = Math.Cos(who.Weave * Math.PI / 180.0);
            double t = 0.0;
            double fall = Next(who.FallEvery), stomp = Next(who.StompEvery), powerup = Next(who.PowerupEvery);
            double tuckFor = 0.0, throwing = 0.0;
            float downFor = 0f, sinceStomp = 9f, nitro = 0f, repellent = 0f, stunned = 0f, immune = 0f;
            bool tucked = true, gold = false;

            while (rider < EndKm * 1000.0)
            {
                t += Dt;
                float km = (float)(rider / 1000.0);
                float grade = (float)(slope(rider) * cosWeave);
                if (who.GoldSkis && rider > 14500.0) gold = true;

                bool down = downFor > 0f;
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
                            repellent = 15f;
                        }
                        powerup = t + Next(who.PowerupEvery);
                    }

                    float scale = (sinceStomp < 1.5f ? 1.08f : 1f) * (gold ? SpeedPerks.GoldSkisScale : 1f)
                        * (nitro > 0f ? SpeedPerks.NitroScaleAt(nitro) : 1f);
                    nitro -= Dt;
                    held = BoardSpeed.HoldTop(held, BoardSpeed.Top(120f * KmhToMs, grade, scale), Dt);
                    speed = BoardSpeed.Step(speed, BoardSpeed.SlopeAngle(grade), 15f, tucked, 1.5f, false, 0.5f, false,
                        held, gold ? SpeedPerks.GoldSkisScale : 1f, Dt, 1f);
                    rider += speed / (1f + grade * grade) * cosWeave * Dt;

                    if (t > fall)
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
                        chase = ChaseRules.Pace(km, cycle.Generation, cycle.StartGap, false, grade);
                    }
                    continue;
                }

                float gap = (float)(rider - sasquatch);
                float target = ChaseRules.Pace(km, cycle.Generation, gap, down, (float)slope(sasquatch));
                if (repellent > 0f) target *= 0.5f;

                // A snowball stuns it for a second, and not again for a few
                stunned -= Dt;
                immune -= Dt;
                if (who.HitEvery > 0.0 && gap < 120f && !down && immune <= 0f && stunned <= 0f)
                {
                    throwing += Dt;
                    if (throwing >= who.HitEvery)
                    {
                        throwing = 0.0;
                        stunned = 1f;
                        immune = stunned + Constants.Targets.StunImmunitySeconds;
                        chase *= 0.2f;
                    }
                }
                if (stunned > 0f) chase += (0f - chase) * Math.Min(1f, 8f * Dt);
                else chase += (target - chase) * Math.Min(1f, 2f * Dt);
                sasquatch += chase * Dt;

                gap = (float)(rider - sasquatch);
                if (gap <= 3f && stunned <= 0f) return rider / 1000.0;
                cycle.Tick(Dt, gap, down);
            }
            return rider / 1000.0;
        }
    }
}
