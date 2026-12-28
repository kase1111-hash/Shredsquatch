using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// A ring of wooded foothills between the rider and the far ranges, in three depths: broken crags of rock and snow, in
    /// front of them hills with a far forest, blue with haze, and in front of those a near forest, darker, tree by tree.
    /// Clumps of trees stand higher than others, a few wear snow, and there are clearings of snow between them. The far
    /// ranges are mostly the sky's own colours; these hills keep green and grey in view after the fog has taken the
    /// snow: green by day, olive at dusk, dark at night, and gone in a storm like the ranges.
    ///
    /// Shapes and colours only, as plain data, like SkyDome. SkyBackdrop draws them after the
    /// ranges, so they cover the far ranges' lower slopes and the far ranges show above them,
    /// and turns them a little as the rider crosses the mountain, so the near hills slide
    /// against the far ones (ParallaxDegrees).
    /// </summary>
    public static class SkyFoothills
    {
        /// <summary>Degrees above the slope's horizon of the hills' foot: out of sight in the haze, like the ranges' feet.</summary>
        public const float FootHeight = SkyRanges.Foot;

        /// <summary>Where the hills come out of the haze: the slope's horizon itself.</summary>
        public const float HazeLine = 0f;

        /// <summary>No tree's tip is higher than this above the slope's horizon (degrees).</summary>
        public const float HighestTree = 3.6f;

        /// <summary>The forests, the far one first.</summary>
        public const int Forests = 2;

        // The crags: how many round the ring, and where their snow begins
        private const int Crags = 40;
        private const float CragSnowLine = 2.0f;

        /// <summary>
        /// Conifers seen from afar: a dark, yellowish green, so the bluish light of midday leaves
        /// them green rather than teal. Each tree is shaded a little lighter or darker.
        /// </summary>
        public static readonly SkyColor ForestAlbedo = new SkyColor(0.10f, 0.29f, 0.09f);

        /// <summary>
        /// How much lighter or darker a tree is at most, as a fraction of every channel alike: enough to tell the
        /// trees apart, not so much that the forest reads as stripes.
        /// </summary>
        public const float ShadeSpread = 0.22f;

        // The forests: how many trees round the ring, how tall and how wide they are, how much haze lies over them
        // and how far up the mist reaches (degrees)
        private static readonly int[] Trees = { 640, 560 };
        private static readonly float[] TreeLow = { 0.28f, 0.44f }, TreeHigh = { 0.70f, 1.30f };
        private static readonly float[] TreeWide = { 0.62f, 0.66f };
        private static readonly float[] Haze = { 0.40f, 0.08f };
        private static readonly float[] Mist = { 0.95f, 0.42f };
        private static readonly int[] Clearings = { 26, 30 };

        // Of the hills under a forest: columns round the ring
        private const int GroundColumns = 120;

        /// <summary>
        /// Metres the hills seem to stand from the rider, for parallax: crossing 288 m of the
        /// mountain (one chute lane) turns them about 8 degrees.
        /// </summary>
        public const float ParallaxDistance = 2000f;

        /// <summary>
        /// The axis the hills turn about for parallax: the built slope's own up (its normal), so they
        /// turn in the plane of the slope's horizon and stay seated on it at any angle (within
        /// 0.06 degrees). Turned about the world's up instead, hills built for the side or the
        /// back of the slope, where its horizon is level or raised, would come round to the
        /// front, where it falls away, and stand that much higher than built: almost 4 degrees
        /// with the rider a kilometre across, 12 at a quarter turn.
        /// </summary>
        public static readonly Vec3 ParallaxAxis = new Vec3(0f, 1f, SkyModel.StartGrade).Normalized();

        private const float Deg = MathF.PI / 180f;

        // The dice: the crags' peaks, and for each forest its trees and its clearings
        private const uint CragStream = 300u, TreeStream = 400u, ClearingStream = 500u, GroundStream = 600u;

        #region Shape

        /// <summary>
        /// Degrees the crags' skyline stands above the slope's horizon at an azimuth (0 = downhill): massifs of broken,
        /// pointed peaks with low hills between them, 1.3 to 5.5 high, so the far ranges and the sky stay in view over
        /// them. The same all the way round and every time.
        /// </summary>
        public static float Crest(float azimuthDegrees)
        {
            return CragLine.At(azimuthDegrees);
        }

        private static SkyRanges.Skyline _crags;

        private static SkyRanges.Skyline CragLine => _crags ??= SkyRanges.Ring(Crags,
            (p, a) => 1.5f + 3.9f * Mass(a * Deg) * (0.45f + 0.55f * SkyHash.Unit(p, CragStream + 10u)),
            (p, a) => 1.3f + 1.0f * Mass(a * Deg) * SkyHash.Unit(p, CragStream + 11u), CragStream);

        // Where the high ground is, 0-1: a few massifs round the ring
        private static float Mass(float a)
        {
            float m = 0.55f - 0.42f * MathF.Cos(7f * a + 0.35f) + 0.25f * MathF.Sin(12f * a + 0.4f);
            return Clamp01(m);
        }

        /// <summary>
        /// Degrees above the slope's horizon of the ground a forest's top row of trees stands on: long, low hills, the far
        /// forest's higher than the near one's.
        /// </summary>
        public static float Hill(int forest, float azimuthDegrees)
        {
            float a = azimuthDegrees * Deg;
            return forest == 0
                ? 2.00f + 0.34f * MathF.Sin(5f * a + 1.9f) + 0.22f * MathF.Sin(13f * a + 0.6f) + 0.10f * MathF.Sin(29f * a)
                : 1.02f + 0.24f * MathF.Sin(4f * a + 4.2f) + 0.17f * MathF.Sin(11f * a + 2.2f) + 0.08f * MathF.Sin(23f * a + 1f);
        }

        #endregion

        #region Parallax

        /// <summary>
        /// Degrees to turn the hills about ParallaxAxis with the camera cameraX metres across the
        /// mountain, as if they stood ParallaxDistance away: the hills ahead slide the other way
        /// to the rider (left as they cross to the right) against far ridges that stay put. A
        /// turn rather than a rebuilt mesh: it is right straight ahead, where the rider looks,
        /// and only roughly right to the sides and behind.
        /// </summary>
        public static float ParallaxDegrees(float cameraX)
        {
            if (float.IsNaN(cameraX)) return 0f;
            return -MathF.Atan(cameraX / ParallaxDistance) / Deg;
        }

        #endregion

        #region Mesh

        /// <summary>The hills, from the crags at the back to the near forest. light: about half of the faces, for a phone.</summary>
        public static SkyFacets Build(bool light)
        {
            var hills = new SkyFacets();
            SkyRanges.AddRange(hills, CragLine, light, new SkyRanges.Style { Haze = 0.26f, Mist = 0.9f, SnowLine = CragSnowLine, Stream = CragStream + 20u });
            for (int forest = 0; forest < Forests; forest++)
            {
                AddGround(hills, forest, light);
                AddClearings(hills, forest, light);
                AddTrees(hills, forest, light);
            }
            return hills;
        }

        // The wooded ground itself: a dark band from the haze up to the hill's edge
        private static void AddGround(SkyFacets hills, int forest, bool light)
        {
            int columns = light ? GroundColumns / 2 : GroundColumns;
            for (int c = 0; c < columns; c++)
            {
                float from = c * 360f / columns, to = (c + 1) * 360f / columns;
                float a = Hill(forest, from), b = Hill(forest, to);
                int face = hills.AddFace(Shaded(ForestAlbedo, 1f + 0.5f * ShadeSpread * SkyHash.Signed(c, GroundStream + (uint)forest)),
                    (from + to) * 0.5f, (a - b) * 0.5f, 1f, 0.6f);

                int below0 = hills.Point(face, HazeLine, from, 1f), below1 = hills.Point(face, HazeLine, to, 1f);
                int mid0 = hills.Point(face, a * 0.5f, from, HazeAt(forest, a * 0.5f)), mid1 = hills.Point(face, b * 0.5f, to, HazeAt(forest, b * 0.5f));
                int top0 = hills.Point(face, a, from, HazeAt(forest, a)), top1 = hills.Point(face, b, to, HazeAt(forest, b));
                hills.Triangle(top0, top1, mid1);
                hills.Triangle(top0, mid1, mid0);
                hills.Triangle(mid0, mid1, below1);
                hills.Triangle(mid0, below1, below0);
                SkyRanges.AddFoot(hills, from, to);
            }
        }

        // Meadows of snow between the trees: low, slanting patches with a ragged edge
        private static void AddClearings(SkyFacets hills, int forest, bool light)
        {
            uint stream = ClearingStream + 10u * (uint)forest;
            int count = Clearings[forest];
            for (int i = 0; i < count; i++)
            {
                float azimuth = (i + 0.5f + 0.4f * SkyHash.Signed(i, stream)) * 360f / count;
                float half = 0.7f + 1.5f * SkyHash.Unit(i, stream + 1u), hill = Hill(forest, azimuth);
                float middle = hill * (0.60f + 0.22f * SkyHash.Unit(i, stream + 2u));
                float thick = (forest == 0 ? 0.13f : 0.10f) + 0.09f * SkyHash.Unit(i, stream + 3u), lean = 0.16f * SkyHash.Signed(i, stream + 4u);
                int face = hills.AddFace(SkyRanges.SnowAlbedo, azimuth, -lean, 1f, 0.5f);

                int Edge(float x, float y) => hills.Point(face, middle + lean * x + y * thick, azimuth + x * half, Math.Max(0.30f, HazeAt(forest, middle)));
                int left = Edge(-1f, 0f), right = Edge(1f, 0f);
                int upLeft = Edge(-0.45f, 0.8f), upRight = Edge(0.35f, 1f);
                int lowLeft = Edge(-0.3f, -0.9f), lowRight = Edge(0.5f, -0.7f);
                hills.Triangle(left, upLeft, lowLeft);
                hills.Triangle(upLeft, upRight, lowLeft);
                hills.Triangle(upRight, lowRight, lowLeft);
                if (!light) hills.Triangle(upRight, right, lowRight);
            }
        }

        // Tree by tree: a pointed one is two faces, the left side and the right, so the sun lights the one or the other
        private static void AddTrees(SkyFacets hills, int forest, bool light)
        {
            uint stream = TreeStream + 10u * (uint)forest;
            int count = light ? Trees[forest] / 2 : Trees[forest];
            float broader = light ? 1.5f : 1f;

            // The row behind first, on the hill's edge, and then the row that stands below it
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < count; i++)
                {
                    if ((SkyHash.Unit(i, stream) < 0.62f ? 0 : 1) != row) continue;
                    float azimuth = (i + 0.5f + 0.45f * SkyHash.Signed(i, stream + 1u)) * 360f / count;

                    // They grow in clumps, high in the middle and low at the edges
                    float clump = SkyHash.Noise(azimuth * 0.42f, 3f + forest, stream + 2u);
                    float tall = TreeLow[forest] + (TreeHigh[forest] - TreeLow[forest]) * Clamp01(0.15f + 0.6f * clump + 0.4f * SkyHash.Signed(i, stream + 3u));
                    float half = 0.5f * TreeWide[forest] * broader * (0.7f + 0.3f * tall / TreeHigh[forest]) * (0.85f + 0.3f * SkyHash.Unit(i, stream + 4u));
                    float ground = Hill(forest, azimuth) - 0.08f - (row == 1 ? 0.20f + 0.34f * Hill(forest, azimuth) * SkyHash.Unit(i, stream + 5u) : 0f);

                    // A few have the snow still on them
                    float frost = SkyHash.Unit(i, stream + 6u) < 0.16f ? 0.34f : 0f;
                    SkyColor cover = SkyColor.Lerp(Shaded(ForestAlbedo, 1f + ShadeSpread * SkyHash.Signed(i, stream + 7u)), SkyRanges.SnowAlbedo, frost);

                    int left = hills.AddFace(cover, azimuth, -0.75f, 0.45f, 0.5f), right = hills.AddFace(cover, azimuth, 0.75f, 0.45f, 0.5f);
                    float low = HazeAt(forest, ground), high = HazeAt(forest, ground + tall), sit = -0.05f * tall;
                    hills.Triangle(hills.Point(left, ground, azimuth - half, low), hills.Point(left, ground + tall, azimuth, high),
                        hills.Point(left, ground + sit, azimuth + 0.1f * half, low));
                    hills.Triangle(hills.Point(right, ground + sit, azimuth + 0.1f * half, low), hills.Point(right, ground + tall, azimuth, high),
                        hills.Point(right, ground, azimuth + half, low));
                }
            }
        }

        private static float HazeAt(int forest, float above) => SkyRanges.HazeAt(above, Mist[forest], Haze[forest]);

        private static SkyColor Shaded(SkyColor c, float k) => new SkyColor(c.R * k, c.G * k, c.B * k);

        #endregion

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}
