using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A moose's temper, ridden at: whoever holds a line at it is warned and then run down once, whoever turns away
    /// when it warns is never touched, whoever keeps wide is let by, and whatever comes of it, it goes. Each on every
    /// difficulty at every speed that is ridden, with the body moved the way MooseActor moves it.
    /// </summary>
    [TestFixture]
    public class MooseMindTests
    {
        private const float Dt = 1f / 60f;
        private static readonly float[] Speeds = { 8f, 15f, 25f, 35f };

        private struct Ride
        {
            public bool Warned, Charged, Hit, Missed;
            public float WarnedAt;      // m off
            public float Warning;       // seconds from the warning to the charge
            public float Run;           // metres charged
            public float Nearest;       // m, from the warning on
        }

        /// <summary>
        /// A rider starts 140 m up the slope, aside metres to the right of a moose, at speed. turnAfter: they turn away
        /// this many seconds after it warns (below 0: never), at what a board can turn at that speed.
        /// </summary>
        private static Ride Go(MooseLevel level, float aside, float speed, float turnAfter, float height = 0f)
        {
            var mind = new MooseMind();
            mind.Reset();
            var ride = new Ride { Nearest = float.MaxValue };
            float x = 0f, z = 0f, yaw = aside > 0f ? 90f : -90f, pace = 0f, ran = 0f;
            float riderX = aside, riderZ = -140f, heading = 0f, warned = -1f;
            for (float time = 0f; time < 40f; time += Dt)
            {
                float vx = speed * MathF.Sin(heading), vz = speed * MathF.Cos(heading), distance = Far(riderX - x, riderZ - z);
                var sense = new MooseSense { DX = riderX - x, DZ = riderZ - z, VX = vx, VZ = vz, May = true };
                MooseNews news = mind.Sense(Dt, sense, level, ran);
                if (news == MooseNews.Warned && !ride.Warned)
                {
                    ride.Warned = true;
                    ride.WarnedAt = distance;
                    warned = time;
                }
                if (news == MooseNews.Charged)
                {
                    ride.Charged = true;
                    ride.Warning = time - warned;
                }
                if (news == MooseNews.Missed)
                {
                    ride.Missed = true;
                    ride.Run = mind.Run;
                    Assert.AreEqual(MooseState.Leaving, mind.State);
                    return ride;
                }

                if (mind.State == MooseState.Warning)
                {
                    float at = (float)(Math.Atan2(riderX - x, riderZ - z) * 180.0 / Math.PI);
                    yaw += Clamp(ElkRules.DeltaAngle(yaw, at), MooseRules.FaceRate * Dt);
                }
                else if (mind.State == MooseState.Charging)
                {
                    float at = MooseRules.AimYaw(riderX - x, riderZ - z, vx, vz, level.ChargeSpeed, level.Lead);
                    yaw += Clamp(ElkRules.DeltaAngle(yaw, at), level.TurnRate * Dt);
                    pace = Math.Min(level.ChargeSpeed, pace + MooseRules.ChargeAccel * Dt);
                }
                float wayX = MathF.Sin(yaw * MathF.PI / 180f), wayZ = MathF.Cos(yaw * MathF.PI / 180f);
                float oldX = x, oldZ = z, oldRiderX = riderX, oldRiderZ = riderZ;
                ran = pace * Dt;
                x += wayX * ran;
                z += wayZ * ran;

                if (turnAfter >= 0f && warned >= 0f && time - warned > turnAfter)
                {
                    float want = aside >= 0f ? 1f : -1f, turn = Math.Min(100f * MathF.PI / 180f, 12f / speed) * Dt;
                    heading += Clamp(want - heading, turn);
                }
                riderX += speed * MathF.Sin(heading) * Dt;
                riderZ += speed * MathF.Cos(heading) * Dt;

                if (Touch(oldRiderX - oldX, oldRiderZ - oldZ, riderX - x, riderZ - z, wayX, wayZ, height, MooseRules.FrontAt, MooseRules.FrontReach)
                    || Touch(oldRiderX - oldX, oldRiderZ - oldZ, riderX - x, riderZ - z, wayX, wayZ, height, MooseRules.RearAt, MooseRules.RearReach))
                {
                    ride.Hit = true;
                    ride.Run = mind.Run;
                    return ride;
                }
                if (ride.Warned) ride.Nearest = Math.Min(ride.Nearest, Far(riderX - x, riderZ - z));
                if (riderZ - z > 70f && !ride.Charged) return ride;
            }
            Assert.Fail("it never came to an end");
            return ride;
        }

        private static bool Touch(float ax, float az, float bx, float bz, float wayX, float wayZ, float height, float at, float reach)
        {
            return MooseRules.Touched(ax - wayX * at, height, az - wayZ * at, bx - wayX * at, height, bz - wayZ * at, reach);
        }

        private static float Far(float x, float z) => MathF.Sqrt(x * x + z * z);

        private static float Clamp(float v, float most) => Math.Max(-most, Math.Min(most, v));

        [Test]
        public void RidingStraightAtIt_IsWarned_AndThenKnockedDown_OnEveryDifficulty()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                MooseLevel level = MooseLevel.For(difficulty);
                foreach (float speed in Speeds)
                {
                    foreach (float aside in new[] { 0f, 2f })
                    {
                        string what = difficulty + " at " + speed + " m/s, " + aside + " m aside";
                        Ride ride = Go(level, aside, speed, -1f);
                        Assert.IsTrue(ride.Warned, what);
                        Assert.IsTrue(ride.Hit, what);
                        if (ride.Charged) Assert.GreaterOrEqual(ride.Warning, level.WarnSeconds - Dt, what + ": the whole warning first");
                        Assert.GreaterOrEqual(ride.WarnedAt, speed * (level.WarnSeconds + 0.4f), what + ": time to turn");
                    }
                }
            }
        }

        /// <summary>Whoever it runs at and who does nothing about it is hit: a dodge is made, not given.</summary>
        [Test]
        public void HoldingALineItMinds_IsNeverPaidAsADodge()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                MooseLevel level = MooseLevel.For(difficulty);
                foreach (float speed in new[] { 8f, 12f, 16f, 20f, 25f, 30f, 35f })
                {
                    for (float aside = 0f; aside <= level.TooClose; aside += 0.5f)
                    {
                        Assert.IsTrue(Go(level, aside, speed, -1f).Hit, difficulty + " at " + speed + " m/s, " + aside + " m aside");
                    }
                }
            }
        }

        /// <summary>From where they are placed: each one warns, and riding straight on past them all, some come, and more the harder it is.</summary>
        [Test]
        public void ThoseDownARun_AllWarn_AndSomeCome()
        {
            int before = 0;
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                const int Of = 200;
                int warned = 0, charged = 0;
                for (int key = 0; key < Of; key++)
                {
                    float aside = -MooseSchedule.SpotAt(7, key, 0f, 1600f, 0f).X;
                    Ride ride = Go(MooseLevel.For(difficulty), aside, 22f, -1f);
                    if (ride.Warned) warned++;
                    if (ride.Charged) charged++;
                }
                Assert.GreaterOrEqual(warned, Of * 9 / 10, difficulty.ToString());
                Assert.That(charged, Is.InRange(Of / 10, Of * 3 / 4), difficulty.ToString());
                Assert.Greater(charged, before, difficulty.ToString());
                before = charged;
            }
        }

        [Test]
        public void TurningAwayWhenItWarns_IsAlwaysInTime()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                foreach (float speed in Speeds)
                {
                    foreach (float aside in new[] { 0f, 2f, 4f, 6f, 8f, 11f })
                    {
                        Ride ride = Go(MooseLevel.For(difficulty), aside, speed, 0.35f);
                        Assert.IsFalse(ride.Hit, difficulty + " at " + speed + " m/s, " + aside + " m aside");
                    }
                }
            }
        }

        [Test]
        public void KeepingWide_IsOnlyWatched()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                MooseLevel level = MooseLevel.For(difficulty);
                foreach (float speed in Speeds)
                {
                    string what = difficulty + " at " + speed;
                    Ride near = Go(level, level.TooClose + 1.5f, speed, -1f);
                    Assert.IsTrue(near.Warned, what + ": near enough to be told");
                    Assert.IsFalse(near.Charged, what + ": but not too close");
                    Ride wide = Go(level, MooseRules.WarnPass + 2f, speed, -1f);
                    Assert.IsFalse(wide.Warned, what);
                }
            }
        }

        [Test]
        public void TheCharge_IsShort_AndTheFastestOneIsTheHardestToMiss()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                MooseLevel level = MooseLevel.For(difficulty);
                foreach (float speed in Speeds)
                {
                    // Turning only when it comes
                    for (float aside = 0f; aside <= 8f; aside += 2f)
                    {
                        Ride ride = Go(level, aside, speed, level.WarnSeconds + 0.3f);
                        Assert.LessOrEqual(ride.Run, level.ChargeLength + 0.3f, difficulty + " at " + speed);
                        Assert.IsTrue(!ride.Charged || ride.Hit || ride.Missed, "a charge ends one way or the other");
                    }
                }
            }
        }

        [Test]
        public void JumpingOverIt_Misses()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                Ride ride = Go(MooseLevel.For(difficulty), 0f, 25f, -1f, MooseRules.JumpOver + 0.2f);
                Assert.IsTrue(ride.Charged, difficulty.ToString());
                Assert.IsTrue(ride.Missed, difficulty.ToString());
            }
        }

        private static MooseSense Standing(float distance, bool may = true)
        {
            return new MooseSense { DX = distance, DZ = 0f, May = may };
        }

        private static MooseNews Run(MooseMind mind, MooseSense sense, float seconds, MooseLevel level, float ran = 0f)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                MooseNews news = mind.Sense(Dt, sense, level, ran);
                if (news != MooseNews.None && news != MooseNews.Warned) return news;
            }
            return MooseNews.None;
        }

        [Test]
        public void StandingTooClose_IsWarnedAndRunAt_StandingOffIsNot()
        {
            MooseLevel level = MooseLevel.Normal;
            var mind = new MooseMind();
            mind.Reset();
            Assert.AreEqual(MooseNews.Charged, Run(mind, Standing(5f), 3f, level));

            mind.Reset();
            Assert.AreEqual(MooseNews.None, Run(mind, Standing(20f), 10f, level));
            Assert.AreEqual(MooseState.Watching, mind.State);
        }

        [Test]
        public void NobodyIsWarned_WhoMayNotBeRunAt()
        {
            MooseLevel level = MooseLevel.Extreme;
            var mind = new MooseMind();
            mind.Reset();
            Assert.AreEqual(MooseNews.None, Run(mind, Standing(4f, false), 5f, level));
            Assert.AreEqual(MooseState.Watching, mind.State);

            // In the middle of the warning something worse comes along: it lets them be
            Run(mind, Standing(4f), 0.3f, level);
            Assert.AreEqual(MooseState.Warning, mind.State);
            mind.Sense(Dt, Standing(4f, false), level, 0f);
            Assert.AreEqual(MooseState.Watching, mind.State);
            Assert.AreEqual(0f, mind.Temper);
        }

        [Test]
        public void AFallDuringTheCharge_EndsIt_AndDoesNotCountAsADodge()
        {
            MooseLevel level = MooseLevel.Hard;
            var mind = new MooseMind();
            mind.Reset();
            Assert.AreEqual(MooseNews.Charged, Run(mind, Standing(5f), 3f, level));
            var down = new MooseSense { DX = 5f, Down = true };
            Assert.AreEqual(MooseNews.GaveUp, mind.Sense(Dt, down, level, 0.1f));
            Assert.AreEqual(MooseState.Leaving, mind.State);
        }

        [Test]
        public void OnceItGoes_ItNeverComesBack()
        {
            MooseLevel level = MooseLevel.Extreme;
            var mind = new MooseMind();
            mind.Reset();
            Assert.IsTrue(mind.Leave(), "a throw");
            Assert.IsFalse(mind.Leave(), "it was going already");
            Assert.AreEqual(MooseNews.None, Run(mind, Standing(2f), 5f, level));
            Assert.AreEqual(MooseState.Leaving, mind.State);

            // Out of breath after its length, wherever the rider is
            mind.Reset();
            Assert.AreEqual(MooseNews.Charged, Run(mind, Standing(6f), 3f, level));
            Assert.AreEqual(MooseNews.Missed, Run(mind, Standing(6f), 5f, level, 0.2f));
            Assert.AreEqual(level.ChargeLength, mind.Run, 0.3f);
            Assert.AreEqual(MooseState.Leaving, mind.State);
        }

        [Test]
        public void ItSnortsOnce_AtOneRider()
        {
            // Wobbling to and fro over the edge of what it minds
            MooseLevel level = MooseLevel.Normal;
            var mind = new MooseMind();
            mind.Reset();
            int warnings = 0;
            for (int frame = 0; frame < 180; frame++)
            {
                float vx = MathF.Sin(frame * 0.25f) * 1.5f;
                var sense = new MooseSense { DX = 10f, DZ = -45f + frame * 0.2f, VX = vx, VZ = 12f, May = true };
                if (mind.Sense(Dt, sense, level, 0f) == MooseNews.Warned) warnings++;
            }
            Assert.LessOrEqual(warnings, 1);
        }

        [Test]
        public void Nonsense_IsNoReasonToCharge()
        {
            var mind = new MooseMind();
            mind.Reset();
            var sense = new MooseSense { DX = float.NaN, VX = float.PositiveInfinity, May = true };
            Assert.AreEqual(MooseNews.None, Run(mind, sense, 5f, MooseLevel.Extreme));
            Assert.AreEqual(MooseState.Browsing, mind.State);
        }
    }
}
