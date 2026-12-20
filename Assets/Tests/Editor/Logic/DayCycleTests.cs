using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The looping day (DayCycle) and the time of day a run has reached (DayProgress): dawn,
    /// midday, dusk and night every 12 km, and a reached time of day that never goes back.
    /// </summary>
    [TestFixture]
    public class DayCycleTests
    {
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
            Assert.AreEqual(TimeOfDay.Night, DayCycle.PhaseAt(11.999f));

            // A day is 12 km: then it all starts again
            Assert.AreEqual(TimeOfDay.Dawn, DayCycle.PhaseAt(12f));
            Assert.AreEqual(TimeOfDay.Midday, DayCycle.PhaseAt(15f));
            Assert.AreEqual(TimeOfDay.Dusk, DayCycle.PhaseAt(18f));
            Assert.AreEqual(TimeOfDay.Night, DayCycle.PhaseAt(22f));
            Assert.AreEqual(TimeOfDay.Dawn, DayCycle.PhaseAt(24f));
            Assert.AreEqual(TimeOfDay.Night, DayCycle.PhaseAt(1210.5f));

            Assert.AreEqual(1, DayCycle.DayAt(0f));
            Assert.AreEqual(1, DayCycle.DayAt(11.999f));
            Assert.AreEqual(2, DayCycle.DayAt(12f));
            Assert.AreEqual(3, DayCycle.DayAt(24.5f));
            Assert.AreEqual(0.5f, DayCycle.DayKmAt(24.5f), 1e-5f);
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
            Assert.AreEqual(4, DayCycle.PhasesBegunAt(12f));
            Assert.AreEqual(7, DayCycle.PhasesBegunAt(23f));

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
                float dawn = day * DayCycle.DayKm;
                Assert.AreEqual(4 * day - 1, DayCycle.PhasesBegunAt(dawn - 0.0005f), $"just before dawn {day}");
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
            Assert.IsTrue(day.Reach(12.05f), "a new dawn");
            Assert.AreEqual(TimeOfDay.Dawn, day.Phase);
            Assert.AreEqual(2, day.Day);
            Assert.AreEqual(4, day.PhasesBegun);

            Assert.IsFalse(day.Reach(float.NaN));
            Assert.IsFalse(day.Reach(float.PositiveInfinity));
            Assert.AreEqual(12.05f, day.FurthestKm, 1e-6f);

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
