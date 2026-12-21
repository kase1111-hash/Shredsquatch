namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The slalom courses on groomed run segments, fixed by the seed: ten gates 30 m apart between
    /// a start and a finish arch. Workstream H owns this file; until it lands there are no courses.
    /// Neither query ever calls TerrainFeatures.IsReserved or BlocksPark (they are part of them),
    /// nor LiftLayout.
    /// </summary>
    public static class SlalomLayout
    {
        /// <summary>
        /// The course's corridor (+-10 m of the run centre from StartZ - 4 to FinishZ + 4, +-13 at
        /// the arches). Part of TerrainFeatures.IsReserved. False when slalom is off (Enabled,
        /// Slalom, Runs). Stub: false.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            return false;
        }

        /// <summary>+-22 m of the run centre from StartZ - 30 to FinishZ + 30: park lines keep off. Part of TerrainFeatures.BlocksPark. Stub: false.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            return false;
        }
    }
}
