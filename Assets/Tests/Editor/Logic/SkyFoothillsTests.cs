using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The foothills in front of the far ridges (SkyFoothills): a closed ring of crags and two forests
    /// that leaves the sky and the far ranges in view, comes out of the haze green by day, olive at dusk
    /// and dark at night, goes in a storm, and turns on the slope's horizon as the rider crosses the
    /// mountain; the sun and the moon stand clear over it while they light the snow, and go down behind it.
    /// </summary>
    [TestFixture]
    public class SkyFoothillsTests
    {
        private static SkyFacets _full, _light;
        private static SkyFacets Hills => _full ??= SkyFoothills.Build(false);
        private static SkyFacets HillsLight => _light ??= SkyFoothills.Build(true);

        /// <summary>True for a point of the forests, by the colour it has of its own: green, or green with some snow on it.</summary>
        private static bool IsForest(SkyFacets hills, int vertex)
        {
            SkyColor c = hills.AlbedoOf(vertex);
            return c.G > c.B + 0.05f && c.G > c.R + 0.05f;
        }

        private static readonly float[] SampleKm =
        {
            0f, 1f, 2.5f, 4.5f, 6.5f, 8f, 9.5f, 10f, 10.2f, 11f, DayCycle.DayKm - 0.5f, DayCycle.DayKm, DayCycle.DayKm + 0.2f, DayCycle.DayKm + 1f,
            DayCycle.DayKm + 10f, 2f * DayCycle.DayKm + 0.5f
        };

        #region Helpers

        private static float Elevation(Vec3 direction)
        {
            return MathF.Asin(Math.Max(-1f, Math.Min(1f, direction.Y))) * 180f / MathF.PI;
        }

        private static float Azimuth(Vec3 direction)
        {
            return MathF.Atan2(direction.X, direction.Z) * 180f / MathF.PI;
        }

        /// <summary>Degrees a direction stands above the slope's horizon, measured as SkyDomeTests measures the sun.</summary>
        private static float AboveHorizon(Vec3 direction)
        {
            return Elevation(direction) - SkyDome.HorizonTilt(Azimuth(direction));
        }

        private static float WrapDegrees(float degrees)
        {
            degrees %= 360f;
            if (degrees > 180f) degrees -= 360f;
            if (degrees < -180f) degrees += 360f;
            return degrees;
        }

        /// <summary>A direction turned about an axis, as Quaternion.AngleAxis turns it (+Z goes to +X about +Y).</summary>
        private static Vec3 Turn(Vec3 v, Vec3 axis, float degrees)
        {
            float t = degrees * MathF.PI / 180f;
            float cos = MathF.Cos(t), sin = MathF.Sin(t);
            return v * cos + Vec3.Cross(axis, v) * sin + axis * (Vec3.Dot(axis, v) * (1f - cos));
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

        /// <summary>Hue in degrees, 0-360 (HSV).</summary>
        private static float Hue(SkyColor c)
        {
            float max = Math.Max(c.R, Math.Max(c.G, c.B));
            float min = Math.Min(c.R, Math.Min(c.G, c.B));
            float span = max - min;
            if (span <= 0f) return 0f;

            float hue;
            if (max == c.R) hue = 60f * ((c.G - c.B) / span);
            else if (max == c.G) hue = 60f * ((c.B - c.R) / span + 2f);
            else hue = 60f * ((c.R - c.G) / span + 4f);
            return hue < 0f ? hue + 360f : hue;
        }

        /// <summary>Saturation, 0-1 (HSV).</summary>
        private static float Saturation(SkyColor c)
        {
            float max = Math.Max(c.R, Math.Max(c.G, c.B));
            float min = Math.Min(c.R, Math.Min(c.G, c.B));
            return max <= 0f ? 0f : (max - min) / max;
        }

        private static float Luminance(SkyColor c)
        {
            return 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;
        }

        #endregion

        #region Shape

        [Test]
        public void Foothills_CloseTheRing()
        {
            Assert.AreEqual(SkyFoothills.Crest(0f), SkyFoothills.Crest(360f), 1e-3f);
            Assert.AreEqual(SkyFoothills.Crest(77f), SkyFoothills.Crest(77f), 0f, "the same every time");
            for (int forest = 0; forest < SkyFoothills.Forests; forest++)
            {
                Assert.AreEqual(SkyFoothills.Hill(forest, 0f), SkyFoothills.Hill(forest, 360f), 1e-3f);
            }

            float lowest = float.MaxValue, highest = float.MinValue;
            for (float azimuth = 0f; azimuth < 360f; azimuth += 0.5f)
            {
                float crest = SkyFoothills.Crest(azimuth);
                lowest = Math.Min(lowest, crest);
                highest = Math.Max(highest, crest);

                float far = SkyFoothills.Hill(0, azimuth), near = SkyFoothills.Hill(1, azimuth);
                Assert.Greater(near, SkyFoothills.HazeLine + 0.3f, $"wooded hills all round: {azimuth}");
                Assert.Greater(far, near, $"the far forest shows over the near one at {azimuth}");
            }

            Assert.Greater(lowest, SkyFoothills.HazeLine + 1f, "every hill stands clear of the haze");
            Assert.Greater(highest - lowest, 1.5f, "a skyline, not a wall");
        }

        [Test]
        public void Foothills_LeaveSkyAhead()
        {
            int ahead = 0, farRangeShows = 0;
            for (float azimuth = -180f; azimuth < 180f; azimuth += 0.625f)
            {
                float top = Math.Max(SkyFoothills.Crest(azimuth), SkyFoothills.Hill(0, azimuth) + 0.7f);
                Assert.Less(top, 6f, $"at azimuth {azimuth}: there is sky over the hills, and room for the clouds");
                if (Math.Abs(azimuth) > 60f) continue;
                ahead++;
                if (SkyRanges.Crest(0, azimuth) > top) farRangeShows++;
            }

            Assert.Greater(ahead, 90);
            Assert.Greater(farRangeShows, ahead / 2, "the far ranges still show over the hills ahead");
            foreach (Vec3 v in Hills.Mesh.Vertices) Assert.Less(AboveHorizon(v), 6f);
        }

        [Test]
        public void Foothills_StayUnderTheSettingSun()
        {
            // The hills turn as the rider crosses the mountain, so the sun has to clear the
            // highest of them wherever it is, not only the one below it
            SkyMesh hills = Hills.Mesh;
            float highest = float.MinValue;
            foreach (Vec3 v in hills.Vertices) highest = Math.Max(highest, AboveHorizon(v));

            int seen = 0;
            for (int k = 0; k <= 200; k++)
            {
                float km = 6f + k * 0.02f;
                SkyState sky = SkyModel.Evaluate(km, true);

                // From the last dusk key on it goes down behind the mountains (SkyDomeTests)
                if (km > 9.3f) continue;

                seen++;
                float lowerEdge = AboveHorizon(SkyDome.TowardDisc(sky)) - SkyDome.DiscRadius(sky);
                Assert.Greater(lowerEdge, highest + 1f, $"at {km} km the whole sun stands clear over the hills");
            }

            Assert.Greater(seen, 150, "the sun is up for most of the way from 6 km to nightfall");
            Assert.AreEqual(1f, SkyDome.DiscAlpha(SkyModel.Evaluate(9.3f, true), 1f));

            // As the far-ridge test puts it: at 9.2 km the last of the sun stands over the hills below it
            Vec3 dusk = SkyDome.TowardLight(SkyModel.Evaluate(9.2f, true));
            Assert.Greater(AboveHorizon(dusk), SkyFoothills.Crest(Azimuth(dusk)));
        }

        [Test]
        public void Foothills_StayUnderTheMoonWhileItShines_AndHideItBeforeAndAfter()
        {
            // The bunny slope, where the backdrop is not pitched down ahead, is the hardest case for a moon that stands
            // clear. For one that is gone it is the main slope, where the hills ahead lie lower
            float highest = float.MinValue, lowest = float.MaxValue;
            foreach (Vec3 v in Hills.Mesh.Vertices) highest = Math.Max(highest, AboveHorizon(v));
            for (float azimuth = -60f; azimuth < 30f; azimuth += 0.5f) lowest = Math.Min(lowest, SkyFoothills.Hill(0, azimuth));

            int clear = 0, hidden = 0;
            for (float km = SkyModel.NightStartKm + 0.05f; km < DayCycle.DayKm - 0.55f; km += 0.01f)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                Assert.AreEqual(1f, sky.Moon, $"at {km:F2} km");
                Vec3 moon = SkyDome.TowardDisc(sky);
                if (sky.LightIntensity > 0.55f)
                {
                    clear++;
                    Assert.Greater(AboveHorizon(moon) - SkyDome.DiscRadius(sky), highest + 1f, $"at {km:F2} km the whole moon stands clear over the hills");
                }

                float upperEdge = sky.DiscElevation + SkyDome.DiscRadius(sky) - SkyDome.HorizonTilt(Azimuth(moon), SkyModel.MainGrade);
                bool below = upperEdge < lowest;
                if (below) hidden++;
                if (SkyDome.DiscAlpha(sky, 1f) < 1f) Assert.IsTrue(below, $"at {km:F2} km it comes and goes out of sight, behind the hills");
            }

            // The next sun, too, once it is up
            for (float km = DayCycle.DayKm + 0.2f; km < DayCycle.DayKm + 1f; km += 0.02f)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                Assert.AreEqual(1f, SkyDome.DiscAlpha(sky, 1f), 1e-4f, $"at {km:F2} km");
                Assert.Greater(AboveHorizon(SkyDome.TowardDisc(sky)) - SkyDome.DiscRadius(sky), highest + 1f, $"at {km:F2} km the whole sun stands clear over the hills");
            }

            Assert.Greater(clear, 300, "the moon is up for most of the night");
            Assert.Greater(hidden, 10, "it comes from behind the hills and goes down behind them");
        }

        [Test]
        public void TheForests_AreTrees_InClumps_WithClearings()
        {
            // Tree tips at many heights over the hill's edge, no two alike beside each other, and none over the highest
            SkyMesh mesh = Hills.Mesh;
            int tips = 0, snow = 0;
            float lowest = float.MaxValue, tallest = 0f;
            for (int v = 0; v < mesh.Vertices.Length; v++)
            {
                float above = AboveHorizon(mesh.Vertices[v]);
                if (IsForest(Hills, v))
                {
                    Assert.LessOrEqual(above, SkyFoothills.HighestTree, $"point {v}");
                    float over = above - SkyFoothills.Hill(1, Azimuth(mesh.Vertices[v]));
                    if (over > 0.25f && over < 1.4f) { tips++; lowest = Math.Min(lowest, over); tallest = Math.Max(tallest, over); }
                }
                else if (above > 0.2f && above < SkyFoothills.Hill(0, Azimuth(mesh.Vertices[v])) - 0.1f && Hills.AlbedoOf(v).G > 0.9f) snow++;
            }
            Assert.Greater(tips, 400, "a forest, tree by tree");
            Assert.Greater(tallest - lowest, 0.6f, "tall trees and small ones");
            Assert.Greater(snow, 100, "and snow between them");
        }

        [Test]
        public void TheHighCrests_AreJaggedPeaks()
        {
            int peaks = 0, sharp = 0;
            const float Step = 0.25f;
            for (float a = 0f; a < 360f; a += Step)
            {
                float here = SkyFoothills.Crest(a);
                if (here < SkyFoothills.Crest(a - Step) || here <= SkyFoothills.Crest(a + Step)) continue;
                peaks++;
                if (here - Math.Max(SkyFoothills.Crest(a - 2.5f), SkyFoothills.Crest(a + 2.5f)) > 0.4f) sharp++;
            }

            Assert.GreaterOrEqual(peaks, 40, "peaks all round");
            Assert.Greater(sharp, 15, "many of them pointed: well over the snow 2.5 degrees to either side");
        }

        #endregion

        #region Colours

        [Test]
        public void Foothills_RiseOutOfTheHaze_ByDayAndNight()
        {
            // The land's far edge sits a little under the slope's horizon, fogged nearly to the
            // horizon's colour. The hills come out of the haze there, so they must start in that
            // very colour: any forest in it draws the edge, and the chunks loading in along it, as
            // a hard line. Checked on the colours the mesh is drawn with, for the sky and clear that
            // EnvironmentController hands the backdrop: a storm turns the horizon to the fog's
            // colour and takes clear down with it
            // The line must not sit under the slope's horizon either, or the far edge (0.1-0.9
            // degrees under it) would stand on colours already part forest
            Assert.That(SkyFoothills.HazeLine, Is.GreaterThanOrEqualTo(0f), "the haze line sits under the slope's horizon");

            var fog = new SkyColor(0.6f, 0.6f, 0.62f);
            foreach (SkyFacets hills in new[] { Hills, HillsLight })
            {
                SkyMesh mesh = hills.Mesh;
                var colors = new SkyColor[mesh.Vertices.Length];
                int line = 0;
                for (int k = 0; k <= 72; k += 3)
                {
                    float km = k * 0.5f;
                    SkyState fair = SkyModel.Evaluate(km, true);
                    foreach (float storm in new[] { 0f, 0.5f, 1f })
                    {
                        SkyState sky = SkyDome.Overcast(fair, SkyColor.Lerp(fair.Horizon, fog, storm), storm);
                        hills.Paint(sky, 1f - storm, colors);
                        for (int v = 0; v < colors.Length; v++)
                        {
                            if (AboveHorizon(mesh.Vertices[v]) > 1e-4f) continue;
                            AssertSame(sky.Horizon, colors[v], 1e-6f, $"point {v} at {km} km, storm {storm}");
                            line++;
                        }
                    }
                }
                Assert.Greater(line, 1000);
            }

            // Above the line they stand out more the higher they go
            for (float above = 0.1f; above < 3f; above += 0.1f)
            {
                Assert.Less(SkyRanges.HazeAt(above, 0.5f, 0.2f), SkyRanges.HazeAt(above - 0.1f, 0.5f, 0.2f) + 1e-6f);
            }
        }

        [Test]
        public void AStorm_HidesTheFoothills()
        {
            var fog = new SkyColor(0.6f, 0.6f, 0.62f);
            var colors = new SkyColor[Hills.VertexCount];

            foreach (float km in SampleKm)
            {
                SkyState storm = SkyDome.Overcast(SkyModel.Evaluate(km, true), fog, 1f);
                Hills.Paint(storm, 0f, colors);
                for (int i = 0; i < colors.Length; i++)
                {
                    AssertSame(fog, colors[i], 1e-6f, $"vertex {i} at {km} km");
                }
            }

            // In fair weather they are there
            SkyState fair = SkyModel.Evaluate(4.5f, true);
            Hills.Paint(fair, 1f, colors);
            float most = 0f;
            foreach (SkyColor c in colors) most = Math.Max(most, Distance(fair.Horizon, c));
            Assert.Greater(most, 0.3f);
        }

        [Test]
        public void TheNearForest_IsGreenByDay()
        {
            // The trees where they stand clear of the haze (in it they take its colour, by design), but for the snowy ones
            var colors = new SkyColor[Hills.VertexCount];
            for (int k = 0; k <= (int)(20f * (DayCycle.DayKm + 8f)); k++)
            {
                // The first day, and the second from its morning key on (before that the sun is
                // only just up and the hills are still in the night's colours)
                float km = k * 0.05f;
                float day = DayCycle.DayKmAt(km);
                if (day > 8.001f || (km >= DayCycle.DayKm && day < 0.999f)) continue;
                SkyState sky = SkyModel.Evaluate(km, true);
                Hills.Paint(sky, 1f, colors);

                int seen = 0;
                for (int v = 0; v < colors.Length; v += 5)
                {
                    if (!IsForest(Hills, v) || Hills.AlbedoOf(v).G > 0.4f || Hills.HazeOf(v) > 0.14f) continue;
                    seen++;
                    float hue = Hue(colors[v]);
                    if (day <= 7.501f)
                    {
                        Assert.That(hue, Is.InRange(60f, 170f), $"point {v} at {km} km: green, not teal or brown");
                        Assert.GreaterOrEqual(Saturation(colors[v]), 0.20f, $"point {v} at {km} km: green, not grey");
                    }
                    else
                    {
                        Assert.GreaterOrEqual(hue, 50f, $"point {v} at {km} km: olive in the dusk, not red");
                    }
                }
                Assert.Greater(seen, 150);
            }
        }

        [Test]
        public void TheForests_AreDarkAtNight()
        {
            var colors = new SkyColor[Hills.VertexCount];
            foreach (float km in new[]
            {
                10.6f, 11f, DayCycle.DayKm - 0.6f, DayCycle.DayKm - 0.45f, DayCycle.DayKm + 10.6f, DayCycle.DayKm + 11f, 2f * DayCycle.DayKm - 0.6f
            })
            {
                Hills.Paint(SkyModel.Evaluate(km, true), 1f, colors);
                for (int v = 0; v < colors.Length; v++)
                {
                    if (!IsForest(Hills, v) || Hills.AlbedoOf(v).G > 0.4f) continue;
                    Assert.Less(Luminance(colors[v]), 0.15f, $"point {v} at {km} km");
                }
            }
        }

        [Test]
        public void TheTrees_DifferInShade_NotInColour()
        {
            float lightest = 0f, darkest = 9f;
            for (int v = 0; v < Hills.VertexCount; v++)
            {
                SkyColor c = Hills.AlbedoOf(v);
                if (!IsForest(Hills, v) || c.G > 0.4f) continue;

                // A lighter or darker green, never another colour: one factor for every channel
                float factor = c.G / SkyFoothills.ForestAlbedo.G;
                Assert.AreEqual(SkyFoothills.ForestAlbedo.R * factor, c.R, 1e-5f, $"point {v}");
                Assert.AreEqual(SkyFoothills.ForestAlbedo.B * factor, c.B, 1e-5f, $"point {v}");
                Assert.That(factor, Is.InRange(1f - SkyFoothills.ShadeSpread - 1e-4f, 1f + SkyFoothills.ShadeSpread + 1e-4f), $"point {v}");
                lightest = Math.Max(lightest, factor);
                darkest = Math.Min(darkest, factor);
            }
            Assert.Greater(lightest - darkest, 0.2f, "one tells the trees apart");
        }

        [Test]
        public void FoothillColours_StayInRange()
        {
            var colors = new SkyColor[Hills.VertexCount];

            for (int k = 0; k <= (int)(4f * DayCycle.DayKm); k++)
            {
                float km = k * 0.75f;
                SkyState sky = SkyModel.Evaluate(km, true);

                foreach (float clear in new[] { 0f, 0.5f, 1f })
                {
                    Hills.Paint(sky, clear, colors);
                    float lowest = float.MaxValue, highest = float.MinValue;
                    foreach (SkyColor c in colors)
                    {
                        lowest = Math.Min(lowest, Math.Min(c.R, Math.Min(c.G, c.B)));
                        highest = Math.Max(highest, Math.Max(c.R, Math.Max(c.G, c.B)));
                    }

                    Assert.GreaterOrEqual(lowest, 0f, $"at {km} km, clear {clear}");
                    Assert.LessOrEqual(highest, 1f, $"at {km} km, clear {clear}");
                }
            }
        }

        #endregion

        #region Parallax

        [Test]
        public void Foothills_SlideAgainstTheFarRidges_OnTheSlopesHorizon()
        {
            Assert.AreEqual(0f, SkyFoothills.ParallaxDegrees(0f));
            Assert.AreEqual(0f, SkyFoothills.ParallaxDegrees(float.NaN));

            // One chute lane to the right turns the hills ahead some 8 degrees to the left
            Assert.AreEqual(-8.19f, SkyFoothills.ParallaxDegrees(288f), 0.01f);
            Assert.AreEqual(8.19f, SkyFoothills.ParallaxDegrees(-288f), 0.01f);
            Assert.That(SkyFoothills.ParallaxDegrees(1e9f), Is.InRange(-90f, -89f), "never more than a quarter turn");

            // The axis is the slope's own up
            Vec3 axis = SkyFoothills.ParallaxAxis;
            Assert.AreEqual(1f, axis.Length, 1e-5f);
            Assert.AreEqual(0f, axis.X, 0f);
            Assert.Greater(axis.Y, 0.98f);
            Assert.AreEqual(SkyModel.StartGrade, axis.Z / axis.Y, 1e-5f);

            SkyMesh hills = Hills.Mesh;
            Vec3 straightAhead = SkyDome.Direction(SkyFoothills.HazeLine, 0f);
            Assert.AreEqual(0f, Azimuth(straightAhead), 1e-3f);

            foreach (float x in new[] { -5000f, -1000f, -288f, 288f, 1000f, 5000f })
            {
                float turn = SkyFoothills.ParallaxDegrees(x);

                // The hills ahead slide the other way to the rider...
                float slid = Azimuth(Turn(straightAhead, axis, turn));
                Assert.AreEqual(turn, slid, Math.Abs(turn) * 0.03f + 0.05f, $"{x} m across");
                Assert.AreEqual(Math.Sign(-x), Math.Sign(slid), $"{x} m across");

                // ...and keep their shape on the slope's horizon: the foot stays in the haze
                // and no hill stands taller in front of the rider than it was built
                float moved = 0f;
                for (int i = 0; i < hills.Vertices.Length; i++)
                {
                    Vec3 v = hills.Vertices[i];
                    moved = Math.Max(moved, Math.Abs(AboveHorizon(Turn(v, axis, turn)) - AboveHorizon(v)));
                }

                Assert.Less(moved, 0.1f, $"{x} m across: the hills stay seated on the slope's horizon");
            }
        }

        #endregion

        #region Mesh

        [Test]
        public void FoothillMesh_IsSound_AndAPhoneHasHalfOfIt()
        {
            foreach (SkyFacets hills in new[] { Hills, HillsLight })
            {
                SkyMesh mesh = hills.Mesh;
                Assert.AreEqual(hills.VertexCount, mesh.Vertices.Length);
                Assert.Less(mesh.Vertices.Length, 65000);
                Assert.IsNull(mesh.Alpha, "solid all over");
                foreach (int index in mesh.Triangles) Assert.That(index, Is.InRange(0, mesh.Vertices.Length - 1));

                bool foot = false;
                foreach (Vec3 v in mesh.Vertices)
                {
                    Assert.IsFalse(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z));
                    Assert.AreEqual(1f, v.Length, 1e-4f);
                    Assert.Greater(AboveHorizon(v), SkyFoothills.FootHeight - 0.1f);
                    foot |= AboveHorizon(v) < SkyFoothills.FootHeight + 0.1f;
                }
                Assert.IsTrue(foot, "it reaches down out of sight");
            }

            Assert.That(Hills.TriangleCount, Is.InRange(3500, 7500));
            Assert.LessOrEqual(HillsLight.TriangleCount, Hills.TriangleCount * 0.55f);
        }

        #endregion
    }
}
