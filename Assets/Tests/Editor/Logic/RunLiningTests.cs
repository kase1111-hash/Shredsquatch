using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The fences, string lights and marker poles along the groomed runs: they stand a metre off
    /// the run's snow, never on reserved ground or in a chute, each post in exactly one chunk,
    /// in stretches with gaps (the runs are lined lightly), and they stay cheap to draw.
    /// </summary>
    [TestFixture]
    public class RunLiningTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const float ChunkSize = 256f;

        // Chunks over the run tracks -6..5, from the top of the runs to past the glacier's edge
        private const int ChunkMinX = -6, ChunkMaxX = 6;
        private const int ChunkMinZ = 1, ChunkMaxZ = 38;

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        private static void PlanChunk(int seed, TerrainFeatureSettings s, int cx, int cz, Func<float, float, bool> blocked,
            List<RunLiningArt.Post> posts)
        {
            posts.Clear();
            RunLiningArt.Plan(seed, s, cx, cz, ChunkSize, blocked, posts);
        }

        [Test]
        public void Lining_StandsAMetreOffTheRunsSnow()
        {
            var s = DefaultSettings();
            var posts = new List<RunLiningArt.Post>();
            int count = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        PlanChunk(seed, s, cx, cz, null, posts);
                        double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;
                        foreach (RunLiningArt.Post post in posts)
                        {
                            count++;
                            double x = ox + post.X, z = oz + post.Z;
                            string at = $"seed {seed} {post.Kind} at ({x:F1}, {z:F1})";

                            Assert.IsFalse(RunLayout.IsOnRun(seed, s, x, z), at);
                            Assert.AreEqual(RunLayout.HalfWidth + RunLiningArt.EdgeOffset,
                                Math.Abs(x - RunLayout.CentreX(seed, RunLayout.TrackOf(x), z)), 0.01, at);

                            // Inside the strip kept clear of trees, so no scattered tree stands on it
                            Assert.IsTrue(RunLayout.ClearsTrees(seed, s, x, z), at);

                            if (!post.Spans) continue;
                            double nx = ox + post.NextX, nz = oz + post.NextZ;
                            Assert.IsFalse(RunLayout.IsOnRun(seed, s, nx, nz), at + " next");
                            Assert.IsFalse(RunLayout.IsOnRun(seed, s, (x + nx) * 0.5, (z + nz) * 0.5), at + " span");
                        }
                    }
                }
            }
            Assert.Greater(count, 1000, "hardly any lining");
        }

        [Test]
        public void Lining_Geometry_StaysOffTheRunsSnow()
        {
            // Every vertex of the built lining, posts, bands, wires and bulbs, is beside the run
            var s = DefaultSettings();
            int seed = 42;
            int vertices = 0;
            for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
            {
                for (int cz = ChunkMinZ; cz <= 30; cz++)
                {
                    ArtModel model = RunLiningArt.Build(seed, s, cx, cz, ChunkSize, (x, z) => 0f);
                    double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;
                    foreach (ArtPart part in model.Parts)
                    {
                        foreach (Vec3 v in part.Vertices)
                        {
                            vertices++;
                            double x = ox + v.X, z = oz + v.Z;
                            double fromCentre = Math.Abs(x - RunLayout.CentreX(seed, RunLayout.TrackOf(x), z));
                            Assert.Greater(fromCentre, RunLayout.HalfWidth + 0.5, $"{part.Name} vertex at ({x:F2}, {z:F2})");
                            Assert.Less(fromCentre, RunLayout.HalfWidth + RunLayout.TreeClearance, $"{part.Name} vertex at ({x:F2}, {z:F2})");
                        }
                    }
                }
            }
            Assert.Greater(vertices, 10000);
        }

        [Test]
        public void Lining_KeepsOffReservedGround_AndOutOfTheChutes()
        {
            var s = DefaultSettings();
            var free = new List<RunLiningArt.Post>();
            var kept = new List<RunLiningArt.Post>();
            int skipped = 0, total = 0;
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;
                        Func<float, float, bool> blocked = (lx, lz) => TerrainFeatures.IsReserved(seed, s, ox + lx, oz + lz);

                        PlanChunk(seed, s, cx, cz, null, free);
                        PlanChunk(seed, s, cx, cz, blocked, kept);
                        skipped += free.Count - kept.Count;
                        total += kept.Count;

                        foreach (RunLiningArt.Post post in kept)
                        {
                            double x = ox + post.X, z = oz + post.Z;
                            string at = $"seed {seed} {post.Kind} at ({x:F1}, {z:F1})";
                            Assert.IsFalse(blocked(post.X, post.Z), at);
                            if (post.Spans)
                            {
                                Assert.IsFalse(blocked(post.NextX, post.NextZ), at + " next");
                                Assert.IsFalse(blocked((post.X + post.NextX) * 0.5f, (post.Z + post.NextZ) * 0.5f), at + " span");
                            }

                            for (int lane = TerrainFeatures.LaneOf(x) - 1; lane <= TerrainFeatures.LaneOf(x) + 1; lane++)
                            {
                                if (!TerrainFeatures.TryGetChute(seed, s, lane, out double jitter, out double phase)) continue;
                                double fromChute = Math.Abs(x - TerrainFeatures.ChuteCentre(lane, z, jitter, phase));
                                Assert.Greater(fromChute, TerrainFeatures.ChuteHalfWidth + 2, at + " in a chute");
                            }
                        }
                    }
                }
            }
            Assert.Greater(total, 1000);
            Assert.Greater(skipped, 0, "no lining met reserved ground, so this proves nothing");
        }

        [Test]
        public void Lining_SkipsJustTheBlockedStretch()
        {
            // Ground a park line or a prop has taken: the posts there go, the rest stay
            var s = DefaultSettings();
            var free = new List<RunLiningArt.Post>();
            var kept = new List<RunLiningArt.Post>();
            int removed = 0;
            for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
            {
                for (int cz = ChunkMinZ; cz <= 30; cz++)
                {
                    Func<float, float, bool> band = (lx, lz) => lz >= -20f && lz < 20f;
                    PlanChunk(42, s, cx, cz, null, free);
                    PlanChunk(42, s, cx, cz, band, kept);

                    int k = 0;
                    foreach (RunLiningArt.Post post in free)
                    {
                        if (band(post.X, post.Z))
                        {
                            removed++;
                            continue;
                        }

                        Assert.Less(k, kept.Count, $"chunk ({cx}, {cz}) lost a post outside the band");
                        RunLiningArt.Post other = kept[k++];
                        Assert.AreEqual(post.X, other.X);
                        Assert.AreEqual(post.Z, other.Z);
                        Assert.AreEqual(post.Kind, other.Kind);

                        // A span into the band is cut; any other span stays
                        bool intoBand = post.Spans && (band(post.NextX, post.NextZ)
                            || band((post.X + post.NextX) * 0.5f, (post.Z + post.NextZ) * 0.5f));
                        Assert.AreEqual(post.Spans && !intoBand, other.Spans, $"chunk ({cx}, {cz}) span at z {post.Z}");
                    }
                    Assert.AreEqual(k, kept.Count, $"chunk ({cx}, {cz}) gained posts");
                }
            }
            Assert.Greater(removed, 20);
        }

        [Test]
        public void Lining_EachPostIsBuiltByOneChunk()
        {
            // A plan over a block of 3 x 3 chunks finds every post once, in one of the nine chunks
            var s = DefaultSettings();
            var whole = new List<RunLiningArt.Post>();
            var part = new List<RunLiningArt.Post>();
            float blockSize = 3f * ChunkSize;
            int compared = 0;
            for (int kx = -2; kx <= 2; kx++)
            {
                for (int kz = 1; kz <= 11; kz++)
                {
                    whole.Clear();
                    RunLiningArt.Plan(42, s, kx, kz, blockSize, null, whole);
                    double bx = kx * (double)blockSize, bz = kz * (double)blockSize;
                    var taken = new bool[whole.Count];

                    for (int cx = 3 * kx - 1; cx <= 3 * kx + 1; cx++)
                    {
                        for (int cz = 3 * kz - 1; cz <= 3 * kz + 1; cz++)
                        {
                            PlanChunk(42, s, cx, cz, null, part);
                            double ox = cx * (double)ChunkSize, oz = cz * (double)ChunkSize;
                            foreach (RunLiningArt.Post post in part)
                            {
                                double x = ox + post.X, z = oz + post.Z;
                                int match = -1;
                                for (int i = 0; i < whole.Count && match < 0; i++)
                                {
                                    if (!taken[i] && Math.Abs(bx + whole[i].X - x) < 0.01 && Math.Abs(bz + whole[i].Z - z) < 0.01) match = i;
                                }
                                Assert.GreaterOrEqual(match, 0, $"post at ({x:F1}, {z:F1}) built twice or not in the block's plan");
                                taken[match] = true;
                                compared++;

                                RunLiningArt.Post want = whole[match];
                                Assert.AreEqual(want.Kind, post.Kind);
                                Assert.AreEqual(want.Spans, post.Spans);
                                Assert.AreEqual(want.Span, post.Span);
                                Assert.AreEqual(want.Colours, post.Colours);
                                Assert.AreEqual(want.Height, post.Height);
                                if (post.Spans)
                                {
                                    Assert.AreEqual(bx + want.NextX, ox + post.NextX, 0.01);
                                    Assert.AreEqual(bz + want.NextZ, oz + post.NextZ, 0.01);
                                }
                            }
                        }
                    }

                    Assert.IsTrue(Array.TrueForAll(taken, t => t), $"block ({kx}, {kz}) has posts no chunk builds");
                }
            }
            Assert.Greater(compared, 300);
        }

        [Test]
        public void Lining_FollowsTheKindOfRun()
        {
            // Fenced runs get fences, lit runs lights and open runs marker poles, nothing else
            var s = DefaultSettings();
            var posts = new List<RunLiningArt.Post>();
            var counts = new Dictionary<RunLiningArt.PostKind, int>();
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        PlanChunk(seed, s, cx, cz, null, posts);
                        foreach (RunLiningArt.Post post in posts)
                        {
                            double x = cx * (double)ChunkSize + post.X, z = cz * (double)ChunkSize + post.Z;
                            RunSegment segment = RunLayout.Segment(seed, s, RunLayout.TrackOf(x), RunLayout.SegmentOf(z));
                            string at = $"seed {seed} {post.Kind} at ({x:F1}, {z:F1}) on a {segment.Kind} segment";

                            RunLiningArt.PostKind expected = segment.Kind == RunKind.Fenced ? RunLiningArt.PostKind.Fence
                                : segment.Kind == RunKind.Lit ? RunLiningArt.PostKind.Light : RunLiningArt.PostKind.Marker;
                            Assert.IsTrue(segment.IsGroomed, at);
                            Assert.AreEqual(expected, post.Kind, at);

                            // Clear of the top of the stretch (where the trail sign stands) and its foot
                            Assert.GreaterOrEqual(z, segment.StartZ + 14, at);
                            Assert.LessOrEqual(z, segment.EndZ - 8 + 1e-6, at);

                            // Fence and light posts stand on the world grid down the slope
                            if (post.Kind != RunLiningArt.PostKind.Marker)
                            {
                                double spacing = post.Kind == RunLiningArt.PostKind.Fence ? RunLiningArt.FenceSpacing : RunLiningArt.LightSpacing;
                                Assert.AreEqual(0.0, Math.IEEERemainder(z, spacing), 1e-3, at);
                                if (post.Spans) Assert.AreEqual(spacing, post.NextZ - post.Z, 1e-3, at);
                            }

                            counts.TryGetValue(post.Kind, out int n);
                            counts[post.Kind] = n + 1;
                        }
                    }
                }
            }

            foreach (RunLiningArt.PostKind kind in Enum.GetValues(typeof(RunLiningArt.PostKind)))
            {
                Assert.IsTrue(counts.ContainsKey(kind) && counts[kind] > 20, kind + " is missing or rare");
            }
        }

        [Test]
        public void Lining_ComesInStretchesWithGaps()
        {
            // Lightly: fences 40-120 m and lights 48-128 m long, with gaps between and both ends
            // of every run stretch left open; some runs lined on both edges, some on one
            var s = DefaultSettings();
            var posts = new List<RunLiningArt.Post>();
            var edges = new Dictionary<long, List<RunLiningArt.Post>>();
            foreach (int seed in Seeds)
            {
                edges.Clear();
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                    {
                        PlanChunk(seed, s, cx, cz, null, posts);
                        foreach (RunLiningArt.Post post in posts)
                        {
                            if (post.Kind == RunLiningArt.PostKind.Marker) continue;

                            // In world space, filed by track, segment and edge
                            var world = post;
                            world.X += cx * ChunkSize;
                            world.Z += cz * ChunkSize;
                            world.NextX += cx * ChunkSize;
                            world.NextZ += cz * ChunkSize;
                            int track = RunLayout.TrackOf(world.X);
                            int side = world.X > RunLayout.CentreX(seed, track, world.Z) ? 1 : 0;
                            long key = ((long)track * 1000 + RunLayout.SegmentOf(world.Z)) * 2 + side;
                            if (!edges.TryGetValue(key, out List<RunLiningArt.Post> list)) edges[key] = list = new List<RunLiningArt.Post>();
                            list.Add(world);
                        }
                    }
                }

                var sides = new Dictionary<long, int>();
                double coverage = 0;
                foreach (KeyValuePair<long, List<RunLiningArt.Post>> edge in edges)
                {
                    List<RunLiningArt.Post> list = edge.Value;
                    list.Sort((a, b) => a.Z.CompareTo(b.Z));
                    bool fence = list[0].Kind == RunLiningArt.PostKind.Fence;
                    float spacing = fence ? RunLiningArt.FenceSpacing : RunLiningArt.LightSpacing;
                    float minLength = (fence ? RunLiningArt.FenceStretchMin : RunLiningArt.LightStretchMin) - 2f * spacing;
                    float maxLength = fence ? RunLiningArt.FenceStretchMax : RunLiningArt.LightStretchMax;
                    float minGap = fence ? 24f : 32f;

                    double start = list[0].Z, lined = 0;
                    for (int i = 1; i <= list.Count; i++)
                    {
                        bool joined = i < list.Count && list[i - 1].Spans && Math.Abs(list[i - 1].NextZ - list[i].Z) < 1e-3;
                        if (joined) continue;

                        // A stretch ends at post i - 1
                        double length = list[i - 1].Z - start;
                        string at = $"seed {seed} edge {edge.Key} stretch from z {start}";
                        Assert.GreaterOrEqual(length, minLength - 1e-3, at);
                        Assert.LessOrEqual(length, maxLength + 1e-3, at);
                        lined += length;

                        if (i < list.Count)
                        {
                            Assert.GreaterOrEqual(list[i].Z - list[i - 1].Z, minGap - 1e-3, at + ": gap");
                            start = list[i].Z;
                        }
                    }

                    double segmentLength = RunLayout.SegmentLength;
                    Assert.Less(lined / segmentLength, 0.85, $"seed {seed} edge {edge.Key} is lined almost all the way");
                    coverage += lined / segmentLength;

                    long segmentKey = edge.Key >> 1;
                    sides.TryGetValue(segmentKey, out int n);
                    sides[segmentKey] = n + 1;
                }

                Assert.Greater(edges.Count, 20, $"seed {seed}: hardly any fences or lights");
                double mean = coverage / edges.Count;
                Assert.That(mean, Is.InRange(0.3, 0.75), $"seed {seed}: mean share of an edge lined");

                int oneSide = 0, twoSides = 0;
                foreach (int n in sides.Values)
                {
                    if (n == 1) oneSide++;
                    else twoSides++;
                }
                Assert.Greater(oneSide, 0, $"seed {seed}: no run lined on one edge only");
                Assert.Greater(twoSides, 0, $"seed {seed}: no run lined on both edges");
            }
        }

        [Test]
        public void Lining_HasJustAFewMarkersOnOpenRuns()
        {
            var s = DefaultSettings();
            var posts = new List<RunLiningArt.Post>();
            var markers = new Dictionary<long, List<double>>();
            for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
            {
                for (int cz = ChunkMinZ; cz <= ChunkMaxZ; cz++)
                {
                    PlanChunk(42, s, cx, cz, null, posts);
                    foreach (RunLiningArt.Post post in posts)
                    {
                        if (post.Kind != RunLiningArt.PostKind.Marker) continue;
                        double x = cx * (double)ChunkSize + post.X, z = cz * (double)ChunkSize + post.Z;
                        Assert.IsFalse(post.Spans);
                        Assert.That(post.Height, Is.InRange(2f, 2.7f));
                        Assert.Less(Math.Sqrt(post.LeanX * post.LeanX + post.LeanZ * post.LeanZ), 0.25);

                        int track = RunLayout.TrackOf(x);
                        int side = x > RunLayout.CentreX(42, track, z) ? 1 : 0;
                        long key = ((long)track * 1000 + RunLayout.SegmentOf(z)) * 2 + side;
                        if (!markers.TryGetValue(key, out List<double> list)) markers[key] = list = new List<double>();
                        list.Add(z);
                    }
                }
            }

            Assert.Greater(markers.Count, 10);
            foreach (KeyValuePair<long, List<double>> edge in markers)
            {
                List<double> list = edge.Value;
                list.Sort();
                Assert.LessOrEqual(list.Count, 10, $"edge {edge.Key}: too many markers");
                for (int i = 1; i < list.Count; i++)
                {
                    Assert.GreaterOrEqual(list[i] - list[i - 1], 40 - 1e-6, $"edge {edge.Key}: markers too close");
                }
            }
        }

        [Test]
        public void Lining_IsDeterministic_AndSwitchesOff()
        {
            var s = DefaultSettings();
            var first = new List<RunLiningArt.Post>();
            var second = new List<RunLiningArt.Post>();
            for (int cx = -3; cx <= 3; cx++)
            {
                for (int cz = 2; cz <= 20; cz++)
                {
                    PlanChunk(7, s, cx, cz, null, first);
                    PlanChunk(7, s, cx, cz, null, second);
                    Assert.AreEqual(first.Count, second.Count);
                    for (int i = 0; i < first.Count; i++)
                    {
                        Assert.AreEqual(first[i].X, second[i].X);
                        Assert.AreEqual(first[i].Z, second[i].Z);
                        Assert.AreEqual(first[i].Kind, second[i].Kind);
                        Assert.AreEqual(first[i].Spans, second[i].Spans);
                    }

                    ArtModel a = RunLiningArt.Build(7, s, cx, cz, ChunkSize, (x, z) => 0.1f * x - 0.15f * z);
                    ArtModel b = RunLiningArt.Build(7, s, cx, cz, ChunkSize, (x, z) => 0.1f * x - 0.15f * z);
                    Assert.AreEqual(a.TriangleCount, b.TriangleCount);
                }
            }

            var off = DefaultSettings();
            off.Runs = false;
            var none = DefaultSettings();
            none.Enabled = false;
            var posts = new List<RunLiningArt.Post>();
            foreach (TerrainFeatureSettings settings in new[] { off, none, null })
            {
                for (int cx = -3; cx <= 3; cx++)
                {
                    for (int cz = 2; cz <= 20; cz++)
                    {
                        Assert.AreEqual(0, RunLiningArt.Plan(42, settings, cx, cz, ChunkSize, null, posts));
                        Assert.AreEqual(0, RunLiningArt.Build(42, settings, cx, cz, ChunkSize, (x, z) => 0f).TriangleCount);
                    }
                }
            }
            Assert.AreEqual(0, posts.Count);

            // Missing inputs build nothing rather than fail
            Assert.AreEqual(0, RunLiningArt.Plan(42, s, 0, 8, ChunkSize, null, null));
            Assert.AreEqual(0, RunLiningArt.Plan(42, s, 0, 8, 0f, null, posts));
            Assert.AreEqual(0, RunLiningArt.Build(42, s, 0, 8, ChunkSize, null).TriangleCount);
        }

        [Test]
        public void Lining_StaysCheapToDraw_AndGlowsGently()
        {
            var s = DefaultSettings();
            int most = 0;
            var names = new HashSet<string>();
            foreach (int seed in Seeds)
            {
                for (int cx = ChunkMinX; cx <= ChunkMaxX; cx++)
                {
                    for (int cz = ChunkMinZ; cz <= 30; cz++)
                    {
                        ArtModel model = RunLiningArt.Build(seed, s, cx, cz, ChunkSize, (x, z) => -0.15f * z);
                        most = Math.Max(most, model.TriangleCount);
                        Assert.LessOrEqual(model.Parts.Count, 7, "one renderer per colour, at most seven");

                        foreach (ArtPart part in model.Parts)
                        {
                            names.Add(part.Name);
                            Assert.LessOrEqual(Math.Max(part.Emission.R, Math.Max(part.Emission.G, part.Emission.B)), 1f, part.Name);
                            Assert.AreEqual(0f, part.Metallic, part.Name);
                            Assert.That(part.Smoothness, Is.InRange(0.5f, 0.6f), part.Name + " is toy plastic");
                        }
                    }
                }
            }

            Assert.LessOrEqual(most, 7000, "triangles in the busiest chunk");
            Assert.Greater(most, 500);
            foreach (string name in new[] { RunLiningArt.FencePart, RunLiningArt.BambooPart, RunLiningArt.LightPostPart,
                RunLiningArt.BulbWarmPart, RunLiningArt.BulbRedPart, RunLiningArt.BulbGreenPart, RunLiningArt.BulbBluePart })
            {
                Assert.IsTrue(names.Contains(name), name + " never built");
            }
        }

        [Test]
        public void Lights_SagBetweenTheirPosts()
        {
            var from = new Vec3(0f, 10f, 0f);
            var to = new Vec3(0f, 9f, 8f);
            Vec3 middle = RunLiningArt.Catenary(from, to, 0.5f);
            Assert.AreEqual(9.5f - 0.45f, middle.Y, 1e-4f);
            Assert.AreEqual(4f, middle.Z, 1e-4f);

            Vec3 start = RunLiningArt.Catenary(from, to, 0f);
            Vec3 end = RunLiningArt.Catenary(from, to, 1f);
            Assert.AreEqual(from.Y, start.Y, 1e-5f);
            Assert.AreEqual(to.Y, end.Y, 1e-5f);

            // Lowest in the middle of a level span
            var level = new Vec3(8f, 10f, 0f);
            float last = from.Y;
            for (int k = 1; k <= 5; k++)
            {
                float y = RunLiningArt.Catenary(from, level, k / 10f).Y;
                Assert.Less(y, last);
                last = y;
            }
        }
    }
}
