using System;
using NUnit.Framework;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ice river at the end of the night: its two ways down can be told apart, and its holes seen, from far enough
    /// off to choose, on every lap; and the air opens and closes with no jump, also where it follows on the light show's.
    /// </summary>
    [TestFixture]
    public class IceRiverSightTests
    {
        // What EnvironmentController lets the rider see at a course z, without a storm
        private static float Sees(double z, bool headlamp)
        {
            return IceRiverSight.Over(LightShowSight.Over(SkyModel.VisibilityAt((float)(z / 1000.0), headlamp), z), z);
        }

        [Test]
        public void TheRider_SeesFarEnough_AlongAllOfTheRiver([Values(false, true)] bool headlamp)
        {
            for (int lap = 0; lap < 6; lap++)
            {
                double start = CourseMap.SectionStart(CourseSection.IceRiver, lap), end = CourseMap.SectionEnd(CourseSection.IceRiver, lap);
                for (double z = start; z < end; z += 4) Assert.GreaterOrEqual(Sees(z, headlamp), IceRiverSight.Visibility - 0.01f, $"lap {lap}, {z - start} m in");
            }
        }

        [Test]
        public void TheAir_OpensAndCloses_WithoutAJump([Values(false, true)] bool headlamp)
        {
            // At 100 km/h a frame is half a metre: sight never changes by more than 2 % of itself in it
            for (int lap = 0; lap < 2; lap++)
            {
                double from = CourseMap.SectionStart(CourseSection.LightShow, lap) - 800, to = CourseMap.SectionEnd(CourseSection.Lake, lap);
                float last = Sees(from, headlamp);
                for (double z = from + 0.5; z < to; z += 0.5)
                {
                    float now = Sees(z, headlamp);
                    Assert.Less(Math.Abs(now - last), 0.02f * last, $"lap {lap}, z {z}");
                    last = now;
                }
            }
        }

        [Test]
        public void ElsewhereAndInClearAir_NothingChanges()
        {
            Assert.AreEqual(0.0, IceRiverSight.ShareAt(4000));
            Assert.AreEqual(0.0, IceRiverSight.ShareAt(double.NaN));
            Assert.AreEqual(0.0, IceRiverSight.ShareAt(double.PositiveInfinity));
            Assert.AreEqual(0.0, IceRiverSight.ShareAt(CourseMap.SectionStart(CourseSection.IceRiver, 0) - IceRiverSight.OpensOver));
            Assert.AreEqual(0.0, IceRiverSight.ShareAt(CourseMap.SectionEnd(CourseSection.IceRiver, 0) + IceRiverSight.ClosesOver));
            Assert.AreEqual(400f, IceRiverSight.Over(400f, CourseMap.SectionStart(CourseSection.IceRiver, 0) + 500), "it never takes any away");
        }
    }
}
