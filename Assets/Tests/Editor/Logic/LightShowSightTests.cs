using System;
using NUnit.Framework;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The light show in the dark: it is at full night on every lap (a day is as long as a lap), and over it the
    /// air is clear enough to see the lights coming (LightShowSight), with no jump on the way in or out.
    /// </summary>
    [TestFixture]
    public class LightShowSightTests
    {
        private const int Laps = 8;

        // What EnvironmentController lets the rider see at a course z, without a storm
        private static float Sees(double z, bool headlamp) => LightShowSight.Over(SkyModel.VisibilityAt((float)(z / 1000.0), headlamp), z);

        [Test]
        public void TheShow_IsAtFullNight_OnEveryOneOfTheFirstEightLaps()
        {
            for (int lap = 0; lap < Laps; lap++)
            {
                double start = CourseMap.SectionStart(CourseSection.LightShow, lap), end = CourseMap.SectionEnd(CourseSection.LightShow, lap);
                for (double z = start; z <= end; z += 8)
                {
                    float km = (float)(z / 1000.0);
                    Assert.AreEqual(Core.TimeOfDay.Night, DayCycle.PhaseAt(km), $"lap {lap}, {z - start} m in");
                    Assert.AreEqual(1f, SkyModel.Evaluate(km, false).Night, 1e-4f, $"lap {lap}, {z - start} m in");
                }
            }
        }

        [Test]
        public void ItsHour_NeverDrifts_HoweverFarTheRunGoes()
        {
            float first = DayCycle.DayKmAt((float)(CourseMap.SectionStart(CourseSection.LightShow, 0) / 1000.0));
            for (int lap = 0; lap < 60; lap++)
            {
                float hour = DayCycle.DayKmAt((float)(CourseMap.SectionStart(CourseSection.LightShow, lap) / 1000.0));
                Assert.AreEqual(first, hour, 0.002f, $"lap {lap}");
            }
        }

        [Test]
        public void WithoutTheHeadlamp_TheRiderSees200Metres_OverAllOfTheShow()
        {
            for (int lap = 0; lap < Laps; lap++)
            {
                double start = CourseMap.SectionStart(CourseSection.LightShow, lap), end = CourseMap.SectionEnd(CourseSection.LightShow, lap);
                for (double z = start - LightShowSight.FullBefore; z <= end; z += 4)
                {
                    Assert.GreaterOrEqual(Sees(z, false), 200f, $"lap {lap}, {z - start} m in");
                    Assert.AreEqual(Sees(z, false), Sees(z, true), 1e-3f, "the headlamp changes nothing there");
                }
            }
        }

        [Test]
        public void TheAir_OpensAndCloses_WithoutAJump([Values(false, true)] bool headlamp)
        {
            // At 100 km/h a frame is half a metre: sight never changes by more than 2 % of itself in it
            for (int lap = 0; lap < 2; lap++)
            {
                double from = CourseMap.SectionStart(CourseSection.LightShow, lap) - 800, to = CourseMap.SectionEnd(CourseSection.LightShow, lap) + 800;
                float last = Sees(from, headlamp);
                for (double z = from + 0.5; z < to; z += 0.5)
                {
                    float now = Sees(z, headlamp);
                    Assert.Less(Math.Abs(now - last), 0.02f * last, $"lap {lap}, z {z}");
                    last = now;
                }
                double glacier = CourseMap.SectionStart(CourseSection.LightShow, lap) - LightShowSight.FullBefore - LightShowSight.OpensOver;
                Assert.AreEqual(0.0, LightShowSight.ShareAt(glacier), "the glacier's night above is as dark as it was");
                Assert.AreEqual(0.0, LightShowSight.ShareAt(CourseMap.SectionEnd(CourseSection.LightShow, lap) + LightShowSight.ClosesOver), "and so is the boulder field's below");
            }
        }

        [Test]
        public void EverywhereElse_TheSkyDecides_AndNobodySeesLessForIt()
        {
            for (double z = -500; z < CourseMap.CycleStart(2); z += 25)
            {
                foreach (float sky in new[] { 40f, 80f, 800f })
                {
                    float over = LightShowSight.Over(sky, z);
                    Assert.GreaterOrEqual(over, sky);
                    CourseSection section = CourseMap.SectionAt(z);
                    if (section != CourseSection.Glacier && section != CourseSection.LightShow && section != CourseSection.Boulders) Assert.AreEqual(sky, over, $"z {z}");
                }
            }
            foreach (double bad in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity }) Assert.AreEqual(40f, LightShowSight.Over(40f, bad));
        }
    }
}
