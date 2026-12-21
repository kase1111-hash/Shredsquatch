using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Slalom;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The slalom judge: the start line, every gate judged where the rider's step crosses it, the
    /// streak, the misses, leaving the course, the finish and its bonuses, without allocating.
    /// </summary>
    [TestFixture]
    public class SlalomJudgeTests
    {
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private const double Speed = 25;    // m/s down the hill
        private const double Dz = 0.5;      // metres a step

        private SlalomCourse _course;

        [OneTimeSetUp]
        public void FindACourse()
        {
            for (int t = 0; t < 40 && _course == null; t++)
            {
                for (int g = SlalomLayout.FirstSegment; g <= SlalomLayout.LastSegment && _course == null; g++)
                {
                    SlalomLayout.TryGetCourse(42, Settings, t, g, out _course);
                }
            }
            Assert.IsNotNull(_course);
        }

        // The rider's x at z: through gate k's centre plus offset(k), the run's centre at the start and finish
        private double PathX(double z, Func<int, double> offset)
        {
            SlalomCourse c = _course;
            if (z <= c.GateZ(0))
            {
                double t = Math.Max(0, (z - c.StartZ) / (c.GateZ(0) - c.StartZ));
                return Lerp(c.CentreX(z), c.GateX(0) + offset(0), Math.Min(1, t));
            }
            for (int k = 1; k < SlalomCourse.Gates; k++)
            {
                if (z <= c.GateZ(k))
                {
                    double t = (z - c.GateZ(k - 1)) / (c.GateZ(k) - c.GateZ(k - 1));
                    return Lerp(c.GateX(k - 1) + offset(k - 1), c.GateX(k) + offset(k), t);
                }
            }
            double last = c.GateZ(SlalomCourse.Gates - 1);
            double u = Math.Min(1, (z - last) / (c.FinishZ - last));
            return Lerp(c.GateX(SlalomCourse.Gates - 1) + offset(SlalomCourse.Gates - 1), c.CentreX(z), u);
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;

        // Ride from 20 m above the start to 20 m past the finish
        private List<SlalomEvent> Ride(SlalomJudge judge, Func<int, double> offset, double speed = Speed)
        {
            var events = new List<SlalomEvent>();
            judge.Begin(_course);
            double dt = Dz / speed;
            double z = _course.StartZ - 20;
            double x = PathX(z, offset);
            while (z < _course.FinishZ + 20)
            {
                double z1 = z + Dz, x1 = PathX(z1, offset);
                judge.Step(x, z, x1, z1, dt, events);
                x = x1;
                z = z1;
            }
            return events;
        }

        private static IEnumerable<SlalomEvent> Of(List<SlalomEvent> events, SlalomEventKind kind) => events.Where(e => e.Kind == kind);

        [Test]
        public void StraightThroughTheGates_PassesAll_PaysTheStreak()
        {
            var judge = new SlalomJudge();
            List<SlalomEvent> events = Ride(judge, k => 0);

            Assert.AreEqual(SlalomEventKind.Started, events[0].Kind);
            Assert.AreEqual(SlalomEventKind.Finished, events[events.Count - 1].Kind);
            SlalomEvent[] passed = Of(events, SlalomEventKind.GatePassed).ToArray();
            Assert.AreEqual(10, passed.Length);
            for (int k = 0; k < 10; k++)
            {
                Assert.AreEqual(k, passed[k].Gate);
                Assert.AreEqual(SlalomJudge.GatePoints + SlalomJudge.StreakStep * k, passed[k].Points);
            }

            Assert.AreEqual(SlalomState.Finished, judge.State);
            SlalomResult result = judge.Result;
            Assert.AreEqual(2625, result.GatePoints);
            Assert.AreEqual(1500, result.CleanBonus);
            Assert.IsTrue(result.Clean);
            Assert.AreEqual(10, result.Passed);
            Assert.AreEqual(0, result.Missed);

            // The time from the start line to the finish line at 25 m/s: 12.56 s, 1.71 s under par
            double seconds = (_course.FinishZ - _course.StartZ) / Speed;
            Assert.AreEqual(seconds, result.Seconds, 1e-6);
            Assert.AreEqual(300, result.TimeBonus);
            Assert.AreEqual(2625 + 1500 + 300, result.Total);
            Assert.AreEqual(10, judge.Streak);
        }

        [Test]
        public void OneWideGate_IsMissed_AndBreaksTheStreak()
        {
            var judge = new SlalomJudge();
            List<SlalomEvent> events = Ride(judge, k => k == 4 ? 6 * _course.GateSide(4) : 0);

            SlalomEvent[] missed = Of(events, SlalomEventKind.GateMissed).ToArray();
            Assert.AreEqual(1, missed.Length);
            Assert.AreEqual(4, missed[0].Gate);
            Assert.AreEqual(0, missed[0].Points);
            SlalomEvent gate5 = Of(events, SlalomEventKind.GatePassed).First(e => e.Gate == 5);
            Assert.AreEqual(SlalomJudge.GatePoints, gate5.Points, "the streak starts over");

            SlalomResult result = judge.Result;
            Assert.IsFalse(result.Clean);
            Assert.AreEqual(0, result.CleanBonus);
            Assert.AreEqual(9, result.Passed);
            Assert.AreEqual(150 + 175 + 200 + 225 + 150 + 175 + 200 + 225 + 250, result.GatePoints);
            Assert.AreEqual(300, result.TimeBonus, "nine gates still earn the time bonus");
        }

        [Test]
        public void ThePassEdge_Is3_5m()
        {
            var judge = new SlalomJudge();
            List<SlalomEvent> inside = Ride(judge, k => k == 2 ? 3.49 : 0);
            Assert.IsTrue(Of(inside, SlalomEventKind.GatePassed).Any(e => e.Gate == 2));
            List<SlalomEvent> outside = Ride(judge, k => k == 2 ? -3.51 : 0);
            Assert.IsTrue(Of(outside, SlalomEventKind.GateMissed).Any(e => e.Gate == 2));
        }

        [Test]
        public void StartOutsideTheBand_DoesNotStart()
        {
            var judge = new SlalomJudge();
            judge.Begin(_course);
            double z = _course.StartZ - 1, x = _course.CentreX(_course.StartZ) + SlalomJudge.StartHalfWidth + 1;
            var events = new List<SlalomEvent>();
            judge.Step(x, z, x, z + 2, 0.08, events);
            Assert.AreEqual(SlalomState.Idle, judge.State);
            Assert.AreEqual(0, events.Count);

            // Inside the band it starts, the time counted from the line
            judge.Begin(_course);
            x = _course.CentreX(_course.StartZ) + SlalomJudge.StartHalfWidth - 1;
            judge.Step(x, z, x, z + 3, 0.12, events);
            Assert.AreEqual(SlalomState.Running, judge.State);
            Assert.AreEqual(SlalomEventKind.Started, events.Single().Kind);
            Assert.AreEqual(0.08, judge.Seconds, 1e-9);
            Assert.AreEqual(0, judge.NextGate);
        }

        [Test]
        public void LeavingWideForASecond_Abandons()
        {
            var judge = new SlalomJudge();
            var events = new List<SlalomEvent>();
            Start(judge, events);
            double z = _course.StartZ + 2;
            double wide = SlalomJudge.AbandonHalfWidth + 1;
            for (int i = 0; i < 9; i++, z += 0.1)
            {
                judge.Step(_course.CentreX(z) + wide, z, _course.CentreX(z + 0.1) + wide, z + 0.1, 0.1, events);
            }
            Assert.AreEqual(SlalomState.Running, judge.State, "0.9 s wide");
            for (int i = 0; i < 3; i++, z += 0.1)
            {
                judge.Step(_course.CentreX(z) + wide, z, _course.CentreX(z + 0.1) + wide, z + 0.1, 0.1, events);
            }
            Assert.AreEqual(SlalomState.Abandoned, judge.State);
            Assert.AreEqual(SlalomEventKind.Abandoned, events.Last().Kind);

            // Abandoned, it says nothing more
            int count = events.Count;
            judge.Step(0, z, 0, z + 1, 0.1, events);
            Assert.AreEqual(count, events.Count);
        }

        [Test]
        public void ClimbingBack_Abandons()
        {
            var judge = new SlalomJudge();
            var events = new List<SlalomEvent>();
            Start(judge, events);
            double x = _course.CentreX(_course.StartZ), z = _course.StartZ + 10;
            judge.Step(x, _course.StartZ + 1, x, z, 0.3, events);
            judge.Step(x, z, x, z - 4.9, 0.3, events);
            Assert.AreEqual(SlalomState.Running, judge.State);
            judge.Step(x, z - 4.9, x, z - 5.1, 0.1, events);
            Assert.AreEqual(SlalomState.Abandoned, judge.State);
        }

        [Test]
        public void ATeleport_Abandons()
        {
            var judge = new SlalomJudge();
            var events = new List<SlalomEvent>();
            Start(judge, events);
            double x = _course.CentreX(_course.StartZ), z = _course.StartZ + 1;
            judge.Step(x, z, x, z + SlalomJudge.Teleport + 1, 0.02, events);
            Assert.AreEqual(SlalomState.Abandoned, judge.State);
            Assert.AreEqual(0, judge.Passed + judge.Missed, "no gate judged across a jump");
        }

        [Test]
        public void LargeSteps_StillJudgeEveryGate()
        {
            var judge = new SlalomJudge();
            var events = new List<SlalomEvent>();
            Start(judge, events);
            events.Clear();

            // One 40 m step through gates 0 and 1, both on their centres
            double z0 = _course.GateZ(0) - 5, z1 = z0 + 40;
            double x0 = _course.GateX(0) - 5 * (_course.GateX(1) - _course.GateX(0)) / 30;
            double x1 = _course.GateX(0) + 35 * (_course.GateX(1) - _course.GateX(0)) / 30;
            judge.Step(_course.CentreX(_course.StartZ + 1), _course.StartZ + 1, x0, z0, 0.6, events);
            judge.Step(x0, z0, x1, z1, 1.6, events);
            SlalomEvent[] passed = Of(events, SlalomEventKind.GatePassed).ToArray();
            Assert.AreEqual(2, passed.Length);
            Assert.AreEqual(0, passed[0].Gate);
            Assert.AreEqual(1, passed[1].Gate);
            Assert.AreEqual(175, passed[1].Points);
        }

        [Test]
        public void RidingRoundTheRest_MissesThem_AndStillFinishes()
        {
            var judge = new SlalomJudge();
            List<SlalomEvent> events = Ride(judge, k => k >= 5 ? 7 * _course.GateSide(k) : 0);
            Assert.AreEqual(SlalomState.Finished, judge.State);
            Assert.AreEqual(5, judge.Result.Passed);
            Assert.AreEqual(5, judge.Result.Missed);
            Assert.AreEqual(0, judge.Result.TimeBonus, "the time bonus needs 8 gates");
            Assert.AreEqual(0, judge.Result.CleanBonus);
            Assert.AreEqual(10, Of(events, SlalomEventKind.GatePassed).Count() + Of(events, SlalomEventKind.GateMissed).Count());
        }

        [Test]
        public void TimeBonus_Steps100Per0_5s_CappedAt1000_AndNeeds8Gates()
        {
            const double par = 14.27;
            Assert.AreEqual(0, SlalomJudge.Score(10, 0, par - 0.49, par, 2625).TimeBonus);
            Assert.AreEqual(100, SlalomJudge.Score(10, 0, par - 0.5, par, 2625).TimeBonus);
            Assert.AreEqual(500, SlalomJudge.Score(10, 0, par - 2.7, par, 2625).TimeBonus);
            Assert.AreEqual(1000, SlalomJudge.Score(10, 0, par - 5.0, par, 2625).TimeBonus);
            Assert.AreEqual(1000, SlalomJudge.Score(10, 0, 1, par, 2625).TimeBonus);
            Assert.AreEqual(0, SlalomJudge.Score(10, 0, par + 3, par, 2625).TimeBonus);
            Assert.AreEqual(1000, SlalomJudge.Score(8, 2, 1, par, 1375).TimeBonus);
            Assert.AreEqual(0, SlalomJudge.Score(7, 3, 1, par, 1000).TimeBonus);
            Assert.AreEqual(5125, SlalomJudge.Score(10, 0, 1, par, 2625).Total);
        }

        [Test]
        public void NoAllocation_PerStep()
        {
            var judge = new SlalomJudge();
            var events = new List<SlalomEvent>(64);
            Ride(judge, k => 0);

            judge.Begin(_course);
            double z = _course.StartZ - 20;
            double x = _course.CentreX(z);
            judge.Step(x, z, x, z + 0.1, 0.004, events);
            events.Clear();

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                double z1 = z + 0.4;
                double x1 = _course.GateX(Math.Min(9, Math.Max(0, (int)((z1 - _course.GateZ(0)) / 30))));
                judge.Step(x, z, x1, z1, 0.016, events);
                if (events.Count > 32) events.Clear();
                x = x1;
                z = z1;
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0, after - before);
        }

        // Across the start line on the centre
        private void Start(SlalomJudge judge, List<SlalomEvent> events)
        {
            judge.Begin(_course);
            double x = _course.CentreX(_course.StartZ);
            judge.Step(x, _course.StartZ - 1, x, _course.StartZ + 1, 0.08, events);
            Assert.AreEqual(SlalomState.Running, judge.State);
        }
    }
}
