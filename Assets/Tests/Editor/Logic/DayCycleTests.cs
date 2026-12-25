using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The looping day (DayCycle) and the time of day a run has reached (DayProgress): dawn,
    /// midday, dusk and night in every lap of the course, and a reached time of day that never goes back.
    /// </summary>
    [TestFixture]
    public class DayCycleTests
    {
        private const float Day = DayCycle.DayKm;

        [Test]
        public void ThePhases_FallWhereTheDecisionsPutThem()
        {
            Assert.AreEqual(TimeOfDay.Dawn, DayCycle.PhaseAt(0f));
            Assert.AreEqual(TimeOfDay.Dawn, DayCycle.PhaseAt(2.999f));
            Assert.AreEqual(TimeOfDay.Midday, DayCycle.PhaseAt(3f));
            Assert.AreEqual(TimeOfDay.Midday, DayCycle.PhaseAt(5.999f));
            Assert.AreEqual(TimeOfDay.Dusk, DayCycle.PhaseAt(6f));
            Assert.AreEqual(TimeOfDay.Dusk, DayCycle.PhaseAt(9.999f));
            Assert.AreEqual(TimeOfDay.Night, DayCycle.PhaseAt(10f));
            Assert.AreEqual(TimeOfDay.Night, DayCycle.PhaseAt(Day - 0.001f));

            // A day is one lap of the course (15.736 km): then it all starts again
            Assert.AreEqual(CourseMap.CycleLength / 1000.0, Day, 1e-6);
            Assert.AreEqual(TimeOfDay.Dawn, DayCycle.PhaseAt(Day));
            Assert.AreEqual(TimeOfDay.Midday, DayCycle.PhaseAt(Day + 3.001f));
            Assert.AreEqual(TimeOfDay.Dusk, DayCycle.PhaseAt(Day + 6.001f));
            Assert.AreEqual(TimeOfDay.Night, DayCycle.PhaseAt(Day + 10.001f));
            Assert.AreEqual(TimeOfDay.Dawn, DayCycle.PhaseAt(2f * Day));
            Assert.AreEqual(TimeOfDay.Night, DayCycle.PhaseAt(100f * Day + 10.5f));

            Assert.AreEqual(1, DayCycle.DayAt(0f));
            Assert.AreEqual(1, DayCycle.DayAt(Day - 0.001f));
            Assert.AreEqual(2, DayCycle.DayAt(Day));
            Assert.AreEqual(3, DayCycle.DayAt(2f * Day + 0.5f));
            Assert.AreEqual(0.5f, DayCycle.DayKmAt(2f * Day + 0.5f), 1e-5f);
        }

        [Test]
        public void TheSky_AgreesWithTheDay()
        {
            Assert.AreEqual(DayCycle.MiddayStartKm, SkyModel.MiddayStartKm);
            Assert.AreEqual(DayCycle.DuskStartKm, SkyModel.DuskStartKm);
            Assert.AreEqual(DayCycle.NightStartKm, SkyModel.NightStartKm);
        }

        [Test]
        public void BadDistances_CountAsTheStartLine()
        {
            foreach (float bad in new[] { float.NaN, -1f, float.NegativeInfinity, float.PositiveInfinity })
            {
                Assert.AreEqual(TimeOfDay.Dawn, DayCycle.PhaseAt(bad), $"{bad}");
                Assert.AreEqual(1, DayCycle.DayAt(bad), $"{bad}");
                Assert.AreEqual(0f, DayCycle.DayKmAt(bad), $"{bad}");
                Assert.AreEqual(0, DayCycle.PhasesBegunAt(bad), $"{bad}");
            }
        }

        [Test]
        public void PhasesBegun_CountsEveryNewPhase_AndOnlyGoesUp()
        {
            Assert.AreEqual(0, DayCycle.PhasesBegunAt(0f));
            Assert.AreEqual(1, DayCycle.PhasesBegunAt(3f));
            Assert.AreEqual(2, DayCycle.PhasesBegunAt(6f));
            Assert.AreEqual(3, DayCycle.PhasesBegunAt(10f));
            Assert.AreEqual(4, DayCycle.PhasesBegunAt(Day));
            Assert.AreEqual(7, DayCycle.PhasesBegunAt(2f * Day - 1f));

            // Fine steps over a long run, and either side of every dawn: never back, never two at once
            int previous = 0;
            for (int i = 0; i <= 1000000; i++)
            {
                float km = i * 0.0001f;
                int begun = DayCycle.PhasesBegunAt(km);
                Assert.That(begun - previous, Is.InRange(0, 1), $"at {km} km");
                previous = begun;
            }
            for (int day = 1; day <= 50; day++)
            {
                // Half a metre either side of it: the product itself is not always the first distance of the day
                float dawn = day * DayCycle.DayKm + 0.0005f;
                Assert.AreEqual(4 * day - 1, DayCycle.PhasesBegunAt(dawn - 0.001f), $"just before dawn {day}");
                Assert.AreEqual(4 * day, DayCycle.PhasesBegunAt(dawn), $"dawn {day}");
                Assert.AreEqual(day + 1, DayCycle.DayAt(dawn), $"dawn {day}");
            }
        }

        [Test]
        public void Progress_MovesOnOnlyWhenTheRunGoesFurther()
        {
            var day = new DayProgress();
            Assert.AreEqual(TimeOfDay.Dawn, day.Phase);
            Assert.AreEqual(1, day.Day);

            Assert.IsFalse(day.Reach(0f), "the start line is the dawn already begun");
            Assert.IsFalse(day.Reach(2.9f));
            Assert.IsTrue(day.Reach(3.01f), "midday begins");
            Assert.AreEqual(TimeOfDay.Midday, day.Phase);
            Assert.IsFalse(day.Reach(3.2f), "still midday");

            // Put back a little way up the slope, across the boundary: the day stays where it was
            Assert.IsFalse(day.Reach(2.95f));
            Assert.AreEqual(TimeOfDay.Midday, day.Phase);
            Assert.AreEqual(3.2f, day.FurthestKm, 1e-6f);

            // ...and riding back down over it is no new phase either
            Assert.IsFalse(day.Reach(3.1f));
            Assert.IsFalse(day.Reach(3.3f));

            Assert.IsTrue(day.Reach(6.5f));
            Assert.AreEqual(TimeOfDay.Dusk, day.Phase);
            Assert.IsTrue(day.Reach(10.2f));
            Assert.AreEqual(TimeOfDay.Night, day.Phase);
            Assert.IsTrue(day.Reach(Day + 0.05f), "a new dawn");
            Assert.AreEqual(TimeOfDay.Dawn, day.Phase);
            Assert.AreEqual(2, day.Day);
            Assert.AreEqual(4, day.PhasesBegun);

            Assert.IsFalse(day.Reach(float.NaN));
            Assert.IsFalse(day.Reach(float.PositiveInfinity));
            Assert.AreEqual(Day + 0.05f, day.FurthestKm, 1e-6f);

            day.Reset();
            Assert.AreEqual(TimeOfDay.Dawn, day.Phase);
            Assert.AreEqual(0f, day.FurthestKm);
            Assert.AreEqual(0, day.PhasesBegun);
            Assert.IsTrue(day.Reach(4f), "a new run announces its midday again");
        }

        [Test]
        public void Progress_SkippingAPhase_IsOneNewPhase()
        {
            // A jump forward (a debug skip) shows the phase it lands in, once
            var day = new DayProgress();
            Assert.IsTrue(day.Reach(10.5f));
            Assert.AreEqual(TimeOfDay.Night, day.Phase);
            Assert.AreEqual(3, day.PhasesBegun);
            Assert.IsFalse(day.Reach(11f));
        }
    }
}
