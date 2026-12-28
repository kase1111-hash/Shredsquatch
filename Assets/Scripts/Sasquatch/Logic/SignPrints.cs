using System;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The line of giant footprints a sign leaves (SignSchedule): something heavy walked down the slope, a little
    /// aslant, right foot and left foot in turn, so that a rider has it beside them for a second or two and crosses
    /// it. (A line straight across the slope is gone in a blink, and too flat to be seen from afar.) Metres from where
    /// the line crosses the rider's way.
    /// </summary>
    public static class SignPrints
    {
        /// <summary>How many prints, how far from one to the next (the lope of something over three metres tall), and how far each foot is from the line's middle (m).</summary>
        public const int Count = 18;
        public const float Stride = 3.6f, FootAside = 0.45f;

        /// <summary>One foot's sole, along and across (m): half as big again as those it leaves on the chase, to be noticed at full speed and no more.</summary>
        public const float Length = 0.85f, Width = 0.5f;

        /// <summary>Its toes: how many, how far in front of the sole's middle and from each other, and the size of one (m).</summary>
        public const int Toes = 3;
        public const float ToeAhead = 0.55f, ToeApart = 0.19f, ToeLength = 0.24f, ToeWidth = 0.17f;

        /// <summary>At least this many of them, and of the MiddleCount in the middle, need open snow under them.</summary>
        public const int LeastOpen = 12, MiddleCount = 6, LeastMiddle = 4;

        // Turned this far from straight down the hill, and the toes this far out (radians)
        private const float Aslant = 0.3f, ToesOut = 0.12f;

        /// <summary>
        /// How far ahead of a rider at this pace (m/s, down the slope) the line's middle lies: some three and a half
        /// seconds, so that not even its near end comes up under their eyes.
        /// </summary>
        public static float Ahead(float pace) => Math.Clamp(pace * 3.5f, 65f, 120f);

        /// <summary>The i-th print: across the slope (world x), down it, and its yaw (about +Y from +Z).</summary>
        public static void At(int i, bool toTheRight, out float across, out float down, out float yaw)
        {
            float side = toTheRight ? 1f : -1f;
            float along = (i - (Count - 1) * 0.5f) * Stride;
            float foot = (i & 1) == 0 ? 1f : -1f;

            float sin = MathF.Sin(Aslant), cos = MathF.Cos(Aslant);
            across = side * (along * sin + foot * FootAside * cos);
            down = along * cos - foot * FootAside * sin;
            yaw = side * (Aslant + foot * ToesOut);
        }

        /// <summary>The t-th toe of a foot at yaw: metres across the slope and down it from the sole's middle.</summary>
        public static void ToeAt(int t, float yaw, out float across, out float down)
        {
            float aside = (t - (Toes - 1) * 0.5f) * ToeApart;
            float ahead = ToeAhead - 0.4f * Math.Abs(aside);
            float sin = MathF.Sin(yaw), cos = MathF.Cos(yaw);
            across = ahead * sin + aside * cos;
            down = ahead * cos - aside * sin;
        }

        /// <summary>Whether a print is one of those in the middle, where the rider passes.</summary>
        public static bool IsMiddle(int i) => i >= (Count - MiddleCount) / 2 && i < (Count + MiddleCount) / 2;
    }

    /// <summary>
    /// Where a rider will cross the slope a few seconds on: along the way they have gone on the whole, not the way
    /// the board points in the middle of a turn, and never far aside of where they are. Fed every frame.
    /// </summary>
    public struct SignAim
    {
        /// <summary>The line of footprints lies at most this far (m) aside of the rider: they reach some 9 m to each side of its middle.</summary>
        public const float MostAside = 11f;

        // Seconds of riding the way is taken from: longer than any turn, or it would point the way the last one went
        private const float Seconds = 12f;

        private float _x, _z;

        /// <summary>One frame: the rider's velocity across (world x) and down the slope (m/s).</summary>
        public void Feed(float across, float down, float dt)
        {
            if (!(dt > 0f) || float.IsNaN(across) || float.IsNaN(down)) return;
            float share = 1f - MathF.Exp(-dt / Seconds);
            _x += (across - _x) * share;
            _z += (down - _z) * share;
        }

        /// <summary>m aside of the rider, this far ahead, that the line's middle belongs.</summary>
        public float Aside(float ahead) => Math.Clamp(Wanted(ahead), -MostAside, MostAside);

        /// <summary>The rider heads near enough down the slope for the line to be where they pass.</summary>
        public bool Settled(float ahead) => Math.Abs(Wanted(ahead)) <= MostAside;

        private float Wanted(float ahead) => _x / Math.Max(3f, _z) * ahead;
    }
}
