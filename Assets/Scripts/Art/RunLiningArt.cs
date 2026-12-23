using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What lines the groomed runs, lightly: orange slope fencing in stretches along fenced runs,
    /// strings of coloured bulbs sagging between posts along lit runs, and a few bamboo marker
    /// poles beside open runs. Everything stands a metre outside the run's edge (inside the
    /// strip kept clear of trees) and skips reserved ground (drops, cliffs, chutes, park lines and
    /// props). A stretch of fencing is solid (Build's solids, FenceSolids): a rider bounces off it, and its
    /// gaps and its top let them through. The lights and the marker poles are only looked at.
    ///
    /// One model per terrain chunk, in the chunk's own space (GroundScatter style), everything of
    /// one colour in one part. Where the stretches go depends only on the seed and the run, so
    /// neighbouring chunks agree: each chunk builds the posts that stand on it and the spans that
    /// start at them. Posts stand on a world grid down the slope (every 4 m for fences, 8 m for
    /// lights), which chunk edges fall on.
    /// </summary>
    public static class RunLiningArt
    {
        public enum PostKind
        {
            Fence,      // a bamboo pole of an orange slope fence
            Light,      // a post of a string of lights
            Marker      // a bamboo marker pole with an orange tip
        }

        /// <summary>One post of the lining, in the chunk's own space.</summary>
        public struct Post
        {
            public PostKind Kind;
            public float X;
            public float Z;

            /// <summary>A fence band or a string of bulbs runs from this post to the next one, at (NextX, NextZ).</summary>
            public bool Spans;
            public float NextX;
            public float NextZ;

            /// <summary>Lights: the span's place on the world grid, which the bulb colours count on from.</summary>
            public int Span;

            /// <summary>Lights: coloured bulbs (red, green, blue and warm white); otherwise all warm white.</summary>
            public bool Colours;

            /// <summary>Markers: height above the snow and how far the top leans out (m).</summary>
            public float Height;
            public float LeanX;
            public float LeanZ;
        }

        /// <summary>Part names.</summary>
        public const string FencePart = "FenceNet";
        public const string BambooPart = "Bamboo";
        public const string LightPostPart = "LightPosts";
        public const string BulbWarmPart = "BulbWarm";
        public const string BulbRedPart = "BulbRed";
        public const string BulbGreenPart = "BulbGreen";
        public const string BulbBluePart = "BulbBlue";

        /// <summary>The lining stands this far outside the run's edge.</summary>
        public const float EdgeOffset = 1f;

        public const float FenceSpacing = 4f;
        public const float LightSpacing = 8f;
        public const int BulbsPerSpan = 6;

        /// <summary>The fencing's top edge at a pole, over the snow (m).</summary>
        public const float FenceHeight = FenceTop;

        public const float FenceStretchMin = 40f;
        public const float FenceStretchMax = 120f;
        public const float LightStretchMin = 48f;
        public const float LightStretchMax = 128f;

        /// <summary>Distance from a lining post to the lining line of the run's other edge.</summary>
        public const double Offset = RunLayout.HalfWidth + EdgeOffset;

        // Hash salts: 0x5A19 is the run lining's; 57-59 are from the runs' range
        public const int SaltLining = 0x5A19;
        public const int SaltGap = 57;
        public const int SaltStyle = 58;
        public const int SaltMarker = 59;

        private const int MaxStretches = 32;
        private const float EndGap = 8f;            // nothing in the last metres of a segment
        private const float FenceTop = 1.1f;
        private const float FenceBottom = 0.2f;
        private const float FenceSag = 0.07f;
        private const float LightHeight = 2.55f;
        private const float WireSag = 0.45f;
        private const int WireSegments = 6;
        private const float BulbRadius = 0.085f;
        private const float Plastic = 0.5f;         // toy plastic: fences, canes, posts
        internal const float Glass = 0.6f;           // the bulbs

        private static readonly ArtColor FenceOrange = new ArtColor(1.00f, 0.42f, 0.06f);
        private static readonly ArtColor BambooColor = new ArtColor(0.86f, 0.72f, 0.40f);
        private static readonly ArtColor LightPostColor = new ArtColor(0.12f, 0.32f, 0.20f);
        private static readonly ArtColor WarmWhite = new ArtColor(1.00f, 0.86f, 0.55f);
        internal static readonly ArtColor BulbRed = new ArtColor(1.00f, 0.26f, 0.20f);
        internal static readonly ArtColor BulbGreen = new ArtColor(0.30f, 1.00f, 0.45f);
        private static readonly ArtColor BulbBlue = new ArtColor(0.32f, 0.60f, 1.00f);

        #region Plan

        /// <summary>
        /// Adds the lining posts that stand on chunk (chunkX, chunkZ) to output (chunk-local) and
        /// returns how many. blocked (optional, chunk-local) says where nothing may stand: a post
        /// there is left out, and so is any span that would end or pass over it.
        /// </summary>
        public static int Plan(int seed, TerrainFeatureSettings s, int chunkX, int chunkZ, float chunkSize,
            Func<float, float, bool> blocked, List<Post> output)
        {
            if (output == null || !RunLayout.Enabled(s) || !(chunkSize > 0f)) return 0;

            var area = new Area(chunkX, chunkZ, chunkSize, blocked);
            var segments = new List<RunSegment>();
            RunLayout.SegmentsInRect(seed, s, area.MinX, area.MinZ, area.MaxX, area.MaxZ, segments);

            int before = output.Count;
            for (int k = 0; k < segments.Count; k++)
            {
                RunSegment segment = segments[k];
                if (!segment.IsGroomed) continue;

                // Which edges are lined: fences and lights take one edge or both, markers both
                double style = TerrainFeatures.U01(seed, segment.Track, -1 - segment.Index, SaltStyle);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (!Lined(segment.Kind, style, side)) continue;

                    if (segment.Kind == RunKind.Fenced) PlanStrung(seed, segment, side, PostKind.Fence, area, output);
                    else if (segment.Kind == RunKind.Lit) PlanStrung(seed, segment, side, PostKind.Light, area, output);
                    else PlanMarkers(seed, segment, side, area, output);
                }
            }
            return output.Count - before;
        }

        private static bool Lined(RunKind kind, double style, int side)
        {
            if (kind == RunKind.Open) return true;
            double both = kind == RunKind.Fenced ? 0.5 : 0.55;
            if (style < both) return true;

            // One edge only: the left or the right, evenly
            bool left = style < both + (1 - both) * 0.5;
            return left == (side < 0);
        }

        /// <summary>The chunk's world rectangle (half-open) and its keep-out test.</summary>
        private readonly struct Area
        {
            public readonly double OriginX, OriginZ;
            public readonly double MinX, MaxX, MinZ, MaxZ;
            private readonly Func<float, float, bool> _blocked;

            public Area(int chunkX, int chunkZ, float chunkSize, Func<float, float, bool> blocked)
            {
                double half = chunkSize * 0.5;
                OriginX = chunkX * (double)chunkSize;
                OriginZ = chunkZ * (double)chunkSize;
                MinX = OriginX - half;
                MaxX = OriginX + half;
                MinZ = OriginZ - half;
                MaxZ = OriginZ + half;
                _blocked = blocked;
            }

            public bool Owns(double x, double z) => x >= MinX && x < MaxX && z >= MinZ && z < MaxZ;

            public bool Blocked(double x, double z)
            {
                return _blocked != null && _blocked((float)(x - OriginX), (float)(z - OriginZ));
            }
        }

        private static double LineX(int seed, int track, double z, int side)
        {
            return RunLayout.CentreX(seed, track, z) + side * Offset;
        }

        /// <summary>Fence or light posts in stretches with gaps between them, down one edge of a segment.</summary>
        private static void PlanStrung(int seed, RunSegment segment, int side, PostKind kind, in Area area, List<Post> output)
        {
            bool fence = kind == PostKind.Fence;
            float spacing = fence ? FenceSpacing : LightSpacing;
            float minLength = fence ? FenceStretchMin : LightStretchMin;
            float maxLength = fence ? FenceStretchMax : LightStretchMax;
            float minGap = fence ? 24f : 32f;
            float maxGap = fence ? 80f : 96f;

            int track = segment.Track;
            int key = (segment.Index * 2 + (side > 0 ? 1 : 0)) * MaxStretches;
            double end = segment.EndZ - EndGap;

            // Each edge starts with a gap: the top of a run is left open (its trail sign stands there)
            double z = segment.StartZ + 16 + 24 * TerrainFeatures.U01(seed, track, key, SaltGap);
            for (int k = 0; k < MaxStretches && z + minLength <= end; k++)
            {
                int stretch = key + k;
                double length = minLength + (maxLength - minLength) * TerrainFeatures.U01(seed, track, stretch, SaltLining);
                double z0 = Math.Ceiling(z / spacing) * spacing;
                double z1 = Math.Floor(Math.Min(z + length, end) / spacing) * spacing;

                bool colours = TerrainFeatures.U01(seed, track, stretch, SaltStyle) < 0.65;
                for (double pz = z0; pz <= z1 + 1e-6; pz += spacing)
                {
                    double px = LineX(seed, track, pz, side);
                    if (!area.Owns(px, pz) || area.Blocked(px, pz)) continue;

                    var post = new Post
                    {
                        Kind = kind,
                        X = (float)(px - area.OriginX),
                        Z = (float)(pz - area.OriginZ),
                        Span = (int)Math.Round(pz / spacing),
                        Colours = colours
                    };

                    double nz = pz + spacing;
                    if (nz <= z1 + 1e-6)
                    {
                        double nx = LineX(seed, track, nz, side);
                        if (!area.Blocked(nx, nz) && !area.Blocked((px + nx) * 0.5, (pz + nz) * 0.5))
                        {
                            post.Spans = true;
                            post.NextX = (float)(nx - area.OriginX);
                            post.NextZ = (float)(nz - area.OriginZ);
                        }
                    }
                    output.Add(post);
                }

                z = z1 + minGap + (maxGap - minGap) * TerrainFeatures.U01(seed, track, stretch + 1, SaltGap);
            }
        }

        /// <summary>A few bamboo marker poles down one edge of an open run, leaning a little this way and that.</summary>
        private static void PlanMarkers(int seed, RunSegment segment, int side, in Area area, List<Post> output)
        {
            int track = segment.Track;
            int key = (segment.Index * 2 + (side > 0 ? 1 : 0)) * MaxStretches;
            double end = segment.EndZ - EndGap;

            double z = segment.StartZ + 14 + 26 * TerrainFeatures.U01(seed, track, key, SaltMarker);
            for (int k = 0; k < MaxStretches && z <= end; k++)
            {
                int marker = key + k;
                double px = LineX(seed, track, z, side);
                if (area.Owns(px, z) && !area.Blocked(px, z))
                {
                    uint look = TerrainFeatures.Hash(seed, track, marker, SaltMarker);
                    float lean = 0.06f + 0.16f * ((look & 0xFF) / 255f);
                    float turn = 2f * MathF.PI * (((look >> 8) & 0xFF) / 256f);
                    output.Add(new Post
                    {
                        Kind = PostKind.Marker,
                        X = (float)(px - area.OriginX),
                        Z = (float)(z - area.OriginZ),
                        Height = 2.1f + 0.5f * (((look >> 16) & 0xFF) / 255f),
                        LeanX = lean * MathF.Cos(turn),
                        LeanZ = lean * MathF.Sin(turn)
                    });
                }

                z += 40 + 50 * TerrainFeatures.U01(seed, track, marker, SaltLining);
            }
        }

        #endregion

        #region Build

        /// <summary>
        /// The lining that stands on chunk (chunkX, chunkZ), as one model in the chunk's own space.
        /// height gives the snow's height at a chunk-local point (asked up to a metre past the
        /// chunk's edges, where a span reaches its next post); blocked is as for Plan. The boxes that make
        /// the fencing solid are added to solids, when given, in the same space.
        /// </summary>
        public static ArtModel Build(int seed, TerrainFeatureSettings s, int chunkX, int chunkZ, float chunkSize,
            Func<float, float, float> height, Func<float, float, bool> blocked = null, List<FenceBox> solids = null)
        {
            var b = new ModelBuilder("RunLining_" + chunkX + "_" + chunkZ);
            if (height == null) return b.Build();

            var posts = new List<Post>();
            Plan(seed, s, chunkX, chunkZ, chunkSize, blocked, posts);
            FenceRuns runs = solids != null ? new FenceRuns() : null;
            for (int i = 0; i < posts.Count; i++)
            {
                Post post = posts[i];
                float y = height(post.X, post.Z);
                if (!Finite(y)) continue;

                if (post.Kind == PostKind.Fence) Fence(b, post, y, height, runs);
                else if (post.Kind == PostKind.Light) Lights(b, post, y, height);
                else Marker(b, post, y);
            }
            if (runs != null) runs.Boxes(FenceBoxes.ThinHalf, solids);
            return b.Build();
        }

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        /// <summary>A bamboo pole and, on to the next pole, an orange band that sags a little in the middle.</summary>
        private static void Fence(ModelBuilder b, Post post, float y, Func<float, float, float> height, FenceRuns runs)
        {
            b.Paint(BambooPart, BambooColor, Plastic);
            b.Tube(new Vec3(post.X, y - 0.3f, post.Z), new Vec3(post.X, y + FenceTop + 0.15f, post.Z), 0.045f, 0.04f, 4, false, true);

            if (!post.Spans) return;
            float y1 = height(post.NextX, post.NextZ);
            float mx = (post.X + post.NextX) * 0.5f, mz = (post.Z + post.NextZ) * 0.5f;
            float ym = height(mx, mz);
            if (!Finite(y1) || !Finite(ym)) return;
            if (runs != null) runs.Add(new Vec3(post.X, y, post.Z), new Vec3(post.NextX, y1, post.NextZ), FenceTop);

            var a0 = new Vec3(post.X, y + FenceBottom, post.Z);
            var a1 = new Vec3(post.X, y + FenceTop, post.Z);
            var m0 = new Vec3(mx, ym + FenceBottom + FenceSag * 0.5f, mz);
            var m1 = new Vec3(mx, ym + FenceTop - FenceSag, mz);
            var c0 = new Vec3(post.NextX, y1 + FenceBottom, post.NextZ);
            var c1 = new Vec3(post.NextX, y1 + FenceTop, post.NextZ);

            // Both faces: the band is a sheet of plastic mesh
            var across = new Vec3(post.NextZ - post.Z, 0f, post.X - post.NextX);
            var back = across * -1f;
            b.Paint(FencePart, FenceOrange, FenceOrange.Scaled(0.08f), Plastic);
            Sheet(b, a0, a1, m0, m1, across, back);
            Sheet(b, m0, m1, c0, c1, across, back);
        }

        private static void Sheet(ModelBuilder b, Vec3 lowA, Vec3 highA, Vec3 lowB, Vec3 highB, Vec3 front, Vec3 back)
        {
            b.Triangle(lowA, lowB, highB, front);
            b.Triangle(lowA, highB, highA, front);
            b.Triangle(lowA, lowB, highB, back);
            b.Triangle(lowA, highB, highA, back);
        }

        /// <summary>A green post and, on to the next post, a sagging wire hung with bulbs.</summary>
        private static void Lights(ModelBuilder b, Post post, float y, Func<float, float, float> height)
        {
            b.Paint(LightPostPart, LightPostColor, Plastic);
            b.Tube(new Vec3(post.X, y - 0.3f, post.Z), new Vec3(post.X, y + LightHeight + 0.15f, post.Z), 0.075f, 0.06f, 5, false, true);

            if (!post.Spans) return;
            float y1 = height(post.NextX, post.NextZ);
            if (!Finite(y1)) return;

            var from = new Vec3(post.X, y + LightHeight, post.Z);
            var to = new Vec3(post.NextX, y1 + LightHeight, post.NextZ);
            for (int i = 0; i < WireSegments; i++)
            {
                b.Tube(Catenary(from, to, (float)i / WireSegments), Catenary(from, to, (float)(i + 1) / WireSegments),
                    0.016f, 0.016f, 3, false, false);
            }

            for (int k = 1; k <= BulbsPerSpan; k++)
            {
                int colour = post.Colours ? (post.Span * BulbsPerSpan + k) & 3 : 3;
                if (colour == 0) b.Paint(BulbRedPart, BulbRed, BulbRed, Glass);
                else if (colour == 1) b.Paint(BulbGreenPart, BulbGreen, BulbGreen, Glass);
                else if (colour == 2) b.Paint(BulbBluePart, BulbBlue, BulbBlue, Glass);
                else b.Paint(BulbWarmPart, WarmWhite, WarmWhite, Glass);

                Vec3 at = Catenary(from, to, (float)k / (BulbsPerSpan + 1)) - new Vec3(0f, 0.05f, 0f);
                Bulb(b, at);
            }
        }

        /// <summary>The wire's curve between two post tops: a straight line pulled down most in the middle.</summary>
        public static Vec3 Catenary(Vec3 from, Vec3 to, float t)
        {
            return Vec3.Lerp(from, to, t) - Vec3.Up * (4f * WireSag * t * (1f - t));
        }

        /// <summary>An 8-triangle bulb hanging from the wire: two four-sided cones base to base, the longer one down.</summary>
        private static void Bulb(ModelBuilder b, Vec3 at)
        {
            b.Push().Translate(at.X, at.Y, at.Z);
            b.Cone(BulbRadius, 0f, BulbRadius * 1.2f, 4, false, false);
            b.Push().RotateX(180f).Cone(BulbRadius, 0f, BulbRadius * 1.9f, 4, false, false).Pop();
            b.Pop();
        }

        /// <summary>A bamboo cane leaning a little, its top wrapped in orange.</summary>
        private static void Marker(ModelBuilder b, Post post, float y)
        {
            var foot = new Vec3(post.X, y - 0.3f, post.Z);
            var top = new Vec3(post.X + post.LeanX, y + post.Height, post.Z + post.LeanZ);
            float band = 0.5f / (post.Height + 0.3f);
            Vec3 bandStart = Vec3.Lerp(foot, top, 1f - band);

            b.Paint(BambooPart, BambooColor, Plastic);
            b.Tube(foot, bandStart, 0.045f, 0.04f, 4, false, false);
            b.Paint(FencePart, FenceOrange, FenceOrange.Scaled(0.08f), Plastic);
            b.Tube(bandStart, top, 0.06f, 0.055f, 4, true, true);
        }

        #endregion
    }
}
