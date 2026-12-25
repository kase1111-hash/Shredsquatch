using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The owls' heads: when they come and which, what they sit on, how they look after the rider,
    /// blink, call and go, and how they fly: down to just over the snow, slowly beating, and round a tree.
    /// </summary>
    [TestFixture]
    public class OwlLogicTests
    {
        private const float Dt = 1f / 60f;

        #region Coming

        [Test]
        public void TheyComeAboutEverySevenHundredMetres_InPairsOfOneEach()
        {
            for (int seed = 1; seed <= 60; seed++)
            {
                var schedule = new OwlSchedule();
                schedule.Start(seed);
                Assert.That(schedule.NextZ, Is.InRange(OwlRules.FirstMinZ, OwlRules.FirstMaxZ));
                int onTheMountain = 0;
                float last = schedule.NextZ;
                while (schedule.NextZ < 8600f)
                {
                    onTheMountain++;
                    last = schedule.NextZ;
                    schedule.Advance();
                    if (schedule.NextZ < 8600f) Assert.That(schedule.NextZ - last, Is.InRange(OwlRules.GapMin, OwlRules.GapMax));
                }
                Assert.That(onTheMountain, Is.InRange(9, 15), "seed " + seed);
                for (int pair = 0; pair < 6; pair++)
                {
                    Assert.AreNotEqual(OwlSchedule.KindOf(seed, 2 * pair), OwlSchedule.KindOf(seed, 2 * pair + 1), "one of each");
                }
            }
        }

        [Test]
        public void PastTheMountain_TheyKeepToTheAnimalsStretches_AndTheBoulderField()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var schedule = new OwlSchedule();
                schedule.Start(seed);
                bool boulders = false;
                while (schedule.NextZ < 45000f)
                {
                    float z = schedule.NextZ;
                    Assert.IsTrue(OwlRules.Contains(z + OwlRules.AheadMin, OwlKind.Snow), "seed " + seed + " at " + z);
                    boulders |= OwlRules.InBoulders(z + OwlRules.ProbeAhead);
                    schedule.Advance();
                    Assert.Greater(schedule.NextZ, z);
                }
                Assert.IsTrue(boulders, "seed " + seed + ": somewhere a snow owl sits in the boulder field at night");
            }
        }

        [Test]
        public void TheBoulderField_IsTheSnowOwlsAlone_AndTheTownIsNobodys()
        {
            double boulders = CourseMap.HighCountryZ + CourseMap.BouldersOffset + 400;
            Assert.IsTrue(OwlRules.Contains(boulders, OwlKind.Snow));
            Assert.IsFalse(OwlRules.Contains(boulders, OwlKind.Brown));
            Assert.IsFalse(OwlRules.Contains(CourseMap.HighCountryZ + 200, OwlKind.Snow));
            Assert.IsFalse(OwlRules.Contains(100, OwlKind.Brown));
            Assert.IsTrue(OwlRules.Contains(3000, OwlKind.Brown));
            Assert.IsTrue(OwlRules.IsDark(boulders));
            Assert.IsTrue(OwlRules.IsDark(7000));
            Assert.IsFalse(OwlRules.IsDark(4000));
        }

        [Test]
        public void AnOwlNoSeatWillDoFor_IsLetGo()
        {
            var schedule = new OwlSchedule();
            schedule.Start(3);
            float z = schedule.NextZ;
            for (int i = 1; i < OwlRules.MaxTries; i++)
            {
                schedule.Retry();
                Assert.AreEqual(i, schedule.Tries);
                Assert.AreEqual(z + i * OwlRules.RetryStep, schedule.NextZ, 1e-2f);
            }
            schedule.Retry();
            Assert.AreEqual(1, schedule.Serial);
            Assert.AreEqual(0, schedule.Tries);

            Assert.Greater(schedule.CatchUp(schedule.NextZ + 5000f), 3);
        }

        [Test]
        public void ASeat_IsAsWideAsAStump_AndNoHigherThanABoulder()
        {
            Assert.IsTrue(OwlRules.IsSeat(0.3f, 0.3f, 0.5f), "a stump");
            Assert.IsTrue(OwlRules.IsSeat(0.2f, 1.6f, 0.45f), "a log");
            Assert.IsTrue(OwlRules.IsSeat(2f, 2.2f, 1.7f), "a boulder");
            Assert.IsFalse(OwlRules.IsSeat(0.1f, 0.1f, 1.2f), "a post");
            Assert.IsFalse(OwlRules.IsSeat(4f, 0.2f, 1.2f), "a wall");
            Assert.IsFalse(OwlRules.IsSeat(1f, 1f, 5f), "a mast");
            Assert.IsFalse(OwlRules.IsSeat(1f, 1f, 0.1f), "a stone under the snow");
            Assert.IsFalse(OwlRules.IsSeat(1f, 1f, float.NaN));

            Assert.Less(OwlRules.SeatScore(120f, 2f, 1f, 1f), 0f, "not on the rider's line");
            Assert.Less(OwlRules.SeatScore(40f, 10f, 1f, 1f), 0f, "not under their nose");
            Assert.Greater(OwlRules.SeatScore(120f, -10f, 1f, 0f), OwlRules.SeatScore(120f, 25f, 1f, 0f), "either side, the nearer the better");
        }

        #endregion

        #region On its seat

        private static OwlSenses Rider(float x, float z, float vz = 0f)
        {
            return new OwlSenses { RiderX = x, RiderZ = z, RiderVelocityZ = vz, SasquatchDistance = float.MaxValue };
        }

        [Test]
        public void ItsFaceFollowsTheRider_PastIt_AndAllTheWayRound()
        {
            for (uint seed = 1; seed < 30; seed++)
            {
                var brain = new OwlBrain();
                brain.Start(OwlKind.Snow, 0f, seed);
                bool noticed = false;
                float worst = 0f;

                // By at 24 m to the side, at the board's pace, from up the slope to far below
                for (float z = -70f; z < 60f; z += 18f * Dt)
                {
                    OwlSignal signal = brain.Step(Dt, Rider(24f, z, 18f));
                    Assert.AreEqual(OwlState.Perched, brain.State);
                    noticed |= (signal & OwlSignal.Noticed) != 0;
                    float look = brain.Motion.LookYaw;
                    Assert.LessOrEqual(Math.Abs(look), OwlRules.NeckMost + 1e-3f, "a neck has an end");
                    if (z > -40f && z < 55f) worst = Math.Max(worst, Math.Abs(OwlBrain.Wrap(brain.FaceYaw - MathF.Atan2(24f, z))));
                }
                Assert.IsTrue(noticed);
                Assert.Less(worst, 0.75f, "seed " + seed + ": it never loses sight of them");
            }
        }

        [Test]
        public void ItBlinks_ButNotAllTheTime()
        {
            var brain = new OwlBrain();
            brain.Start(OwlKind.Brown, 0f, 9);
            int shut = 0, blinks = 0, frames = 60 * 120;
            bool was = false;
            for (int i = 0; i < frames; i++)
            {
                brain.Step(Dt, Rider(40f, 0f));
                bool now = brain.Motion.Blink > 0.95f;
                if (now) shut++;
                if (now && !was) blinks++;
                was = now;
            }
            Assert.That(blinks, Is.InRange(25, 90));
            Assert.Less(shut, frames / 12);
        }

        [Test]
        public void OnlyTheBrownOwlCalls_MoreOftenInTheDark_AndNeverRightBesideTheRider()
        {
            int Hoots(OwlKind kind, bool dark, float distance)
            {
                int hoots = 0;
                for (uint seed = 1; seed <= 40; seed++)
                {
                    var brain = new OwlBrain();
                    brain.Start(kind, 0f, seed * 7919u);
                    for (int i = 0; i < 60 * 30; i++)
                    {
                        OwlSenses senses = Rider(distance, 0f);
                        senses.Dark = dark;
                        if ((brain.Step(Dt, senses) & OwlSignal.Hooted) != 0) hoots++;
                    }
                }
                return hoots;
            }

            int night = Hoots(OwlKind.Brown, true, 50f), day = Hoots(OwlKind.Brown, false, 50f);
            Assert.That(night / 40f, Is.InRange(3f, 6f), "a call every several seconds");
            Assert.That(day / 40f, Is.InRange(0.5f, 2f), "now and then");
            Assert.AreEqual(0, Hoots(OwlKind.Snow, true, 50f));
            Assert.AreEqual(0, Hoots(OwlKind.Brown, true, 200f), "too far off to be heard");
        }

        [Test]
        public void ItGoes_FromTheRider_AThrow_AndTheSasquatch_AndStaysWhereNobodyComes()
        {
            OwlSignal After(OwlSenses senses)
            {
                var brain = new OwlBrain();
                brain.Start(OwlKind.Brown, 0f, 5);
                return brain.Step(Dt, senses) & OwlSignal.Flew;
            }

            Assert.AreEqual(OwlSignal.Flew, After(Rider(14f, 0f)), "close");
            Assert.AreEqual(OwlSignal.Flew, After(Rider(8f, -32f, 30f)), "close in a second");
            Assert.AreEqual(OwlSignal.None, After(Rider(8f, -32f)), "standing there");
            Assert.AreEqual(OwlSignal.None, After(Rider(30f, -20f, 30f)), "going by further off");

            OwlSenses far = Rider(60f, 0f);
            Assert.AreEqual(OwlSignal.None, After(far));
            far.SasquatchDistance = 20f;
            Assert.AreEqual(OwlSignal.Flew, After(far));
            far.SasquatchDistance = float.MaxValue;
            far.Startled = true;
            Assert.AreEqual(OwlSignal.Flew, After(far));
            far.Coasting = true;
            Assert.AreEqual(OwlSignal.None, After(far), "not behind the results");
        }

        [Test]
        public void ItsWingsOpen_BeforeItLetsGo()
        {
            var brain = new OwlBrain();
            brain.Start(OwlKind.Snow, 0f, 5);
            OwlSenses senses = Rider(60f, 0f);
            Assert.AreEqual(0f, brain.Motion.Fly);
            senses.Startled = true;
            brain.Step(Dt, senses);
            Assert.AreEqual(OwlState.Flying, brain.State);
            while (brain.StateTime < OwlRules.OpenSeconds) brain.Step(Dt, default);
            Assert.That(brain.Motion.Fly, Is.InRange(0.2f, 0.8f));
            while (brain.StateTime < OwlRules.SpreadSeconds + 0.01f) brain.Step(Dt, default);
            Assert.AreEqual(1f, brain.Motion.Fly);
        }

        #endregion

        #region In the air

        // A slope of so many metres down to the metre, from a seat this high over it
        private static List<float> Fly(float fall, float seat, out OwlFlight flight, Func<OwlFlight, OwlAir, OwlAir> trees = null, float seconds = 7f)
        {
            flight = new OwlFlight();
            flight.Start(0f, seat, 0f, 0.6f);
            var over = new List<float>();
            float Ground(float z) => -fall * z;
            for (float t = 0f; t < seconds; t += Dt)
            {
                var air = new OwlAir
                {
                    HasGround = true,
                    Ground = Ground(flight.Z),
                    GroundAhead = Ground(flight.Z + MathF.Cos(flight.Heading) * OwlRules.LookAhead)
                };
                flight.Step(Dt, trees != null ? trees(flight, air) : air);
                over.Add(flight.Y - Ground(flight.Z));
            }
            return over;
        }

        [TestCase(0f, 0.6f)]
        [TestCase(0.35f, 0.6f)]
        [TestCase(0.35f, 1.8f)]
        [TestCase(0.55f, 4f)]
        [TestCase(0.35f, 11f)]
        public void ItSweepsDown_ToJustOverTheSnow_AndStaysThere(float fall, float seat)
        {
            List<float> over = Fly(fall, seat, out OwlFlight flight);
            for (int i = 0; i < over.Count; i++)
            {
                Assert.GreaterOrEqual(over[i], 0.45f, "never into the snow, at " + i * Dt);
                if (i * Dt > 3.2f && i * Dt < OwlRules.LaterAfter) Assert.Less(over[i], 4f, "low, at " + i * Dt);
                Assert.Less(over[i], Math.Max(seat + 1.2f, 6.5f));
            }
            Assert.Greater(MathF.Sqrt(flight.X * flight.X + flight.Z * flight.Z), 65f, "long");
        }

        [Test]
        public void ItBeatsSlowly_AndGlidesBetween()
        {
            var flight = new OwlFlight();
            flight.Start(0f, 2f, 0f, 0f);
            int beats = 0, still = 0, frames = 60 * 8;
            float before = flight.Wing;
            bool rising = false;
            for (int i = 0; i < frames; i++)
            {
                flight.Step(Dt, new OwlAir { HasGround = true });
                float change = flight.Wing - before;
                before = flight.Wing;
                Assert.That(flight.Wing, Is.InRange(-0.75f, 1f));
                if (Math.Abs(change) < 0.012f) still++;
                if (change > 0.02f && !rising) { rising = true; beats++; }
                else if (change < -0.02f) rising = false;
            }
            Assert.That(beats, Is.InRange(6, 16), "beats in eight seconds");
            Assert.Greater(still, frames / 5, "and long glides");
        }

        [Test]
        public void ItTurnsRoundATree_ToTheFreeSide_AndClimbsWhereThereIsNone()
        {
            Fly(0.3f, 1f, out OwlFlight left, (f, air) => { air.Blocked = f.Time > 1f && f.Time < 1.8f; air.RightBlocked = air.Blocked; return air; }, 3f);
            Fly(0.3f, 1f, out OwlFlight right, (f, air) => { air.Blocked = f.Time > 1f && f.Time < 1.8f; air.LeftBlocked = air.Blocked; return air; }, 3f);
            Assert.Less(left.Heading, 0f);
            Assert.Greater(right.Heading, 1.2f);

            List<float> over = Fly(0.3f, 1f, out _, (f, air) => { air.Blocked = air.LeftBlocked = air.RightBlocked = f.Time > 1f; return air; }, 3f);
            Assert.Greater(over[over.Count - 1], 4f);
        }

        [Test]
        public void TheMovedWorld_MovesItWithoutAJolt()
        {
            var flight = new OwlFlight();
            flight.Start(1f, 2f, 3f, 0.3f);
            flight.Shift(-900f, -4096f);
            Assert.AreEqual(2f - 900f, flight.Y);
            Assert.AreEqual(3f - 4096f, flight.Z);
            Assert.AreEqual(1f, flight.X);
        }

        #endregion
    }
}
