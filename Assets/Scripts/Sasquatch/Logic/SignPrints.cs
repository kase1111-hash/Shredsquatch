using System;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The line of giant footprints a sign leaves (SignSchedule): something heavy walked across the slope, a little
    /// downhill, right foot and left foot in turn. Metres from where the line crosses the rider's way.
    /// </summary>
    public static class SignPrints
    {
        /// <summary>How many prints, how far from one to the next, and how far each foot is from the line's middle (m).</summary>
        public const int Count = 22;
        public const float Stride = 1.45f, FootAside = 0.3f;

        /// <summary>One foot's print, along and across (m): a third longer than those it leaves on the chase.</summary>
        public const float Length = 0.72f, Width = 0.42f;

        /// <summary>At least this many of them, and of the MiddleCount in the middle, need open snow under them.</summary>
        public const int LeastOpen = 14, MiddleCount = 8, LeastMiddle = 6;

        // Turned this far down the hill from straight across it, and the toes this far out (radians)
        private const float Downhill = 0.3f, ToesOut = 0.12f;

        /// <summary>How far ahead of a rider at this pace (m/s, down the slope) the line lies: some three seconds.</summary>
        public static float Ahead(float pace) => Math.Clamp(pace * 3f, 45f, 110f);

        /// <summary>The i-th print: across the slope (world x), down it, and its yaw (about +Y from +Z).</summary>
        public static void At(int i, bool toTheRight, out float across, out float down, out float yaw)
        {
            float side = toTheRight ? 1f : -1f;
            float heading = MathF.PI * 0.5f - Downhill;
            float along = (i - (Count - 1) * 0.5f) * Stride;
            float foot = (i & 1) == 0 ? 1f : -1f;

            float sin = MathF.Sin(heading), cos = MathF.Cos(heading);
            across = side * (along * sin + foot * FootAside * cos);
            down = along * cos - foot * FootAside * sin;
            yaw = side * (heading + foot * ToesOut);
        }

        /// <summary>Whether a print is one of those in the middle, where the rider passes.</summary>
        public static bool IsMiddle(int i) => i >= (Count - MiddleCount) / 2 && i < (Count + MiddleCount) / 2;
    }
}
