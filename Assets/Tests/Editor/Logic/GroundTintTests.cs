using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ground tint (GroundTint): palette coordinates for every chunk vertex, so the snow shows
    /// earth on steep ground, blue-white hollows, packed snow on the groomed runs and the forest
    /// floor under the trees, while plain open snow looks exactly as it always has.
    /// </summary>
    [TestFixture]
    public class GroundTintTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };

        // The scene's terrain: 256 m chunks of 65 x 65 vertices, heights in units of 50 m
        private const int Resolution = 65;
        private const double ChunkSize = 256;
        private const double HeightMultiplier = 50;
        private const double BaseGrade = 0.15;

        private static double Luminance(float r, float g, float b) => 0.2126 * r + 0.7152 * g + 0.0722 * b;

        #region The palette

        [Test]
        public void Neutral_IsTheSnowMaterial()
        {
            // Snow.mat's base colour, so untinted ground looks as it always has
            GroundTint.Texel(0, GroundTint.OpenRow, out float r, out float g, out float b);
            Assert.AreEqual(0.95f, r);
            Assert.AreEqual(0.97f, g);
            Assert.AreEqual(1.00f, b);

            // Flat open snow (the mountain's grade alone, no curvature beyond the base noise's, no
            // forest, not groomed) samples the centre of that texel exactly, in every zone and at
            // every grade of the course
            foreach (double z in new[] { 0.0, 600, 1999, 2000, 3500, 5000, 8000, 11000 })
            {
                foreach (double laplacian in new[] { 0.0, 0.0003, -0.0003 })
                {
                    Assert.AreEqual(0.5f / 8, GroundTint.U(GroundTint.Exposure(BaseGrade, laplacian, z, 0, 0)), $"z {z}, laplacian {laplacian}");
                    Assert.AreEqual(0.5f / 8, GroundTint.U(GroundTint.Exposure(CourseMap.Grade(z), laplacian, z, 0, 0)), $"z {z}, laplacian {laplacian}");
                    Assert.AreEqual(1.5f / 4, GroundTint.V(GroundTint.Tone(0, laplacian, 0)), $"z {z}, laplacian {laplacian}");
                }
            }
            Assert.AreEqual(0.5f / 8, GroundTint.PlainU);
            Assert.AreEqual(1.5f / 4, GroundTint.PlainV);
        }

        [Test]
        public void SteepGround_ShowsEarth()
        {
            // Chute walls and landings are bare from the Forest zone on, as steep beyond the course's
            // own grade there as they were beyond the old 0.15...
            foreach (double z in new[] { 2300.0, 3500, 4700, 5300, 8000 })
            {
                foreach (double slope in new[] { 0.55, 0.6, 0.72, 1.2 })
                {
                    double steep = slope + GroundTint.SteepShift(z);
                    Assert.AreEqual(1.0, GroundTint.Exposure(steep, 0, z, 0, 0), 1e-12, $"slope {steep} at z {z}");
                    Assert.AreEqual(7.5f / 8, GroundTint.U(GroundTint.Exposure(steep, 0, z, 0, 0)), 1e-6f);
                }
            }

            // ...and mostly bare in the gentle Tutorial zone
            Assert.AreEqual(GroundTint.RockTutorial, GroundTint.Exposure(0.6, 0, 1000, 0, 0), 1e-12);

            // Gentler ground keeps its snow unless it is a sharp crest
            foreach (double z in new[] { 600.0, 3000, 7000 })
            {
                foreach (double slope in new[] { 0.0, 0.15, 0.25, 0.30 })
                {
                    foreach (double laplacian in new[] { 0.2, 0.0175, 0.0, -GroundTint.CurveFrom })
                    {
                        Assert.AreEqual(0.0, GroundTint.Exposure(slope, laplacian, z, 0, 0), $"slope {slope}, laplacian {laplacian}, z {z}");
                    }
                }
            }

            // A chute's rim shows a little earth, a roller's crest less
            Assert.AreEqual(GroundTint.CrestExposure, GroundTint.Exposure(BaseGrade, -0.125, 3000, 0, 0), 1e-12);
            double roller = GroundTint.Exposure(BaseGrade, -0.0175, 3000, 0, 0);
            Assert.That(roller, Is.GreaterThan(0.2).And.LessThanOrEqualTo(GroundTint.CrestExposure));

            // Ice has its own material: no earth on it
            Assert.AreEqual(0.0, GroundTint.Exposure(0.7, -0.1, 9500, 0, 1));
        }

        [Test]
        public void SteepShift_FollowsTheGrade()
        {
            // The earth's thresholds move up with the course's grade: not on the bunny slope, by the
            // main slope's 0.08 past it, and never faster down the slope than MaxShiftPerMetre
            Assert.AreEqual(0.0, GroundTint.SteepShift(0));
            Assert.AreEqual(0.0, GroundTint.SteepShift(CourseMap.BunnyEndZ), 1e-12);
            Assert.AreEqual(0.08, GroundTint.SteepShift(3000), 1e-12);

            double fastest = 0;
            for (double z = 0; z <= 30000; z += 0.25)
            {
                double rate = Math.Abs(GroundTint.SteepShift(z + 0.01) - GroundTint.SteepShift(z)) / 0.01;
                fastest = Math.Max(fastest, rate);
                if (GroundTint.SteepShift(z) < -1e-12) Assert.Fail($"the thresholds sink below the bunny slope's at z {z}");
            }
            Assert.LessOrEqual(fastest, GroundTint.MaxShiftPerMetre);
            Assert.Greater(fastest, 0.5 * GroundTint.MaxShiftPerMetre, "the bound is near the fastest change");
        }

        [Test]
        public void CouloirRock_ShowsBare()
        {
            // The couloir's rock faces are bare earth whatever their slope, and its gully floors keep
            // their snow, from world positions as TerrainGenerator.GenerateHeightMap makes them
            var s = new TerrainFeatureSettings();
            const int seed = 42;
            var uv = new float[2 * Resolution * Resolution];
            int span = Resolution - 1;
            double spacing = ChunkSize / span;
            int rock = 0, floor = 0;
            int top = CourseRows.First(CourseSection.Couloir);
            foreach ((int cx, int cz) in new[] { (2, top + 3), (0, top + 3), (-1, top + 4) })
            {
                GroundTint.Build(seed, s, cx, cz, ChunkSize, Apron(seed, s, cx, cz), HeightMultiplier, Grove, uv);
                int i = 0;
                for (int y = 0; y < Resolution; y++)
                {
                    double wz = (cz * span + y) * spacing - ChunkSize * 0.5;
                    Assert.AreEqual(CourseSection.Couloir, CourseMap.SectionAt(wz), $"z {wz}");
                    for (int x = 0; x < Resolution; x++, i++)
                    {
                        double wx = (cx * span + x) * spacing - ChunkSize * 0.5;

                        // Where a snow tunnel goes through the rock the chunk's snow is the tunnel's floor (SnowTunnelThroughTests)
                        if (CourseMap.CouloirRock(seed, wx, wz) >= GroundTint.CouloirRockTo && !SnowTunnelThrough.InSlot(seed, wx, wz))
                        {
                            rock++;
                            Assert.AreEqual(7.5f / 8, uv[2 * i], 1e-6f, $"rock at ({wx}, {wz})");
                        }

                        // A vertex whose neighbours are all on the floor too: the snow of the gully
                        bool onFloor = true;
                        for (int k = -1; k <= 1 && onFloor; k++)
                        {
                            for (int m = -1; m <= 1; m++)
                            {
                                if (CourseMap.CouloirWall(seed, wx + k * spacing, wz + m * spacing) > 0) { onFloor = false; break; }
                            }
                        }
                        if (onFloor)
                        {
                            floor++;
                            Assert.AreEqual(GroundTint.PlainU, uv[2 * i], 1e-6f, $"floor at ({wx}, {wz})");
                        }
                    }
                }
            }
            Assert.Greater(rock, 200, "rock faces");
            Assert.Greater(floor, 200, "gully floors");
        }

        [Test]
        public void GroomedSnow_IsPackedNotBare()
        {
            foreach (double z in new[] { 600.0, 3000, 7000 })
            {
                foreach (double slope in new[] { 0.15, 0.45, 0.8 })
                {
                    foreach (double laplacian in new[] { -0.2, -0.0175, 0.0, 0.2 })
                    {
                        Assert.AreEqual(0.0, GroundTint.Exposure(slope, laplacian, z, 1, 0), $"slope {slope}, laplacian {laplacian}");
                        Assert.AreEqual(0.0, GroundTint.Tone(0, laplacian, 1), $"laplacian {laplacian}");
                    }
                }
            }
            Assert.AreEqual(0.5f / 8, GroundTint.U(0));
            Assert.AreEqual(0.5f / 4, GroundTint.V(0));

            // Hollows go the same way, toward the packed row
            Assert.AreEqual(0.0, GroundTint.Tone(0, 0.125, 0), 1e-12);
        }

        [Test]
        public void ForestFloor_IsDarkerAndCool_NeverGreen()
        {
            // Snow in the trees' shade: darker than the open snow and cool, blue over green over
            // red. A green-grey snow under the warm morning sun reads as a field of grass
            GroundTint.Texel(0, GroundTint.FloorRow, out float r, out float g, out float b);
            GroundTint.Texel(0, GroundTint.OpenRow, out float openR, out float openG, out float openB);
            Assert.Less(Luminance(r, g, b), Luminance(openR, openG, openB) - 0.10);
            Assert.Greater(b, g);
            Assert.Greater(g, r);

            // The forest's edge lies between the two, as cool
            GroundTint.Texel(0, GroundTint.EdgeRow, out float edgeR, out float edgeG, out float edgeB);
            Assert.Less(Luminance(edgeR, edgeG, edgeB), Luminance(openR, openG, openB));
            Assert.Greater(Luminance(edgeR, edgeG, edgeB), Luminance(r, g, b));
            Assert.Greater(edgeB, edgeG);
            Assert.Greater(edgeG, edgeR);

            // Where the snow thins under the trees, needle litter and earth: brown, red over green
            // over blue, from the first exposed column on
            foreach (int row in new[] { GroundTint.EdgeRow, GroundTint.FloorRow })
            {
                for (int column = 2; column < GroundTint.Columns; column++)
                {
                    GroundTint.Texel(column, row, out float lr, out float lg, out float lb);
                    Assert.Greater(lr, lg, $"row {row}, column {column}");
                    Assert.Greater(lg, lb, $"row {row}, column {column}");
                }
            }

            // A full forest takes the tone to the floor's row, half of one to the edge's
            Assert.AreEqual(3.5f / 4, GroundTint.V(GroundTint.Tone(1, 0, 0)), 1e-6f);
            Assert.AreEqual(2.0 / 3, GroundTint.Tone(0.5, 0, 0), 1e-12);
        }

        [Test]
        public void ExposureRamps_DarkenMonotonically()
        {
            for (int row = 0; row < GroundTint.Rows; row++)
            {
                GroundTint.Texel(0, row, out float r0, out float g0, out float b0);
                for (int column = 1; column < GroundTint.Columns; column++)
                {
                    GroundTint.Texel(column, row, out float r, out float g, out float b);
                    Assert.Less(Luminance(r, g, b), Luminance(r0, g0, b0), $"row {row}, column {column}");
                    Assert.LessOrEqual(r, r0, $"row {row}, column {column}");
                    Assert.LessOrEqual(g, g0, $"row {row}, column {column}");
                    Assert.LessOrEqual(b, b0, $"row {row}, column {column}");
                    r0 = r;
                    g0 = g;
                    b0 = b;
                }
            }
        }

        [Test]
        public void Texels_InRange()
        {
            for (int row = 0; row < GroundTint.Rows; row++)
            {
                for (int column = 0; column < GroundTint.Columns; column++)
                {
                    GroundTint.Texel(column, row, out float r, out float g, out float b);
                    foreach (float channel in new[] { r, g, b })
                    {
                        Assert.That(channel, Is.InRange(0f, 1f), $"row {row}, column {column}");
                    }
                }
            }

            // The columns between the anchors blend them
            GroundTint.Texel(1, GroundTint.OpenRow, out float midR, out _, out _);
            Assert.AreEqual(0.5f * (0.95f + 0.91f), midR, 1e-6f);

            Assert.Throws<ArgumentOutOfRangeException>(() => GroundTint.Texel(-1, 0, out _, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => GroundTint.Texel(GroundTint.Columns, 0, out _, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => GroundTint.Texel(0, -1, out _, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => GroundTint.Texel(0, GroundTint.Rows, out _, out _, out _));

            // Coordinates stay on the texel centres at either end, whatever comes in
            Assert.AreEqual(GroundTint.U(0), GroundTint.U(-3));
            Assert.AreEqual(GroundTint.U(0), GroundTint.U(double.NaN));
            Assert.AreEqual(GroundTint.U(1), GroundTint.U(4));
            Assert.AreEqual(GroundTint.V(0), GroundTint.V(-1));
            Assert.AreEqual(GroundTint.V(1), GroundTint.V(9));
        }

        [Test]
        public void Tint_IsContinuous()
        {
            // A Lipschitz bound on every input, from the steepest part of each smoothstep (1.5 over
            // its width), so neighbouring vertices never jump from one colour to another
            double slopeBound = 1.5 / (GroundTint.SteepTo - GroundTint.SteepFrom) * GroundTint.RockExtreme;
            double curveBound = 1.5 / (GroundTint.CurveTo - GroundTint.CurveFrom);
            double crestBound = GroundTint.CrestExposure * curveBound * GroundTint.RockExtreme;
            double zBound = 1.5 * (GroundTint.RockForest - GroundTint.RockTutorial) / 400 + slopeBound * GroundTint.MaxShiftPerMetre;

            for (int i = 0; i < 20000; i++)
            {
                double slope = 1.2 * TerrainFeatures.U01(3, i, 0, 1);
                double laplacian = 0.4 * (TerrainFeatures.U01(3, i, 0, 2) - 0.5);
                double z = 12000 * TerrainFeatures.U01(3, i, 0, 3);
                double groomed = TerrainFeatures.U01(3, i, 0, 4);
                double ice = TerrainFeatures.U01(3, i, 0, 5);
                double forest = TerrainFeatures.U01(3, i, 0, 6);
                double h = 1e-4;

                double e = GroundTint.Exposure(slope, laplacian, z, groomed, ice);
                Within(e, GroundTint.Exposure(slope + h, laplacian, z, groomed, ice), slopeBound * h, "exposure by slope");
                Within(e, GroundTint.Exposure(slope, laplacian + h * 0.01, z, groomed, ice), crestBound * h * 0.01, "exposure by curvature");
                Within(e, GroundTint.Exposure(slope, laplacian, z + h * 1000, groomed, ice), zBound * h * 1000, "exposure by z");
                Within(e, GroundTint.Exposure(slope, laplacian, z, groomed + h, ice), h, "exposure by grooming");
                Within(e, GroundTint.Exposure(slope, laplacian, z, groomed, ice + h), h, "exposure by ice");

                double t = GroundTint.Tone(forest, laplacian, groomed);
                Within(t, GroundTint.Tone(forest + h, laplacian, groomed), 2.0 / 3 * h, "tone by forest");
                Within(t, GroundTint.Tone(forest, laplacian + h * 0.01, groomed), curveBound / 3 * h * 0.01, "tone by curvature");
                Within(t, GroundTint.Tone(forest, laplacian, groomed + h), h / 3, "tone by grooming");
            }
        }

        private static void Within(double a, double b, double bound, string what)
        {
            if (Math.Abs(a - b) > bound * (1 + 1e-9) + 1e-12) Assert.Fail($"{what}: {a} to {b} is more than {bound}");
        }

        [Test]
        public void ForestDensity_IsSmoothAcrossZones()
        {
            // The trees each zone plants, well inside it
            Assert.AreEqual(GroundTint.TreesTutorial, GroundTint.ForestDensity(1000), 1e-12);
            Assert.AreEqual(GroundTint.TreesForest, GroundTint.ForestDensity(3500), 1e-12);
            Assert.AreEqual(GroundTint.TreesExtreme, GroundTint.ForestDensity(8000), 1e-12);

            // No step anywhere, the zone edges at 2 and 5 km included: no faster than the blends allow
            var curves = new Func<double, double>[] { GroundTint.ForestDensity, GroundTint.ZoneRock, GroundTint.BandCover };
            foreach (Func<double, double> curve in curves)
            {
                double bound = 1.5 * 0.7 / 400 * 0.5;
                double previous = curve(-200);
                for (double z = -199.5; z <= 12000; z += 0.5)
                {
                    double value = curve(z);
                    if (Math.Abs(value - previous) > bound + 1e-12) Assert.Fail($"{curve.Method.Name} steps {value - previous} at z {z}");
                    previous = value;
                }
                foreach (double edge in new[] { 2000.0, 5000 })
                {
                    Assert.AreEqual(curve(edge - 1e-6), curve(edge + 1e-6), 1e-8, $"{curve.Method.Name} at {edge}");
                }
            }
        }

        #endregion

        #region A chunk's tint

        [Test]
        public void Fallback_IsThePlainTexel()
        {
            // What a chunk gets when its tint cannot be built: one UV per vertex, every one on the
            // plain snow's texel, never the chunk's 0-1 grid
            var uv = new float[2 * Resolution * Resolution];
            for (int i = 0; i < uv.Length; i++) uv[i] = 0.9f;
            GroundTint.FillPlain(uv);

            Assert.AreEqual(2 * 4225, uv.Length);
            for (int i = 0; i < Resolution * Resolution; i++)
            {
                Assert.AreEqual(0.0625f, uv[2 * i], $"vertex {i}");
                Assert.AreEqual(0.375f, uv[2 * i + 1], $"vertex {i}");
            }

            // That is the centre of texel (0, OpenRow), the snow material's own colour
            Assert.AreEqual(0.5, GroundTint.PlainU * GroundTint.Columns, 1e-9);
            Assert.AreEqual(GroundTint.OpenRow + 0.5, GroundTint.PlainV * GroundTint.Rows, 1e-9);
            Assert.DoesNotThrow(() => GroundTint.FillPlain(null));
        }

        [Test]
        public void Build_Throws_OnAMisfitApron()
        {
            // The caller catches it and draws the plain snow
            var s = new TerrainFeatureSettings();
            var uv = new float[2 * Resolution * Resolution];
            Func<double, double, double> grove = (x, z) => 0.5;
            var apron = new float[Resolution + 2, Resolution + 2];

            Assert.Catch<ArgumentException>(() => GroundTint.Build(1, s, 0, 4, ChunkSize, null, HeightMultiplier, grove, uv));
            Assert.Catch<ArgumentException>(() => GroundTint.Build(1, s, 0, 4, ChunkSize, new float[Resolution, Resolution], HeightMultiplier, grove, uv));
            Assert.Catch<ArgumentException>(() => GroundTint.Build(1, s, 0, 4, ChunkSize, new float[Resolution + 2, Resolution + 1], HeightMultiplier, grove, uv));
            Assert.Catch<ArgumentException>(() => GroundTint.Build(1, s, 0, 4, ChunkSize, apron, HeightMultiplier, null, uv));
            Assert.Catch<ArgumentException>(() => GroundTint.Build(1, s, 0, 4, ChunkSize, apron, HeightMultiplier, grove, null));
            Assert.Catch<ArgumentException>(() => GroundTint.Build(1, s, 0, 4, ChunkSize, apron, HeightMultiplier, grove, new float[Resolution * Resolution]));
            Assert.Catch<ArgumentException>(() => GroundTint.Build(1, s, 0, 4, 0, apron, HeightMultiplier, grove, uv));
            Assert.DoesNotThrow(() => GroundTint.Build(1, s, 0, 4, ChunkSize, apron, HeightMultiplier, grove, uv));
        }

        private static bool StepRow(int seed, TerrainFeatureSettings s, double wx, double wz, double left, double right,
            double back, double front, double here, double spacing)
        {
            return CliffStep.InStep(seed, s, wx, wz, 0.1)
                || SnowEdge.IsBreak(left * HeightMultiplier, here * HeightMultiplier, right * HeightMultiplier, spacing)
                || SnowEdge.IsBreak(back * HeightMultiplier, here * HeightMultiplier, front * HeightMultiplier, spacing);
        }

        [Test]
        public void Build_MatchesThePointByPointTint()
        {
            // Build caches the run lookups per row; vertex by vertex it must say what the point
            // functions say, from world positions as TerrainGenerator.GenerateHeightMap makes them
            var s = new TerrainFeatureSettings();
            const int seed = 42;
            var chunks = new[] { (0, 0), (1, 3), (0, 8), (-1, 12), (2, 16), (-1, 20), (1, 20), (-2, 30), (0, 41) };
            var uv = new float[2 * Resolution * Resolution];
            int groomed = 0, banded = 0, treeRun = 0, iced = 0, bare = 0, forested = 0, hollow = 0, thicketFloor = 0, littered = 0, stepped = 0;

            foreach ((int cx, int cz) in chunks)
            {
                float[,] apron = Apron(seed, s, cx, cz);
                GroundTint.Build(seed, s, cx, cz, ChunkSize, apron, HeightMultiplier, Grove, uv);

                int span = Resolution - 1;
                double spacing = ChunkSize / span;
                int i = 0;
                for (int y = 0; y < Resolution; y++)
                {
                    double wz = (cz * span + y) * spacing - ChunkSize * 0.5;
                    for (int x = 0; x < Resolution; x++, i++)
                    {
                        double wx = (cx * span + x) * spacing - ChunkSize * 0.5;
                        // Summed in double, as Build sums them: the curvature is a small difference of
                        // large heights, and a sum in float would lose its last digits
                        double here = apron[x + 1, y + 1];
                        double left = apron[x, y + 1], right = apron[x + 2, y + 1];
                        double back = apron[x + 1, y], front = apron[x + 1, y + 2];
                        double gx = (right - left) * HeightMultiplier / (2 * spacing);
                        double gz = (front - back) * HeightMultiplier / (2 * spacing);
                        double slope = Math.Sqrt(gx * gx + gz * gz);
                        double laplacian = (left + right + back + front - 4 * here) * HeightMultiplier / (spacing * spacing);

                        // A vertical step's rows are plain snow under its cap, not a slope of earth
                        if (StepRow(seed, s, wx, wz, left, right, back, front, here, spacing))
                        {
                            slope = 0;
                            laplacian = 0;
                            stepped++;
                        }

                        double ice = GlacierLayout.IceAmount(seed, s, 0, wz);
                        bool cleared = RunLayout.ClearsTrees(seed, s, wx, wz) || ice > 0;
                        double band = GroundTint.ForestBand(seed, s, wx, wz);
                        double grove = 0, floor = 0, litter = 0;
                        if (!cleared)
                        {
                            grove = GroundTint.GroveShare * GroundTint.ForestDensity(wz) * Grove(wx, wz);
                            floor = GroundTint.ThicketFloor(seed, wx, wz, Grove, out litter);
                        }
                        double forest = Math.Max(Math.Max(grove, floor), GroundTint.BandCover(wz) * band);
                        double packed = GroundTint.Groomed(seed, s, wx, wz);
                        double e = GroundTint.Exposure(slope, laplacian, wz, packed, ice, litter);
                        double t = GroundTint.Tone(forest, laplacian, packed);

                        // A groomed run carries the comb in its U, but not a town's streets
                        double combed = CourseMap.SectionAt(wz) == CourseSection.Town ? 0 : packed * (1 - Math.Min(1, Math.Max(0, ice)));
                        Assert.AreEqual(GroundTint.Combed(GroundTint.U(e), combed), uv[2 * i], 1e-6f, $"U of chunk ({cx}, {cz}) vertex ({x}, {y})");
                        Assert.AreEqual(GroundTint.V(t), uv[2 * i + 1], 1e-6f, $"V of chunk ({cx}, {cz}) vertex ({x}, {y})");

                        if (packed > 0.5) groomed++;
                        if (band > 0.5) banded++;
                        if (cleared && RunLayout.KindOf(seed, s, RunLayout.TrackOf(wx), RunLayout.SegmentOf(wz)) == RunKind.TreeRun) treeRun++;
                        if (ice > 0) iced++;
                        if (e > 0.5) bare++;
                        if (grove > 0.25 && band <= 0 && floor <= 0) forested++;
                        if (floor > 0.5) thicketFloor++;
                        if (litter > 0.1 && e > 0.1) littered++;
                        if (laplacian > GroundTint.CurveTo) hollow++;
                    }
                }
            }

            // Every kind of ground came up
            Assert.Greater(groomed, 500, "groomed snow");
            Assert.Greater(banded, 500, "forest bands");
            Assert.Greater(treeRun, 100, "tree runs");
            Assert.Greater(iced, 500, "ice");
            Assert.Greater(bare, 20, "bare earth");
            Assert.Greater(forested, 500, "the groves' greyer snow");
            Assert.Greater(thicketFloor, 40, "thicket floors");
            Assert.Greater(littered, 5, "needle litter under the thickets");
            Assert.Greater(hollow, 20, "hollows");
            Assert.Greater(stepped, 20, "the rows of a cliff's step");
        }

        [Test]
        public void Build_AgreesAcrossChunkEdges()
        {
            // Two chunks that share an edge give its vertices the same coordinates, bit for bit
            var s = new TerrainFeatureSettings();
            var left = new float[2 * Resolution * Resolution];
            var right = new float[2 * Resolution * Resolution];
            int last = Resolution - 1;
            foreach (int seed in Seeds)
            {
                foreach ((int cx, int cz) in new[] { (-1, 8), (0, 20), (-2, 30), (1, 34) })
                {
                    GroundTint.Build(seed, s, cx, cz, ChunkSize, Apron(seed, s, cx, cz), HeightMultiplier, Grove, left);

                    GroundTint.Build(seed, s, cx + 1, cz, ChunkSize, Apron(seed, s, cx + 1, cz), HeightMultiplier, Grove, right);
                    for (int y = 0; y < Resolution; y++)
                    {
                        int a = y * Resolution + last, b = y * Resolution;
                        Assert.AreEqual(left[2 * a], right[2 * b], $"seed {seed}: U across x at chunk ({cx}, {cz}) row {y}");
                        Assert.AreEqual(left[2 * a + 1], right[2 * b + 1], $"seed {seed}: V across x at chunk ({cx}, {cz}) row {y}");
                    }

                    GroundTint.Build(seed, s, cx, cz + 1, ChunkSize, Apron(seed, s, cx, cz + 1), HeightMultiplier, Grove, right);
                    for (int x = 0; x < Resolution; x++)
                    {
                        int a = last * Resolution + x, b = x;
                        Assert.AreEqual(left[2 * a], right[2 * b], $"seed {seed}: U across z at chunk ({cx}, {cz}) column {x}");
                        Assert.AreEqual(left[2 * a + 1], right[2 * b + 1], $"seed {seed}: V across z at chunk ({cx}, {cz}) column {x}");
                    }
                }
            }
        }

        [Test]
        public void GroomedRuns_ArePacked_AndTheirBandsAreForestFloor()
        {
            var s = new TerrainFeatureSettings();
            int groomedSegments = 0, otherSegments = 0;
            foreach (int seed in Seeds)
            {
                for (int track = -3; track <= 3; track++)
                {
                    for (int segment = 1; segment < 24; segment++)
                    {
                        RunKind kind = RunLayout.KindOf(seed, s, track, segment);
                        double z = (segment + 0.37) * RunLayout.SegmentLength;
                        double centre = RunLayout.CentreX(seed, track, z);

                        if (kind == RunKind.Open || kind == RunKind.Fenced || kind == RunKind.Lit)
                        {
                            groomedSegments++;
                            foreach (int side in new[] { -1, 1 })
                            {
                                // Packed across the run, gone just past its edge
                                Assert.AreEqual(1.0, GroundTint.Groomed(seed, s, centre + side * 13.9, z), 1e-12);
                                Assert.AreEqual(0.0, GroundTint.Groomed(seed, s, centre + side * (RunLayout.HalfWidth + 1), z), 1e-12);
                                Assert.IsTrue(RunLayout.IsOnGroomedRun(seed, s, centre + side * 13.9, z));

                                // The bands' floor from BandNear to BandFar, none on the run's verge and margin
                                Assert.AreEqual(0.0, GroundTint.ForestBand(seed, s, centre + side * 18, z), 1e-12);
                                for (double d = GroundTint.BandNear; d <= GroundTint.BandFar; d += 2)
                                {
                                    Assert.AreEqual(1.0, GroundTint.ForestBand(seed, s, centre + side * d, z), 1e-9, $"band at {d} m");
                                }
                                Assert.AreEqual(0.0, GroundTint.ForestBand(seed, s, centre + side * 46, z), 1e-12);

                                // So the run is packed blue-white and its bands nearly the forest floor
                                double inBand = GroundTint.Tone(GroundTint.BandCover(z) * GroundTint.ForestBand(seed, s, centre + side * 30, z), 0, 0);
                                Assert.GreaterOrEqual(inBand, 0.8 - 1e-9);
                            }
                            Assert.AreEqual(0.0, GroundTint.Tone(0, 0, GroundTint.Groomed(seed, s, centre, z)), 1e-12);
                        }
                        else
                        {
                            // No packed snow and no bands beside a tree run or open mountain
                            otherSegments++;
                            for (double d = -60; d <= 60; d += 3)
                            {
                                Assert.AreEqual(0.0, GroundTint.Groomed(seed, s, centre + d, z), $"{kind} segment");
                                Assert.AreEqual(0.0, GroundTint.ForestBand(seed, s, centre + d, z), $"{kind} segment");
                            }
                        }
                    }
                }
            }
            Assert.Greater(groomedSegments, 50);
            Assert.Greater(otherSegments, 50);
        }

        #endregion

        [Test]
        public void ForestBands_AreTheOnesThatArePlanted()
        {
            // The tinted forest floor beside a groomed run and ForestLayout's band trees are one
            // band: the same distances from the run's centre and the same share of stations kept
            Assert.AreEqual(ForestLayout.BandNear, GroundTint.BandNear, "near edge");
            Assert.AreEqual(ForestLayout.BandFar, GroundTint.BandFar, "far edge");

            double stations = 100 / ((ForestLayout.StationMin + ForestLayout.StationMax) * 0.5);
            double everyStation = 2 * ForestLayout.BandRows * stations * (1 - ForestLayout.GladeShare);
            double[] kept = { GroundTint.BandTutorial, GroundTint.BandForest, GroundTint.BandExtreme };
            for (int zone = 0; zone < kept.Length; zone++)
            {
                Assert.AreEqual(ForestLayout.BandTreesPer100m(zone) / everyStation, kept[zone], 1e-12, $"zone {zone}");
            }
        }

        [Test]
        public void Thickets_StandOnTheirFloor_AndItStaysInTheirCell()
        {
            // The floor reaches past the thicket's trees but never out of its cell, so Build need
            // only look up the cell a vertex lies in
            Assert.Less(GroundTint.ThicketFloorFull, ForestLayout.ThicketRadius);
            Assert.Greater(GroundTint.ThicketFloorEdge, ForestLayout.ThicketRadius);
            Assert.LessOrEqual(GroundTint.ThicketFloorEdge, 0.2 * ForestLayout.ThicketCell);
            Assert.LessOrEqual(GroundTint.ThicketLitterEdge, GroundTint.ThicketFloorEdge);

            // The profile: whole at the heart, gone past the edge, smooth between
            Assert.AreEqual(1.0, GroundTint.ThicketProfile(0, out double heart), 1e-12);
            Assert.AreEqual(GroundTint.ThicketLitter, heart, 1e-12);
            Assert.AreEqual(0.0, GroundTint.ThicketProfile(GroundTint.ThicketFloorEdge, out double rim), 1e-12);
            Assert.AreEqual(0.0, rim, 1e-12);
            double floorBound = 1.5 / (GroundTint.ThicketFloorEdge - GroundTint.ThicketFloorFull);
            double litterBound = 1.5 * GroundTint.ThicketLitter / GroundTint.ThicketLitterEdge;
            for (double d = 0; d < 20; d += 0.05)
            {
                double f0 = GroundTint.ThicketProfile(d, out double l0);
                double f1 = GroundTint.ThicketProfile(d + 0.05, out double l1);
                Assert.LessOrEqual(f1, f0, $"floor at {d} m");
                Assert.LessOrEqual(l1, l0, $"litter at {d} m");
                Within(f0, f1, floorBound * 0.05, "floor by distance");
                Within(l0, l1, litterBound * 0.05, "litter by distance");
            }

            // Every thicket tree ForestLayout plants stands on its thicket's floor
            var s = new TerrainFeatureSettings();
            var trees = new System.Collections.Generic.List<ForestLayout.Tree>();
            int checkedTrees = 0;
            foreach (int seed in Seeds)
            {
                trees.Clear();
                ForestLayout.Thickets(seed, s, -600, 400, 600, 6000, Grove, null, trees);
                foreach (ForestLayout.Tree tree in trees)
                {
                    double floor = GroundTint.ThicketFloor(seed, tree.X, tree.Z, Grove, out _);
                    Assert.Greater(floor, 0.3, $"seed {seed}: the thicket tree at ({tree.X:F1}, {tree.Z:F1})");
                    checkedTrees++;
                }
            }
            Assert.Greater(checkedTrees, 100);

            // ...and no floor lies where there is no thicket: in a cell without one, nothing
            int empty = 0;
            for (int i = -10; i < 10; i++)
            {
                for (int j = 8; j < 90; j++)
                {
                    ForestLayout.ThicketCentre(42, i, j, out double cx, out double cz);
                    if (ForestLayout.HasThicket(42, i, j, cx, cz, Grove)) continue;
                    empty++;
                    Assert.AreEqual(0.0, GroundTint.ThicketFloor(42, cx, cz, Grove, out double none), $"cell ({i}, {j})");
                    Assert.AreEqual(0.0, none);
                }
            }
            Assert.Greater(empty, 100);
        }

        [Test]
        public void TheMoraine_AndTheScree_AreGreyerThanTheSnowAboutThem()
        {
            var s = new TerrainFeatureSettings();
            var uv = new float[2 * Resolution * Resolution];
            foreach (int seed in Seeds)
            {
                double crest = MoraineLayout.Crest(seed, 0, 0);
                int cz = (int)Math.Round(crest / ChunkSize);
                // Without it that snow is as white as any
                var none = new TerrainFeatureSettings { Moraine = false };
                GroundTint.Build(seed, none, 0, cz, ChunkSize, Apron(seed, none, 0, cz), HeightMultiplier, Grove, uv);
                ForEach(0, cz, (x, z, i) => { if (Math.Abs(z - crest) < 6) Assert.Less(uv[2 * i], GroundTint.U(0.5)); });

                // With it stones show, and all but a few in a hollow, which is bluer, are greyer than earth
                GroundTint.Build(seed, s, 0, cz, ChunkSize, Apron(seed, s, 0, cz), HeightMultiplier, Grove, uv);
                int stony = 0, grey = 0;
                ForEach(0, cz, (x, z, i) =>
                {
                    double share = MoraineLayout.Stoniness(seed, s, x, z);
                    if (share <= 0.5) return;
                    stony++;
                    Assert.GreaterOrEqual(uv[2 * i], GroundTint.U(GroundTint.MoraineBare * share) - 1e-6f);
                    if (uv[2 * i + 1] < GroundTint.PlainV) grey++;
                });
                Assert.Greater(stony, 60, "seed " + seed);
                Assert.Greater(grey, 0.75 * stony);

                var fans = new List<ScreeLayout.Fan>();
                double top = CourseMap.SectionStart(CourseSection.Couloir, 0);
                ScreeLayout.InRect(seed, s, -400, top, 400, top + CourseMap.CouloirLength, fans);
                Assert.IsNotEmpty(fans);
                foreach (ScreeLayout.Fan fan in fans)
                {
                    int cx = (int)Math.Round(fan.X / ChunkSize), row = (int)Math.Round(fan.Z / ChunkSize), gravel = 0;
                    GroundTint.Build(seed, s, cx, row, ChunkSize, Apron(seed, s, cx, row), HeightMultiplier, Grove, uv);
                    ForEach(cx, row, (x, z, i) =>
                    {
                        double share = ScreeLayout.Share(seed, fan, x, z);
                        if (share < 0.6) return;
                        gravel++;
                        Assert.GreaterOrEqual(uv[2 * i], GroundTint.U(GroundTint.ScreeBare * share) - 1e-6f);
                        Assert.Less(uv[2 * i + 1], GroundTint.V(0.5 / 3), "the cool grey of stone, not brown earth");
                    });
                    if (Math.Abs(fan.X - cx * ChunkSize) < 118 && Math.Abs(fan.Z - row * ChunkSize) < 118) Assert.Greater(gravel, 2, "it is there to see");
                }
            }

            void ForEach(int cx, int cz, Action<double, double, int> what)
            {
                int span = Resolution - 1;
                for (int i = 0; i < Resolution * Resolution; i++) what((cx * span + i % Resolution) * (ChunkSize / span) - 0.5 * ChunkSize, (cz * span + i / Resolution) * (ChunkSize / span) - 0.5 * ChunkSize, i);
            }
        }

        // The chunk's apron height map as TerrainGenerator.GenerateHeightMap makes it (without the
        // base noise): heights in units of HeightMultiplier, vertex (x, y) at [x + 1, y + 1], world
        // positions from global vertex indices, the course's drop (CourseMap.Drop) for the slope
        private static float[,] Apron(int seed, TerrainFeatureSettings s, int cx, int cz)
        {
            int span = Resolution - 1;
            double spacing = ChunkSize / span;
            double half = ChunkSize * 0.5;
            var apron = new float[Resolution + 2, Resolution + 2];
            for (int ya = 0; ya < Resolution + 2; ya++)
            {
                double wz = (cz * span + ya - 1) * spacing - half;
                for (int xa = 0; xa < Resolution + 2; xa++)
                {
                    double wx = (cx * span + xa - 1) * spacing - half;
                    apron[xa, ya] = (float)((-CourseMap.Drop(wz) + TerrainFeatures.HeightOffset(seed, s, wx, wz)) / HeightMultiplier);
                }
            }
            return apron;
        }

        // A stand-in for TerrainGenerator.GroveCover: groves and glades, 0.08 to 1
        private static double Grove(double x, double z)
        {
            double t = Math.Max(0, Math.Min(1, (TerrainFeatures.ValueNoise(9, x / 90, z / 90, 1) - 0.35) / 0.25));
            return Math.Max(0.08, t * t * (3 - 2 * t));
        }
    }
}
