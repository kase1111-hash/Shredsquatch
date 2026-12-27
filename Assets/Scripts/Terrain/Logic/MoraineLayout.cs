namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The moraine: the long bank of stones across the slope below the end of each glacier's ice. Course metres, pure in the seed.
    /// Nothing here may ask TerrainFeatures.IsReserved or BlocksPark, which ask it.
    /// </summary>
    public static class MoraineLayout
    {
        public const int SaltMoraine = 305;

        /// <summary>Metres below the ice's end: its middle line and how far that wanders; its foot above and below; how high it is.</summary>
        public const double Middle = 46, Sway = 6, Above = 18, Below = 12, Least = 1.0, Most = 2.6;
        public const double From = Middle - Sway - Above, To = Middle + Sway + Below;

        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Glacier && s.Moraine;

        public static double Crest(int seed, int band, double x) => 0;

        public static double Height(int seed, int band, double x) => 0;

        public static double RiseAt(int seed, TerrainFeatureSettings s, double x, double z) => 0;

        /// <summary>How much of the rollers is left at z: 1 away from the moraine.</summary>
        public static double RollerRoom(int seed, TerrainFeatureSettings s, double z) => 1;

        public static double Stoniness(int seed, TerrainFeatureSettings s, double x, double z) => 0;

        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => false;
    }
}
