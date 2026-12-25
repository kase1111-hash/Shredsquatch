using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The foothills in front of the far ridges (SkyFoothills): a closed ring of low wooded hills
    /// that leaves the sky and the far ranges in view and the setting sun above it, comes out of
    /// the haze green by day, olive at dusk and dark at night, goes in a storm, and turns on the
    /// slope's horizon as the rider crosses the mountain.
    /// </summary>
    [TestFixture]
    public class SkyFoothillsTests
    {
        private const int Columns = SkyFoothills.Segments + 1;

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

            SkyMesh hills = SkyFoothills.Build();
            var colors = new SkyColor[hills.Vertices.Length];
            SkyFoothills.ColorFoothills(SkyModel.Evaluate(4.5f, true), 1f, colors);

            for (int r = 0; r < SkyFoothills.Rows; r++)
            {
                int first = r * Columns;
                int last = first + SkyFoothills.Segments;
                Assert.Less((hills.Vertices[first] - hills.Vertices[last]).Length, 1e-3f, $"row {r} closes");
                AssertSame(colors[first], colors[last], 0f, $"row {r} has one colour at the seam");
            }

            float lowest = float.MaxValue, highest = float.MinValue;
            for (float azimuth = 0f; azimuth < 360f; azimuth += 0.5f)
            {
                float crest = SkyFoothills.Crest(azimuth);
                lowest = Math.Min(lowest, crest);
                highest = Math.Max(highest, crest);
            }

            Assert.Greater(lowest, SkyFoothills.HazeLine + 1f, "every hill stands clear of the haze");
            Assert.Greater(highest - lowest, 1.5f, "a skyline, not a wall");
        }

        [Test]
        public void Foothills_LeaveSkyAhead()
        {
            int ahead = 0, farRangeShows = 0;
            for (int c = 0; c < SkyFoothills.Segments; c++)
            {
                float azimuth = SkyFoothills.ColumnAzimuth(c);
                float top = SkyFoothills.RowHeight(SkyFoothills.CrestRow, c);
                Assert.Less(top, 9f, $"column {c}: under the far ridges' cap all the way round");

                if (Math.Abs(WrapDegrees(azimuth)) > 60f) continue;
                Assert.Less(top, 7f, $"column {c} at azimuth {azimuth}: there is sky over the hills ahead");

                ahead++;
                if (SkyDome.RidgeCrest(0, azimuth) > top) farRangeShows++;
            }

            Assert.Greater(ahead, 90);
            Assert.Greater(farRangeShows, ahead / 2, "the far ranges still show over the hills ahead");
        }

        [Test]
        public void Foothills_StayUnderTheSettingSun()
        {
            // The hills turn as the rider crosses the mountain, so the sun has to clear the
            // highest of them wherever it is, not only the one below it
            SkyMesh hills = SkyFoothills.Build();
            float highest = float.MinValue;
            foreach (Vec3 v in hills.Vertices) highest = Math.Max(highest, AboveHorizon(v));

            int seen = 0;
            for (int k = 0; k <= 200; k++)
            {
                float km = 6f + k * 0.02f;
                SkyState sky = SkyModel.Evaluate(km, true);
                if (SkyDome.DiscAlpha(sky, 1f) <= 0f) continue;

                seen++;
                float lowerEdge = AboveHorizon(SkyDome.TowardLight(sky)) - SkyDome.DiscRadius(sky);
                Assert.Greater(lowerEdge, highest + 1f, $"at {km} km the whole sun stands clear over the hills");
            }

            Assert.Greater(seen, 150, "the sun is up for most of the way from 6 km to nightfall");

            // As the far-ridge test puts it: at 9.2 km the last of the sun stands over the hills below it
            Vec3 dusk = SkyDome.TowardLight(SkyModel.Evaluate(9.2f, true));
            Assert.Greater(AboveHorizon(dusk), SkyFoothills.Crest(Azimuth(dusk)));
        }

        [Test]
        public void Foothills_StayUnderTheMoonAndTheRisingSun()
        {
            // The moon from its rising to its setting, and the next sun from first light to well up.
            // Both are ahead of the rider, so the bunny slope, where the backdrop is not pitched
            // down ahead, is the hardest case
            SkyMesh hills = SkyFoothills.Build();
            float highest = float.MinValue;
            foreach (Vec3 v in hills.Vertices) highest = Math.Max(highest, AboveHorizon(v));

            int seen = 0;
            for (int k = 0; k <= (int)(50f * (DayCycle.DayKm + 1f - SkyModel.NightStartKm)); k++)
            {
                float km = SkyModel.NightStartKm + k * 0.02f;
                SkyState sky = SkyModel.Evaluate(km, true);
                if (SkyDome.DiscAlpha(sky, 1f) <= 0f) continue;

                seen++;
                float lowerEdge = AboveHorizon(SkyDome.TowardLight(sky)) - SkyDome.DiscRadius(sky);
                Assert.Greater(lowerEdge, highest + 1f, $"at {km} km the whole disc stands clear over the hills");
            }

            Assert.Greater(seen, 100, "the moon or the sun is up for most of the night and the sunrise");
        }

        [Test]
        public void TheTreeLine_IsASawTooth_AndLowHillsAreWoodedToTheTop()
        {
            SkyState noon = SkyModel.Evaluate(4.5f, true);
            int teeth = 0, wooded = 0, capped = 0;

            for (int c = 0; c < SkyFoothills.Segments; c++)
            {
                float crest = SkyFoothills.Crest(SkyFoothills.ColumnAzimuth(c));
                float forest = SkyFoothills.ForestTop(c);
                float top = SkyFoothills.RowHeight(SkyFoothills.CrestRow, c);

                Assert.Greater(forest, SkyFoothills.HazeLine, $"column {c}");
                Assert.LessOrEqual(forest, SkyFoothills.TreeLine + SkyFoothills.TreeTip + 1e-4f, $"column {c}: no trees above the tree line");
                Assert.GreaterOrEqual(top, crest - 1e-5f, $"column {c}: the skyline is the crest...");
                Assert.LessOrEqual(top, crest + SkyFoothills.TreeTip + 1e-4f, $"column {c}: ...give or take a tree tip");

                // An even column's trees stand a tip taller than the odd column's beside it
                if (c % 2 == 0)
                {
                    float next = SkyFoothills.Crest(SkyFoothills.ColumnAzimuth(c + 1));
                    if (crest >= SkyFoothills.TreeLine + 0.2f && next >= SkyFoothills.TreeLine + 0.2f)
                    {
                        Assert.AreEqual(SkyFoothills.TreeTip, forest - SkyFoothills.ForestTop(c + 1), 1e-4f, $"columns {c} and {c + 1}");
                        teeth++;
                    }
                }

                SkyColor treeTop = SkyFoothills.FoothillColor(noon, SkyFoothills.ForestRow, c, 1f);
                if (SkyFoothills.IsWoodedToTheTop(c))
                {
                    wooded++;
                    Assert.Less(crest, SkyFoothills.TreeLine + SkyFoothills.WoodedMargin, $"column {c}");
                    for (int r = SkyFoothills.RockRow; r < SkyFoothills.Rows; r++)
                    {
                        AssertSame(treeTop, SkyFoothills.FoothillColor(noon, r, c, 1f), 0f, $"column {c} row {r} is forest to the top");
                        Assert.AreEqual(Math.Max(crest, forest), SkyFoothills.RowHeight(r, c), 1e-5f, $"column {c} row {r} sits on the top");
                    }
                }
                else
                {
                    capped++;
                    Assert.Greater(SkyFoothills.RowHeight(SkyFoothills.RockRow, c), forest, $"column {c}: rock above the trees");
                    Assert.Greater(Luminance(SkyFoothills.FoothillColor(noon, SkyFoothills.CrestRow, c, 1f)), Luminance(treeTop) + 0.3f,
                        $"column {c}: snow on the crest");
                }
            }

            Assert.Greater(teeth, 20, "a saw-tooth of tips along the tree line");
            Assert.Greater(wooded, SkyFoothills.Segments / 10, "some hills are wooded to the top");
            Assert.Greater(capped, SkyFoothills.Segments / 10, "and some rise into rock and snow");
        }

        [Test]
        public void TheHighCrests_AreJaggedPeaks()
        {
            int peaks = 0, sharp = 0;
            for (int c = 0; c < SkyFoothills.Segments; c++)
            {
                float here = SkyFoothills.Crest(SkyFoothills.ColumnAzimuth(c));
                float left = SkyFoothills.Crest(SkyFoothills.ColumnAzimuth(c) - 2.5f), right = SkyFoothills.Crest(SkyFoothills.ColumnAzimuth(c) + 2.5f);
                float before = SkyFoothills.Crest(SkyFoothills.ColumnAzimuth(c - 1)), after = SkyFoothills.Crest(SkyFoothills.ColumnAzimuth(c + 1));
                if (SkyFoothills.IsWoodedToTheTop(c) || here < before || here <= after) continue;
                peaks++;
                if (here - Math.Max(left, right) > 0.4f) sharp++;
            }

            Assert.Greater(peaks, 40, "peaks all round");
            Assert.Greater(sharp, 15, "many of them pointed: well over the snow 2.5 degrees to either side");
        }

        #endregion

        #region Colours

        [Test]
        public void Foothills_RiseOutOfTheHaze()
        {
            foreach (float km in SampleKm)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                for (int c = 0; c < SkyFoothills.Segments; c++)
                {
                    AssertSame(sky.Horizon, SkyFoothills.FoothillColor(sky, SkyFoothills.FootRow, c, 1f), 0f, $"column {c}'s foot at {km} km");

                    float line = Distance(sky.Horizon, SkyFoothills.FoothillColor(sky, SkyFoothills.HazeRow, c, 1f));
                    float forest = Distance(sky.Horizon, SkyFoothills.FoothillColor(sky, SkyFoothills.ForestRow, c, 1f));
                    Assert.Greater(forest, line, $"column {c} at {km} km stands out more above the haze line");
                }
            }
        }

        [Test]
        public void TheHazeLine_IsTheHorizonsColour_DayNightAndStorm()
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
            var colors = new SkyColor[SkyFoothills.Rows * Columns];
            int line = SkyFoothills.HazeRow * Columns;

            for (int k = 0; k <= 72; k++)
            {
                // Every half kilometre from dawn at the top through three days and nights
                float km = k * 0.5f;
                SkyState fair = SkyModel.Evaluate(km, true);

                foreach (float storm in new[] { 0f, 0.5f, 1f })
                {
                    SkyState sky = SkyDome.Overcast(fair, SkyColor.Lerp(fair.Horizon, fog, storm), storm);
                    float clear = 1f - storm;
                    SkyFoothills.ColorFoothills(sky, clear, colors);

                    for (int s = 0; s < Columns; s++)
                    {
                        string where = $"column {s} at {km} km, storm {storm}";
                        AssertSame(sky.Horizon, colors[line + s], 1e-6f, where);
                        AssertSame(sky.Horizon, SkyFoothills.FoothillColor(sky, SkyFoothills.HazeRow, s, clear), 1e-6f, where);
                    }
                }
            }
        }

        [Test]
        public void AStorm_HidesTheFoothills()
        {
            var fog = new SkyColor(0.6f, 0.6f, 0.62f);
            var colors = new SkyColor[SkyFoothills.Rows * Columns];

            foreach (float km in SampleKm)
            {
                SkyState storm = SkyDome.Overcast(SkyModel.Evaluate(km, true), fog, 1f);
                SkyFoothills.ColorFoothills(storm, 0f, colors);
                for (int i = 0; i < colors.Length; i++)
                {
                    AssertSame(fog, colors[i], 1e-6f, $"vertex {i} at {km} km");
                }
            }

            // In fair weather they are there
            SkyState fair = SkyModel.Evaluate(4.5f, true);
            SkyFoothills.ColorFoothills(fair, 1f, colors);
            float most = 0f;
            foreach (SkyColor c in colors) most = Math.Max(most, Distance(fair.Horizon, c));
            Assert.Greater(most, 0.3f);
        }

        [Test]
        public void Foothills_AreGreenByDay()
        {
            // Row 2, the forest standing clear of the haze (row 1 is all haze by design), in
            // every column, however it is shaded
            for (int k = 0; k <= (int)(20f * (DayCycle.DayKm + 8f)); k++)
            {
                // The first day, and the second from its morning key on (before that the sun is
                // only just up and the hills are still in the night's colours)
                float km = k * 0.05f;
                float day = DayCycle.DayKmAt(km);
                if (day > 8.001f || (km >= DayCycle.DayKm && day < 0.999f)) continue;
                SkyState sky = SkyModel.Evaluate(km, true);

                for (int c = 0; c < SkyFoothills.Segments; c++)
                {
                    SkyColor forest = SkyFoothills.FoothillColor(sky, SkyFoothills.ForestRow, c, 1f);
                    float hue = Hue(forest);
                    if (day <= 7.501f)
                    {
                        Assert.That(hue, Is.InRange(60f, 170f), $"column {c} at {km} km: green, not teal or brown");
                        Assert.GreaterOrEqual(Saturation(forest), 0.20f, $"column {c} at {km} km: green, not grey");
                    }
                    else
                    {
                        Assert.GreaterOrEqual(hue, 50f, $"column {c} at {km} km: olive in the dusk, not red");
                    }
                }
            }
        }

        [Test]
        public void Foothills_AreDarkAtNight()
        {
            foreach (float km in new[]
            {
                10.6f, 11f, DayCycle.DayKm - 0.6f, DayCycle.DayKm - 0.45f, DayCycle.DayKm + 10.6f, DayCycle.DayKm + 11f, 2f * DayCycle.DayKm - 0.6f
            })
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                for (int c = 0; c < SkyFoothills.Segments; c++)
                {
                    float luminance = Luminance(SkyFoothills.FoothillColor(sky, SkyFoothills.ForestRow, c, 1f));
                    Assert.Less(luminance, 0.15f, $"column {c} at {km} km");
                }
            }
        }

        [Test]
        public void Foothills_AreForest_MottledButNotStriped()
        {
            // Under a plain white light and a black haze a row shows its own colour, only dimmed
            // by its haze, so the forest's colour can be read off it directly
            var white = new SkyState
            {
                Ambient = new SkyColor(1f, 1f, 1f),
                LightColor = new SkyColor(1f, 1f, 1f),
                LightIntensity = 0f,
                Horizon = new SkyColor(0f, 0f, 0f)
            };

            float lightest = 0f, darkest = 2f, clearOfHaze = -1f;

            for (int c = 0; c < SkyFoothills.Segments; c++)
            {
                SkyColor ground = SkyFoothills.FoothillColor(white, SkyFoothills.ForestRow, c, 1f);
                float shade = SkyFoothills.Shade(c);
                Assert.That(shade, Is.InRange(1f - SkyFoothills.ShadeSpread, 1f + SkyFoothills.ShadeSpread), $"column {c}");
                lightest = Math.Max(lightest, shade);
                darkest = Math.Min(darkest, shade);

                // A lighter or darker green, never another colour: one factor for every channel
                float factor = ground.G / SkyFoothills.ForestAlbedo.G;
                Assert.AreEqual(SkyFoothills.ForestAlbedo.R * factor, ground.R, 1e-5f, $"column {c}");
                Assert.AreEqual(SkyFoothills.ForestAlbedo.B * factor, ground.B, 1e-5f, $"column {c}");

                // ...and that factor is the column's shade, under the same haze in every column
                float haze = factor / shade;
                if (clearOfHaze < 0f) clearOfHaze = haze;
                Assert.AreEqual(clearOfHaze, haze, 1e-5f, $"column {c}");
            }

            Assert.Greater(lightest - darkest, 0.1f, "the forest is mottled, not one flat green");
            Assert.LessOrEqual(SkyFoothills.ShadeSpread, 0.1f, "...and not striped: neighbouring columns differ by a fifth at most");
        }

        [Test]
        public void FoothillColours_MatchTheModelAtEveryVertex()
        {
            var colors = new SkyColor[SkyFoothills.Build().Vertices.Length];

            foreach (float km in new[] { 0f, 4.5f, 8.5f, 11f, DayCycle.DayKm + 0.2f })
            {
                foreach (float clear in new[] { 1f, 0.4f })
                {
                    SkyState sky = SkyModel.Evaluate(km, true);
                    SkyFoothills.ColorFoothills(sky, clear, colors);

                    for (int r = 0; r < SkyFoothills.Rows; r++)
                    {
                        for (int s = 0; s < Columns; s += 3)
                        {
                            AssertSame(SkyFoothills.FoothillColor(sky, r, s, clear), colors[r * Columns + s], 1e-6f,
                                $"row {r}, column {s} at {km} km, clear {clear}");
                        }
                    }
                }
            }

            // A short buffer is filled as far as it goes, not overrun, and no buffer is no harm
            SkyState noon = SkyModel.Evaluate(4.5f, true);
            var few = new SkyColor[10];
            Assert.DoesNotThrow(() => SkyFoothills.ColorFoothills(noon, 1f, few));
            Assert.DoesNotThrow(() => SkyFoothills.ColorFoothills(noon, 1f, null));
        }

        [Test]
        public void FoothillColours_StayInRange()
        {
            var colors = new SkyColor[SkyFoothills.Rows * Columns];

            for (int k = 0; k <= (int)(12f * DayCycle.DayKm); k++)
            {
                float km = k * 0.25f;
                SkyState sky = SkyModel.Evaluate(km, true);

                foreach (float clear in new[] { 0f, 0.5f, 1f })
                {
                    SkyFoothills.ColorFoothills(sky, clear, colors);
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

            SkyMesh hills = SkyFoothills.Build();
            Vec3 straightAhead = hills.Vertices[SkyFoothills.HazeRow * Columns];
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
        public void FoothillMesh_IsSound()
        {
            SkyMesh hills = SkyFoothills.Build();

            Assert.AreEqual(SkyFoothills.Rows * Columns, hills.Vertices.Length);
            Assert.AreEqual((SkyFoothills.Rows - 1) * SkyFoothills.Segments * 2, hills.Triangles.Length / 3);
            Assert.AreEqual(0, hills.Triangles.Length % 3);
            Assert.IsNull(hills.Alpha, "solid all over");

            foreach (int index in hills.Triangles)
            {
                Assert.That(index, Is.InRange(0, hills.Vertices.Length - 1));
            }

            foreach (Vec3 v in hills.Vertices)
            {
                Assert.IsFalse(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z));
                Assert.AreEqual(1f, v.Length, 1e-4f);
            }

            for (int s = 0; s < Columns; s++)
            {
                float azimuth = SkyFoothills.ColumnAzimuth(s);
                Assert.Less(Elevation(hills.Vertices[s]), SkyDome.HorizonTilt(azimuth), $"column {s}: the foot is below the slope's horizon");
                Assert.AreEqual(SkyFoothills.HazeLine, AboveHorizon(hills.Vertices[SkyFoothills.HazeRow * Columns + s]), 0.01f,
                    $"column {s}: the hills come out of the haze on the slope's horizon");

                for (int r = 1; r < SkyFoothills.Rows; r++)
                {
                    float below = Elevation(hills.Vertices[(r - 1) * Columns + s]);
                    float above = Elevation(hills.Vertices[r * Columns + s]);
                    Assert.GreaterOrEqual(above, below - 1e-4f, $"column {s}, row {r}: the hills never fold over");
                }
            }
        }

        #endregion
    }
}
