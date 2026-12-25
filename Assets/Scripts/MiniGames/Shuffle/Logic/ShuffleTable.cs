namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The shuffleboard table: nine metres of smooth wood with a gutter down each side. Space: its near end on the
    /// floor, z along it, x to the right, y up. Engine-free.
    /// </summary>
    public static class ShuffleTable
    {
        /// <summary>From the near end to the far edge, and half the smooth part between the gutters (m).</summary>
        public const float Length = 9f, Half = 0.345f;

        /// <summary>How high the wood is (LodgePlan's table), and half of the whole table with its rails.</summary>
        public const float Height = 0.9f, Outer = 0.5f;

        /// <summary>Half a puck across, and how high it is.</summary>
        public const float PuckRadius = 0.062f, PuckHeight = 0.042f;

        /// <summary>A puck is pushed from here.</summary>
        public const float StartZ = 0.34f;

        /// <summary>One that does not get past this line is taken off.</summary>
        public const float ShortZ = 4.8f;

        /// <summary>Here one, two and three points begin; the last goes to the edge, and a puck that hangs over it makes four.</summary>
        public const float OneZ = 6.2f, TwoZ = 7.4f, ThreeZ = 8.25f;

        public const int Most = 4;

        /// <summary>What a puck counts that lies still with its middle at z.</summary>
        public static int PointsAt(float z)
        {
            if (z > Length) return 0;
            if (z > Length - PuckRadius) return Most;
            return z >= ThreeZ ? 3 : z >= TwoZ ? 2 : z >= OneZ ? 1 : 0;
        }
    }
}
