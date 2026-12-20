using System;
using NUnit.Framework;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// SkyModel is pure math over distance, so the day/night curves run without a scene.
    /// </summary>
    [TestFixture]
    public class SkyModelTests
    {
        private const float Step = 0.01f;   // km
        private const float MaxKm = 14f;

        // Full daylight: from the start line to where the dusk sun is getting low (the last
        // of the dusk, past this, is meant to be going dim and flat)
        private const float DaylightKm = 7.5f;

        // The late-dusk key: past it the sun sets and the haze darkens into the night's
        private const float LateDuskKm = 9.2f;

        [Test]
        public void Visibility_MatchesEachPhase()
        {
            Assert.AreEqual(SkyModel.DawnVisibility, SkyModel.VisibilityAt(0f, true), 0.01f);
            Assert.AreEqual(SkyModel.DawnVisibility, SkyModel.VisibilityAt(1.5f, true), 0.01f);
            Assert.AreEqual(SkyModel.MiddayVisibility, SkyModel.VisibilityAt(4.5f, true), 0.01f);
            Assert.AreEqual(SkyModel.DuskVisibility, SkyModel.VisibilityAt(8f, true), 0.01f);
            Assert.AreEqual(SkyModel.NightVisibility, SkyModel.VisibilityAt(12f, true), 0.01f);
            Assert.AreEqual(SkyModel.NightVisibilityNoLamp, SkyModel.VisibilityAt(12f, false), 0.01f);
        }

        [Test]
        public void Headlamp_OnlyMattersAtNight()
        {
            for (float km = 0f; km <= SkyModel.NightStartKm - SkyModel.BlendKm; km += 0.25f)
            {
                Assert.AreEqual(SkyModel.VisibilityAt(km, true), SkyModel.VisibilityAt(km, false), 0.001f, $"at {km} km");
            }

            Assert.Greater(SkyModel.VisibilityAt(11f, true), SkyModel.VisibilityAt(11f, false));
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

                // The light may only swing while it is too dim to see it move (sun handing over to the moon)
                float swing = Math.Abs(state.LightElevation - previous.LightElevation) + Math.Abs(state.LightAzimuth - previous.LightAzimuth);
                if (swing > 1.5f)
                {
                    Assert.Less(state.LightIntensity, 0.05f, "light direction jumps while lit " + at);
                }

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
        public void SlopeFacing_IsTheLightingFactorForTheMeanSlope()
        {
            // Straight down onto level ground would be 1; the slope tilts away by its grade
            Assert.AreEqual(1.0 / Math.Sqrt(1.0 + SkyModel.SlopeGrade * SkyModel.SlopeGrade), SkyModel.SlopeFacing(90f, 0f), 0.0001);

            // A sun up the hill (its light travelling downhill) at the slope's own angle skims it
            float slopeAngle = (float)(Math.Atan(SkyModel.SlopeGrade) * 180.0 / Math.PI);
            Assert.AreEqual(0f, SkyModel.SlopeFacing(slopeAngle, 0f), 0.0001f);
            Assert.AreEqual(0f, SkyModel.SlopeFacing(2f, 0f), "lower than that it is behind the hill");

            // The same low sun ahead of the rider lights the slope, and from the side it is in between
            Assert.Greater(SkyModel.SlopeFacing(slopeAngle, 180f), SkyModel.SlopeFacing(slopeAngle, 90f));
            Assert.Greater(SkyModel.SlopeFacing(slopeAngle, 90f), 0.1f);
        }

        [Test]
        public void Daylight_ReachesTheSlope()
        {
            // From the start line to sunset the sun has to light the snow the rider is on. (The
            // first dawn key once pointed exactly along the slope: no direct light for a kilometre.)
            for (float km = 0f; km <= 9.4f; km += Step)
            {
                SkyState state = SkyModel.Evaluate(km, true);
                float facing = SkyModel.SlopeFacing(state.LightElevation, state.LightAzimuth);
                Assert.GreaterOrEqual(facing, 0.15f, $"at {km:F2} km");

                // ...and strongly enough that the shaded side of a bump reads as shade, until the
                // last of the dusk, when the light is meant to be going. In linear light, the
                // sunlit slope is at least a quarter brighter than its shade.
                if (km > 8f) continue;
                float lit = SkyModel.SlopeLight(state, 1);
                float shade = SkyModel.ToLinear(state.Ambient.G);
                Assert.GreaterOrEqual(lit, 1.25f * shade, $"relief at {km:F2} km");
            }
        }

        [Test]
        public void SunlitSnow_StaysInsideWhite()
        {
            // Ambient plus direct light on near-white snow, in linear light: past about 1.1 it
            // clips to flat white (there is no tonemapper on the web tier) and the slope loses
            // all its shape
            for (float km = 0f; km <= MaxKm; km += Step)
            {
                SkyState state = SkyModel.Evaluate(km, true);
                string at = $"at {km:F2} km";

                Assert.LessOrEqual(SkyModel.SlopeLight(state, 0), 1.1f, "red " + at);
                Assert.LessOrEqual(SkyModel.SlopeLight(state, 1), 1.1f, "green " + at);
                Assert.LessOrEqual(SkyModel.SlopeLight(state, 2), 1.1f, "blue " + at);
            }
        }

        [Test]
        public void MiddaySnow_IsWhiteAndItsShadeIsBlue()
        {
            SkyState midday = SkyModel.Evaluate(4.5f, true);

            // Sunlit snow uses nearly the whole range, evenly: white, not grey and not tinted
            for (int channel = 0; channel < 3; channel++)
            {
                Assert.Greater(SkyModel.SlopeLight(midday, channel), 0.92f, "channel " + channel);
            }
            Assert.Less(Math.Abs(SkyModel.SlopeLight(midday, 0) - SkyModel.SlopeLight(midday, 2)), 0.08f);

            // The shade is clearly darker, and bluer than it is red
            Assert.Less(SkyModel.ToLinear(midday.Ambient.G), 0.55f * SkyModel.SlopeLight(midday, 1));
            Assert.Greater(midday.Ambient.B, midday.Ambient.R + 0.08f);
        }

        [Test]
        public void Daylight_HasRelief()
        {
            // All day a bump turned to the sun stands clear of one turned away: the sunlit slope
            // gets at least two and a half times the light of its shade (green, in linear
            // light). At about twice, where the keys once were, the whole slope reads as one
            // pastel and the sunlit and the shaded snow barely part.
            for (int i = 0; i <= (int)Math.Round(DaylightKm * 100f); i++)
            {
                float km = i / 100f;
                SkyState state = SkyModel.Evaluate(km, true);
                float lit = SkyModel.SlopeLight(state, 1);
                float shade = SkyModel.ToLinear(state.Ambient.G);
                Assert.GreaterOrEqual(lit, 2.5f * shade, $"at {km:F2} km");
            }
        }

        [Test]
        public void Shade_IsSkyBlueAllDay()
        {
            // The shade takes the sky's blue, set against the warm sun. A lavender shade under an
            // orange sun adds up to one pink over the whole frame at dawn and dusk.
            for (int i = 0; i <= (int)Math.Round(DaylightKm * 100f); i++)
            {
                float km = i / 100f;
                SkyColor shade = SkyModel.Evaluate(km, true).Ambient;
                Assert.GreaterOrEqual(shade.B, shade.R + 0.2f, $"at {km:F2} km");
            }
        }

        [Test]
        public void TheHaze_NeverGoesGrey()
        {
            // The fog lays the horizon's colour over everything past a hundred metres or so, so a
            // grey horizon greys out the whole frame. Blended straight from blue to orange it
            // would pass through grey; from the start line to late dusk it keeps a colour.
            for (int i = 0; i <= (int)Math.Round(LateDuskKm * 100f); i++)
            {
                float km = i / 100f;
                SkyColor haze = SkyModel.Evaluate(km, true).Horizon;
                float max = Math.Max(haze.R, Math.Max(haze.G, haze.B));
                float min = Math.Min(haze.R, Math.Min(haze.G, haze.B));
                Assert.Greater(max, 0f, $"at {km:F2} km");
                Assert.GreaterOrEqual((max - min) / max, 0.08f, $"at {km:F2} km");
            }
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
            SkyState midday = SkyModel.Evaluate(4.5f, true);
            SkyState night = SkyModel.Evaluate(12f, true);

            Assert.AreEqual(0f, midday.Night, 0.0001f);
            Assert.AreEqual(1f, night.Night, 0.0001f);
            Assert.Greater(SkyModel.SlopeLight(midday, 1), 3f * SkyModel.SlopeLight(night, 1), "the slope gets several times the light by day");
            Assert.Greater(Brightness(midday.Ambient), 2f * Brightness(night.Ambient));
            Assert.Greater(Brightness(midday.Horizon), 4f * Brightness(night.Horizon));
        }

        [Test]
        public void Evaluate_ToleratesBadDistances()
        {
            SkyState atStart = SkyModel.Evaluate(0f, true);
            SkyState negative = SkyModel.Evaluate(-5f, true);
            SkyState nan = SkyModel.Evaluate(float.NaN, true);
            SkyState far = SkyModel.Evaluate(5000f, true);

            Assert.AreEqual(atStart.Visibility, negative.Visibility);
            Assert.AreEqual(atStart.LightIntensity, nan.LightIntensity);
            Assert.AreEqual(SkyModel.NightVisibility, far.Visibility, 0.01f);
            Assert.AreEqual(1f, far.Night, 0.0001f);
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
