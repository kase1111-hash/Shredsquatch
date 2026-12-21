namespace Shredsquatch.Terrain
{
    /// <summary>The two kinds of lift line: open chairs beside the runs, and a gondola's cabins climbing from a town.</summary>
    public enum LiftKind
    {
        /// <summary>Open chairs beside a groomed run.</summary>
        Chairlift = 0,
        /// <summary>Cabins climbing from a town.</summary>
        Gondola = 1
    }

    /// <summary>
    /// The ski lifts: chairlifts beside the groomed runs and a gondola climbing from every town,
    /// fixed by the seed. Workstream H owns this file; until it lands there are no lifts.
    /// Neither query ever calls TerrainFeatures.IsReserved or BlocksPark (they are part of them):
    /// lifts place themselves with IsReservedByTerrain, BlocksParkByTerrain, StructureLayout and
    /// SlalomLayout.BlocksPark only.
    /// </summary>
    public static class LiftLayout
    {
        /// <summary>
        /// True on a lift line's cut (|x - X| &lt;= 6), its station pads (+-12) and its kicker
        /// footprints: trees, rocks, coins, rails and props keep off. Part of
        /// TerrainFeatures.IsReserved. False when lifts are off (Enabled, Lifts, Runs). Stub: false.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            return false;
        }

        /// <summary>IsReserved with wider pads (+-20) and kicker footprints (+8): park lines keep off. Part of TerrainFeatures.BlocksPark. Stub: false.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            return false;
        }
    }
}
