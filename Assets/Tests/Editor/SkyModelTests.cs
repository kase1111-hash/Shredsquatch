using System;
using NUnit.Framework;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// SkyModel is pure math over distance, so the day/night curves run without a scene. The
    /// day repeats with every lap of the course (DayCycle), so the sweeps run over three days, and the light on
    /// the snow is checked on the bunny slope's grade and on the main slope's.
    /// </summary>
    [TestFixture]
    public class SkyModelTests
    {
        private const float Step = 0.01f;   // km
        private const float MaxKm = 3f * DayCycle.DayKm;

        // The bunny slope, where every run starts, and the main slope, where most of it is ridden
        private static readonly float[] Grades = { SkyModel.StartGrade, SkyModel.MainGrade };

        // Full daylight: from the start line to where the dusk sun is getting low (the last
        // of the dusk, past this, is meant to be going dim and flat)
        private const float DaylightKm = 7.5f;

        [Test]
        public void Visibility_MatchesEachPhase()
        {
            Assert.AreEqual(SkyModel.DawnVisibility, SkyModel.VisibilityAt(0f, true), 0.01f);
            Assert.AreEqual(SkyModel.DawnVisibility, SkyModel.VisibilityAt(1.5f, true), 0.01f);
            Assert.AreEqual(SkyModel.MiddayVisibility, SkyModel.VisibilityAt(4.5f, true), 0.01f);
            Assert.AreEqual(SkyModel.DuskVisibility, SkyModel.VisibilityAt(8f, true), 0.01f);
            Assert.AreEqual(SkyModel.NightVisibility, SkyModel.VisibilityAt(11f, true), 0.01f);
            Assert.AreEqual(SkyModel.NightVisibilityNoLamp, SkyModel.VisibilityAt(11f, false), 0.01f);

            // ...and every day after the first, the same again
            Assert.AreEqual(SkyModel.DawnVisibility, SkyModel.VisibilityAt(DayCycle.DayKm + 1.5f, true), 0.01f);
            Assert.AreEqual(SkyModel.MiddayVisibility, SkyModel.VisibilityAt(DayCycle.DayKm + 4.5f, true), 0.01f);
            Assert.AreEqual(SkyModel.DuskVisibility, SkyModel.VisibilityAt(DayCycle.DayKm + 8f, true), 0.01f);
            Assert.AreEqual(SkyModel.NightVisibility, SkyModel.VisibilityAt(DayCycle.DayKm + 11f, true), 0.01f);
            Assert.AreEqual(SkyModel.NightVisibilityNoLamp, SkyModel.VisibilityAt(DayCycle.DayKm + 11f, false), 0.01f);
            Assert.AreEqual(SkyModel.DawnVisibility, SkyModel.VisibilityAt(2f * DayCycle.DayKm + 1.5f, false), 0.01f);
        }

        [Test]
        public void Headlamp_OnlyMattersAtNight()
        {
            for (float km = 0f; km <= MaxKm; km += 0.25f)
            {
                // The headlamp is lit from half a kilometre before nightfall to half a kilometre
                // after the next dawn
                float day = DayCycle.DayKmAt(km);
                if (km >= SkyModel.NightStartKm - SkyModel.BlendKm && (day >= SkyModel.NightStartKm - SkyModel.BlendKm || day <= SkyModel.BlendKm)) continue;
                Assert.AreEqual(SkyModel.VisibilityAt(km, true), SkyModel.VisibilityAt(km, false), 0.001f, $"at {km} km");
            }

            Assert.Greater(SkyModel.VisibilityAt(11f, true), SkyModel.VisibilityAt(11f, false));
            Assert.Greater(SkyModel.VisibilityAt(DayCycle.DayKm + 11f, true), SkyModel.VisibilityAt(DayCycle.DayKm + 11f, false));
        }

        [Test]
        public void Sky_ChangesSmoothlyAllTheWayDown()
        {
            SkyState previous = SkyModel.Evaluate(0f, true);
            for (float km = Step; km <= MaxKm; km += Step)
            {
                SkyState state = SkyModel.Evaluate(km, true);
                string at = $"at {km:F2} km";

                // Nothing the eye would catch as a pop: 10 m of riding moves each value a little
                Assert.Less(Math.Abs(state.LightIntensity - previous.LightIntensity), 0.02f, "light intensity " + at);
                Assert.Less(Math.Abs(state.Visibility - previous.Visibility), 3f, "visibility " + at);
                Assert.Less(Math.Abs(state.Night - previous.Night), 0.04f, "night " + at);
                AssertColorNear(previous.Ambient, state.Ambient, 0.02f, "ambient " + at);
                AssertColorNear(previous.Horizon, state.Horizon, 0.02f, "horizon " + at);
                AssertColorNear(previous.LightColor, state.LightColor, 0.02f, "light colour " + at);

                // The light may only swing round while it is too dim to see it move (the sun
                // handing over to the moon, and the moon to the sun), and never jumps even then
                float swing = Math.Abs(state.LightElevation - previous.LightElevation) + Math.Abs(state.LightAzimuth - previous.LightAzimuth);
                if (swing > 1.5f)
                {
                    Assert.Less(state.LightIntensity, 0.05f, "light direction jumps while lit " + at);
                }
                Assert.Less(swing, 10f, "light direction jumps " + at);

                previous = state;
            }
        }

        [Test]
        public void Sky_StaysInRange()
        {
            for (float km = 0f; km <= MaxKm; km += Step)
            {
                SkyState state = SkyModel.Evaluate(km, km % 2f < 1f);
                string at = $"at {km:F2} km";

                Assert.GreaterOrEqual(state.LightElevation, 1f, "the light never comes from below the slope " + at);
                Assert.LessOrEqual(state.LightElevation, 90f, at);
                Assert.GreaterOrEqual(state.LightIntensity, 0f, at);
                Assert.LessOrEqual(state.LightIntensity, 2.5f, at);
                Assert.GreaterOrEqual(state.Visibility, SkyModel.NightVisibilityNoLamp - 0.01f, at);
                Assert.LessOrEqual(state.Visibility, SkyModel.MiddayVisibility + 0.01f, at);
                Assert.GreaterOrEqual(state.Night, 0f, at);
                Assert.LessOrEqual(state.Night, 1f, at);
                AssertColorInRange(state.LightColor, "light colour " + at);
                AssertColorInRange(state.Ambient, "ambient " + at);
                AssertColorInRange(state.Horizon, "horizon " + at);
            }
        }

        [Test]
        public void TheAmbientFromTheSideAndFromBelow_ChangesSmoothlyAndStaysInRange()
        {
            // The trilight ambient's other two colours (upright faces, undersides) are held to
            // what the sky light is held to: 10 m of riding moves them a little, never past 0-1
            SkyState previous = SkyModel.Evaluate(0f, true);
            AssertColorInRange(previous.Equator, "equator at 0 km");
            AssertColorInRange(previous.Ground, "ground at 0 km");

            for (int i = 1; i <= (int)Math.Round(MaxKm * 100f); i++)
            {
                float km = i / 100f;
                SkyState state = SkyModel.Evaluate(km, true);
                string at = $"at {km:F2} km";

                AssertColorNear(previous.Equator, state.Equator, 0.02f, "equator " + at);
                AssertColorNear(previous.Ground, state.Ground, 0.02f, "ground " + at);
                AssertColorInRange(state.Equator, "equator " + at);
                AssertColorInRange(state.Ground, "ground " + at);

                previous = state;
            }
        }

        [Test]
        public void SlopeFacing_IsTheLightingFactorForTheSlope()
        {
            foreach (float grade in Grades)
            {
                // Straight down onto level ground would be 1; the slope tilts away by its grade
                Assert.AreEqual(1.0 / Math.Sqrt(1.0 + grade * grade), SkyModel.SlopeFacing(90f, 0f, grade), 0.0001, $"grade {grade}");

                // A sun up the hill (its light travelling downhill) at the slope's own angle skims it
                float slopeAngle = (float)(Math.Atan(grade) * 180.0 / Math.PI);
                Assert.AreEqual(0f, SkyModel.SlopeFacing(slopeAngle, 0f, grade), 0.0001f, $"grade {grade}");
                Assert.AreEqual(0f, SkyModel.SlopeFacing(2f, 0f, grade), $"grade {grade}: lower than that it is behind the hill");

                // The same low sun ahead of the rider lights the slope, and from the side it is in between
                Assert.Greater(SkyModel.SlopeFacing(slopeAngle, 180f, grade), SkyModel.SlopeFacing(slopeAngle, 90f, grade));
                Assert.Greater(SkyModel.SlopeFacing(slopeAngle, 90f, grade), 0.1f);
            }

            // The course's grades: the bunny slope the backdrop is built for, and the main slope
            // the keys are tuned against (a change to either is a retune of the light)
            Assert.AreEqual(0.15f, SkyModel.StartGrade, 1e-6f);
            Assert.AreEqual(0.23f, SkyModel.MainGrade, 1e-6f);

            // Without a grade it is the main slope's
            Assert.AreEqual(SkyModel.SlopeFacing(31f, 122.5f, SkyModel.MainGrade), SkyModel.SlopeFacing(31f, 122.5f), 0f);
            SkyState noon = SkyModel.Evaluate(4.5f, true);
            Assert.AreEqual(SkyModel.SlopeLight(noon, 1, SkyModel.MainGrade), SkyModel.SlopeLight(noon, 1), 0f);
        }

        [Test]
        public void Daylight_ReachesTheSlope()
        {
            // From the start line to sunset the sun has to light the snow the rider is on. (The
            // first dawn key once pointed exactly along the slope: no direct light for a kilometre.)
            // Every later day too, from half a kilometre after its dawn, once the sun is well up
            foreach (float grade in Grades)
            {
                for (int i = 0; i <= (int)Math.Round(MaxKm * 100f); i++)
                {
                    float km = i / 100f;
                    float day = DayCycle.DayKmAt(km);
                    bool firstDay = km < DayCycle.DayKm;
                    if (day > 9.4f || (!firstDay && day < 0.5f)) continue;

                    SkyState state = SkyModel.Evaluate(km, true);
                    float facing = SkyModel.SlopeFacing(state.LightElevation, state.LightAzimuth, grade);
                    Assert.GreaterOrEqual(facing, 0.15f, $"at {km:F2} km, grade {grade}");

                    // ...and strongly enough that the shaded side of a bump reads as shade, until the
                    // last of the dusk, when the light is meant to be going. In linear light, the
                    // sunlit slope is at least a quarter brighter than its shade.
                    if (day > 8f) continue;
                    float lit = SkyModel.SlopeLight(state, 1, grade);
                    float shade = SkyModel.ToLinear(state.Ambient.G);
                    Assert.GreaterOrEqual(lit, 1.25f * shade, $"relief at {km:F2} km, grade {grade}");
                }
            }
        }

        // The course's steepest snow: the couloir's drop-in (CourseMap.Grade), where a dusk couloir comes round every few days
        private static float SteepestCourseGrade()
        {
            double steepest = 0;
            for (double z = 0; z < Shredsquatch.Terrain.CourseMap.HighCountryZ + 2 * Shredsquatch.Terrain.CourseMap.CycleLength; z += 1)
            {
                steepest = Math.Max(steepest, Shredsquatch.Terrain.CourseMap.Grade(z));
            }
            return (float)steepest;
        }

        [Test]
        public void SunlitSnow_StaysInsideWhite_OnTheCoursesSteepestSnow()
        {
            float grade = SteepestCourseGrade();
            Assert.Greater(grade, 0.45f, "the couloir's drop-in");
            for (float km = 0f; km <= MaxKm; km += Step)
            {
                SkyState state = SkyModel.Evaluate(km, true);
                for (int channel = 0; channel < 3; channel++)
                {
                    string at = $"channel {channel} at {km:F2} km, grade ";
                    Assert.LessOrEqual(SkyModel.SlopeLight(state, channel, 0.362f), 1.1f, at + "0.362");

                    // At the very steepest, a low sun ahead fills the snow's red a little more for
                    // part of the dusk: green and blue, which carry its shape then, stay well inside
                    Assert.LessOrEqual(SkyModel.SlopeLight(state, channel, grade), channel == 0 ? 1.15f : 1.1f, at + grade);
                    if (SkyModel.SlopeLight(state, 0, grade) > 1.1f) Assert.Less(SkyModel.SlopeLight(state, 1, grade), 0.9f, at + grade);
                }
            }
        }

        [Test]
        public void SunlitSnow_StaysInsideWhite()
        {
            // Ambient plus direct light on near-white snow, in linear light: past about 1.1 it
            // clips to flat white (there is no tonemapper on the web tier) and the slope loses
            // all its shape
            foreach (float grade in Grades)
            {
                for (float km = 0f; km <= MaxKm; km += Step)
                {
                    SkyState state = SkyModel.Evaluate(km, true);
                    string at = $"at {km:F2} km, grade {grade}";

                    Assert.LessOrEqual(SkyModel.SlopeLight(state, 0, grade), 1.1f, "red " + at);
                    Assert.LessOrEqual(SkyModel.SlopeLight(state, 1, grade), 1.1f, "green " + at);
                    Assert.LessOrEqual(SkyModel.SlopeLight(state, 2, grade), 1.1f, "blue " + at);
                }
            }
        }

        [Test]
        public void MiddaySnow_IsWhiteAndItsShadeIsBlue()
        {
            foreach (float grade in Grades)
            {
                foreach (float km in new[] { 4.5f, 4.5f + DayCycle.DayKm })
                {
                    SkyState midday = SkyModel.Evaluate(km, true);
                    string at = $"at {km} km, grade {grade}";

                    // Sunlit snow uses nearly the whole range, evenly: white, not grey and not tinted
                    for (int channel = 0; channel < 3; channel++)
                    {
                        Assert.Greater(SkyModel.SlopeLight(midday, channel, grade), 0.92f, "channel " + channel + " " + at);
                    }
                    Assert.Less(Math.Abs(SkyModel.SlopeLight(midday, 0, grade) - SkyModel.SlopeLight(midday, 2, grade)), 0.08f, at);

                    // The shade is clearly darker, and bluer than it is red
                    Assert.Less(SkyModel.ToLinear(midday.Ambient.G), 0.55f * SkyModel.SlopeLight(midday, 1, grade), at);
                    Assert.Greater(midday.Ambient.B, midday.Ambient.R + 0.08f, at);
                }
            }
        }

        [Test]
        public void Daylight_HasRelief()
        {
            // All day a bump turned to the sun stands clear of one turned away: the sunlit slope
            // gets at least two and a half times the light of its shade (green, in linear
            // light). At about twice, where the keys once were, the whole slope reads as one
            // pastel and the sunlit and the shaded snow barely part. Every later day the same,
            // from its morning key on (before that the sun is only just up)
            foreach (float grade in Grades)
            {
                for (int i = 0; i <= (int)Math.Round(MaxKm * 100f); i++)
                {
                    float km = i / 100f;
                    float day = DayCycle.DayKmAt(km);
                    if (day > DaylightKm || (km >= DayCycle.DayKm && day < 1f)) continue;

                    SkyState state = SkyModel.Evaluate(km, true);
                    float lit = SkyModel.SlopeLight(state, 1, grade);
                    float shade = SkyModel.ToLinear(state.Ambient.G);
                    Assert.GreaterOrEqual(lit, 2.5f * shade, $"at {km:F2} km, grade {grade}");
                }
            }
        }

        [Test]
        public void Shade_IsSkyBlueAllDay()
        {
            // The shade takes the sky's blue, set against the warm sun. A lavender shade under an
            // orange sun adds up to one pink over the whole frame at dawn and dusk.
            // Every later day from its dawn, the sun coming up included
            for (int i = 0; i <= (int)Math.Round(MaxKm * 100f); i++)
            {
                float km = i / 100f;
                if (DayCycle.DayKmAt(km) > DaylightKm) continue;

                SkyColor shade = SkyModel.Evaluate(km, true).Ambient;
                Assert.GreaterOrEqual(shade.B, shade.R + 0.2f, $"at {km:F2} km");
            }
        }

        [Test]
        public void TheHaze_NeverGoesGrey()
        {
            // The fog lays the horizon's colour over everything past a hundred metres or so, so a
            // grey horizon greys out the whole frame. Blended straight from blue to orange it
            // would pass through grey; from the start line to late dusk it keeps a colour, and
            // through the night and the sunrise as well. At 0.08 the frame still looked washed.
            for (int i = 0; i <= (int)Math.Round(MaxKm * 100f); i++)
            {
                float km = i / 100f;
                SkyColor haze = SkyModel.Evaluate(km, true).Horizon;
                float max = Math.Max(haze.R, Math.Max(haze.G, haze.B));
                float min = Math.Min(haze.R, Math.Min(haze.G, haze.B));
                Assert.Greater(max, 0f, $"at {km:F2} km");
                Assert.GreaterOrEqual((max - min) / max, 0.15f, $"at {km:F2} km");
            }
        }

        [Test]
        public void TheDay_RepeatsFromTheFirstNightfall()
        {
            // Every day the same sky: the day, the night and the sunrise between, for ever
            for (int i = 0; i <= (int)(100f * DayCycle.DayKm); i++)
            {
                float km = SkyModel.RepeatFromKm + i / 100f;
                SkyState a = SkyModel.Evaluate(km, true);
                foreach (float later in new[] { km + DayCycle.DayKm, km + 10f * DayCycle.DayKm })
                {
                    SkyState b = SkyModel.Evaluate(later, true);
                    string at = $"at {km:F2} and {later:F2} km";
                    Assert.AreEqual(a.LightIntensity, b.LightIntensity, 1e-3f, at);
                    Assert.AreEqual(a.LightElevation, b.LightElevation, 0.05f, at);
                    Assert.AreEqual(a.LightAzimuth, b.LightAzimuth, 0.05f, at);
                    Assert.AreEqual(a.Visibility, b.Visibility, 0.05f, at);
                    Assert.AreEqual(a.Night, b.Night, 1e-3f, at);
                    AssertColorNear(a.Horizon, b.Horizon, 1e-3f, at);
                    AssertColorNear(a.Zenith, b.Zenith, 1e-3f, at);
                }
            }

            // The first day alone starts with the start line's dawn; the others start with a
            // sunrise and are the first day again from its morning key on
            for (float km = 1f; km <= SkyModel.RepeatFromKm; km += 0.25f)
            {
                Assert.AreEqual(SkyModel.Evaluate(km, true).LightIntensity, SkyModel.Evaluate(km + DayCycle.DayKm, true).LightIntensity, 1e-4f, $"at {km} km");
            }
            Assert.Greater(SkyModel.Evaluate(0f, true).LightIntensity, 2f, "the first dawn is the start line's, sun well up");
            Assert.Less(SkyModel.Evaluate(DayCycle.DayKm, true).LightIntensity, 1f, "a later dawn has the sun just coming up");
        }

        [Test]
        public void TheMoonGoesDown_AndTheSunComesUpAhead()
        {
            // The moon at its height
            SkyState moon = SkyModel.Evaluate(11f, true);
            Assert.That(moon.LightElevation, Is.InRange(19f, 22.5f), "low enough to be in the picture while riding");
            Assert.That(moon.LightAzimuth, Is.InRange(158f, 165f), "...and near enough to straight ahead for a tall phone's");
            Assert.AreEqual(1f, moon.Moon);
            Assert.Greater(moon.LightColor.B, moon.LightColor.R, "moonlight is cold");

            // Between the moonset and first light there is no light to speak of
            for (float km = DayCycle.DayKm - 0.6f; km <= DayCycle.DayKm - 0.45f; km += 0.01f)
            {
                Assert.Less(SkyModel.Evaluate(km, true).LightIntensity, 0.05f, $"at {km:F2} km");
            }

            // The sun comes up low, warm and ahead of the rider, where they are looking...
            SkyState sunrise = SkyModel.Evaluate(DayCycle.DayKm + 0.2f, true);
            Assert.Less(sunrise.LightElevation, 10f);
            Assert.Greater(sunrise.LightIntensity, 0.6f);
            Assert.Greater(sunrise.LightColor.R, sunrise.LightColor.B + 0.5f, "a rising sun is red");
            Assert.Greater(sunrise.LightAzimuth, 90f, "its light comes back up the hill toward the rider");

            // ...and the night is over half a kilometre after the dawn
            Assert.AreEqual(0.5f, SkyModel.Evaluate(DayCycle.DayKm, true).Night, 1e-3f);
            Assert.AreEqual(0f, SkyModel.Evaluate(DayCycle.DayKm + SkyModel.BlendKm, true).Night, 1e-4f);
            Assert.AreEqual(1f, SkyModel.Evaluate(DayCycle.DayKm - SkyModel.BlendKm, true).Night, 1e-4f);
        }

        [Test]
        public void TheMoonlitSlope_IsAsBrightAsUnderAHighMoon()
        {
            // The moon used to stand 40 degrees up, out of the picture, at a strength of 0.42. Low as it is now, it is
            // the stronger, so that no slope of the night's sections is darker than it was
            var high = SkyModel.Evaluate(11f, true);
            high.LightElevation = 40f;
            high.LightAzimuth = 150f;
            high.LightIntensity = 0.42f;
            foreach (float grade in new[] { SkyModel.StartGrade, 0.20f, SkyModel.MainGrade })
            {
                for (float km = SkyModel.NightStartKm + 0.62f; km <= DayCycle.DayKm - 0.99f; km += 0.05f)
                {
                    SkyState low = SkyModel.Evaluate(km, true);
                    for (int channel = 0; channel < 3; channel++)
                    {
                        float was = SkyModel.SlopeLight(high, channel, grade), now = SkyModel.SlopeLight(low, channel, grade);
                        Assert.GreaterOrEqual(now, was * 0.999f, $"grade {grade}, channel {channel} at {km:F2} km");
                        Assert.Less(now, was * 1.25f, $"grade {grade}, channel {channel} at {km:F2} km: a night still");
                    }
                }
            }

            // Nor is it darker while the moon comes up and goes down, when it hangs low over the hills: the light there was on
            // the main slope with the high one (green), every 100 m from the nightfall and to the first light
            float[] rising = { 0.0516f, 0.0542f, 0.0616f, 0.0852f, 0.1306f, 0.1829f, 0.2023f };
            for (int i = 0; i < rising.Length; i++)
            {
                float km = SkyModel.NightStartKm + i * 0.1f, now = SkyModel.SlopeLight(SkyModel.Evaluate(km, true), 1);
                Assert.That(now, Is.InRange(rising[i] * 0.99f, rising[i] * 1.8f), $"at {km:F1} km");
            }
            float[] setting = { 0.2023f, 0.1848f, 0.1188f, 0.0619f, 0.0390f, 0.0382f };
            for (int i = 0; i < setting.Length; i++)
            {
                float km = 14.7f + i * 0.1f, now = SkyModel.SlopeLight(SkyModel.Evaluate(km, true), 1);
                Assert.That(now, Is.InRange(setting[i] * 0.99f, setting[i] * 1.8f), $"at {km:F1} km");
            }
        }

        [Test]
        public void TheMoon_RisesDriftsOverAndSets()
        {
            // From out of sight behind the hills, up, slowly on from left to right, and down behind them again
            float up = SkyModel.Evaluate(SkyModel.NightStartKm + 0.10f, true).DiscElevation;
            float down = SkyModel.Evaluate(DayCycle.DayKm - 0.60f, true).DiscElevation;
            Assert.Less(up, -14f);
            Assert.Less(down, -14f);

            float highest = 0f, km0 = SkyModel.NightStartKm + 0.9f, km1 = DayCycle.DayKm - 1.2f;
            float azimuth = 0f;
            for (float km = km0; km <= km1; km += 0.1f)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                highest = Math.Max(highest, sky.DiscElevation);
                Assert.That(sky.DiscElevation, Is.InRange(19f, 22.5f), $"at {km:F1} km");
                Assert.Greater(sky.LightAzimuth, azimuth, $"at {km:F1} km it drifts on");
                azimuth = sky.LightAzimuth;
            }
            Assert.Greater(highest, SkyModel.MoonHeight + 1f, "it climbs a little and comes down again");
        }

        [Test]
        public void EveryNight_HasAMoonOfItsOwnNumber()
        {
            Assert.AreEqual(1, SkyModel.Evaluate(11f, true).MoonNight);
            Assert.AreEqual(2, SkyModel.Evaluate(DayCycle.DayKm + 11f, true).MoonNight);
            Assert.AreEqual(7, SkyModel.Evaluate(6f * DayCycle.DayKm + 11f, true).MoonNight);

            // The number changes when the day does, and there is no moon to be seen then
            Assert.AreEqual(0f, SkyModel.Evaluate(DayCycle.DayKm - 0.01f, true).Moon);
            Assert.AreEqual(0f, SkyModel.Evaluate(DayCycle.DayKm + 0.01f, true).Moon);
        }

        [Test]
        public void ToLinear_IsTheDisplayCurve()
        {
            Assert.AreEqual(0f, SkyModel.ToLinear(0f));
            Assert.AreEqual(1f, SkyModel.ToLinear(1f), 0.0001f);
            Assert.AreEqual(0.2140f, SkyModel.ToLinear(0.5f), 0.0005f);
            Assert.AreEqual(0.0030f, SkyModel.ToLinear(0.0392f), 0.0002f);
            Assert.AreEqual(0f, SkyModel.ToLinear(-1f));
        }

        [Test]
        public void Night_IsDarkAndDayIsNot()
        {
            foreach (float km in new[] { 11f, 11f + DayCycle.DayKm })
            {
                SkyState midday = SkyModel.Evaluate(km - 6.5f, true);
                SkyState night = SkyModel.Evaluate(km, true);

                Assert.AreEqual(0f, midday.Night, 0.0001f);
                Assert.AreEqual(1f, night.Night, 0.0001f);
                Assert.Greater(SkyModel.SlopeLight(midday, 1), 3f * SkyModel.SlopeLight(night, 1), "the slope gets several times the light by day");
                Assert.Greater(Brightness(midday.Ambient), 2f * Brightness(night.Ambient));
                Assert.Greater(Brightness(midday.Horizon), 4f * Brightness(night.Horizon));
            }
        }

        [Test]
        public void Evaluate_ToleratesBadDistances()
        {
            SkyState atStart = SkyModel.Evaluate(0f, true);
            SkyState negative = SkyModel.Evaluate(-5f, true);
            SkyState nan = SkyModel.Evaluate(float.NaN, true);
            SkyState infinite = SkyModel.Evaluate(float.PositiveInfinity, true);
            SkyState far = SkyModel.Evaluate(100f * DayCycle.DayKm + 8f, true);

            Assert.AreEqual(atStart.Visibility, negative.Visibility);
            Assert.AreEqual(atStart.LightIntensity, nan.LightIntensity);
            Assert.AreEqual(atStart.LightIntensity, infinite.LightIntensity);

            // Far down the mountain, 8 km into a day: dusk, as at 8 km (a float is good to a tenth of a metre there)
            SkyState eight = SkyModel.Evaluate(8f, true);
            Assert.AreEqual(eight.LightIntensity, far.LightIntensity, 1e-3f);
            Assert.AreEqual(SkyModel.DuskVisibility, far.Visibility, 0.01f);
            Assert.AreEqual(0f, far.Night, 0.0001f);
        }

        [Test]
        public void FogDensity_HidesHalfAtTheVisibilityDistance()
        {
            foreach (float visibility in new[] { 40f, 50f, 80f, 120f, 150f, 200f })
            {
                float density = SkyModel.FogDensity(visibility);
                Assert.AreEqual(0.5f, SkyModel.FogTransmittance(density, visibility), 0.005f, $"visibility {visibility}");

                // Nearly gone at twice the distance, barely touched up close
                Assert.Less(SkyModel.FogTransmittance(density, 2f * visibility), 0.08f, $"visibility {visibility}");
                Assert.Greater(SkyModel.FogTransmittance(density, 0.25f * visibility), 0.94f, $"visibility {visibility}");
            }

            // Thicker fog for a shorter view, and no division by zero
            Assert.Greater(SkyModel.FogDensity(40f), SkyModel.FogDensity(200f));
            Assert.IsFalse(float.IsInfinity(SkyModel.FogDensity(0f)));
        }

        [Test]
        public void Storm_SeesLessThanAnyClearDay()
        {
            Assert.Less(SkyModel.StormVisibility, SkyModel.DuskVisibility);
            Assert.Less(SkyModel.StormVisibility, SkyModel.NightVisibility);
        }

        private static float Brightness(SkyColor c)
        {
            return (c.R + c.G + c.B) / 3f;
        }

        private static void AssertColorNear(SkyColor a, SkyColor b, float tolerance, string message)
        {
            Assert.Less(Math.Abs(a.R - b.R), tolerance, message);
            Assert.Less(Math.Abs(a.G - b.G), tolerance, message);
            Assert.Less(Math.Abs(a.B - b.B), tolerance, message);
        }

        private static void AssertColorInRange(SkyColor c, string message)
        {
            Assert.IsTrue(c.R >= 0f && c.R <= 1f && c.G >= 0f && c.G <= 1f && c.B >= 0f && c.B <= 1f, message);
        }
    }
}
