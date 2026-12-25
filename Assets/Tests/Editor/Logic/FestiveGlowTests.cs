using System;
using NUnit.Framework;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What the light show throws on its rider: nothing outside it, all of it through most of it, and no jumps.</summary>
    [TestFixture]
    public class FestiveGlowTests
    {
        [Test]
        public void ItShines_OnlyInTheShow_AndFullyThroughMostOfIt()
        {
            for (int lap = 0; lap < 3; lap++)
            {
                double start = CourseMap.SectionStart(CourseSection.LightShow, lap), end = CourseMap.SectionEnd(CourseSection.LightShow, lap);
                Assert.AreEqual(0f, FestiveGlow.ShareAt(start - 1), $"lap {lap}, above it");
                Assert.AreEqual(0f, FestiveGlow.ShareAt(end + 1), $"lap {lap}, below it");
                for (double z = start + FestiveGlow.RisesOver; z <= end - FestiveGlow.FadesOver; z += 5)
                {
                    Assert.AreEqual(1f, FestiveGlow.ShareAt(z), 1e-5f, $"lap {lap}, {z - start} m in");
                }
            }

            foreach (double odd in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -50, 0 })
            {
                Assert.AreEqual(0f, FestiveGlow.ShareAt(odd), odd.ToString());
            }
        }

        [Test]
        public void NothingJumps_NeitherHowMuchNorItsColour()
        {
            double start = CourseMap.SectionStart(CourseSection.LightShow, 0), end = CourseMap.SectionEnd(CourseSection.LightShow, 0);
            for (double z = start - 10; z < end + 10; z += 0.5)
            {
                Assert.Less(Math.Abs(FestiveGlow.ShareAt(z + 0.5) - FestiveGlow.ShareAt(z)), 0.02f, $"{z - start} m in");
                foreach (bool warm in new[] { true, false })
                {
                    SkyColor a = FestiveGlow.ColourAt(z, warm), b = FestiveGlow.ColourAt(z + 0.5, warm);
                    Assert.Less(Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B), 0.03f, $"{z - start} m in");
                    // A face stays a face: some of every colour is in it
                    Assert.Greater(Math.Min(a.R, Math.Min(a.G, a.B)), 0.3f);
                    if (warm) Assert.Greater(a.R, a.B);
                }
            }
        }
    }
}
