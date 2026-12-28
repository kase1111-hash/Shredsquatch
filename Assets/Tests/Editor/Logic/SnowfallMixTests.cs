using System;
using NUnit.Framework;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What falls when: more of one flake or another with the time of day, and in a storm.</summary>
    [TestFixture]
    public class SnowfallMixTests
    {
        private static void Same(SnowfallMix expected, SnowfallMix actual, string when)
        {
            foreach (SnowKind kind in new[] { SnowKind.Clump, SnowKind.Classic, SnowKind.Pellet })
                Assert.AreEqual(expected[kind], actual[kind], 1e-4f, when + ": " + kind);
        }

        [Test]
        public void EachPartOfTheDay_HasItsOwn_EveryDay()
        {
            Same(SnowfallMix.Clear, SnowfallMix.At(0f, 0f), "the start line");
            for (int day = 0; day < 4; day++)
            {
                float km = day * DayCycle.DayKm;
                Same(SnowfallMix.Clear, SnowfallMix.At(km + 1f, 0f), "dawn");
                Same(SnowfallMix.Clear, SnowfallMix.At(km + 5f, 0f), "midday");
                Same(SnowfallMix.Flurry, SnowfallMix.At(km + 8f, 0f), "dusk");
                Same(SnowfallMix.Night, SnowfallMix.At(km + 11f, 0f), "night");
            }
            Same(SnowfallMix.Clear, SnowfallMix.At(float.NaN, 0f), "no distance yet");
        }

        [Test]
        public void AStorm_CoversAllOfIt()
        {
            for (float km = 0f; km < 30f; km += 0.5f) Same(SnowfallMix.Storm, SnowfallMix.At(km, 1f), km + " km");
            Same(SnowfallMix.Storm, SnowfallMix.At(3f, 7f), "no more than all");
        }

        [Test]
        public void TheEveningIsForTheBigSoftOnes_AndTheStormForGrains()
        {
            Assert.Greater(SnowfallMix.Flurry.Clump, 2f * SnowfallMix.Clear.Clump);
            Assert.Greater(SnowfallMix.Flurry.Classic, SnowfallMix.Night.Classic);
            Assert.Greater(SnowfallMix.Storm.Pellet, 4f * SnowfallMix.Night.Pellet);
        }

        [Test]
        public void HeavySnow_OnlyEverAdds_AndLeavesAnOrdinaryDayAsItWas()
        {
            for (float km = 0f; km < 20f; km += 0.25f)
            foreach (float storm in new[] { 0f, 0.5f, 1f })
            {
                SnowfallMix plain = SnowfallMix.At(km, storm), last = plain;
                Same(plain, plain.With(0f), km + " km, no snowfall");
                Same(plain, plain.With(float.NaN), km + " km");
                foreach (float snow in new[] { 0.25f, 0.5f, 0.75f, 1f })
                {
                    SnowfallMix heavier = plain.With(snow);
                    foreach (SnowKind kind in new[] { SnowKind.Clump, SnowKind.Classic, SnowKind.Pellet })
                    {
                        Assert.GreaterOrEqual(heavier[kind], last[kind] - 1e-5f, km + " km: " + kind);
                        Assert.LessOrEqual(heavier[kind], 1f);
                    }
                    last = heavier;
                }
                Assert.GreaterOrEqual(last.Clump, SnowfallMix.Heavy.Clump - 1e-5f);
                Assert.GreaterOrEqual(last.Classic, SnowfallMix.Heavy.Classic - 1e-5f);
            }
            SnowfallMix morning = SnowfallMix.At(1f, 0f), snowing = morning.With(1f);
            Assert.Greater(snowing.Clump + snowing.Classic + snowing.Pellet, 2.5f * (morning.Clump + morning.Classic + morning.Pellet));
        }

        [Test]
        public void TheWeather_ChangesByDegrees()
        {
            SnowfallMix last = SnowfallMix.At(0f, 0f);
            for (float km = 0f; km < 37f; km += 0.01f)
            {
                SnowfallMix mix = SnowfallMix.At(km, 0f);
                foreach (SnowKind kind in new[] { SnowKind.Clump, SnowKind.Classic, SnowKind.Pellet })
                {
                    Assert.Less(Math.Abs(mix[kind] - last[kind]), 0.03f, km + " km");
                    Assert.That(mix[kind], Is.InRange(0f, 1f));
                }
                last = mix;
            }
        }
    }
}
