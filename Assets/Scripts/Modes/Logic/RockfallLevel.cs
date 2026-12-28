using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// How much rock comes down the couloir on a difficulty: Easy and Normal have the cycle's own groups, one off one wall at a time;
    /// from Hard on they come sooner, are more rocks with a greater one, and some come off both walls together; and whoever rides slowly meets them too.
    /// </summary>
    public readonly struct RockfallLevel
    {
        /// <summary>A group has this many rocks more than its cycle's own number, but at most Most.</summary>
        public readonly int Most, Extra;

        /// <summary>Groups come this much of the usual time after one another.</summary>
        public readonly float Interval;

        /// <summary>A group's leader is a great one (RockfallFormation.GreatMin to GreatMax), and no low stone stops a rock.</summary>
        public readonly bool Great;

        /// <summary>The share of groups that come off both walls at once.</summary>
        public readonly float BothWalls;

        /// <summary>The rider meets a group at least this long after the one before (s); 0: however it falls out.</summary>
        public readonly float Apart;

        /// <summary>A group rolls no faster than this share of the rider's own speed, so that a slow rider catches up with it as well; 0: at its own pace.</summary>
        public readonly float OfRider;

        /// <summary>Groups and rocks about at once.</summary>
        public readonly int Groups, Rocks;

        private RockfallLevel(int most, int extra, float interval, bool great, float bothWalls, float apart, float ofRider, int groups, int rocks)
        {
            Most = most;
            Extra = extra;
            Interval = interval;
            Great = great;
            BothWalls = bothWalls;
            Apart = apart;
            OfRider = ofRider;
            Groups = groups;
            Rocks = rocks;
        }

        public static RockfallLevel For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy:
                    return new RockfallLevel(RockfallSim.MinGroup, 0, 1f, false, 0f, 0f, 0f, RockfallSim.MaxGroups, RockfallSim.MaxRocks);
                case Difficulty.Hard:
                    // One group's warning is over before the next one's begins
                    return new RockfallLevel(RockfallFormation.MaxRocks, 2, 0.5f, true, 0.25f, RockfallSim.WarnSeconds, 0.5f, RockfallSim.HardGroups, RockfallSim.HardRocks);
                case Difficulty.Extreme:
                    return new RockfallLevel(RockfallFormation.MaxRocks, 3, 0.4f, true, 0.25f, 2.8f, 0.5f, RockfallSim.HardGroups, RockfallSim.HardRocks);
                default:
                    return new RockfallLevel(RockfallFormation.MaxRocks, 0, 1f, false, 0f, 0f, 0f, RockfallSim.MaxGroups, RockfallSim.MaxRocks);
            }
        }
    }
}
