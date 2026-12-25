using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The layouts of the sections that dress their own ground (LightShowLayout, BoulderFieldLayout, LakeLayout,
    /// CliffSectionLayout, TrickParkLayout, LodgeLayout, ResortLayout and IceRiverLayout) and the snow tunnels in three of them (SnowTunnelLayout), asked all at once: what TerrainFeatures, LiftLayout, the pickups
    /// and the places a rider is put back on need to know. False above the high country, and
    /// when the settings are missing or switch the course's sections off. None of them calls
    /// back into any of those.
    /// </summary>
    public static class SectionLayouts
    {
        /// <summary>True where a section's own layout keeps scattered things off. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return Asked(s, z)
                && (BoulderFieldLayout.IsReserved(seed, s, x, z) || LakeLayout.IsReserved(seed, s, x, z) || CliffSectionLayout.IsReserved(seed, s, x, z)
                    || TrickParkLayout.IsReserved(seed, s, x, z) || LodgeLayout.IsReserved(seed, s, x, z)
                    || LightShowLayout.IsReserved(seed, s, x, z) || ResortLayout.IsReserved(seed, s, x, z)
                    || IceRiverLayout.IsReserved(seed, s, x, z) || SnowTunnelLayout.IsReserved(seed, s, x, z));
        }

        /// <summary>True where a section's own layout keeps the mountain's park lines off. Part of TerrainFeatures.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return Asked(s, z)
                && (BoulderFieldLayout.BlocksPark(seed, s, x, z) || LakeLayout.BlocksPark(seed, s, x, z) || CliffSectionLayout.BlocksPark(seed, s, x, z)
                    || TrickParkLayout.BlocksPark(seed, s, x, z) || LodgeLayout.BlocksPark(seed, s, x, z)
                    || LightShowLayout.BlocksPark(seed, s, x, z) || ResortLayout.BlocksPark(seed, s, x, z)
                    || IceRiverLayout.BlocksPark(seed, s, x, z) || SnowTunnelLayout.BlocksPark(seed, s, x, z));
        }

        /// <summary>True where a section keeps pickups off: whatever it built is overhead, underfoot or in the way of a run-up or a landing.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return Asked(s, z)
                && (BoulderFieldLayout.Blocks(seed, s, x, z) || LakeLayout.Blocks(seed, s, x, z) || CliffSectionLayout.Blocks(seed, s, x, z)
                    || TrickParkLayout.Blocks(seed, s, x, z) || LodgeLayout.Blocks(seed, s, x, z)
                    || LightShowLayout.Blocks(seed, s, x, z) || ResortLayout.Blocks(seed, s, x, z)
                    || IceRiverLayout.Blocks(seed, s, x, z) || SnowTunnelLayout.Blocks(seed, s, x, z));
        }

        /// <summary>
        /// True where nobody may be put back on their feet on the snow. In the park and the lodge only what really
        /// stands there counts, not the room Blocks leaves for the riding: a rider who falls in the half pipe or
        /// at the lodge's doors must be able to get up there, not at the last place far up the hill that Blocks allows.
        /// On the lake it is more than Blocks: nobody starts again right above thin ice, which only speed crosses.
        /// </summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return Asked(s, z)
                && (BoulderFieldLayout.Blocks(seed, s, x, z) || LakeLayout.BlocksRider(seed, s, x, z) || CliffSectionLayout.Blocks(seed, s, x, z)
                    || TrickParkLayout.BlocksRider(seed, s, x, z) || LodgeLayout.BlocksRider(seed, s, x, z)
                    || LightShowLayout.BlocksRider(seed, s, x, z) || ResortLayout.BlocksRider(seed, s, x, z)
                    || IceRiverLayout.BlocksRider(seed, s, x, z) || SnowTunnelLayout.BlocksRider(seed, s, x, z));
        }

        /// <summary>
        /// Adds every long grind line that a section's own layout places (all of these and the
        /// couloir's) and whose top end stands in the course rectangle [minX, maxX) x [minZ, maxZ) to
        /// output (not cleared first).
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || !Asked(s, maxZ)) return;

            BoulderFieldLayout.RailLines(seed, s, minX, minZ, maxX, maxZ, output);
            LakeLayout.RailLines(seed, s, minX, minZ, maxX, maxZ, output);
            CourseMap.CouloirRailLines(seed, s, minX, minZ, maxX, maxZ, output);
            CliffSectionLayout.RailLines(seed, s, minX, minZ, maxX, maxZ, output);
            TrickParkLayout.RailLines(seed, s, minX, minZ, maxX, maxZ, output);
            LodgeLayout.RailLines(seed, s, minX, minZ, maxX, maxZ, output);
            LightShowLayout.RailLines(seed, s, minX, minZ, maxX, maxZ, output);
            ResortLayout.RailLines(seed, s, minX, minZ, maxX, maxZ, output);
            IceRiverLayout.RailLines(seed, s, minX, minZ, maxX, maxZ, output);
        }

        private static bool Asked(TerrainFeatureSettings s, double z)
        {
            return s != null && s.Enabled && s.Sections && z >= CourseMap.HighCountryZ;
        }
    }
}
