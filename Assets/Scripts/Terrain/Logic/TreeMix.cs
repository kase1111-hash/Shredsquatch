namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Which kind of tree a scattered tree is: mostly evergreens, a few birches and some dead
    /// snags, by zone. It used to be a uniform pick over every tree prefab, so with one pine and
    /// one dead tree in the registry half the slope stood grey and bare. The pick takes one number
    /// the caller has already drawn (0 to 1), so the seeded stream it comes from moves on exactly
    /// as before.
    /// </summary>
    public static class TreeMix
    {
        /// <summary>The kinds of scattered tree, as the prefab registry keeps them apart.</summary>
        public enum Kind
        {
            Conifer,
            Birch,
            Dead
        }

        /// <summary>Which of a kind's prefabs a tree is (a hash of the tree's index and chunk).</summary>
        public const int SaltPrefab = 121;

        // Shares of conifers, birches and dead trees in the Tutorial, Forest and Extreme zones.
        // Snags rise near the tree line, where they read brown against the snow.
        private static readonly double[,] Weights =
        {
            { 0.70, 0.20, 0.10 },
            { 0.75, 0.15, 0.10 },
            { 0.70, 0.08, 0.22 }
        };

        /// <summary>How many zones there are (0 Tutorial, 1 Forest, 2 Extreme).</summary>
        public const int Zones = 3;

        /// <summary>The share of kind in zone (out-of-range zones take the nearest one), before any kind is found empty.</summary>
        public static double Weight(int zone, Kind kind)
        {
            return Weights[ClampZone(zone), (int)kind];
        }

        /// <summary>
        /// The kind of tree for the draw u (0 to 1) in zone, among the kinds that have at least one
        /// prefab (conifers, birches and dead give how many each has): the zone's weights shared
        /// out again over those kinds. With no prefab of any kind it answers Conifer.
        /// </summary>
        public static Kind Pick(double u, int zone, int conifers, int birches, int dead)
        {
            int row = ClampZone(zone);
            double wc = conifers > 0 ? Weights[row, 0] : 0;
            double wb = birches > 0 ? Weights[row, 1] : 0;
            double wd = dead > 0 ? Weights[row, 2] : 0;
            double total = wc + wb + wd;
            if (!(total > 0)) return Kind.Conifer;

            double at = (u < 0 ? 0 : u) * total;
            if (wc > 0 && (at < wc || (wb <= 0 && wd <= 0))) return Kind.Conifer;
            if (wb > 0 && (at < wc + wb || wd <= 0)) return Kind.Birch;
            return Kind.Dead;
        }

        /// <summary>
        /// Which of count prefabs tree number index of chunk (chunkX, chunkZ) is: uniform over
        /// them, from a hash rather than a draw from the seeded stream.
        /// </summary>
        public static int PrefabIndex(int seed, int chunkX, int chunkZ, int index, int count)
        {
            if (count <= 1) return 0;
            uint chunk = TerrainFeatures.Hash(seed, chunkX, chunkZ, SaltPrefab);
            return (int)(TerrainFeatures.Hash(unchecked((int)chunk), index, 0, SaltPrefab) % (uint)count);
        }

        private static int ClampZone(int zone)
        {
            return zone < 0 ? 0 : (zone >= Zones ? Zones - 1 : zone);
        }
    }
}
