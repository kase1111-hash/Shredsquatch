using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The very long rails, about 250 m each: which of RailLineLayout's cells try for one before the
    /// ordinary line, how long it is and what it looks like. A steel pipe or a cable down the open
    /// mountain, an ice fin on the glacier, a snow fence across the moguls: looks an ordinary rail of that
    /// place does not have on the mountain, and everywhere two poles with a sign over the ride-on ramp
    /// (RailGateArt), so that nobody takes one for the short kind. RailLineLayout places them. Engine-free.
    /// </summary>
    public static class LongRailSupers
    {
        /// <summary>The length in plan (m).</summary>
        public const double MinRun = 235, MaxRun = 262;

        /// <summary>They lean at most this far across the fall line (m of x to a metre of z): their ends stay in their column.</summary>
        public const double MostSlant = 0.06;

        /// <summary>Spots tried in a cell before it takes an ordinary line.</summary>
        public const int Tries = 28;

        /// <summary>A line of at least this length is one of these (m).</summary>
        public const double Shortest = 230;

        public const int SaltLongRail = 460;
        public const int SaltLongRailPlace = 461;
        public const int SaltLongRailLean = 462;
        public const int SaltLongRailLook = 463;

        /// <summary>The share of a kind of place's cells that try for one.</summary>
        public const double MountainShare = 0.30, IceShare = 0.35, MogulShare = 0.35;

        /// <summary>Whether the cell (a, b) tries for one.</summary>
        public static bool Rolls(int seed, int a, int b, double share) => TerrainFeatures.U01(seed, a, b, SaltLongRail) < share;

        /// <summary>The open mountain's look: a pipe or a cable, half each.</summary>
        public static RailLineLook MountainLook(int seed, int a, int b)
        {
            return TerrainFeatures.U01(seed, a, b, SaltLongRailLook) < 0.5 ? RailLineLook.Pipe : RailLineLook.SteelCable;
        }

        /// <summary>What the HUD calls a ride of one.</summary>
        public static string Name(RailLineLook look)
        {
            switch (look)
            {
                case RailLineLook.Pipe: return "Pipeline";
                case RailLineLook.SteelCable: return "Long Cable";
                case RailLineLook.IceFin: return "Great Ice Fin";
                case RailLineLook.SnowFence: return "Long Snow Fence";
                case RailLineLook.RopeLine: return "Lake Crossing";
                default: return RailLineLooks.Name(look);
            }
        }

        /// <summary>Makes a line one of these: its name, and the sign over its ramp.</summary>
        public static void Dress(ref RailLineSpec spec, int variant)
        {
            spec.Name = Name(spec.Look);
            spec.Gate = true;
            spec.Variant = variant;
        }
    }
}
