using System;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The little folding signs out on the resort's pavements (FoldingSigns, ResortLayout.SignsInRect): when a rider runs into one, what
    /// that costs them, and how it goes over. Engine-free.
    /// </summary>
    public static class FoldingSignRules
    {
        /// <summary>A rider whose board is this high over the snow is over a sign (m); half a rider's width; and half a sign's depth.</summary>
        public const float Clears = 1f, RiderHalf = 0.3f, DepthHalf = 0.3f;

        /// <summary>At more than this (km/h) a sign puts the rider down; slower it is a bump, which costs BumpCostKmh and leaves BumpKeepKmh.</summary>
        public const float WreckKmh = Constants.Speed.CrashThreshold, BumpCostKmh = 12f, BumpKeepKmh = 25f;

        /// <summary>Signs are put out this far ahead of the rider, and kept this far behind and to either side (m).</summary>
        public const double Ahead = 135, Behind = 25, Beside = 70;

        /// <summary>How many stand at once, and in the light version.</summary>
        public const int Most = 24, LightMost = 16;

        /// <summary>Seconds from the hit until it lies still, and how flat it has folded by then.</summary>
        public const float FallSeconds = 0.55f, Folded = 0.16f;

        /// <summary>
        /// Does a rider going straight from (ax, az) to (bx, bz) run into a sign? Seen from the sign: x across its face, z through it,
        /// the origin in its middle.
        /// </summary>
        public static bool Hits(float ax, float az, float bx, float bz)
        {
            const float wide = (float)ResortLayout.SignHalf + RiderHalf, deep = DepthHalf + RiderHalf;
            float from = 0f, to = 1f;
            return Clip(ax, bx - ax, wide, ref from, ref to) && Clip(az, bz - az, deep, ref from, ref to);
        }

        private static bool Clip(float p, float d, float half, ref float from, ref float to)
        {
            if (MathF.Abs(d) < 1e-6f) return MathF.Abs(p) < half;
            float a = (-half - p) / d, b = (half - p) / d;
            from = MathF.Max(from, MathF.Min(a, b));
            to = MathF.Min(to, MathF.Max(a, b));
            return from <= to;
        }

        /// <summary>
        /// How it stands seconds after the hit: turned over by over (0 standing, 1 flat on the snow, a little past it as it slaps down), its
        /// two boards folded to fold of their spread, and hop off the snow (0 to 1).
        /// </summary>
        public static void Fall(float seconds, out float over, out float fold, out float hop)
        {
            float t = MathF.Max(0f, MathF.Min(1f, seconds / FallSeconds));
            // Down in the first two thirds, then one small bounce
            float down = MathF.Min(1f, t / 0.66f), bounce = MathF.Max(0f, (t - 0.66f) / 0.34f);
            over = down * down * (3f - 2f * down) - 0.09f * 4f * bounce * (1f - bounce);
            fold = 1f + (Folded - 1f) * down;
            hop = 4f * down * (1f - down);
        }

        /// <summary>How far a hit at this speed (km/h) sends it (m).</summary>
        public static float Flies(float kmh) => 0.4f + 2.6f * MathF.Max(0f, MathF.Min(1f, kmh / 110f));
    }
}
