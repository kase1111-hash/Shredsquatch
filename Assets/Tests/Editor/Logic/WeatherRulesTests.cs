using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The weather: each kind the player can ask for, the fog on top of it, the mountain's own that comes and goes on the
    /// way down, and how far the camera has to draw in it. Nobody ever sees further in any of it than without.
    /// </summary>
    [TestFixture]
    public class WeatherRulesTests
    {
        private const int Seeds = 200;

        // As far as a rider sees at a course z by the hour and the place alone (EnvironmentController)
        private static float Sees(double z, bool headlamp)
        {
            return IceRiverSight.Over(LightShowSight.Over(SkyModel.VisibilityAt((float)(z / 1000.0), headlamp), z), z);
        }

        private static WeatherNow Asked(WeatherChoice weather, FogChoice fog, float sight) => WeatherRules.At(weather, fog, 1, 500, 500, sight);

        #region Asked for

        [Test]
        public void TheFogRow_SaysHowFarOneSees_InEveryWeather()
        {
            const float midday = SkyModel.MiddayVisibility;
            foreach (WeatherChoice weather in Enum.GetValues(typeof(WeatherChoice)))
            {
                float before = Asked(weather, FogChoice.Natural, midday).Visibility;
                foreach (FogChoice fog in new[] { FogChoice.Light, FogChoice.Thick, FogChoice.Dense })
                {
                    WeatherNow now = Asked(weather, fog, midday);
                    if (weather == WeatherChoice.Fog) Assert.AreEqual(WeatherRules.Cap(fog), now.Visibility, 1e-3f, "the fog's own row says how thick it is");
                    else Assert.AreEqual(Math.Min(before, WeatherRules.Cap(fog)), now.Visibility, 1e-3f, weather + ", " + fog);
                    Assert.GreaterOrEqual(now.Overcast, WeatherRules.OvercastOf(fog));
                }
            }
            Assert.AreEqual(110f, WeatherRules.Cap(FogChoice.Light));
            Assert.AreEqual(70f, WeatherRules.Cap(FogChoice.Thick));
            Assert.AreEqual(45f, WeatherRules.Cap(FogChoice.Dense));
        }

        [Test]
        public void EachWeather_LooksLikeItself()
        {
            const float midday = SkyModel.MiddayVisibility;
            WeatherNow clear = Asked(WeatherChoice.Clear, FogChoice.Natural, midday), snow = Asked(WeatherChoice.Snowfall, FogChoice.Natural, midday);
            WeatherNow fog = Asked(WeatherChoice.Fog, FogChoice.Natural, midday), storm = Asked(WeatherChoice.Snowstorm, FogChoice.Natural, midday);

            Assert.AreEqual(midday, clear.Visibility);
            Assert.AreEqual(0f, clear.Overcast + clear.Storm + clear.Snow + Math.Abs(clear.Drift), "nothing at all");

            Assert.AreEqual(1f, snow.Snow);
            Assert.Less(snow.Overcast, 0.6f, "a light one");
            Assert.AreEqual(0f, snow.Storm);
            Assert.GreaterOrEqual(snow.Visibility, 120f);

            Assert.AreEqual(80f, fog.Visibility, 1f);
            Assert.AreEqual(0f, fog.Storm + fog.Snow, "fog is only fog");

            Assert.AreEqual(60f, storm.Visibility, 1f);
            Assert.AreEqual(0.85f, storm.Storm, 1e-4f);
            Assert.Greater(Math.Abs(storm.Drift), 1f);
        }

        [Test]
        public void NoWeather_LetsAnyoneSeeFurther_NorLessThanTheDarkestNight()
        {
            foreach (WeatherChoice weather in Enum.GetValues(typeof(WeatherChoice)))
            foreach (FogChoice fog in Enum.GetValues(typeof(FogChoice)))
            foreach (bool headlamp in new[] { false, true })
            {
                for (double z = 0; z < 2 * CourseMap.CycleLength; z += 90)
                {
                    float sight = Sees(z, headlamp);
                    WeatherNow now = WeatherRules.At(weather, fog, 7, z, z, sight);
                    Assert.LessOrEqual(now.Visibility, sight + 1e-3f, $"{weather}, {fog}, z {z}");
                    Assert.GreaterOrEqual(now.Visibility, WeatherRules.LeastVisibility - 1e-3f, $"{weather}, {fog}, z {z}");
                    Assert.That(now.Overcast, Is.InRange(0f, 1f));
                    Assert.That(now.Storm, Is.InRange(0f, 1f));
                    Assert.That(now.Snow, Is.InRange(0f, 1f));
                }
            }
        }

        [Test]
        public void InStormMode_TheFogRowOnlyEverMakesItThicker()
        {
            Assert.AreEqual(SkyModel.StormVisibility, WeatherRules.Thicken(FogChoice.Natural, SkyModel.StormVisibility));
            Assert.AreEqual(SkyModel.StormVisibility, WeatherRules.Thicken(FogChoice.Light, SkyModel.StormVisibility));
            Assert.AreEqual(SkyModel.StormVisibility, WeatherRules.Thicken(FogChoice.Thick, SkyModel.StormVisibility));
            Assert.AreEqual(WeatherRules.DenseFog, WeatherRules.Thicken(FogChoice.Dense, SkyModel.StormVisibility));
        }

        [Test]
        public void TheChoices_GoRound_AndASavedNumberThatIsNoneIsTheNaturalOne()
        {
            Assert.AreEqual(WeatherChoices.Weathers, Enum.GetValues(typeof(WeatherChoice)).Length);
            Assert.AreEqual(WeatherChoices.Fogs, Enum.GetValues(typeof(FogChoice)).Length);
            WeatherChoice weather = WeatherChoice.Natural;
            for (int i = 0; i < WeatherChoices.Weathers; i++)
            {
                Assert.AreEqual(i, (int)weather);
                Assert.AreEqual(weather, WeatherChoices.Next(WeatherChoices.Next(weather, 1), -1));
                weather = WeatherChoices.Next(weather, 1);
            }
            Assert.AreEqual(WeatherChoice.Natural, weather);
            Assert.AreEqual(FogChoice.Dense, WeatherChoices.Next(FogChoice.Natural, -1));
            Assert.AreEqual(FogChoice.Natural, WeatherChoices.Next(FogChoice.Dense, 1));
            foreach (int none in new[] { -1, 9, int.MaxValue, int.MinValue })
            {
                Assert.AreEqual(WeatherChoice.Natural, WeatherChoices.Weather(none));
                Assert.AreEqual(FogChoice.Natural, WeatherChoices.Fog(none));
            }
        }

        #endregion

        #region The mountain's own

        [Test]
        public void TheMountainsOwn_StartsClear_IsClearMostOfTheWay_AndHasSomeOfEach()
        {
            var metres = new double[5];
            int runsWithout = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                bool any = false;
                for (double m = 0; m < 20000; m += 25)
                {
                    WeatherChoice kind = WeatherRules.SpellAt(seed, m, out double share, out double strength);
                    if (m <= WeatherRules.ClearFrom) Assert.AreEqual(0.0, share, "the first kilometre");
                    if (kind == WeatherChoice.Snowstorm) Assert.Greater(m, WeatherRules.NoSnowstormBefore, "no snowstorm early on");
                    Assert.That(strength, Is.InRange(0.0, 1.0));
                    Assert.That(share, Is.InRange(0.0, 1.0));
                    metres[share > 0.1 ? (int)kind : (int)WeatherChoice.Clear] += 25;
                    if (m < 10000) any |= share > 0.5;
                }
                if (!any) runsWithout++;
            }
            double all = Seeds * 20000.0;
            TestContext.WriteLine($"clear {metres[1] / all:P0}, snowfall {metres[2] / all:P0}, fog {metres[3] / all:P0}, snowstorm {metres[4] / all:P1}; no weather in ten km: {runsWithout} of {Seeds} runs");
            Assert.AreEqual(0.0, metres[0]);
            Assert.That(metres[1] / all, Is.InRange(0.55, 0.8), "clear");
            Assert.That(metres[2] / all, Is.InRange(0.1, 0.25), "snowfall");
            Assert.That(metres[3] / all, Is.InRange(0.08, 0.2), "fog");
            Assert.That(metres[4] / all, Is.InRange(0.005, 0.04), "snowstorm");
            Assert.Less(runsWithout, Seeds / 10);
        }

        [Test]
        public void ByDay_ItNeverHidesTheSlope_AndByNightItTakesNothingFromTheHeadlamp()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            for (double z = 0; z < CourseMap.CycleLength; z += 60)
            {
                float sight = Sees(z, true);
                Assert.GreaterOrEqual(WeatherRules.Natural(seed, z, z, sight).Visibility, Math.Min(sight, WeatherRules.NaturalLeast) - 1e-3f, $"seed {seed}, z {z}");
            }
        }

        [Test]
        public void ItLeavesTheLightShow_AndTheRiver_TheirClearAir()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.IceRiver })
            for (int lap = 0; lap < 2; lap++)
            for (double z = CourseMap.SectionStart(section, lap); z < CourseMap.SectionEnd(section, lap); z += 40)
            {
                WeatherNow now = WeatherRules.Natural(seed, z, z, 170f);
                Assert.AreEqual(170f, now.Visibility, 1e-3f, $"seed {seed}, {section}, z {z}");
                Assert.AreEqual(0f, now.Overcast + now.Storm + now.Snow, 1e-4f);
            }

            // What the player asked for is there too
            double river = CourseMap.SectionStart(CourseSection.IceRiver, 0) + 500;
            Assert.AreEqual(WeatherRules.DenseFog, WeatherRules.At(WeatherChoice.Natural, FogChoice.Dense, 3, river, river, 170f).Visibility);
        }

        [Test]
        public void ItComesAndGoes_WithoutAJump()
        {
            // Half a metre is a frame at 100 km/h
            for (int seed = 1; seed <= 12; seed++)
            {
                WeatherNow last = WeatherRules.Natural(seed, 0, 0, 200f);
                for (double m = 0.5; m < 16000; m += 0.5)
                {
                    WeatherNow now = WeatherRules.Natural(seed, m, m, 200f);
                    Assert.Less(Math.Abs(now.Visibility - last.Visibility), 1.5f, $"seed {seed}, {m} m");
                    Assert.Less(Math.Abs(now.Overcast - last.Overcast), 0.012f, $"seed {seed}, {m} m");
                    Assert.Less(Math.Abs(now.Storm - last.Storm), 0.012f, $"seed {seed}, {m} m");
                    last = now;
                }
            }
        }

        [Test]
        public void ItIsTheSameForTheSameRun_AndAnotherForAnother()
        {
            int differ = 0;
            for (double m = 1500; m < 20000; m += 500)
            {
                WeatherNow a = WeatherRules.Natural(5, m, m, 150f), b = WeatherRules.Natural(5, m, m, 150f), other = WeatherRules.Natural(6, m, m, 150f);
                Assert.AreEqual(a, b);
                if (!a.Equals(other)) differ++;
            }
            Assert.Greater(differ, 5);
            foreach (double bad in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -50.0, 1e300 })
                Assert.DoesNotThrow(() => WeatherRules.Natural(5, bad, 0, 150f), bad.ToString());
        }

        [Test]
        public void TheSpells_FollowOneAnother()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            for (int i = 0; i < 40; i++)
            {
                double length = WeatherRules.SpellStart(seed, i + 1) - WeatherRules.SpellStart(seed, i);
                Assert.GreaterOrEqual(length, WeatherRules.SpellLength - 2 * WeatherRules.SpellJitter);
                Assert.Greater(length, 2 * WeatherRules.SpellBlend, "room to come and go");
            }
            Assert.GreaterOrEqual(WeatherRules.LongestSnowstorm, 2 * WeatherRules.SpellBlend);
        }

        #endregion

        #region How far is drawn

        [Test]
        public void ThickerFog_DrawsLess_AndClearWeatherAllThereIs()
        {
            const float full = 1000f, midday = SkyModel.MiddayVisibility;
            float last = full;
            foreach (FogChoice fog in Enum.GetValues(typeof(FogChoice)))
            {
                WeatherNow now = Asked(WeatherChoice.Clear, fog, midday);
                float far = WeatherRules.DrawnTo(now.Visibility, now.Overcast, full);
                TestContext.WriteLine($"{fog}: sees {now.Visibility} m, drawn to {far:0} m");
                if (fog == FogChoice.Natural) Assert.AreEqual(full, far);
                else Assert.Less(far, last - 40f, fog.ToString());
                last = far;
            }
            Assert.Less(last, 130f);

            // The darkest night under an open sky: the hills still stand against the stars
            Assert.AreEqual(full, WeatherRules.DrawnTo(SkyModel.NightVisibilityNoLamp, 0f, full));
            Assert.AreEqual(full, WeatherRules.DrawnTo(float.NaN, 1f, full));
        }

        [Test]
        public void WhatIsNotDrawn_CouldNotBeSeen()
        {
            for (float sight = 40f; sight <= 220f; sight += 5f)
            for (float overcast = 0f; overcast <= 1f; overcast += 0.05f)
            {
                float far = WeatherRules.DrawnTo(sight, overcast, 1000f);
                Assert.GreaterOrEqual(far, WeatherRules.LeastDrawn);
                Assert.LessOrEqual(SkyModel.FogTransmittance(SkyModel.FogDensity(sight), far), 0.0101f);
                // The sky's dome stands at nine tenths of it, before the farthest of the snow
                Assert.LessOrEqual(SkyModel.FogTransmittance(SkyModel.FogDensity(sight), 0.9f * far), 0.025f);
                // Riders and animals come out of the fog at 1.318 times the visibility: never past the end of the picture
                Assert.Greater(far, 1.4f * sight);
            }
        }

        [Test]
        public void TheEndOfThePicture_StaysBehindTheShadows_AndTheLightShowsFarTree()
        {
            Assert.Greater(WeatherRules.LeastDrawn, 100f, "the furthest shadows of the best graphics");
            Assert.AreEqual(165f, WeatherRules.DrawnTo(45f, 1f, 1000f, LightShowGlow.FarDrawn * 1.1f), 0.1f);
        }

        #endregion
    }
}
