using System;
using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A rabbit's mind against a rider who comes down the slope: it waits, sits up, dashes out in
    /// front and holds its lead at any speed and frame rate, straight or carving, then shoots off
    /// to one side and is gone within two seconds; anything that ends the fun sends it off early.
    /// </summary>
    [TestFixture]
    public class RabbitBrainTests
    {
        private const float Settled = 1.3f;     // seconds after its dash: by then it holds its lead

        /// <summary>A rabbit sitting by the way of a rider who comes from 120 m up the slope, both moved by hand.</summary>
        private sealed class Meeting
        {
            public readonly RabbitBrain Brain = new RabbitBrain();
            public RabbitSenses Extra = new RabbitSenses { SasquatchDistance = float.MaxValue };
            public Func<float, float> Heading = _ => 0f;    // radians off straight down, by time
            public float RiderSpeed;
            public float Dt = 1f / 60f;

            public float X, Z;
            public float RiderX, RiderZ;
            public float Time;
            public float DashedAt = -1f, BoltedAt = -1f, DivedAt = -1f, GoneAt = -1f;
            public float Closest = float.MaxValue;
            public RabbitSignal Signals;
            private float _vx, _vz;

            public Meeting(float riderSpeed, float side = 6f, uint seed = 7u, float leadSeconds = 3.4f)
            {
                RiderSpeed = riderSpeed;
                X = side;
                Z = 120f;
                _vz = riderSpeed;
                Brain.Start(seed, 0, 0f, 0f, leadSeconds);
            }

            public float Distance => MathF.Sqrt((X - RiderX) * (X - RiderX) + (Z - RiderZ) * (Z - RiderZ));
            public float SinceDash => DashedAt < 0f ? 0f : Time - DashedAt;

            public RabbitSignal Step()
            {
                Time += Dt;
                float heading = Heading(Time);
                float vx = RiderSpeed * MathF.Sin(heading), vz = RiderSpeed * MathF.Cos(heading);
                RiderX += vx * Dt;
                RiderZ += vz * Dt;

                // As the director smooths it for the rabbits
                float k = 1f - MathF.Exp(-12f * Dt);
                _vx += (vx - _vx) * k;
                _vz += (vz - _vz) * k;

                RabbitSenses senses = Extra;
                senses.OffsetX = X - RiderX;
                senses.OffsetZ = Z - RiderZ;
                senses.RiderX = _vx;
                senses.RiderZ = _vz;
                RabbitSignal signal = Brain.Step(Dt, senses);
                X += Brain.VelocityX * Dt;
                Z += Brain.VelocityZ * Dt;

                Signals |= signal;
                if ((signal & RabbitSignal.Dashed) != 0) DashedAt = Time;
                if ((signal & RabbitSignal.Bolted) != 0) BoltedAt = Time;
                if ((signal & RabbitSignal.Dived) != 0) DivedAt = Time;
                if ((signal & RabbitSignal.Left) != 0) GoneAt = Time;
                if (Brain.State != RabbitState.Gone) Closest = Math.Min(Closest, Distance);
                return signal;
            }

            public bool RunTo(RabbitState state, float seconds = 40f)
            {
                for (float end = Time + seconds; Time < end;)
                {
                    if (Brain.State == state) return true;
                    Step();
                }
                return false;
            }

            /// <summary>Until it has led for this long.</summary>
            public void Lead(float seconds)
            {
                Assert.IsTrue(RunTo(RabbitState.Leading), "it dashes out");
                while (SinceDash < seconds) Step();
                Assert.AreEqual(RabbitState.Leading, Brain.State, "still running ahead");
            }
        }

        // ------------------------------------------------------------------ the whole meeting

        [Test]
        public void ItWaits_SitsUp_Dashes_ShootsOffAside_DivesAndIsGone_InThatOrder()
        {
            var m = new Meeting(20f);
            Assert.AreEqual(RabbitState.Sitting, m.Brain.State);
            foreach (RabbitState state in new[]
            {
                RabbitState.Alert, RabbitState.Leading, RabbitState.Bolting, RabbitState.Diving, RabbitState.Gone
            })
            {
                Assert.IsTrue(m.RunTo(state), "never " + state);
            }
            Assert.AreEqual(RabbitSignal.Alerted | RabbitSignal.Dashed | RabbitSignal.Bolted | RabbitSignal.Dived | RabbitSignal.Left, m.Signals);
            Assert.AreEqual(RabbitSignal.None, m.Step(), "gone, it does nothing more");
        }

        [Test]
        public void BeforeAStraightRider_ItHoldsItsLead_AtAnySpeedAndFrameRate(
            [Values(5f, 14f, 23f, 33f)] float speed, [Values(30, 60, 120)] int fps, [Values(0f, -8f, 12f)] float side)
        {
            var m = new Meeting(speed, side) { Dt = 1f / fps };
            Assert.IsTrue(m.RunTo(RabbitState.Leading));
            while (m.Brain.State == RabbitState.Leading)
            {
                if (m.SinceDash > Settled)
                {
                    Assert.That(m.Brain.Ahead, Is.InRange(8f, 16.5f), "its lead " + m.SinceDash + " s after its dash");
                    Assert.That(MathF.Abs(m.Brain.Aside), Is.LessThan(8f), "in front of the rider, " + m.SinceDash + " s after its dash");
                }
                m.Step();
            }
            Assert.That(m.BoltedAt - m.DashedAt, Is.InRange(3.3f, 5.1f), "for about as long as it meant to");
            Assert.Greater(m.Closest, 8f, "the board never reaches it");
        }

        [Test]
        public void EvenAtFullTilt_TheBoardNeverReachesIt([Values(44f, 50f)] float speed, [Values(30, 60, 120)] int fps,
            [Values(0f, 8f, 18f)] float side)
        {
            for (uint seed = 1; seed <= 10; seed++)
            {
                var m = new Meeting(speed, side, seed * 101u) { Dt = 1f / fps };
                Assert.IsTrue(m.RunTo(RabbitState.Gone));
                Assert.Greater(m.DashedAt, 0f, "it ran ahead");
                Assert.Greater(m.Closest, 8f, "seed " + seed);
            }
        }

        [Test]
        public void ACarvingRider_NeverRunsItDown([Values(5f, 14f, 23f, 33f)] float speed, [Values(30, 60, 120)] int fps)
        {
            int led = 0;
            for (uint seed = 1; seed <= 30; seed++)
            {
                float phase = seed * 0.37f;
                var m = new Meeting(speed, 8f * MathF.Sin(seed), seed * 77u)
                {
                    Dt = 1f / fps,
                    Heading = t => 0.45f * MathF.Sin(1.6f * t + phase) * MathF.Min(1f, t)
                };
                if (!m.RunTo(RabbitState.Leading, 200f / speed)) continue;      // the rider carved right past it
                led++;
                float closestAhead = float.MaxValue;
                while (m.Brain.State == RabbitState.Leading)
                {
                    closestAhead = MathF.Min(closestAhead, m.Distance);
                    m.Step();
                }
                Assert.Greater(closestAhead, 8f, "running ahead, seed " + seed);
                Assert.IsTrue(m.RunTo(RabbitState.Gone));
                Assert.Greater(m.Closest, 6.5f, "going off, seed " + seed);
            }
            Assert.Greater(led, 24, "most carving riders get their rabbit");
        }

        [Test]
        public void ItSwingsFromSideToSide_AsItRunsAhead()
        {
            var m = new Meeting(20f, 6f, 5u, 4.2f);
            m.Lead(Settled);
            float left = float.MaxValue, right = float.MinValue;
            while (m.Brain.State == RabbitState.Leading)
            {
                left = MathF.Min(left, m.Brain.Aside);
                right = MathF.Max(right, m.Brain.Aside);
                m.Step();
            }
            Assert.Greater(right - left, 1.5f, "it zigzags");
        }

        [Test]
        public void ItShootsOffWellToTheSide_AndAheadOfTheRider([Values(8f, 20f, 40f)] float speed)
        {
            var m = new Meeting(speed);
            Assert.IsTrue(m.RunTo(RabbitState.Diving));
            Assert.Greater(MathF.Abs(m.Brain.Aside), 12f, "to one side");
            Assert.Greater(m.Brain.Ahead, 6f, "still in front, where the rider looks");
            Assert.AreEqual(m.Brain.BoltSide, MathF.Sign(m.Brain.Aside), "the side it says");
            Assert.Less(MathF.Abs(m.Brain.Aside), 1.6f * (m.Brain.Ahead + 5f), "still inside a wide view from 5 m behind the rider");
        }

        [Test]
        public void OnceItShootsOff_ItIsGoneWithinTwoSeconds([Values(5f, 20f, 33f, 50f)] float speed, [Values(20, 30, 60, 144)] int fps)
        {
            var m = new Meeting(speed) { Dt = 1f / fps };
            Assert.IsTrue(m.RunTo(RabbitState.Gone));
            Assert.LessOrEqual(m.GoneAt - m.BoltedAt, RabbitRules.BoltSeconds + RabbitRules.DiveSeconds + 3f / fps);
            Assert.AreEqual(RabbitRules.DiveSeconds, m.GoneAt - m.DivedAt, 2f / fps, "the dive is seen whole");
        }

        // ------------------------------------------------------------------ before it runs

        [Test]
        public void ARiderPassingFarToTheSide_IsLetGoBy()
        {
            var m = new Meeting(20f, 60f);
            while (m.RiderZ < 200f) m.Step();
            Assert.AreEqual(RabbitState.Sitting, m.Brain.State);
            Assert.AreEqual(0f, m.Brain.Speed);
        }

        [Test]
        public void ARiderWhoCreepsUp_IsWatched_AndThenItJustGoesAside()
        {
            var m = new Meeting(2f, 1f);
            Assert.IsTrue(m.RunTo(RabbitState.Alert, 90f), "it watches");
            Assert.IsTrue(m.RunTo(RabbitState.Bolting, 90f), "and goes");
            Assert.Less(m.DashedAt, 0f, "nobody to run in front of");
            Assert.That(m.Distance, Is.InRange(RabbitRules.CreepRange - 0.5f, RabbitRules.CreepRange + 0.1f));
        }

        [Test]
        public void ARiderOnARail_StartsNoRabbit()
        {
            var m = new Meeting(15f, 9f) { Extra = { RiderHeld = true } };
            while (m.RiderZ < 114f) m.Step();
            Assert.AreEqual(RabbitState.Alert, m.Brain.State, "it only watches");
        }

        [Test]
        public void ADownedRider_StartsNoRabbit()
        {
            var m = new Meeting(10f) { Extra = { RiderDown = true } };
            while (m.RiderZ < 114f) m.Step();
            Assert.AreEqual(RabbitState.Sitting, m.Brain.State);
        }

        [Test]
        public void ARiderSuddenlyOnTopOfIt_SendsItStraightAside()
        {
            var m = new Meeting(20f, 0f) { Z = 4f };
            m.Step();
            Assert.AreEqual(RabbitState.Bolting, m.Brain.State);
        }

        // ------------------------------------------------------------------ off early

        private static void AssertGoesAtOnce(Meeting m, string why)
        {
            m.Step();
            Assert.AreEqual(RabbitState.Bolting, m.Brain.State, why);
            Assert.AreNotEqual(0, m.Brain.BoltSide);
        }

        [Test]
        public void ItGoesEarly_WhenTheRiderIsDown()
        {
            var m = new Meeting(20f);
            m.Lead(1f);
            m.Extra.RiderDown = true;
            AssertGoesAtOnce(m, "the rider fell");
        }

        [Test]
        public void ItGoesEarly_WhenTheSnowEnds_OrTheSasquatchIsClose()
        {
            var m = new Meeting(20f);
            m.Lead(1f);
            m.Extra.SnowEnds = true;
            AssertGoesAtOnce(m, "the snow ends");

            m = new Meeting(20f);
            m.Lead(1f);
            m.Extra.SasquatchDistance = RabbitRules.SasquatchRange - 1f;
            AssertGoesAtOnce(m, "the Sasquatch");
        }

        [Test]
        public void ItGoesEarly_WhenTheRiderStaysInTheAir_ButNotOverAHop()
        {
            var m = new Meeting(20f);
            m.Lead(1f);
            m.Extra.RiderAir = RabbitRules.AirSeconds - 0.1f;
            m.Step();
            Assert.AreEqual(RabbitState.Leading, m.Brain.State, "a hop is nothing");
            m.Extra.RiderAir = RabbitRules.AirSeconds + 0.1f;
            AssertGoesAtOnce(m, "a big air");
        }

        [Test]
        public void ItGoesEarly_WhenTheRiderStops_OrTurnsAway()
        {
            var m = new Meeting(20f);
            m.Lead(1f);
            m.RiderSpeed = 0f;
            float stopped = m.Time;
            Assert.IsTrue(m.RunTo(RabbitState.Bolting, 3f));
            Assert.That(m.Time - stopped, Is.InRange(RabbitRules.StoppedSeconds, 1.5f));

            m = new Meeting(20f);
            m.Lead(1.5f);
            m.Heading = _ => 1.5f;
            float turned = m.Time;
            Assert.IsTrue(m.RunTo(RabbitState.Bolting, 3f));
            Assert.Less(m.Time - turned, 1.2f, "a rider going across the slope has turned away");
        }

        [Test]
        public void ItGoesEarly_WhenThereIsNoWayRound()
        {
            var m = new Meeting(20f);
            m.Lead(1f);
            m.Extra.Blocked = true;
            m.Extra.LeftBlocked = true;
            m.Extra.RightBlocked = true;
            AssertGoesAtOnce(m, "boxed in");
        }

        [Test]
        public void ATreeAhead_ItGoesRound_OnTheSideWithRoom()
        {
            foreach (int open in new[] { -1, 1 })
            {
                var m = new Meeting(20f);
                m.Lead(1.5f);
                float from = m.Brain.Aside;
                m.Extra.Blocked = true;
                m.Extra.LeftBlocked = open > 0;
                m.Extra.RightBlocked = open < 0;
                for (int i = 0; i < 6; i++) m.Step();
                m.Extra.Blocked = m.Extra.LeftBlocked = m.Extra.RightBlocked = false;
                for (int i = 0; i < 15; i++) m.Step();
                Assert.AreEqual(RabbitState.Leading, m.Brain.State, "one tree does not end it");
                Assert.Greater(open * (m.Brain.Aside - from), 1f, "round it, on side " + open);
            }
        }

        [Test]
        public void AThrow_SendsItOff_Once()
        {
            var m = new Meeting(20f);
            m.Lead(1f);
            Assert.AreEqual(RabbitSignal.Bolted, m.Brain.Bolt());
            Assert.AreEqual(RabbitState.Bolting, m.Brain.State);
            Assert.AreEqual(RabbitSignal.None, m.Brain.Bolt(), "already going");
            Assert.IsTrue(m.RunTo(RabbitState.Gone));
            Assert.AreEqual(RabbitSignal.None, m.Brain.Bolt(), "already gone");
        }

        // ------------------------------------------------------------------ which way

        [Test]
        public void ItNeverShootsOffIntoSomethingSolid()
        {
            foreach (int open in new[] { -1, 1 })
            {
                var m = new Meeting(20f);
                m.Lead(1f);
                m.Extra.LeftBlocked = open > 0;
                m.Extra.RightBlocked = open < 0;
                m.Extra.SnowEnds = true;
                m.Step();
                Assert.AreEqual(open, m.Brain.BoltSide);
            }
        }

        [Test]
        public void TwoRabbits_GoOppositeWays()
        {
            foreach (int taken in new[] { -1, 1 })
            {
                var m = new Meeting(20f);
                m.Lead(Settled + 0.5f);
                m.Extra.TakenSide = taken;
                m.Extra.SnowEnds = true;
                m.Step();
                Assert.AreEqual(-taken, m.Brain.BoltSide);
            }
        }

        [Test]
        public void SomethingSolidOnItsWayOut_PutsItDownAHoleEarly()
        {
            var m = new Meeting(20f);
            Assert.IsTrue(m.RunTo(RabbitState.Bolting));
            while (m.Time - m.BoltedAt < 0.65f) m.Step();
            m.Extra.Blocked = true;
            m.Step();
            Assert.AreEqual(RabbitState.Diving, m.Brain.State);
        }

        [Test]
        public void OutOfSight_ItIsSimplyGone()
        {
            var m = new Meeting(20f) { Extra = { Unseen = true } };
            Assert.IsTrue(m.RunTo(RabbitState.Gone));
            Assert.Less(m.DivedAt, 0f);
            Assert.AreEqual(RabbitRules.BoltUnseenSeconds, m.GoneAt - m.BoltedAt, 0.04f);
        }

        // ------------------------------------------------------------------ groups, dice and odd numbers

        [Test]
        public void AGroup_RunsOutOneAfterAnother_EachAheadOfTheLast_AndNoneIsRunDown([Values(10f, 25f, 40f)] float speed)
        {
            float last = 0f, lastGap = 0f;
            for (int i = 0; i < 3; i++)
            {
                var m = new Meeting(speed);
                m.Brain.Start(9u, i, 0.35f * i, 0.7f, 4f);
                Assert.IsTrue(m.RunTo(RabbitState.Leading));
                Assert.Greater(m.DashedAt, last, "one after another");
                last = m.DashedAt;
                while (m.SinceDash < 3f) m.Step();
                Assert.AreEqual(RabbitState.Leading, m.Brain.State);
                Assert.Greater(m.Brain.Ahead, lastGap + 1f, "strung out ahead");
                lastGap = m.Brain.Ahead;
                Assert.IsTrue(m.RunTo(RabbitState.Gone));
                Assert.Greater(m.Closest, 8f);
            }
        }

        [Test]
        public void TheSameSeed_IsTheSameRun()
        {
            Meeting a = new Meeting(25f, 5f, 1234u), b = new Meeting(25f, 5f, 1234u), c = new Meeting(25f, 5f, 99u);
            bool differs = false;
            while (a.Brain.State != RabbitState.Gone)
            {
                Assert.AreEqual(a.Step(), b.Step());
                c.Step();
                Assert.AreEqual(a.X, b.X);
                Assert.AreEqual(a.Z, b.Z);
                differs |= MathF.Abs(a.X - c.X) > 0.5f;
            }
            Assert.IsTrue(differs, "another seed runs another way");
        }

        [Test]
        public void OneHopInSix_IsABinky_AndOnlyRunningAhead()
        {
            var m = new Meeting(20f, 6f, 3u, 6f);
            Assert.IsFalse(m.Brain.RollBinky(), "sitting still");
            m.Lead(0.5f);
            int binkies = 0;
            for (int i = 0; i < 6000; i++) if (m.Brain.RollBinky()) binkies++;
            Assert.That(binkies, Is.InRange(850, 1150));
        }

        [Test]
        public void OddNumbers_NeverMakeItsVelocityOdd()
        {
            foreach (float odd in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e20f, 0f })
            {
                var m = new Meeting(20f);
                m.Lead(0.5f);
                RabbitSenses senses = m.Extra;
                senses.OffsetZ = 12f;
                senses.RiderX = odd;
                senses.RiderZ = odd;
                m.Brain.Step(0.016f, senses);
                senses.RiderX = 0f;
                senses.RiderZ = 20f;
                for (int i = 0; i < 30; i++) m.Brain.Step(0.016f, senses);
                Assert.That(m.Brain.Speed, Is.InRange(0f, 100f), "after a rider velocity of " + odd);
            }

            var brain = new RabbitBrain();
            Assert.AreEqual(RabbitSignal.None, brain.Step(0.016f, default), "never started");
            brain.Start(0u);
            Assert.AreEqual(RabbitSignal.None, brain.Step(0f, default));
            Assert.AreEqual(RabbitSignal.None, brain.Step(float.NaN, default));
        }
    }
}
