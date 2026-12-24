using System;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The chase round a visit to the lodge (LodgeVisit) with the real cycle, pace and board: nothing
    /// pays or changes indoors however long the stay, the hunt goes on at a gap a stopped rider can ride
    /// away from, and it runs round the building, not through it.
    /// </summary>
    [TestFixture]
    public class LodgeVisitTests
    {
        private const float Dt = 1f / 60f;
        private const double LodgeStart = CourseMap.HighCountryZ + CourseMap.LodgeOffset, LodgeEnd = LodgeStart + CourseMap.LodgeLength;

        [Test]
        public void SevenHundredSeconds_And720Metres_ChangeNothing()
        {
            var visit = new LodgeVisit();
            var cycle = new ChaseCycle(7);
            cycle.Begin();
            float gap = 500f;
            for (float t = 0f; t < 60f; t += Dt) Assert.That(Hunt(visit, cycle, false, gap), Is.EqualTo(ChaseMoment.None));
            float hunted = cycle.HuntSeconds;

            // In for 700 s, the rider's own z running on 720 m: the give-up's 600 s and the escape's 1000 m both pass
            float ridden = 0f;
            for (float t = 0f; t < 700f; t += Dt)
            {
                ridden += 720f / 700f * Dt;
                float raw = 500f + ridden;
                Assert.That(Hunt(visit, cycle, true, raw), Is.EqualTo(ChaseMoment.None), "no news indoors");
            }
            // ...and for the second after
            float outside = 0f;
            float far = 500f + ridden;
            while (visit.Step(false, far, 0.0, Dt)) outside += Dt;
            Assert.That(outside, Is.EqualTo(LodgeVisit.GraceSeconds).Within(2f * Dt));

            Assert.That(cycle.HuntSeconds, Is.EqualTo(hunted), "the give-up's clock stood still");
            Assert.That(cycle.Phase, Is.EqualTo(ChasePhase.Hunting));
            Assert.That(visit.ExitGap, Is.EqualTo(500f).Within(0.05f), "the gap at the door");
        }

        [Test]
        public void TheExitGap_IsHeldToAStretchThatCanBeRidden()
        {
            foreach ((float entry, float exit) in new[] { (40f, 450f), (449f, 450f), (520f, 520f), (900f, 600f), (float.NaN, 450f), (-30f, 450f) })
            {
                var visit = new LodgeVisit();
                visit.Step(true, entry, LodgeEnd, Dt);
                visit.Step(true, 5000f, LodgeEnd, Dt);
                Assert.That(visit.ExitGap, Is.EqualTo(exit), "entered at " + entry);
            }
            foreach ((float entry, float exit) in new[] { (40f, 250f), (270f, 270f), (900f, 300f), (float.NaN, 250f) })
            {
                var visit = new LodgeVisit(ChaseTuning.Hard);
                visit.Step(true, entry, LodgeEnd, Dt);
                visit.Step(true, 5000f, LodgeEnd, Dt);
                Assert.That(visit.ExitGap, Is.EqualTo(exit), "on Hard, entered at " + entry);
            }
        }

        [Test]
        public void AGapBetweenTwoZones_IsNotAnExit()
        {
            var visit = new LodgeVisit();
            visit.Step(true, 300f, LodgeStart + 200.0, Dt);
            for (int i = 0; i < 45; i++) Assert.That(visit.Step(false, 800f, 0.0, Dt), Is.True);
            visit.Step(true, 800f, LodgeEnd, Dt);
            Assert.That(visit.ExitGap, Is.EqualTo(450f), "still the gap at the front door");
        }

        [Test]
        public void ItRunsRoundTheBuilding_OnTheNearerSide()
        {
            var visit = new LodgeVisit();
            Assert.That(visit.RoundX(3.0, LodgeStart), Is.EqualTo(3.0), "no visit yet");
            visit.Step(true, 500f, LodgeEnd, Dt);

            Assert.That(visit.RoundX(3.0, LodgeStart + 10.0), Is.EqualTo(110.0));
            Assert.That(visit.RoundX(-20.0, LodgeStart + 10.0), Is.EqualTo(-110.0));
            Assert.That(visit.RoundX(512.0 * 3 - 5.0, LodgeStart + 10.0), Is.EqualTo(512.0 * 3 - 110.0), "any lane");
            Assert.That(visit.RoundX(-512.0 + 90.0, LodgeStart + 10.0), Is.EqualTo(-512.0 + 110.0));
            Assert.That(visit.RoundX(200.0, LodgeStart + 10.0), Is.EqualTo(200.0), "outside already");
            Assert.That(visit.RoundX(3.0, LodgeEnd + LodgeVisit.PastEnd), Is.EqualTo(3.0), "past the end");

            visit.Reset();
            Assert.That(visit.Beside(LodgeStart), Is.False);
        }

        [Test]
        public void ARiderLeavingAtAStandstill_GetsAway()
        {
            // From 0 km/h at the doors, tucking down the terrace (0.08 for 100 m) and out onto the mountain;
            // the Sasquatch at the least exit gap, round the building and then straight at the rider
            foreach (float km in new[] { 18.2f, 48f, 100f })
            {
                for (int generation = 0; generation <= 3; generation++)
                {
                    float least = RideAway(km, generation, out float after);
                    TestContext.WriteLine($"{km} km, generation {generation}: closest {least:0} m, {after:0} m after 60 s");
                    Assert.That(least, Is.GreaterThan(25f), km + " km, generation " + generation);
                    Assert.That(after, Is.GreaterThanOrEqualTo(least - 0.01f));
                }
            }
        }

        // The closest it comes (m) in the first minute, by the ground between them, and where it is at the end
        private static float RideAway(float km, int generation, out float after)
        {
            var visit = new LodgeVisit();
            visit.Step(true, 100f, LodgeEnd, Dt);
            while (visit.Step(false, 100f, 0.0, Dt)) { }

            const float baseTop = 120f / 3.6f;
            double riderX = 5.0, riderZ = LodgeEnd + 5.0, z = riderZ - visit.ExitGap, x = visit.RoundX(riderX, z);
            float speed = 0f, grade0 = 0.08f, held = baseTop * BoardSpeed.TopScale(grade0), smoothed = grade0;
            float pace = ChaseRules.Pace(km, generation, visit.ExitGap, false, grade0);
            float least = float.MaxValue;
            after = 0f;
            for (float t = 0f; t < 60f; t += Dt)
            {
                float grade = Grade(riderZ);
                smoothed = BoardSpeed.Smooth(smoothed, grade, Dt);
                held = BoardSpeed.HoldTop(held, BoardSpeed.Top(baseTop, smoothed, 1f), Dt);
                speed = BoardSpeed.Step(speed, BoardSpeed.SlopeAngle(grade), 15f, true, 1.5f, false, 0.5f, false, held, 1f, Dt, 1f);
                riderZ += speed / (1.0 + grade * grade) * Dt;

                float gap = (float)(riderZ - z);
                pace += (ChaseRules.Pace(km + (float)(riderZ - LodgeEnd) / 1000f, generation, gap, false, Grade(z)) - pace) * 2f * Dt;
                double toX, toZ;
                if (visit.Beside(z))
                {
                    toX = visit.RoundX(x, z) - x;
                    toZ = 40.0;
                }
                else
                {
                    toX = riderX - x;
                    toZ = riderZ - z;
                }
                double length = Math.Sqrt(toX * toX + toZ * toZ);
                x += toX / length * pace * Dt;
                z += toZ / length * pace * Dt;
                if (visit.Beside(z)) Assert.That(Math.Abs(x), Is.GreaterThanOrEqualTo(LodgeVisit.KeepOut - 0.01), "never through the building");

                after = (float)Math.Sqrt((riderX - x) * (riderX - x) + (riderZ - z) * (riderZ - z));
                least = Math.Min(least, after);
            }
            return least;
        }

        private static float Grade(double z) => z < LodgeStart + 100.0 ? 0.2f : z < LodgeEnd + 100.0 ? 0.08f : 0.23f;

        private static ChaseMoment Hunt(LodgeVisit visit, ChaseCycle cycle, bool indoors, float gap)
        {
            if (visit.Step(indoors, gap, LodgeEnd, Dt)) return ChaseMoment.None;
            return cycle.Tick(Dt, gap, false);
        }
    }
}
