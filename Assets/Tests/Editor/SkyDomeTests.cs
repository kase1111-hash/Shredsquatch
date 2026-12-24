using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// SkyDome is shapes and colours as plain data, so what is drawn behind the mountain can be
    /// checked without a scene: the sky meets the fogged snow in the fog's colour, the sun is
    /// where its light comes from, and the ridges and stars are the same every time. The day
    /// repeats with every lap of the course, so the sweeps run over three days, and the backdrop, built for the
    /// bunny slope, is pitched to lie on whatever slope the rider is on.
    /// </summary>
    [TestFixture]
    public class SkyDomeTests
    {
        private const float MaxKm = 3f * DayCycle.DayKm;

        // The first day, its night, the moonset, the sunrise, and the second day
        private static readonly float[] SampleKm =
        {
            0f, 1f, 2.5f, 4.5f, 6.5f, 8f, 9.5f, 10f, 10.2f, 11f, DayCycle.DayKm - 0.5f, DayCycle.DayKm, DayCycle.DayKm + 0.2f, DayCycle.DayKm + 1f,
            DayCycle.DayKm + 10f, 2f * DayCycle.DayKm + 0.5f
        };

        // Grades the backdrop is pitched for: a gentle stretch, the main slope, and the couloir's floor
        private static readonly float[] Grades = { 0.19f, SkyModel.MainGrade, 0.30f };

        private static float Azimuth(Vec3 direction)
        {
            return MathF.Atan2(direction.X, direction.Z) * 180f / MathF.PI;
        }

        private static float Elevation(Vec3 direction)
        {
            return MathF.Asin(direction.Y) * 180f / MathF.PI;
        }

        private static void AssertSame(SkyColor expected, SkyColor actual, float tolerance, string message)
        {
            Assert.AreEqual(expected.R, actual.R, tolerance, message + " (red)");
            Assert.AreEqual(expected.G, actual.G, tolerance, message + " (green)");
            Assert.AreEqual(expected.B, actual.B, tolerance, message + " (blue)");
        }

        private static float Distance(SkyColor a, SkyColor b)
        {
            return Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
        }

        #region The sky model's zenith

        [Test]
        public void Zenith_IsAColourAndChangesSmoothly()
        {
            SkyState previous = SkyModel.Evaluate(0f, true);
            for (float km = 0f; km <= MaxKm; km += 0.01f)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                Assert.That(sky.Zenith.R, Is.InRange(0f, 1f), $"at {km} km");
                Assert.That(sky.Zenith.G, Is.InRange(0f, 1f), $"at {km} km");
                Assert.That(sky.Zenith.B, Is.InRange(0f, 1f), $"at {km} km");
                Assert.Less(Distance(sky.Zenith, previous.Zenith), 0.03f, $"zenith jumps at {km} km");
                previous = sky;
            }
        }

        [Test]
        public void Zenith_IsDeeperThanTheHorizon_AllDayAndAllNight()
        {
            for (float km = 0f; km <= MaxKm; km += 0.25f)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                float zenith = sky.Zenith.R + sky.Zenith.G + sky.Zenith.B;
                float horizon = sky.Horizon.R + sky.Horizon.G + sky.Horizon.B;
                Assert.Less(zenith, horizon, $"at {km} km the sky overhead should be darker than the haze");
                Assert.Greater(sky.Zenith.B, sky.Zenith.R, $"at {km} km the sky overhead should be blue");
            }
        }

        #endregion

        #region Directions

        [Test]
        public void Horizon_FollowsTheFallOfTheSlope()
        {
            float fall = MathF.Atan(SkyModel.StartGrade) * 180f / MathF.PI;

            Assert.AreEqual(-fall, SkyDome.HorizonTilt(0f), 0.01f, "downhill the snow meets the sky below eye level");
            Assert.AreEqual(fall, SkyDome.HorizonTilt(180f), 0.01f, "uphill, above it");
            Assert.AreEqual(0f, SkyDome.HorizonTilt(90f), 0.01f);
            Assert.AreEqual(0f, SkyDome.HorizonTilt(270f), 0.01f);

            Assert.AreEqual(-fall, Elevation(SkyDome.Direction(0f, 0f)), 0.01f);
            Assert.AreEqual(fall, Elevation(SkyDome.Direction(0f, 180f)), 0.01f);

            // The backdrop is built for the bunny slope; any other grade has its own horizon
            for (float azimuth = 0f; azimuth < 360f; azimuth += 15f)
            {
                Assert.AreEqual(SkyDome.HorizonTilt(azimuth), SkyDome.HorizonTilt(azimuth, SkyModel.StartGrade), 0f);
            }
            float mainFall = MathF.Atan(SkyModel.MainGrade) * 180f / MathF.PI;
            Assert.AreEqual(-mainFall, SkyDome.HorizonTilt(0f, SkyModel.MainGrade), 0.01f);
            Assert.AreEqual(mainFall, SkyDome.HorizonTilt(180f, SkyModel.MainGrade), 0.01f);
        }

        [Test]
        public void TheBackdrop_PitchedForAGrade_MeetsThatSlope()
        {
            Assert.AreEqual(0f, SkyDome.TiltFor(SkyModel.StartGrade), 0f, "built for the bunny slope");
            Assert.AreEqual(4.42f, SkyDome.TiltFor(SkyModel.MainGrade), 0.01f);
            Assert.Greater(SkyDome.TiltFor(0.30f), SkyDome.TiltFor(SkyModel.MainGrade));

            // Pitching forward takes the downhill side down and the uphill side up
            Assert.Less(SkyDome.Pitch(new Vec3(0f, 0f, 1f), 5f).Y, 0f);
            Assert.Greater(SkyDome.Pitch(new Vec3(0f, 0f, -1f), 5f).Y, 0f);
            Assert.AreEqual(1f, SkyDome.Pitch(new Vec3(1f, 0f, 0f), 5f).X, 0f, "left and right stay put");

            // The built horizon, pitched, is that slope's horizon all the way round: no gap
            // between the backdrop and the edge of the snow in any direction
            foreach (float grade in Grades)
            {
                float tilt = SkyDome.TiltFor(grade);
                for (float azimuth = 0f; azimuth < 360f; azimuth += 5f)
                {
                    Vec3 pitched = SkyDome.Pitch(SkyDome.Direction(0f, azimuth), tilt);
                    Assert.AreEqual(1f, pitched.Length, 1e-4f);
                    Assert.AreEqual(SkyDome.HorizonTilt(Azimuth(pitched), grade), Elevation(pitched), 0.01f, $"grade {grade}, azimuth {azimuth}");
                }
            }
        }

        [Test]
        public void TheBackdrop_FollowsTheCourse_WithoutJumps()
        {
            // Not pitched on the bunny slope, pitched for the main grade once on it, and never
            // more than a fraction of a degree further in 10 m, in the couloir's drop-in included. It
            // leans back (below 0) only over the floors gentler than the bunny slope: the frozen lake's, never
            // further than its grade asks, and the Alpine Lodge's.
            Assert.AreEqual(0f, SkyDome.TiltFor(SkyDome.GradeAhead(0.0)), 1e-3f);
            Assert.AreEqual(SkyModel.MainGrade, SkyDome.GradeAhead(3000.0), 1e-4f);

            float flattest = SkyDome.TiltFor((float)CourseMap.LakeGrade);
            Assert.Greater(flattest, -6.5f);
            float previous = SkyDome.TiltFor(SkyDome.GradeAhead(-100.0));
            for (int i = -9; i <= 3200; i++)
            {
                double z = i * 10.0;
                float tilt = SkyDome.TiltFor(SkyDome.GradeAhead(z));
                Assert.That(tilt, Is.InRange(flattest - 0.001f, 16.5f), $"at z {z}");

                // At the lake's foot the flat gives way to the couloir's drop, the biggest change of slope of the course: the
                // horizon sinks with it, still under two degrees a second at 120 km/h
                double foot = CourseMap.SectionEnd(CourseSection.Lake, Math.Max(0, CourseMap.CycleOf(z)));
                bool brink = z > foot - SkyDome.GradeReach && z < foot + SkyDome.GradeReach;
                Assert.Less(Math.Abs(tilt - previous), brink ? 0.6f : 0.35f, $"at z {z}");
                bool lake = z > CourseMap.SectionStart(CourseSection.Lake, 0) - SkyDome.GradeReach && z < CourseMap.SectionEnd(CourseSection.Lake, 0);
                if (!lake && z < CourseMap.SectionStart(CourseSection.TrickPark, 0) - SkyDome.GradeReach) Assert.GreaterOrEqual(tilt, -0.001f, $"at z {z}");
                previous = tilt;
            }
        }

        [Test]
        public void TheGradeAhead_IsTheCoursesMeanFall()
        {
            Assert.AreEqual(SkyModel.StartGrade, SkyDome.GradeAhead(0.0, 10.0), 1e-4f, "the bunny slope");
            Assert.AreEqual(SkyModel.MainGrade, SkyDome.GradeAhead(3000.0, 10.0), 1e-4f, "the main slope");
            Assert.AreEqual((float)CourseMap.Grade(10300.0), SkyDome.GradeAhead(10300.0, 0.0), 1e-6f, "no reach: the grade where it is");
            Assert.AreEqual(SkyDome.GradeAhead(5000.0, SkyDome.GradeReach), SkyDome.GradeAhead(5000.0), 0f);

            // Across the end of the bunny slope the mean lies between the two grades
            float across = SkyDome.GradeAhead(400.0, 400.0);
            Assert.Greater(across, SkyModel.StartGrade);
            Assert.Less(across, SkyModel.MainGrade);
        }

        [Test]
        public void Directions_AreUnitVectors_AndStraightUpIsStraightUp()
        {
            for (float azimuth = 0f; azimuth < 360f; azimuth += 15f)
            {
                for (float above = -40f; above <= 90f; above += 5f)
                {
                    Vec3 d = SkyDome.Direction(above, azimuth);
                    Assert.AreEqual(1f, d.Length, 1e-4f, $"{above} deg at azimuth {azimuth}");
                }

                Assert.AreEqual(90f, Elevation(SkyDome.Direction(90f, azimuth)), 0.05f, $"zenith at azimuth {azimuth}");
            }

            // +Z is downhill, +X to the rider's right
            Vec3 ahead = SkyDome.Direction(0f, 0f);
            Assert.Greater(ahead.Z, 0.9f);
            Vec3 right = SkyDome.Direction(0f, 90f);
            Assert.Greater(right.X, 0.9f);
        }

        [Test]
        public void Directions_RiseWithTheirHeightAboveTheHorizon()
        {
            for (float azimuth = 0f; azimuth < 360f; azimuth += 30f)
            {
                float previous = -91f;
                for (float above = -40f; above <= 90f; above += 2.5f)
                {
                    float elevation = Elevation(SkyDome.Direction(above, azimuth));
                    Assert.Greater(elevation, previous - 1e-3f, $"{above} deg at azimuth {azimuth}");
                    previous = elevation;
                }
            }
        }

        [Test]
        public void TheSun_IsWhereItsLightComesFrom()
        {
            float norm = MathF.Sqrt(1f + SkyModel.MainGrade * SkyModel.MainGrade);
            var slopeNormal = new Vec3(0f, 1f / norm, SkyModel.MainGrade / norm);

            for (float km = 0f; km <= MaxKm; km += 0.25f)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                Vec3 toward = SkyDome.TowardLight(sky);

                Assert.AreEqual(1f, toward.Length, 1e-4f, $"at {km} km");
                Assert.Greater(toward.Y, 0f, $"at {km} km the sun or moon is in the sky");

                // The light on the slope is what SkyModel says it is
                float facing = Math.Max(0f, Vec3.Dot(toward, slopeNormal));
                Assert.AreEqual(SkyModel.SlopeFacing(sky.LightElevation, sky.LightAzimuth), facing, 1e-3f, $"at {km} km");
            }
        }

        [Test]
        public void TheSun_SetsAheadOfTheRider_AboveTheRidges()
        {
            SkyState dusk = SkyModel.Evaluate(9.2f, true);
            Vec3 toward = SkyDome.TowardLight(dusk);
            Assert.Greater(toward.Z, 0.7f, "the sun goes down ahead, where the rider is looking");

            // Still clear of the far skyline when its light gives out
            float azimuth = MathF.Atan2(toward.X, toward.Z) * 180f / MathF.PI;
            float aboveHorizon = Elevation(toward) - SkyDome.HorizonTilt(azimuth);
            Assert.Greater(aboveHorizon, SkyDome.RidgeCrest(0, azimuth), "the last of the sun stands over the ridges");

            // On a steeper slope the ridges ahead are pitched down with the horizon, the sun stays put
            foreach (float grade in Grades)
            {
                Vec3 crest = SkyDome.Pitch(SkyDome.Direction(SkyDome.RidgeCrest(0, azimuth), azimuth), SkyDome.TiltFor(grade));
                Assert.Greater(Elevation(toward), Elevation(crest), $"grade {grade}");
            }
        }

        #endregion

        #region Colours

        [Test]
        public void TheSkyMeetsTheSnow_InTheFogsColour()
        {
            foreach (float km in SampleKm)
            {
                SkyState sky = SkyModel.Evaluate(km, true);

                for (float azimuth = 0f; azimuth < 360f; azimuth += 20f)
                {
                    foreach (float above in new[] { -40f, -8f, 0f, SkyDome.HorizonBand })
                    {
                        SkyColor color = SkyDome.DomeColor(sky, above, SkyDome.Direction(above, azimuth), 1f);
                        AssertSame(sky.Horizon, color, 0f, $"{above} deg, azimuth {azimuth}, {km} km");
                    }
                }
            }
        }

        [Test]
        public void TheSky_DeepensTowardTheZenith()
        {
            foreach (float km in SampleKm)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                float span = Distance(sky.Horizon, sky.Zenith);
                float previous = -1f;

                for (float above = 0f; above <= 90f; above += 1f)
                {
                    float gone = Distance(sky.Horizon, SkyDome.Gradient(sky, above));
                    Assert.GreaterOrEqual(gone, previous - 1e-5f, $"{above} deg at {km} km");
                    previous = gone;
                }

                AssertSame(sky.Zenith, SkyDome.Gradient(sky, 90f), 1e-4f, $"overhead at {km} km");

                // What the rider sees (the top of the view is some 25 degrees up) is well into the change
                float inView = Distance(sky.Horizon, SkyDome.Gradient(sky, 25f));
                Assert.Greater(inView, 0.5f * span, $"at {km} km");
            }
        }

        [Test]
        public void ALowSun_WarmsTheSkyAroundIt()
        {
            SkyState dusk = SkyModel.Evaluate(8.5f, true);
            Vec3 toward = SkyDome.TowardLight(dusk);
            float azimuth = MathF.Atan2(toward.X, toward.Z) * 180f / MathF.PI;

            SkyColor nearSun = SkyDome.DomeColor(dusk, 14f, SkyDome.Direction(14f, azimuth), 1f);
            SkyColor away = SkyDome.DomeColor(dusk, 14f, SkyDome.Direction(14f, azimuth + 180f), 1f);

            Assert.Greater(nearSun.R - nearSun.B, away.R - away.B + 0.15f, "the sky by the setting sun is warm");
            AssertSame(SkyDome.Gradient(dusk, 14f), away, 1e-4f, "and untouched on the far side");

            // A high sun has only its corona
            SkyState noon = SkyModel.Evaluate(4.5f, true);
            Vec3 high = SkyDome.TowardLight(noon);
            var aside = new Vec3(-high.X, high.Y, -high.Z);
            Assert.Less(SkyDome.Glow(noon, aside), 0.02f);
            Assert.Greater(SkyDome.Glow(noon, high), 0.3f);
        }

        [Test]
        public void Glow_StaysInRange_AndAStormHasNone()
        {
            foreach (float km in SampleKm)
            {
                SkyState sky = SkyModel.Evaluate(km, true);

                for (float azimuth = 0f; azimuth < 360f; azimuth += 10f)
                {
                    for (float above = 0f; above <= 90f; above += 5f)
                    {
                        Vec3 d = SkyDome.Direction(above, azimuth);
                        Assert.That(SkyDome.Glow(sky, d), Is.InRange(0f, 1f));

                        SkyColor c = SkyDome.DomeColor(sky, above, d, 1f);
                        Assert.That(c.R, Is.InRange(0f, 1f));
                        Assert.That(c.G, Is.InRange(0f, 1f));
                        Assert.That(c.B, Is.InRange(0f, 1f));

                        AssertSame(SkyDome.Gradient(sky, above), SkyDome.DomeColor(sky, above, d, 0f), 0f, "no glow in a storm");
                    }
                }
            }
        }

        [Test]
        public void AStorm_ClosesTheSkyOver()
        {
            SkyState sky = SkyModel.Evaluate(4.5f, true);
            var fog = new SkyColor(0.6f, 0.6f, 0.62f);

            SkyState storm = SkyDome.Overcast(sky, fog, 1f);
            AssertSame(fog, storm.Horizon, 0f, "horizon");
            AssertSame(fog, storm.Zenith, 1e-6f, "zenith");

            for (float above = -40f; above <= 90f; above += 10f)
            {
                AssertSame(fog, SkyDome.DomeColor(storm, above, SkyDome.Direction(above, 30f), 0f), 1e-6f, $"{above} deg");
            }

            for (int layer = 0; layer < SkyDome.RidgeLayers; layer++)
            {
                for (int row = 0; row < SkyDome.RidgeRows; row++)
                {
                    AssertSame(fog, SkyDome.RidgeColor(storm, layer, row, 0f), 1e-6f, $"ridge {layer} row {row}");
                }
            }

            Assert.AreEqual(0f, SkyDome.DiscAlpha(storm, 0f));
            Assert.AreEqual(0f, SkyDome.StarAlpha(SkyDome.Overcast(SkyModel.Evaluate(11f, true), fog, 1f), 0f));

            // Fair weather keeps the sky overhead and takes the fog's colour at the horizon
            SkyState fair = SkyDome.Overcast(sky, sky.Horizon, 0f);
            AssertSame(sky.Zenith, fair.Zenith, 0f, "zenith in fair weather");
            AssertSame(sky.Horizon, fair.Horizon, 0f, "horizon in fair weather");
        }

        [Test]
        public void TheDisc_IsTheSunByDay_TheMoonByNight_AndNeitherInBetween()
        {
            Assert.AreEqual(1f, SkyDome.DiscAlpha(SkyModel.Evaluate(0f, true), 1f), 1e-4f, "dawn");
            Assert.AreEqual(1f, SkyDome.DiscAlpha(SkyModel.Evaluate(4.5f, true), 1f), 1e-4f, "midday");
            Assert.AreEqual(1f, SkyDome.DiscAlpha(SkyModel.Evaluate(11f, true), 1f), 1e-4f, "night");
            Assert.AreEqual(1f, SkyDome.DiscAlpha(SkyModel.Evaluate(DayCycle.DayKm + 0.2f, true), 1f), 1e-4f, "the next sunrise");

            // Where the light swings from the setting sun to the moon, and from the moon to the
            // rising sun, there is nothing to see swing
            foreach (float km in new[] { SkyModel.NightStartKm - 0.001f, SkyModel.NightStartKm, SkyModel.NightStartKm + 0.04f, DayCycle.DayKm - 0.55f, DayCycle.DayKm - 0.5f })
            {
                Assert.AreEqual(0f, SkyDome.DiscAlpha(SkyModel.Evaluate(km, true), 1f), 1e-4f, $"at {km} km");
            }

            Assert.Greater(SkyDome.DiscRadius(SkyModel.Evaluate(4.5f, true)), SkyDome.DiscRadius(SkyModel.Evaluate(11f, true)));

            SkyColor sun = SkyDome.DiscColor(SkyModel.Evaluate(8.5f, true));
            SkyColor moon = SkyDome.DiscColor(SkyModel.Evaluate(11f, true));
            SkyColor rising = SkyDome.DiscColor(SkyModel.Evaluate(DayCycle.DayKm + 0.2f, true));
            Assert.Greater(sun.R, sun.B, "a setting sun is warm");
            Assert.Greater(moon.B, moon.R, "the moon is cold");
            Assert.Greater(rising.R, rising.B, "a rising sun is warm");
        }

        [Test]
        public void Stars_ComeOutAtNight()
        {
            for (float km = 0f; km <= SkyModel.NightStartKm - SkyModel.BlendKm; km += 0.5f)
            {
                Assert.AreEqual(0f, SkyDome.StarAlpha(SkyModel.Evaluate(km, true), 1f), 1e-5f, $"at {km} km");
            }

            Assert.AreEqual(1f, SkyDome.StarAlpha(SkyModel.Evaluate(11f, true), 1f), 1e-5f);
            Assert.AreEqual(0f, SkyDome.StarAlpha(SkyModel.Evaluate(11f, true), 0f), 1e-5f, "not through a storm");

            // ...and go in again with the next dawn
            for (float km = DayCycle.DayKm + SkyModel.BlendKm; km <= DayCycle.DayKm + SkyModel.NightStartKm - SkyModel.BlendKm; km += 0.5f)
            {
                Assert.AreEqual(0f, SkyDome.StarAlpha(SkyModel.Evaluate(km, true), 1f), 1e-5f, $"at {km} km");
            }
            Assert.AreEqual(1f, SkyDome.StarAlpha(SkyModel.Evaluate(DayCycle.DayKm + 11f, true), 1f), 1e-5f);
        }

        #endregion

        #region Ridges

        [Test]
        public void Ridges_CloseTheRing_AndStandClearOfTheHaze()
        {
            for (int layer = 0; layer < SkyDome.RidgeLayers; layer++)
            {
                Assert.AreEqual(SkyDome.RidgeCrest(layer, 0f), SkyDome.RidgeCrest(layer, 360f), 1e-3f, $"layer {layer}");
                Assert.AreEqual(SkyDome.RidgeCrest(layer, 77f), SkyDome.RidgeCrest(layer, 77f), 0f);

                float lowest = float.MaxValue, highest = float.MinValue;
                for (float azimuth = 0f; azimuth < 360f; azimuth += 0.5f)
                {
                    float crest = SkyDome.RidgeCrest(layer, azimuth);
                    Assert.Greater(crest, SkyDome.RidgeShoulder, $"layer {layer} at {azimuth}");
                    Assert.Less(crest, 30f, $"layer {layer} at {azimuth}");
                    lowest = Math.Min(lowest, crest);
                    highest = Math.Max(highest, crest);
                }

                Assert.Greater(highest - lowest, 1.5f, $"layer {layer} is a skyline, not a wall");
            }
        }

        [Test]
        public void TheSummit_StandsBehindTheRider()
        {
            float behind = SkyDome.RidgeCrest(0, 180f);

            for (float azimuth = -120f; azimuth <= 120f; azimuth += 1f)
            {
                Assert.Less(SkyDome.RidgeCrest(0, azimuth), behind - 5f, $"at azimuth {azimuth}");
            }

            // Ahead, the far ranges stay in the lower sky: there is sky above them to ride into
            for (float azimuth = -60f; azimuth <= 60f; azimuth += 1f)
            {
                for (int layer = 0; layer < SkyDome.RidgeLayers; layer++)
                {
                    Assert.Less(SkyDome.RidgeCrest(layer, azimuth), 9f, $"layer {layer} at azimuth {azimuth}");
                }
            }
        }

        [Test]
        public void Ridges_StandOutMoreTheNearerTheyAre_AndRiseOutOfTheHaze()
        {
            foreach (float km in SampleKm)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                int crest = SkyDome.RidgeRows - 1;
                float previous = 0f;

                for (int layer = 0; layer < SkyDome.RidgeLayers; layer++)
                {
                    AssertSame(sky.Horizon, SkyDome.RidgeColor(sky, layer, 0, 1f), 0f, $"layer {layer} foot at {km} km");

                    float shoulder = Distance(sky.Horizon, SkyDome.RidgeColor(sky, layer, 1, 1f));
                    float top = Distance(sky.Horizon, SkyDome.RidgeColor(sky, layer, crest, 1f));

                    Assert.Greater(top, shoulder, $"layer {layer} at {km} km");
                    Assert.Greater(top, previous, $"layer {layer} at {km} km should stand out more than the one behind");
                    previous = top;
                }
            }
        }

        #endregion

        #region Meshes

        private static void AssertSound(SkyMesh mesh, string name)
        {
            Assert.Greater(mesh.Vertices.Length, 0, name);
            Assert.AreEqual(0, mesh.Triangles.Length % 3, name);

            foreach (int index in mesh.Triangles)
            {
                Assert.That(index, Is.InRange(0, mesh.Vertices.Length - 1), name);
            }

            foreach (Vec3 v in mesh.Vertices)
            {
                Assert.IsFalse(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z), name);
            }

            if (mesh.Alpha != null)
            {
                Assert.AreEqual(mesh.Vertices.Length, mesh.Alpha.Length, name);
                foreach (float a in mesh.Alpha) Assert.That(a, Is.InRange(0f, 1f), name);
            }
        }

        [Test]
        public void Dome_CoversTheWholeSky()
        {
            SkyMesh dome = SkyDome.BuildDome();
            AssertSound(dome, "dome");

            int columns = SkyDome.Segments + 1;
            Assert.AreEqual(SkyDome.Rings.Length * columns, dome.Vertices.Length);
            Assert.AreEqual((SkyDome.Rings.Length - 1) * SkyDome.Segments * 2, dome.Triangles.Length / 3);

            float lowest = 90f, highest = -90f;
            foreach (Vec3 v in dome.Vertices)
            {
                Assert.AreEqual(1f, v.Length, 1e-4f);
                lowest = Math.Min(lowest, Elevation(v));
                highest = Math.Max(highest, Elevation(v));
            }

            Assert.Less(lowest, -30f, "the dome reaches well below the horizon");
            Assert.AreEqual(90f, highest, 0.1f, "and closes overhead");

            for (int r = 1; r < SkyDome.Rings.Length; r++)
            {
                Assert.Greater(SkyDome.Rings[r], SkyDome.Rings[r - 1], "rings go upward");

                // The seam: first and last point of a ring are the same place
                Vec3 first = dome.Vertices[r * columns];
                Vec3 last = dome.Vertices[r * columns + SkyDome.Segments];
                Assert.Less((first - last).Length, 1e-3f, $"ring {r} closes");
            }

            Assert.Contains(SkyDome.HorizonBand, SkyDome.Rings, "a ring marks the top of the fog's band");
            Assert.Contains(0f, SkyDome.Rings, "and one the horizon");
        }

        [Test]
        public void DomeColours_MatchTheModelAtEveryVertex()
        {
            SkyState sky = SkyModel.Evaluate(8.5f, true);
            var colors = new SkyColor[SkyDome.BuildDome().Vertices.Length];
            SkyDome.ColorDome(sky, 1f, colors);

            int columns = SkyDome.Segments + 1;
            for (int r = 0; r < SkyDome.Rings.Length; r++)
            {
                for (int s = 0; s < columns; s += 5)
                {
                    float azimuth = SkyDome.DomeAzimuth(s);
                    SkyColor expected = SkyDome.DomeColor(sky, SkyDome.Rings[r], SkyDome.Direction(SkyDome.Rings[r], azimuth), 1f);
                    AssertSame(expected, colors[r * columns + s], 1e-6f, $"ring {r}, segment {s}");
                }

                // The seam has one colour
                AssertSame(colors[r * columns], colors[r * columns + SkyDome.Segments], 1e-4f, $"ring {r} seam");
            }

            // A short buffer is filled as far as it goes, not overrun
            var few = new SkyColor[10];
            Assert.DoesNotThrow(() => SkyDome.ColorDome(sky, 1f, few));
            Assert.DoesNotThrow(() => SkyDome.ColorDome(sky, 1f, few, 4f));
        }

        [Test]
        public void DomeColours_Pitched_KeepTheGlowRoundTheSun()
        {
            // The dome is pitched but the sun is not: each vertex's glow is worked out where the
            // vertex then points, so the warm patch stays round the disc
            SkyState sky = SkyModel.Evaluate(8.5f, true);
            var flat = new SkyColor[SkyDome.BuildDome().Vertices.Length];
            var colors = new SkyColor[flat.Length];
            SkyDome.ColorDome(sky, 1f, flat);
            SkyDome.ColorDome(sky, 1f, colors, 0f);
            for (int i = 0; i < flat.Length; i++) AssertSame(flat[i], colors[i], 0f, $"vertex {i} unpitched");

            int columns = SkyDome.Segments + 1;
            foreach (float grade in Grades)
            {
                float tilt = SkyDome.TiltFor(grade);
                SkyDome.ColorDome(sky, 1f, colors, tilt);
                for (int r = 0; r < SkyDome.Rings.Length; r++)
                {
                    for (int s = 0; s < columns; s += 5)
                    {
                        float ring = SkyDome.Rings[r];
                        Vec3 pitched = SkyDome.Pitch(SkyDome.Direction(ring, SkyDome.DomeAzimuth(s)), tilt);
                        AssertSame(SkyDome.DomeColor(sky, ring, pitched, 1f), colors[r * columns + s], 1e-6f, $"grade {grade}, ring {r}, segment {s}");
                    }
                }
            }
        }

        [Test]
        public void RidgeMesh_HasEveryLayerFootToCrest()
        {
            SkyMesh ridges = SkyDome.BuildRidges();
            AssertSound(ridges, "ridges");

            int columns = SkyDome.RidgeSegments + 1;
            int perLayer = SkyDome.RidgeRows * columns;
            Assert.AreEqual(SkyDome.RidgeLayers * perLayer, ridges.Vertices.Length);
            Assert.AreEqual(SkyDome.RidgeLayers * (SkyDome.RidgeRows - 1) * SkyDome.RidgeSegments * 2, ridges.Triangles.Length / 3);

            for (int layer = 0; layer < SkyDome.RidgeLayers; layer++)
            {
                for (int s = 0; s < columns; s += 7)
                {
                    float foot = Elevation(ridges.Vertices[layer * perLayer + s]);
                    float shoulder = Elevation(ridges.Vertices[layer * perLayer + columns + s]);
                    float crest = Elevation(ridges.Vertices[layer * perLayer + 2 * columns + s]);

                    Assert.Less(foot, shoulder, $"layer {layer}, segment {s}");
                    Assert.Less(shoulder, crest, $"layer {layer}, segment {s}");

                    float azimuth = s * 360f / SkyDome.RidgeSegments;
                    Assert.Less(foot, SkyDome.HorizonTilt(azimuth), "a ridge's foot is below the slope's horizon");

                    // ...and stays below it on any slope the backdrop is pitched for
                    foreach (float grade in Grades)
                    {
                        Vec3 pitched = SkyDome.Pitch(ridges.Vertices[layer * perLayer + s].Normalized(), SkyDome.TiltFor(grade));
                        Assert.Less(Elevation(pitched), SkyDome.HorizonTilt(Azimuth(pitched), grade), $"grade {grade}, layer {layer}, segment {s}");
                    }
                }
            }

            var colors = new SkyColor[ridges.Vertices.Length];
            SkyState sky = SkyModel.Evaluate(4.5f, true);
            SkyDome.ColorRidges(sky, 1f, colors);
            AssertSame(sky.Horizon, colors[0], 0f, "first foot");
            AssertSame(SkyDome.RidgeColor(sky, 2, 2, 1f), colors[colors.Length - 1], 0f, "last crest");
        }

        [Test]
        public void Stars_AreTheSameEveryNight_AndAllInTheSky()
        {
            SkyMesh stars = SkyDome.BuildStars();
            AssertSound(stars, "stars");
            Assert.AreEqual(SkyDome.StarCount * 4, stars.Vertices.Length);
            Assert.AreEqual(SkyDome.StarCount * 2, stars.Triangles.Length / 3);

            SkyMesh again = SkyDome.BuildStars();
            for (int i = 0; i < stars.Vertices.Length; i++)
            {
                Assert.AreEqual(stars.Vertices[i].X, again.Vertices[i].X);
                Assert.AreEqual(stars.Vertices[i].Y, again.Vertices[i].Y);
                Assert.AreEqual(stars.Alpha[i], again.Alpha[i]);
            }

            int bright = 0, ahead = 0;
            for (int i = 0; i < stars.Vertices.Length; i += 4)
            {
                Vec3 v = stars.Vertices[i];
                Assert.Greater(Elevation(v.Normalized()), 9f, "stars keep clear of the ridges");

                // A speck, not a blob: well under half a degree across
                float across = (stars.Vertices[i] - stars.Vertices[i + 2]).Length * 180f / MathF.PI;
                Assert.That(across, Is.InRange(0.1f, 0.7f));

                if (stars.Alpha[i] > 0.6f) bright++;
                if (v.Z > 0f) ahead++;
            }

            Assert.Greater(bright, 20, "some stars are bright");
            Assert.Less(bright, SkyDome.StarCount / 2, "most are faint");
            Assert.That(ahead, Is.InRange(SkyDome.StarCount / 3, 2 * SkyDome.StarCount / 3), "they are spread around the sky");

            SkyMesh other = SkyDome.BuildStars(SkyDome.StarCount, 12345);
            Assert.AreNotEqual(stars.Vertices[0].X, other.Vertices[0].X, "another seed is another sky");
        }

        [Test]
        public void Disc_IsSolidInTheMiddleAndFadesToNothing()
        {
            SkyMesh disc = SkyDome.BuildDisc();
            AssertSound(disc, "disc");

            Assert.AreEqual(1f, disc.Alpha[0], "centre");
            float widest = 0f;
            for (int i = 0; i < disc.Vertices.Length; i++)
            {
                Vec3 v = disc.Vertices[i];
                Assert.AreEqual(1f, v.Z, 1e-6f, "the disc sits one unit along +Z");

                float radius = MathF.Sqrt(v.X * v.X + v.Y * v.Y);
                widest = Math.Max(widest, radius);

                if (radius <= 1.0001f) Assert.AreEqual(1f, disc.Alpha[i], $"vertex {i} is on the face");
                if (radius >= SkyDome.HaloRadius - 1e-3f) Assert.AreEqual(0f, disc.Alpha[i], $"vertex {i} is the halo's edge");
            }

            Assert.AreEqual(SkyDome.HaloRadius, widest, 1e-3f);
        }

        #endregion
    }
}
