using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Props;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the forest stands: three rows of trees down both sides of every groomed run, 22 to
    /// 37 m out, glades and all, at the density the zone asks for; thickets of six to twelve trees
    /// where the groves are thick, more of them at the top; nothing on a run or the strip cleared
    /// beside it, on blocked ground, on the ice or in the start lane; and every tree built by
    /// exactly one chunk, the same way every time.
    /// </summary>
    [TestFixture]
    public class ForestLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Chunk = 256;

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        // Groves that come and go over a hundred metres or so, from 0 to 1
        private static double Groves(double x, double z)
        {
            return 0.5 + 0.5 * Math.Sin(x / 83.0 + 0.4) * Math.Cos(z / 67.0 - 1.1);
        }

        // Blocked ground: about one 40 m square in six
        private static bool Blocked(double x, double z)
        {
            return TerrainFeatures.U01(7, (int)Math.Floor(x / 40), (int)Math.Floor(z / 40), 999) < 0.16;
        }

        private static List<ForestLayout.Tree> ChunkTrees(int seed, TerrainFeatureSettings s, int cx, int cz,
            Func<double, double, double> cover, Func<double, double, bool> blocked)
        {
            var trees = new List<ForestLayout.Tree>();
            double x = cx * Chunk, z = cz * Chunk;
            ForestLayout.Plan(seed, s, x - Chunk / 2, z - Chunk / 2, x + Chunk / 2, z + Chunk / 2, cover, blocked, trees);
            return trees;
        }

        private static bool IsGroomed(RunKind kind)
        {
            return kind == RunKind.Open || kind == RunKind.Fenced || kind == RunKind.Lit;
        }

        // How far (x, z) is from the centre line of the nearest groomed run, measured as RunLayout
        // measures a run's width: straight across the run beside it, and from the end of its
        // centre line beyond the end
        private static double GroomedDistance(int seed, TerrainFeatureSettings s, double x, double z)
        {
            double best = double.MaxValue;
            int track = RunLayout.TrackOf(x);       // the next track is a lane (288 m) away
            for (int index = RunLayout.SegmentOf(z) - 1; index <= RunLayout.SegmentOf(z) + 1; index++)
            {
                if (!IsGroomed(RunLayout.KindOf(seed, s, track, index))) continue;

                double top = index * RunLayout.SegmentLength, bottom = top + RunLayout.SegmentLength;
                if (z >= top && z <= bottom)
                {
                    best = Math.Min(best, Math.Abs(x - RunLayout.CentreX(seed, track, z)));
                    continue;
                }

                double end = z < top ? top : bottom;
                double dx = x - RunLayout.CentreX(seed, track, end), dz = z - end;
                best = Math.Min(best, Math.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        private static string Where(ForestLayout.Tree tree)
        {
            return $"{tree.Species} at ({tree.X:F1}, {tree.Z:F1})";
        }

        [Test]
        public void Salts_AreUniqueAndInTheForestBlock()
        {
            int[] salts =
            {
                TreeMix.SaltPrefab,
                ForestLayout.SaltStation, ForestLayout.SaltGlade, ForestLayout.SaltKeep, ForestLayout.SaltLook,
                ForestLayout.SaltSpecies, ForestLayout.SaltThicket, ForestLayout.SaltThicketTree, ForestLayout.SaltThicketLook
            };

            var seen = new HashSet<int>();
            foreach (int salt in salts)
            {
                Assert.IsTrue(seen.Add(salt), "salt " + salt + " is used twice");
                Assert.That(salt, Is.InRange(121, 129), "salt " + salt + " is outside the forest's block");
            }
        }

        [Test]
        public void TheBands_StandWhereTheGroundTintExpectsThem()
        {
            // The ground tint's forest floor reads these two (its own copies of them)
            Assert.AreEqual(22.0, ForestLayout.BandNear);
            Assert.AreEqual(40.0, ForestLayout.BandFar);
            Assert.Less(ForestLayout.BandNear + (ForestLayout.BandRows - 1) * ForestLayout.RowPitch + ForestLayout.RowJitter,
                ForestLayout.BandFar, "the last row's trunks stand inside the band");
            Assert.GreaterOrEqual(ForestLayout.BandNear, ForestLayout.RunClear, "the front row stands past the cleared strip");

            var s = DefaultSettings();
            int trees = 0;
            foreach (int seed in Seeds)
            {
                var output = new List<ForestLayout.Tree>();
                for (int cz = 2; cz < 34; cz++)
                {
                    for (int cx = -3; cx <= 3; cx++)
                    {
                        double x = cx * Chunk, z = cz * Chunk;
                        output.Clear();
                        ForestLayout.Bands(seed, s, x - Chunk / 2, z - Chunk / 2, x + Chunk / 2, z + Chunk / 2, null, output);
                        foreach (ForestLayout.Tree tree in output)
                        {
                            int track = RunLayout.TrackOf(tree.X);
                            Assert.IsTrue(IsGroomed(RunLayout.KindOf(seed, s, track, RunLayout.SegmentOf(tree.Z))), Where(tree) + " is not beside a groomed run");

                            double offset = Math.Abs(tree.X - RunLayout.CentreX(seed, track, tree.Z));
                            Assert.That(offset, Is.InRange(ForestLayout.BandNear - 1e-9,
                                ForestLayout.BandNear + (ForestLayout.BandRows - 1) * ForestLayout.RowPitch + ForestLayout.RowJitter), Where(tree));
                            Assert.That(tree.Scale, Is.InRange(ForestLayout.ScaleMin, ForestLayout.ScaleMax), Where(tree));
                            Assert.That(tree.Variant, Is.InRange(0, ForestLayout.Variants - 1), Where(tree));
                            Assert.That(tree.Yaw, Is.InRange(0f, 360f), Where(tree));
                            Assert.That(tree.Keep, Is.InRange(0f, 3f), Where(tree));
                            trees++;
                        }
                    }
                }
            }
            Assert.Greater(trees, 3000);
        }

        [Test]
        public void BandTrees_Per100mOfGroomedRun_AreTheZonesTarget()
        {
            var s = DefaultSettings();
            var trees = new List<ForestLayout.Tree>();
            foreach (int seed in Seeds)
            {
                var count = new double[3];
                var length = new double[3];
                for (int track = -6; track <= 6; track++)
                {
                    double baseX = RunLayout.BaseX(track);
                    for (int index = 0; index < 24; index++)
                    {
                        if (!IsGroomed(RunLayout.KindOf(seed, s, track, index))) continue;

                        double top = index * RunLayout.SegmentLength;
                        trees.Clear();
                        ForestLayout.Bands(seed, s, baseX - 60, top, baseX + 60, top + RunLayout.SegmentLength, null, trees);
                        foreach (ForestLayout.Tree tree in trees) count[ForestLayout.ZoneOf(tree.Z)]++;
                        for (double z = top + 0.5; z < top + RunLayout.SegmentLength; z += 1) length[ForestLayout.ZoneOf(z)] += 1;
                    }
                }

                for (int zone = 0; zone < 3; zone++)
                {
                    Assert.Greater(length[zone], 5000, $"seed {seed} zone {zone}: too little run measured");
                    double per100 = count[zone] / length[zone] * 100;
                    double target = ForestLayout.BandTreesPer100m(zone);
                    Assert.AreEqual(target, per100, target * 0.10, $"seed {seed} zone {zone}: trees per 100 m of groomed run");
                }
            }

            // Three rows a side, a station every 5.5 to 8 m, 22 % glades and the zone's share kept
            Assert.AreEqual(55.5, ForestLayout.BandTreesPer100m(0), 0.1);
            Assert.AreEqual(58.9, ForestLayout.BandTreesPer100m(1), 0.1);
            Assert.AreEqual(48.5, ForestLayout.BandTreesPer100m(2), 0.1);
        }

        [Test]
        public void Bands_AreTheBriefsMix_WithSaplingsInFront()
        {
            // Pine, spruce, fir and bare broadleaf trees, blue spruces and ponderosas in the Tutorial, Forest and
            // Extreme zones. The last two are taken out of the first three's shares, which were 40, 22 and 30 %;
            // 42, 32 and 18 %; and 34, 50 and 10 %
            double[,] mix =
            {
                { 0.240, 0.220, 0.195, 0.08, 0.105, 0.160 },
                { 0.315, 0.288, 0.108, 0.08, 0.104, 0.105 },
                { 0.340, 0.420, 0.100, 0.06, 0.080, 0 }
            };

            var s = DefaultSettings();
            var back = new double[3, 7];
            var backCount = new double[3];
            double frontSaplings = 0, front = 0;
            var trees = new List<ForestLayout.Tree>();
            foreach (int seed in Seeds)
            {
                for (int track = -6; track <= 6; track++)
                {
                    double baseX = RunLayout.BaseX(track);
                    for (int index = 0; index < 24; index++)
                    {
                        double top = index * RunLayout.SegmentLength;
                        trees.Clear();
                        ForestLayout.Bands(seed, s, baseX - 60, top, baseX + 60, top + RunLayout.SegmentLength, null, trees);
                        foreach (ForestLayout.Tree tree in trees)
                        {
                            double offset = Math.Abs(tree.X - RunLayout.CentreX(seed, RunLayout.TrackOf(tree.X), tree.Z));
                            int row = (int)Math.Floor((offset - ForestLayout.BandNear) / ForestLayout.RowPitch);
                            if (row == 0)
                            {
                                front++;
                                if (tree.Species == ForestLayout.Species.Sapling) frontSaplings++;
                                continue;
                            }

                            int zone = ForestLayout.ZoneOf(tree.Z);
                            Assert.AreNotEqual(ForestLayout.Species.Sapling, tree.Species, Where(tree) + ": saplings stand in the front row");
                            back[zone, (int)tree.Species]++;
                            backCount[zone]++;
                        }
                    }
                }
            }

            Assert.AreEqual(ForestLayout.FrontSaplings, frontSaplings / front, 0.02, "the front row's saplings");
            ForestLayout.Species[] kinds = { ForestLayout.Species.Pine, ForestLayout.Species.Spruce, ForestLayout.Species.Fir, ForestLayout.Species.Broadleaf,
                ForestLayout.Species.BlueSpruce, ForestLayout.Species.Ponderosa };
            for (int zone = 0; zone < 3; zone++)
            {
                for (int k = 0; k < kinds.Length; k++)
                {
                    Assert.AreEqual(mix[zone, k], back[zone, (int)kinds[k]] / backCount[zone], 0.03, $"zone {zone} {kinds[k]}");
                }
            }
        }

        [Test]
        public void Plan_IsTheSameEveryTime_AndEveryTreeIsBuiltByOneChunk()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                // The chunks one at a time: each tree inside the chunk that built it
                var fromChunks = new List<ForestLayout.Tree>();
                for (int cz = 0; cz < 12; cz++)
                {
                    for (int cx = -2; cx <= 2; cx++)
                    {
                        List<ForestLayout.Tree> trees = ChunkTrees(seed, s, cx, cz, Groves, Blocked);
                        List<ForestLayout.Tree> again = ChunkTrees(seed, s, cx, cz, Groves, Blocked);
                        Assert.AreEqual(trees.Count, again.Count, $"chunk ({cx}, {cz})");
                        for (int i = 0; i < trees.Count; i++)
                        {
                            Assert.AreEqual(trees[i].X, again[i].X);
                            Assert.AreEqual(trees[i].Z, again[i].Z);
                            Assert.AreEqual(trees[i].Species, again[i].Species);
                            Assert.AreEqual(trees[i].Variant, again[i].Variant);
                            Assert.AreEqual(trees[i].Scale, again[i].Scale);
                            Assert.AreEqual(trees[i].Yaw, again[i].Yaw);
                            Assert.AreEqual(trees[i].Keep, again[i].Keep);
                        }

                        double x = cx * Chunk, z = cz * Chunk;
                        foreach (ForestLayout.Tree tree in trees)
                        {
                            Assert.IsTrue(tree.X >= x - Chunk / 2 && tree.X < x + Chunk / 2 && tree.Z >= z - Chunk / 2 && tree.Z < z + Chunk / 2,
                                Where(tree) + $" is outside chunk ({cx}, {cz})");
                        }
                        fromChunks.AddRange(trees);
                    }
                }

                // The whole area at once: the same trees, none twice and none missed
                var whole = new List<ForestLayout.Tree>();
                ForestLayout.Plan(seed, s, -2.5 * Chunk, -0.5 * Chunk, 2.5 * Chunk, 11.5 * Chunk, Groves, Blocked, whole);
                Assert.Greater(whole.Count, 500, $"seed {seed}");
                Assert.AreEqual(whole.Count, fromChunks.Count, $"seed {seed}");

                Comparison<ForestLayout.Tree> byPlace = (a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Z.CompareTo(b.Z);
                whole.Sort(byPlace);
                fromChunks.Sort(byPlace);
                for (int i = 0; i < whole.Count; i++)
                {
                    Assert.AreEqual(whole[i].X, fromChunks[i].X, $"seed {seed} tree {i}");
                    Assert.AreEqual(whole[i].Z, fromChunks[i].Z, $"seed {seed} tree {i}");
                    Assert.AreEqual(whole[i].Species, fromChunks[i].Species, $"seed {seed} tree {i}");
                    if (i > 0) Assert.IsFalse(whole[i].X == whole[i - 1].X && whole[i].Z == whole[i - 1].Z, $"seed {seed}: two trees in one place");
                }
            }
        }

        [Test]
        public void NoTree_StandsOnARun_ItsClearedStrip_OrBlockedGround()
        {
            var s = DefaultSettings();
            int trees = 0;
            foreach (int seed in Seeds)
            {
                for (int cz = 1; cz < 36; cz++)
                {
                    for (int cx = -3; cx <= 3; cx++)
                    {
                        foreach (ForestLayout.Tree tree in ChunkTrees(seed, s, cx, cz, Groves, Blocked))
                        {
                            trees++;
                            Assert.GreaterOrEqual(GroomedDistance(seed, s, tree.X, tree.Z), ForestLayout.RunClear, Where(tree) + " is too near a groomed run");
                            Assert.IsFalse(RunLayout.ClearsTrees(seed, s, tree.X, tree.Z), Where(tree) + " is on a run's cleared ground");
                            Assert.IsFalse(RunLayout.IsOnRun(seed, s, tree.X, tree.Z), Where(tree) + " is on a run");
                            Assert.IsFalse(GlacierLayout.IceAmount(seed, s, tree.X, tree.Z) > 0, Where(tree) + " is on the ice");

                            // The trunk and a metre round it
                            Assert.IsFalse(Blocked(tree.X, tree.Z), Where(tree) + " is on blocked ground");
                            Assert.IsFalse(Blocked(tree.X + 1, tree.Z) || Blocked(tree.X - 1, tree.Z)
                                || Blocked(tree.X, tree.Z + 1) || Blocked(tree.X, tree.Z - 1), Where(tree) + " is against blocked ground");
                        }
                    }
                }
            }
            Assert.Greater(trees, 5000);
        }

        [Test]
        public void ThicketTrees_StandWellOffTheGroomedRuns()
        {
            var s = DefaultSettings();
            int trees = 0, blue = 0, ponderosas = 0;
            var output = new List<ForestLayout.Tree>();
            foreach (int seed in Seeds)
            {
                output.Clear();
                ForestLayout.Thickets(seed, s, -1000, 0, 1000, 9000, (x, z) => 1.0, null, output);
                foreach (ForestLayout.Tree tree in output)
                {
                    trees++;
                    Assert.GreaterOrEqual(GroomedDistance(seed, s, tree.X, tree.Z), ForestLayout.ThicketClear, Where(tree));
                    Assert.IsFalse(RunLayout.ClearsTrees(seed, s, tree.X, tree.Z), Where(tree));
                    Assert.AreNotEqual(ForestLayout.Species.Broadleaf, tree.Species, Where(tree) + ": thickets are evergreen");
                    if (tree.Species == ForestLayout.Species.BlueSpruce) blue++;
                    if (tree.Species != ForestLayout.Species.Ponderosa) continue;

                    // In the middle of a thicket, and low on the mountain
                    ponderosas++;
                    Assert.GreaterOrEqual(tree.Keep, 1f, Where(tree) + ": a ponderosa on a thicket's rim");
                    Assert.Less(ForestLayout.ZoneOf(tree.Z), 2, Where(tree) + ": a ponderosa in the high country");
                }
            }
            Assert.Greater(trees, 3000);
            Assert.That(blue / (double)trees, Is.InRange(0.05, 0.11), "blue spruces");
            Assert.That(ponderosas / (double)trees, Is.InRange(0.01, 0.06), "ponderosas");
        }

        [Test]
        public void Thickets_StandInThickGroves_AsOftenAsTheZoneSays()
        {
            // No runs, so nothing is taken out of a thicket and each one can be counted whole: its
            // trees stand within 10 m of a centre in the middle 60 % of its cell, so inside the cell
            var s = new TerrainFeatureSettings { Runs = false };
            var output = new List<ForestLayout.Tree>();

            Assert.AreEqual(0, ForestLayout.Thickets(42, s, -2000, 0, 2000, 8000, (x, z) => ForestLayout.ThicketCover - 0.01, null, output),
                "no thicket where the groves are thin");
            Assert.AreEqual(0, ForestLayout.Thickets(42, s, -2000, 0, 2000, 8000, null, null, output));

            // Rows of cells by zone (the opening's columns keep clear of the start lane)
            Check(s, 2 * 64, 9 * 64, 3, ForestLayout.OpeningChance, 0.05, "the opening");
            Check(s, 10 * 64, 31 * 64, 0, 0.25, 0.04, "Tutorial");
            Check(s, 32 * 64, 78 * 64, 0, 0.45, 0.04, "Forest");
            Check(s, 79 * 64, 124 * 64, 0, 0.35, 0.04, "Extreme");
        }

        // Counts the cells in rows [minZ, maxZ) that hold a thicket, apart from the columns
        // within skip cells of x = 0, and checks their share and their sizes
        private static void Check(TerrainFeatureSettings s, double minZ, double maxZ, int skip, double chance, double tolerance, string where)
        {
            const int columns = 25;
            var cells = new Dictionary<long, int>();
            int total = 0;
            foreach (int seed in Seeds)
            {
                var output = new List<ForestLayout.Tree>();
                ForestLayout.Thickets(seed, s, -columns * 64, minZ, columns * 64, maxZ, (x, z) => 1.0, null, output);

                cells.Clear();
                foreach (ForestLayout.Tree tree in output)
                {
                    long i = (long)Math.Floor(tree.X / 64), j = (long)Math.Floor(tree.Z / 64);
                    if (i >= -skip && i < skip) continue;
                    long key = i * 100000 + j;
                    cells.TryGetValue(key, out int n);
                    cells[key] = n + 1;
                }

                foreach (KeyValuePair<long, int> cell in cells)
                {
                    Assert.That(cell.Value, Is.InRange(ForestLayout.ThicketMin, ForestLayout.ThicketMax), $"{where}: a thicket's trees");
                }
                total += cells.Count;
            }

            int rows = (int)Math.Round((maxZ - minZ) / 64);
            double share = total / (double)(Seeds.Length * rows * (2 * columns - 2 * skip));
            Assert.AreEqual(chance, share, tolerance, $"{where}: share of cells with a thicket");
        }

        [Test]
        public void TheStartLane_StaysClear_AndTheOpeningViewHasTrees()
        {
            var s = DefaultSettings();
            int near = 0;
            foreach (int seed in Seeds)
            {
                for (int cz = 0; cz <= 2; cz++)
                {
                    for (int cx = -2; cx <= 2; cx++)
                    {
                        foreach (ForestLayout.Tree tree in ChunkTrees(seed, s, cx, cz, (x, z) => 1.0, null))
                        {
                            double r = ForestLayout.Reach(tree.Species) * tree.Scale;
                            Assert.GreaterOrEqual(tree.Z - r, PropLayout.SpawnZ, Where(tree) + " reaches above the spawn");
                            if (tree.Z - r < PropLayout.StartLaneZ)
                            {
                                Assert.GreaterOrEqual(Math.Abs(tree.X), PropLayout.StartLaneHalfWidth + r, Where(tree) + " reaches into the start lane");
                            }
                            if (tree.Z < ForestLayout.OpeningZ && Math.Abs(tree.X) < 300) near++;
                        }
                    }
                }
            }
            Assert.Greater(near, 30, "the first frames have thickets to look at");

            // The rule itself
            Assert.IsFalse(ForestLayout.KeepsStartLane(200, 121, 2), "above the spawn's line");
            Assert.IsFalse(ForestLayout.KeepsStartLane(17, 300, 2), "its crown over the lane");
            Assert.IsTrue(ForestLayout.KeepsStartLane(18.5, 300, 2));
            Assert.IsTrue(ForestLayout.KeepsStartLane(0, 403, 2), "below the lane's end");
        }

        [Test]
        public void NearGroomedCentre_MeasuresAsTheRunsDo()
        {
            var s = DefaultSettings();
            int near = 0, far = 0, ends = 0;
            foreach (int seed in Seeds)
            {
                for (int k = 0; k < 6000; k++)
                {
                    double x = -900 + 1800 * TerrainFeatures.U01(seed, k, 1, 998);
                    double z = 400 + 8000 * TerrainFeatures.U01(seed, k, 2, 998);
                    double distance = GroomedDistance(seed, s, x, z);
                    bool expected = distance < 22;
                    Assert.AreEqual(expected, ForestLayout.NearGroomedCentre(seed, s, x, z, 22), $"({x:F1}, {z:F1}) at {distance:F2} m");

                    if (expected) near++;
                    else far++;
                }
            }
            Assert.Greater(near, 1000);
            Assert.Greater(far, 10000);
            Assert.IsFalse(ForestLayout.NearGroomedCentre(1, new TerrainFeatureSettings { Runs = false }, RunLayout.BaseX(0), 3000, 22));

            // Past the end of a run its centre line stops: near the end counts, a run's length further on does not
            foreach (int seed in Seeds)
            {
                for (int track = -3; track <= 3; track++)
                {
                    for (int index = 2; index < 22; index++)
                    {
                        if (!IsGroomed(RunLayout.KindOf(seed, s, track, index)) || IsGroomed(RunLayout.KindOf(seed, s, track, index + 1))) continue;

                        double bottom = (index + 1) * RunLayout.SegmentLength;
                        double x = RunLayout.CentreX(seed, track, bottom);
                        Assert.IsTrue(ForestLayout.NearGroomedCentre(seed, s, x, bottom + 21, 22), $"seed {seed} track {track}: just past the end");
                        Assert.IsFalse(ForestLayout.NearGroomedCentre(seed, s, x, bottom + 23, 22), $"seed {seed} track {track}: past the end");
                        ends++;
                    }
                }
            }
            Assert.Greater(ends, 20);
        }

        [Test]
        public void NoForest_InTheCourseSections()
        {
            // Every section but the glacier is dressed by the course itself, in every cycle
            for (int cycle = 0; cycle < 3; cycle++)
            {
                for (int order = 0; order < CourseMap.SectionsPerCycle; order++)
                {
                    CourseSection section = CourseMap.SectionInOrder(order);
                    double start = CourseMap.SectionStart(section, cycle), end = CourseMap.SectionEnd(section, cycle);
                    foreach (double z in new[] { start, 0.5 * (start + end), end - 1e-6 })
                    {
                        Assert.AreEqual(section != CourseSection.Glacier, ForestLayout.InCourseSection(z), $"{section} of cycle {cycle}, at {z}");
                    }
                }
            }
            Assert.IsFalse(ForestLayout.InCourseSection(5000), "the mountain");

            // Thick groves everywhere, from the extreme slopes down through the first cycle: not a
            // crown reaches into a section the course dresses itself
            var s = DefaultSettings();
            int above = 0;
            foreach (int seed in Seeds)
            {
                for (int cz = 31; cz <= CourseRows.At(CourseMap.CycleStart(1)); cz++)
                {
                    for (int cx = -4; cx <= 4; cx++)
                    {
                        foreach (ForestLayout.Tree tree in ChunkTrees(seed, s, cx, cz, (x, z) => 1.0, null))
                        {
                            double r = ForestLayout.Reach(tree.Species) * tree.Scale;
                            Assert.IsFalse(ForestLayout.InCourseSection(tree.Z - r) || ForestLayout.InCourseSection(tree.Z + r),
                                $"seed {seed}: {Where(tree)}");
                            if (tree.Z < CourseMap.HighCountryZ) above++;
                        }
                    }
                }
            }
            Assert.Greater(above, 1000, "the forest still stands above the high country");
        }
    }
}
