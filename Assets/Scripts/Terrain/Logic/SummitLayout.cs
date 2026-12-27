namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The busy top of the mountain: the huts, the lift's top station and its line, and the ground they have to themselves on
    /// both sides of the first snow belt. Course metres. Nothing here may ask TerrainFeatures.IsReserved or BlocksPark, which ask it.
    /// </summary>
    public static class SummitLayout
    {
        /// <summary>From here to here down the course (m); nothing solid stands above SolidFrom.</summary>
        public const double From = -6, To = 316, SolidFrom = 16;

        /// <summary>The lift's line, and the z of its top and its bottom station.</summary>
        public const double LiftX = 32, LiftTop = 48, LiftBottom = 300;

        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Summit;

        public static bool Reaches(double fromZ, double toZ) => toZ > From && fromZ < To;

        /// <summary>The lift, one and the same every time; null without lifts or without the summit.</summary>
        public static LiftLine Lift(TerrainFeatureSettings s) => null;

        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => false;

        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z) => false;

        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double room) => false;
    }
}
