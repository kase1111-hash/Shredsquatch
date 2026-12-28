using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The far mountains (SkyRanges) and how distant land takes the light (SkyFacets): three rings of peaks with the summit
    /// behind the rider and sky over them ahead, a sunlit side and a shaded one that change with the hour, haze at the
    /// foot, and nothing of them in a storm.
    /// </summary>
    [TestFixture]
    public class SkyRangesTests
    {
        private static readonly float[] SampleKm =
        {
            0f, 1f, 2.5f, 4.5f, 6.5f, 8f, 9.5f, 10f, 10.2f, 11f, DayCycle.DayKm - 0.5f, DayCycle.DayKm, DayCycle.DayKm + 0.2f, DayCycle.DayKm + 1f,
            DayCycle.DayKm + 10f, 2f * DayCycle.DayKm + 0.5f
        };

        private static float Elevation(Vec3 direction) => MathF.Asin(Math.Max(-1f, Math.Min(1f, direction.Y))) * 180f / MathF.PI;

        private static float Azimuth(Vec3 direction) => MathF.Atan2(direction.X, direction.Z) * 180f / MathF.PI;

        private static float Above(Vec3 direction) => Elevation(direction) - SkyDome.HorizonTilt(Azimuth(direction));

        private static float Light(SkyColor c) => 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;

        private static float Distance(SkyColor a, SkyColor b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);

        [Test]
        public void Ranges_CloseTheRing_AndAreSkylines()
        {
            for (int layer = 0; layer < SkyRanges.Layers; layer++)
            {
                Assert.AreEqual(SkyRanges.Crest(layer, 0f), SkyRanges.Crest(layer, 360f), 1e-3f, $"layer {layer}");
                Assert.AreEqual(SkyRanges.Crest(layer, -90f), SkyRanges.Crest(layer, 270f), 1e-3f, $"layer {layer}");
                Assert.AreEqual(SkyRanges.Crest(layer, 359.99f), SkyRanges.Crest(layer, 0.01f), 0.05f, $"layer {layer}");

                float lowest = float.MaxValue, highest = float.MinValue;
                int peaks = 0;
                for (float azimuth = 0f; azimuth < 360f; azimuth += 0.25f)
                {
                    float crest = SkyRanges.Crest(layer, azimuth);
                    Assert.GreaterOrEqual(crest, SkyRanges.Lowest, $"layer {layer} at {azimuth}");
                    Assert.Less(crest, 30f, $"layer {layer} at {azimuth}");
                    lowest = Math.Min(lowest, crest);
                    highest = Math.Max(highest, crest);
                    if (crest > SkyRanges.Crest(layer, azimuth - 0.25f) && crest >= SkyRanges.Crest(layer, azimuth + 0.25f)) peaks++;
                }

                Assert.Greater(highest - lowest, 1.5f, $"layer {layer} is a skyline, not a wall");
                Assert.Greater(peaks, 18, $"layer {layer} has peaks all round");
            }
        }

        [Test]
        public void TheSummit_StandsBehindTheRider()
        {
            float behind = SkyRanges.Crest(0, 180f);
            for (float azimuth = -120f; azimuth <= 120f; azimuth += 1f) Assert.Less(SkyRanges.Crest(0, azimuth), behind - 5f, $"at azimuth {azimuth}");
            for (float azimuth = 0f; azimuth < 360f; azimuth += 1f) Assert.LessOrEqual(SkyRanges.Crest(0, azimuth), behind, $"at azimuth {azimuth}");

            // Ahead, the far ranges stay in the lower sky: there is sky above them to ride into
            float highest = 0f;
            for (float azimuth = -60f; azimuth <= 60f; azimuth += 1f)
            {
                for (int layer = 0; layer < SkyRanges.Layers; layer++)
                {
                    float crest = SkyRanges.Crest(layer, azimuth);
                    Assert.Less(crest, SkyRanges.HighestAhead, $"layer {layer} at azimuth {azimuth}");
                    highest = Math.Max(highest, crest);
                }
            }
            Assert.Greater(highest, 7.5f, "and yet they are mountains");
        }

        [Test]
        public void TheMesh_ReachesFromOutOfSightToItsSkylines_AndAPhoneHasHalfOfIt()
        {
            SkyFacets full = SkyRanges.Build(false), light = SkyRanges.Build(true);
            Assert.That(full.TriangleCount, Is.InRange(3000, 6000));
            Assert.LessOrEqual(light.TriangleCount, full.TriangleCount * 0.55f);

            foreach (SkyFacets ranges in new[] { full, light })
            {
                SkyMesh mesh = ranges.Mesh;
                Assert.AreEqual(ranges.VertexCount, mesh.Vertices.Length);
                Assert.Less(mesh.Vertices.Length, 65000);
                foreach (int i in mesh.Triangles) Assert.That(i, Is.InRange(0, mesh.Vertices.Length - 1));

                var top = new float[72];
                bool foot = false;
                for (int v = 0; v < mesh.Vertices.Length; v++)
                {
                    Vec3 at = mesh.Vertices[v];
                    Assert.AreEqual(1f, at.Length, 1e-4f, $"point {v}");
                    float above = Above(at);
                    int sector = ((int)MathF.Floor(Azimuth(at) / 5f) + 72) % 72;
                    top[sector] = Math.Max(top[sector], above);
                    if (above < SkyRanges.Foot + 0.1f)
                    {
                        // Out of sight on the steepest slope the backdrop is pitched for, too
                        foot = true;
                        foreach (float grade in new[] { 0.10f, SkyModel.MainGrade, 0.30f, 0.46f })
                        {
                            Vec3 pitched = SkyDome.Pitch(at, SkyDome.TiltFor(grade));
                            Assert.Less(Elevation(pitched), SkyDome.HorizonTilt(Azimuth(pitched), grade), $"grade {grade}, point {v}");
                        }
                    }

                    // All that lies at the horizon or under it is haze
                    if (above <= 0f) Assert.AreEqual(1f, ranges.HazeOf(v), 1e-4f, $"point {v}, {above} up");
                }
                Assert.IsTrue(foot);
                for (int s = 0; s < 72; s++) Assert.Greater(top[s], 1.2f, $"mountains all round: sector {s}");

                // The points on a range's skyline are on it
                float summit = 0f;
                foreach (Vec3 v in mesh.Vertices) summit = Math.Max(summit, Above(v));
                Assert.AreEqual(Above(SkyDome.Direction(SkyRanges.Crest(0, 180f), 180f)), summit, 0.05f);
            }
        }

        [Test]
        public void TheFootIsTheHorizonsColour_AndAStormHidesThemAll()
        {
            SkyFacets ranges = SkyRanges.Build(false);
            var colors = new SkyColor[ranges.VertexCount];
            var fog = new SkyColor(0.6f, 0.6f, 0.62f);
            foreach (float km in SampleKm)
            {
                SkyState sky = SkyModel.Evaluate(km, true);
                ranges.Paint(sky, 1f, colors);
                float most = 0f;
                for (int v = 0; v < colors.Length; v++)
                {
                    Assert.That(Math.Min(colors[v].R, Math.Min(colors[v].G, colors[v].B)), Is.GreaterThanOrEqualTo(0f));
                    Assert.That(Math.Max(colors[v].R, Math.Max(colors[v].G, colors[v].B)), Is.LessThanOrEqualTo(1f));
                    if (ranges.HazeOf(v) >= 1f) Assert.AreEqual(0f, Distance(sky.Horizon, colors[v]), 0f, $"point {v} at {km} km");
                    most = Math.Max(most, Distance(sky.Horizon, colors[v]));
                }
                Assert.Greater(most, 0.12f, $"at {km} km they stand out of the haze");

                ranges.Paint(SkyDome.Overcast(sky, fog, 1f), 0f, colors);
                foreach (SkyColor c in colors) Assert.AreEqual(0f, Distance(fog, c), 1e-6f, $"a storm at {km} km");
            }

            // A short buffer is filled as far as it goes, and no buffer is no harm
            Assert.DoesNotThrow(() => ranges.Paint(SkyModel.Evaluate(4f, true), 1f, new SkyColor[10]));
            Assert.DoesNotThrow(() => ranges.Paint(SkyModel.Evaluate(4f, true), 1f, null));
        }

        [Test]
        public void ANearerRange_StandsOutMore_ThanTheOneBehindIt()
        {
            // The mesh holds them one after the other, the farthest first, with 24, 30 and 36 peaks
            SkyFacets ranges = SkyRanges.Build(false);
            int[] end = { ranges.VertexCount * 24 / 90, ranges.VertexCount * 54 / 90, ranges.VertexCount };
            float before = 1f;
            for (int layer = 0, v = 0; layer < SkyRanges.Layers; layer++)
            {
                float least = 1f;
                for (; v < end[layer]; v++) least = Math.Min(least, ranges.HazeOf(v));
                Assert.Less(least, before - 0.05f, $"layer {layer}");
                before = least;
            }
        }

        [Test]
        public void APeak_HasALitSideAndAShadedOne_AndTheyChangeWithTheSun()
        {
            // Two faces of one snowy peak straight ahead, one to each side, and one that lies up to the sky
            var snow = SkyRanges.SnowAlbedo;
            var peak = new SkyFacets();
            int left = peak.AddFace(snow, 0f, -0.7f, 0.5f, 0.5f), right = peak.AddFace(snow, 0f, 0.7f, 0.5f, 0.5f), up = peak.AddFace(snow, 0f, 0f, 1f, 0.2f);
            peak.Point(left, 5f, -1f, 0f);
            peak.Point(right, 5f, 1f, 0f);
            peak.Point(up, 5f, 0f, 0f);
            var colors = new SkyColor[3];

            // The sun is on the left all day, and the moon is
            foreach (float km in new[] { 0f, 2f, 4.5f, 7f, 8.5f, 12f })
            {
                peak.Paint(SkyModel.Evaluate(km, true), 1f, colors);
                Assert.Greater(Light(colors[0]), Light(colors[1]) + 0.02f, $"the left face is the lit one at {km} km");
                Assert.Greater(Light(colors[2]), Light(colors[1]), $"the sky lights what looks up at {km} km");
            }

            // With the light on the other side it is the other one
            SkyState other = SkyModel.Evaluate(4.5f, true);
            other.LightAzimuth = -other.LightAzimuth;
            peak.Paint(other, 1f, colors);
            Assert.Greater(Light(colors[1]), Light(colors[0]) + 0.05f);
        }

        [Test]
        public void ALowSun_SetsTheHighSnowAglow()
        {
            var facets = new SkyFacets();
            int plain = facets.AddFace(SkyRanges.SnowAlbedo, 0f, -0.7f, 0.5f, 0.5f), high = facets.AddFace(SkyRanges.SnowAlbedo, 0f, -0.7f, 0.5f, 0.5f, 1f);
            facets.Point(plain, 3f, 0f, 0f);
            facets.Point(high, 6f, 0f, 0f);
            var colors = new SkyColor[2];

            facets.Paint(SkyModel.Evaluate(8.8f, true), 1f, colors);
            Assert.Greater(colors[1].R, colors[0].R + 0.02f, "the peaks catch the last of the sun");
            Assert.Greater(colors[1].R - colors[1].B, colors[0].R - colors[0].B, "and it is red");

            facets.Paint(SkyModel.Evaluate(4.5f, true), 1f, colors);
            Assert.AreEqual(0f, Distance(colors[0], colors[1]), 1e-5f, "at midday there is no glow");
        }

        [Test]
        public void SomeOfThemIsSnow_AndSomeIsRock()
        {
            SkyFacets ranges = SkyRanges.Build(false);
            int snow = 0, rock = 0, snowLow = 0, rockLow = 0;
            for (int v = 0; v < ranges.VertexCount; v++)
            {
                if (ranges.HazeOf(v) >= 1f) continue;
                float albedo = ranges.AlbedoOf(v).G;
                bool high = Above(ranges.Mesh.Vertices[v]) > 3f;
                if (albedo > 0.9f) { if (high) snow++; else snowLow++; }
                else if (albedo < 0.45f) { if (high) rock++; else rockLow++; }
            }
            Assert.Greater(snow, 4 * rock, "the high ground is snow");
            Assert.Greater(rock, 100, "with rock showing through");
            Assert.Greater(rockLow, snowLow, "and there is more rock below");
            Assert.Greater(snowLow, 1000, "with snow down there too");
        }
    }
}
