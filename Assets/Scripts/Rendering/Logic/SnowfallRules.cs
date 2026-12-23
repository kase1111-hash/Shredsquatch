using System;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The arithmetic of the falling snow, engine-free: what the three kinds of flake are like, the box
    /// of air each kind fills, and the sums Assets/Shaders/Snowfall.shader does for every flake, written
    /// out here the same way so tests can hold them to account.
    ///
    /// The flakes are one mesh that never changes. Each has a place in a box of air round the view, and
    /// the box repeats: a flake that leaves on one side comes in on the other. The box holds everything
    /// the view can see as deep as the flakes are drawn, on any screen, and a flake is faded by how deep
    /// in the picture it is rather than by how far away: that is what keeps the edges of a wide screen as
    /// full as its middle, and no flake is ever seen to come or go.
    /// </summary>
    public static class SnowfallRules
    {
        public const int Kinds = 3;

        /// <summary>One kind of flake.</summary>
        public readonly struct Kind
        {
            /// <summary>Its share of all the flakes in the mesh.</summary>
            public readonly float Share;

            /// <summary>How deep in the picture the last of them are drawn, m.</summary>
            public readonly float Depth;

            /// <summary>Across, m: bigger than life, or a flake would be under a pixel two metres off.</summary>
            public readonly float MinSize, MaxSize;

            public readonly float Alpha;

            /// <summary>m/s down, on an ordinary day and in a storm.</summary>
            public readonly float Fall, StormFall;

            /// <summary>m to each side it sways, and how often in ClockSeconds (a whole number, so the clock can start over).</summary>
            public readonly float Sway;
            public readonly int Sways;

            /// <summary>No flake is drawn taller than this share of the picture, however near.</summary>
            public readonly float Cap;

            /// <summary>The most it is drawn out into a streak, as a share of its size.</summary>
            public readonly float Stretch;

            /// <summary>The share of the rider's speed it is carried along at: the light ones hang in the air long enough to be seen.</summary>
            public readonly float Drag;

            public Kind(float share, float depth, float minSize, float maxSize, float alpha, float fall, float stormFall,
                float sway, int sways, float cap, float stretch, float drag)
            {
                Share = share;
                Depth = depth;
                MinSize = minSize;
                MaxSize = maxSize;
                Alpha = alpha;
                Fall = fall;
                StormFall = stormFall;
                Sway = sway;
                Sways = sways;
                Cap = cap;
                Stretch = stretch;
                Drag = drag;
            }
        }

        private static readonly Kind[] Table =
        {
            new Kind(0.09f, 12f, 0.130f, 0.250f, 0.42f, 1.6f, 2.2f, 0.35f, 10, 0.055f, 1.4f, 0.25f),
            new Kind(0.14f, 8f, 0.085f, 0.150f, 0.92f, 1.3f, 1.8f, 0.25f, 14, 0.050f, 1.0f, 0.25f),
            new Kind(0.77f, 15f, 0.038f, 0.064f, 0.90f, 3.2f, 4.5f, 0f, 0, 0.016f, 3.0f, 0f)
        };

        public static ref readonly Kind Of(SnowKind kind) => ref Table[(int)kind];

        /// <summary>The clock the flakes sway and turn by starts over after this long; everything in it goes round a whole number of times.</summary>
        public const float ClockSeconds = 40f;

        /// <summary>The most a star turns, in whole turns a ClockSeconds: 36 degrees a second, either way.</summary>
        public const int MostTurns = 4;

        /// <summary>Flakes fade out over the last of their depth, from this share of it on.</summary>
        public const float FadeFrom = 0.65f;

        /// <summary>m in front of the lens: gone at the first, all there at the second.</summary>
        public const float NearClear = 0.6f;
        public const float NearFull = 1.5f;

        /// <summary>No flake is drawn smaller than this many pixels: what it gains in size it loses in strength.</summary>
        public const float LeastPixels = 1.6f;

        /// <summary>A share of the flakes is thinned out over this much of it, so that a change of weather fades them.</summary>
        public const float RankBand = 0.05f;

        /// <summary>s the lens is open: how far a flake smears.</summary>
        public const float Shutter = 1f / 250f;

        /// <summary>A camera going faster than this has been put down somewhere else, m/s.</summary>
        public const float FastestCamera = 80f;

        #region The box of air

        // The view the box has to hold: FirstPersonCamera's own numbers, at any speed
        private const float BaseFov = 75f;
        private const float MaxFov = 100f;
        private const float FovInfluence = 0.2f;
        private const float AnySpeed = 1000f;

        private const float NarrowestAspect = 0.3f;
        private const float WidestAspect = 5f;
        private const float UsualAspect = 16f / 9f;

        // How far up or down the view tips with the box still round all of it. Further down there is
        // only the snow at the rider's feet to see
        private const float MostTilt = 40f * MathF.PI / 180f;

        // Room to spare round the view, for a flake's own size and sway
        private const float Spare = 1.05f;

        /// <summary>A screen's width over its height, made safe to reckon with.</summary>
        public static float SafeAspect(float aspect)
        {
            if (!(aspect > 0f) || float.IsInfinity(aspect)) return UsualAspect;
            return Math.Clamp(aspect, NarrowestAspect, WidestAspect);
        }

        /// <summary>The widest the view gets on a screen of this aspect, degrees from bottom to top.</summary>
        public static float WidestFov(float aspect)
        {
            return ViewFov.Apply(SpeedFov.Target(BaseFov, MaxFov, FovInfluence, AnySpeed), SafeAspect(aspect), BaseFov);
        }

        /// <summary>
        /// The box for flakes drawn depth metres deep: its side and height, and how far ahead of the eye,
        /// along the view, its middle is. It holds the whole view down to that depth whichever way the
        /// rider looks round, and well up and down.
        /// </summary>
        public static void Box(float aspect, float depth, out float side, out float height, out float ahead)
        {
            aspect = SafeAspect(aspect);
            float t = MathF.Tan(WidestFov(aspect) * 0.5f * MathF.PI / 180f);
            float across = t * aspect;

            // Seen from above, the view reaches from the eye to the corners of its far end, and tipped it
            // reaches further on. The middle goes where both are as far off, a depth of 1 ahead at most
            float cos = MathF.Cos(MostTilt), sin = MathF.Sin(MostTilt);
            float middle = 1f, reach = Corner(1f);
            if (reach < 1f)
            {
                float low = 0.5f;
                for (int i = 0; i < 20; i++)
                {
                    float half = 0.5f * (low + middle);
                    if (Corner(half) < half) middle = half;
                    else low = half;
                }
                reach = middle;
            }
            float tall = MathF.Max(MathF.Max(t, middle * sin), (1f - middle) * sin + t * cos);

            side = 2f * depth * reach * Spare;
            height = 2f * depth * tall * Spare;
            ahead = depth * middle;

            float Corner(float at)
            {
                float on = MathF.Max(1f - at, (1f - at) * cos + t * sin);
                return MathF.Sqrt(on * on + across * across);
            }
        }

        private const int UsualQuads = 20000;       // at 16:9
        public const int LeastQuads = 8000;
        public const int MostQuads = 48000;
        private const float LightShare = 0.45f;      // on Low and on phones

        /// <summary>How many flakes the mesh has for a screen: as many to the cubic metre on each, up to the most there may be.</summary>
        public static int Quads(float aspect, bool light)
        {
            float share = Volume(aspect) / Volume(UsualAspect);
            return Math.Clamp((int)MathF.Round(UsualQuads * share * (light ? LightShare : 1f)), LeastQuads, MostQuads);
        }

        private static float Volume(float aspect)
        {
            Box(aspect, 1f, out float side, out float height, out _);
            return side * side * height;
        }

        /// <summary>Whether a mesh made for one screen has to be made again for another.</summary>
        public static bool NeedsAnother(float madeFor, float aspect)
        {
            return MathF.Abs(SafeAspect(aspect) / SafeAspect(madeFor) - 1f) > 0.05f;
        }

        /// <summary>
        /// Every corner of every flake, four to a flake, for quads of them. The same each time.
        /// </summary>
        public static SnowfallVertex[] Build(int quads)
        {
            var vertices = new SnowfallVertex[quads * 4];
            var random = new ArtRandom(8231);
            int clumps = (int)MathF.Round(quads * Table[0].Share), classics = (int)MathF.Round(quads * Table[1].Share);
            for (int i = 0; i < quads; i++)
            {
                SnowKind kind = i < clumps ? SnowKind.Clump : i < clumps + classics ? SnowKind.Classic : SnowKind.Pellet;
                var flake = new SnowfallVertex
                {
                    X = random.Next(),
                    Y = random.Next(),
                    Z = random.Next(),
                    Kind = (byte)kind,
                    Cell = (byte)(FlakeAtlas.First(kind) + Math.Min((int)(random.Next() * FlakeAtlas.Count(kind)), FlakeAtlas.Count(kind) - 1)),
                    Size = Roll(ref random),
                    Phase = Roll(ref random),
                    Turn = Roll(ref random),
                    Rank = Roll(ref random)
                };
                for (int corner = 0; corner < 4; corner++)
                {
                    flake.CornerX = (byte)(corner == 1 || corner == 2 ? 255 : 0);
                    flake.CornerY = (byte)(corner >= 2 ? 255 : 0);
                    vertices[i * 4 + corner] = flake;
                }
            }
            return vertices;
        }

        private static byte Roll(ref ArtRandom random) => (byte)Math.Min(255, (int)(random.Next() * 256f));

        /// <summary>The two triangles of each flake.</summary>
        public static int[] Triangles(int quads)
        {
            var indices = new int[quads * 6];
            for (int i = 0; i < quads; i++)
            {
                int at = i * 6, v = i * 4;
                indices[at] = v;
                indices[at + 1] = v + 2;
                indices[at + 2] = v + 1;
                indices[at + 3] = v;
                indices[at + 4] = v + 3;
                indices[at + 5] = v + 2;
            }
            return indices;
        }

        #endregion

        #region Where a flake is: the shader's own sums

        /// <summary>
        /// How far round the box the flakes have come along one side, 0 (inclusive) to 1 (exclusive):
        /// drift is how far they have drifted and centre where the box's middle is, both along the course
        /// in doubles, so neither the length of a run nor the world being moved under the rider is felt.
        /// </summary>
        public static float Phase(double drift, double centre, double side)
        {
            double turns = (drift - centre) / side;
            float phase = (float)(turns - Math.Floor(turns));
            return phase < 1f ? phase : 0f;     // a hair under one rounds up to it
        }

        /// <summary>m from the box's middle along one side, for a flake's place in the mesh (0-1).</summary>
        public static float Wrap(float seed, float phase, float side)
        {
            float sum = seed + phase;
            return (sum - MathF.Floor(sum) - 0.5f) * side;
        }

        /// <summary>How much of a flake is seen at a depth in the picture, m in front of the lens.</summary>
        public static float Fade(float depth, float deepest)
        {
            float far = 1f - Smooth((depth - FadeFrom * deepest) / ((1f - FadeFrom) * deepest));
            return far * Clamp01((depth - NearClear) / (NearFull - NearClear));
        }

        /// <summary>How much of a flake of this rank (0-1) is seen when share of its kind is falling.</summary>
        public static float Shown(float share, float rank)
        {
            return Clamp01((share * (1f + RankBand) - rank) / RankBand);
        }

        /// <summary>
        /// How big a flake is drawn, m, and what is left of its strength: never under LeastPixels nor over
        /// its kind's Cap. tan is that of half the view's height, pixels the picture's height.
        /// </summary>
        public static float Drawn(float size, float depth, float tan, float pixels, float cap, out float strength)
        {
            float view = 2f * depth * tan;
            float least = LeastPixels / pixels * view;
            float drawn = MathF.Max(size, least);
            strength = size / drawn * (size / drawn);
            return MathF.Min(drawn, cap * view);
        }

        #endregion

        private static float Clamp01(float t) => t > 0f ? (t < 1f ? t : 1f) : 0f;

        private static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
