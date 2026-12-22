using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Where the animals may be, and the hash salts every species rolls with. z is world metres
    /// downhill (the run starts near z = 0). Each species keeps its own tuning beside its code;
    /// what they all share is here.
    /// </summary>
    public static class WildlifeRules
    {
        /// <summary>No animal is placed before the rider has come this far down (test spots and the start line stay empty).</summary>
        public const float StartZ = 500f;

        /// <summary>
        /// No animal is placed past this on the mountain: the glacier's features start 200 m further
        /// down (the NPC riders' limit too). Further down they live on the stretches WildlifeRange gives.
        /// </summary>
        public const float LimitZ = (float)(GlacierLayout.StartZ - GlacierLayout.FeatureMargin);

        /// <summary>Animals leave once they are this far from the rider (unless a species says otherwise, like the chased bear).</summary>
        public const float DespawnDistance = 400f;

        /// <summary>
        /// A quiet moment to build the animals' bodies ahead of time: not riding (the title, a
        /// pause, the results), or riding where no animal is placed yet.
        /// </summary>
        public static bool CanWarmUp(bool riding, float riderZ)
        {
            return !riding || riderZ < StartZ - 100f;
        }

        // Hash salts (TerrainFeatures.Hash/U01, last argument): 101-119 are the animals'.
        // Elk 101-105
        public const int SaltElkSchedule = 101;
        public const int SaltElkPlace = 102;
        public const int SaltElkSide = 103;
        public const int SaltElkHerd = 104;
        public const int SaltElkChance = 105;

        // Foxes 106-110
        public const int SaltFoxSchedule = 106;
        public const int SaltFoxPlace = 107;
        public const int SaltFoxSide = 108;
        public const int SaltFoxPair = 109;
        public const int SaltFoxChance = 110;

        // Birds 111-113
        public const int SaltBirdTree = 111;
        public const int SaltBirdFlock = 112;
        public const int SaltBirdChance = 113;

        // The bear 114-117 (118 and 119 are spare)
        public const int SaltBearSchedule = 114;
        public const int SaltBearPlace = 115;
        public const int SaltBearSide = 116;
        public const int SaltBearChance = 117;

        /// <summary>Every salt from 101 to 119, for the test that keeps them unique.</summary>
        public static readonly int[] Salts =
        {
            SaltElkSchedule, SaltElkPlace, SaltElkSide, SaltElkHerd, SaltElkChance,
            SaltFoxSchedule, SaltFoxPlace, SaltFoxSide, SaltFoxPair, SaltFoxChance,
            SaltBirdTree, SaltBirdFlock, SaltBirdChance,
            SaltBearSchedule, SaltBearPlace, SaltBearSide, SaltBearChance
        };

        // The high country's own rolls: a stretch's first herd and a cycle's bear (280-284, 282 on are spare)
        public const int SaltElkStretch = 280;
        public const int SaltBearCycle = 281;
    }
}
