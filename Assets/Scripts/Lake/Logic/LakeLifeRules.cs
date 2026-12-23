namespace Shredsquatch.Lake
{
    /// <summary>What there is of the lake's life near the rider.</summary>
    public enum LakeSet
    {
        None,
        Skaters,
        Hockey
    }

    /// <summary>
    /// Which of the lake's two sets is out, by how far down the rider is: one at a time, so ten bodies do for both.
    /// Each comes out while it is still a long way off and goes once it is well behind. Engine-free.
    /// </summary>
    public static class LakeLifeRules
    {
        /// <summary>Bodies there are to go round, and with the light tree line.</summary>
        public const int Pool = 10, LightPool = 6;

        /// <summary>A set is out from this far above its first metre to this far below its last (m).</summary>
        public const float Ahead = 175f, Behind = 45f;

        /// <summary>The callout comes this far above it (m).</summary>
        public const float CallAhead = 120f;

        /// <summary>The Sasquatch sends them running from this near (m, along the lake from the set's middle).</summary>
        public const float BeastReach = 75f;

        /// <summary>The set for a rider at z: hockeyFrom.. are the course places of the two (from their top edges to their bottom ones).</summary>
        public static LakeSet SetAt(double z, double skatersFrom, double skatersTo, double hockeyFrom, double hockeyTo)
        {
            // The game below counts first: whoever has the skaters behind them looks down the lake
            if (z >= hockeyFrom - Ahead && z <= hockeyTo + Behind) return LakeSet.Hockey;
            return z >= skatersFrom - Ahead && z <= skatersTo + Behind ? LakeSet.Skaters : LakeSet.None;
        }
    }
}
