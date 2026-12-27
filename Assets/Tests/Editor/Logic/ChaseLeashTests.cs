using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// On Easy the Sasquatch keeps behind a rider who is up and rides on, near enough for the meter to turn red and
    /// amber by turns, and catches one who falls near it, stands, brakes or crawls (ChaseRules.Leashed). It pays
    /// such a rider nothing, and no other difficulty knows of it. Ridden down the course's own grades with the real
    /// board (BoardSpeed).
    /// </summary>
    [TestFixture]
    public class ChaseLeashTests
    {
        private const float Dt = 1f / 30f;
        private const float KmhToMs = 1f / 3.6f;

        private struct Hunt
        {
            public double CaughtAfter;      // s from its coming, or -1
            public double Km, Nearest, Hunted, Amber, Red, Pulse;
            public int Surges;              // times it came inside the red again
            public int Escapes, GiveUps, Points;

            public override string ToString()
            {
                double all = Math.Max(1e-6, Hunted);
                return (CaughtAfter >= 0.0 ? $"caught after {CaughtAfter:0} s" : "not caught") + $", at {Km:0.0} km; nearest {Nearest:0} m, amber {100 * Amber / all:0} %, "
                    + $"red {100 * Red / all:0} % (pulsing {100 * Pulse / all:0} %), {Surges} surges, {Escapes} escapes, {GiveUps} give-ups, {Points} points";
            }
        }

        [Test]
        public void ACoastingRider_KeepsAhead_WithItComingAndGoing()
        {
            Hunt hunt = Ride(minutes: 30, tuck: false, fallEvery: 0, leash: true);
            TestContext.WriteLine("coasting: " + hunt);
            TestContext.WriteLine("coasting, no leash: " + Ride(30, false, 0, false));
            Assert.Less(hunt.CaughtAfter, 0.0, "rode on for half an hour");
            Assert.Greater(hunt.Nearest, 30.0, "never on the rider's heels");
            Assert.Less(hunt.Nearest, 150.0, "near enough for the meter to pulse");
            Assert.Greater(hunt.Red, 0.3 * hunt.Hunted);
            Assert.Greater(hunt.Amber, 0.05 * hunt.Hunted, "it falls back too");
            Assert.GreaterOrEqual(hunt.Surges, 5, "again and again, not at one distance for ever");
            Assert.AreEqual(0, hunt.Points, "riding along pays nothing");
        }

        [Test]
        public void ATuckingRider_IsHuntedAsBefore()
        {
            Hunt with = Ride(30, true, 0, true), without = Ride(30, true, 0, false);
            TestContext.WriteLine("tucking: " + with);
            TestContext.WriteLine("tucking, no leash: " + without);
            Assert.Less(with.CaughtAfter, 0.0);
            Assert.LessOrEqual(with.Points, without.Points);
        }

        [Test]
        public void ARiderWhoFalls_CanGetAway_ButNotFromEveryFall()
        {
            Hunt hunt = Ride(30, false, 30, true);
            TestContext.WriteLine("falling every 30 s: " + hunt);
            TestContext.WriteLine("falling every 30 s, no leash: " + Ride(30, false, 30, false));
            foreach (double every in new[] { 20.0, 25.0, 35.0, 45.0, 60.0, 90.0 }) TestContext.WriteLine($"falling every {every:0} s: " + Ride(30, false, every, true));
            Assert.GreaterOrEqual(hunt.CaughtAfter, 300.0, "it takes a fall while it is close, and there are many before that");
            Assert.AreEqual(0, hunt.Points);
        }

        [Test]
        public void ARiderWhoStandsBrakesOrCrawls_IsCaught()
        {
            Hunt standing = Ride(5, false, 0, true, most: 0f);
            Hunt crawling = Ride(5, false, 0, true, most: 6f);
            Hunt braking = Ride(5, false, 0, true, most: 12f, braking: true);
            TestContext.WriteLine("standing: " + standing);
            TestContext.WriteLine("crawling at 6 m/s: " + crawling);
            TestContext.WriteLine("braking at 12 m/s: " + braking);
            foreach (Hunt hunt in new[] { standing, crawling, braking }) Assert.That(hunt.CaughtAfter, Is.InRange(10.0, 90.0));
        }

        [Test]
        public void NoOtherDifficulty_KnowsOfIt()
        {
            foreach (Difficulty difficulty in Enum.GetValues(typeof(Difficulty)))
            {
                ChaseTuning tuning = ChaseTuning.For(difficulty);
                Assert.AreEqual(difficulty == Difficulty.Easy, tuning.LeashGap > 0f, difficulty.ToString());
                if (difficulty == Difficulty.Easy) continue;
                for (float km = 3f; km < 40f; km += 4f)
                for (float gap = -5f; gap <= 1000f; gap += 15f)
                for (int i = 0; i < 4; i++)
                {
                    bool down = (i & 1) != 0, braking = (i & 2) != 0;
                    float pace = ChaseRules.Pace(km, i, gap, down, 0.23f, tuning);
                    Assert.IsTrue(pace == ChaseRules.Leashed(pace, gap, 20.7f, down, braking, km * 7f, tuning), difficulty + ", bit for bit the same");
                }
            }
        }

        [Test]
        public void TheLeash_OnlyEverHoldsBack_AndOnlyForWhoRidesOn()
        {
            ChaseTuning easy = ChaseTuning.Easy;
            for (float gap = 0f; gap <= 1000f; gap += 10f)
            for (float seconds = 0f; seconds < ChaseRules.LeashSeconds; seconds += 7f)
            {
                float held = ChaseRules.Leashed(23f, gap, 20.7f, false, false, seconds, easy);
                Assert.That(held, Is.InRange(5f, 23f));
                if (gap >= easy.LeashGap) Assert.AreEqual(23f, held, "it still comes back into reach from afar");
                Assert.AreEqual(23f, ChaseRules.Leashed(23f, gap, 20.7f, true, false, seconds, easy), "down");
                Assert.AreEqual(23f, ChaseRules.Leashed(23f, gap, 20.7f, false, true, seconds, easy), "braking");
                Assert.AreEqual(23f, ChaseRules.Leashed(23f, gap, 7.9f, false, false, seconds, easy), "crawling");
                Assert.AreEqual(23f, ChaseRules.Leashed(23f, gap, float.NaN, false, false, seconds, easy));
                Assert.That(ChaseRules.LeashHolds(seconds), Is.InRange(ChaseRules.LeashNear - 0.01f, ChaseRules.LeashFar + 0.01f));
            }
            Assert.Less(ChaseRules.Leashed(23f, 40f, 20.7f, false, false, 60f, easy), 20.7f, "too near: it drops back");
        }

        /// <summary>From its coming, for so many minutes. most: the rider goes no faster (m/s).</summary>
        private static Hunt Ride(double minutes, bool tuck, double fallEvery, bool leash, float most = 999f, bool braking = false)
        {
            ChaseTuning tuning = ChaseTuning.Easy;
            var cycle = new ChaseCycle(1, tuning);
            cycle.Begin();
            double rider = tuning.SpawnKm * 1000.0, sasquatch = rider - cycle.StartGap;
            float speed = Math.Min(most, 21f), held = 120f * KmhToMs, downFor = 0f;
            float chase = ChaseRules.Pace(tuning.SpawnKm, 0, cycle.StartGap, false, 0.23f, tuning);
            double fall = fallEvery > 0.0 ? fallEvery : 1e18, seconds = 0.0;
            bool wasRed = false;
            var hunt = new Hunt { CaughtAfter = -1.0, Nearest = 1e9 };

            for (double t = 0.0; t < minutes * 60.0; t += Dt)
            {
                float km = (float)(rider / 1000.0), grade = (float)CourseMap.Grade(rider);
                bool down = downFor > 0f;
                float course = 0f;
                if (down)
                {
                    downFor -= Dt;
                    if (downFor <= 0f)
                    {
                        speed = WipeoutRules.RestartKmh * KmhToMs;
                        fall = t + fallEvery;
                    }
                }
                else
                {
                    held = BoardSpeed.HoldTop(held, BoardSpeed.Top(120f * KmhToMs, grade, 1f), Dt);
                    float grip = IceGrip.Grip(CourseMap.SectionAt(rider) == CourseSection.Lake ? 1f : 0f);
                    speed = BoardSpeed.Step(speed, BoardSpeed.SlopeAngle(grade), 15f, tuck, 1.5f, false, 0.5f, false, held, 1f, Dt, grip);
                    if (speed > most) speed = most;
                    course = speed / (1f + grade * grade);
                    rider += course * Dt;
                    if (t >= fall) downFor = WipeoutRules.LockedSeconds(speed / KmhToMs);
                }
                hunt.Km = rider / 1000.0;

                if (cycle.Phase != ChasePhase.Hunting)
                {
                    if (cycle.Tick(Dt, 0f, down) == ChaseMoment.Respawned)
                    {
                        sasquatch = rider - cycle.StartGap;
                        seconds = 0.0;
                    }
                    continue;
                }

                float gap = (float)(rider - sasquatch);
                seconds += Dt;
                float free = ChaseRules.Pace(km, cycle.Generation, gap, down, (float)CourseMap.Grade(sasquatch), tuning);
                if (CourseMap.SectionAt(sasquatch) == CourseSection.Lake) free *= ChaseRules.IceScale;
                float target = leash ? ChaseRules.Leashed(free, gap, course, down, braking, (float)seconds, tuning) : free;
                chase += (target - chase) * Math.Min(1f, 2f * Dt);
                sasquatch += chase * Dt;

                gap = (float)(rider - sasquatch);
                hunt.Nearest = Math.Min(hunt.Nearest, gap);
                hunt.Hunted += Dt;
                if (gap < ChaseRules.RedZone) hunt.Red += Dt;
                else if (gap < 600f) hunt.Amber += Dt;
                if (gap < 150f) hunt.Pulse += Dt;
                if (gap < 250f && !wasRed) hunt.Surges++;
                wasRed = gap < (wasRed ? ChaseRules.RedZone : 250f);
                if (gap <= 3f)
                {
                    hunt.CaughtAfter = t;
                    break;
                }

                ChaseMoment moment = cycle.Tick(Dt, gap, down, target < free);
                if (moment == ChaseMoment.Escaped || moment == ChaseMoment.GaveUp) hunt.Points += cycle.LastPoints;
            }
            hunt.Escapes = cycle.Escapes;
            hunt.GiveUps = cycle.GiveUps;
            return hunt;
        }
    }
}
