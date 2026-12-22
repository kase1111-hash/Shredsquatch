using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The trick park above the main lodge (CourseSection.TrickPark), one to every lane
    /// (CourseMap.LodgeLane): its lines, its features and the fences that lead every rider to the
    /// lodge. Empty until it is laid out.
    /// Pure functions of the seed, the settings and the course position (metres, doubles), so
    /// every chunk agrees and a rebuilt chunk gets the same ones. Every question is asked for the whole
    /// mountain, so each turns away what is outside the section by z first, and answers for nothing
    /// when the settings are missing or switch the course's sections off.
    ///
    /// SectionLayouts asks all four of these layouts at once and is part of TerrainFeatures.IsReserved
    /// and BlocksPark and of LiftLayout's own clear test: nothing here may ask any of those, nor
    /// the long rails' layout. The terrain's own rules (TerrainFeatures.IsReservedByTerrain), StructureLayout
    /// and TownLayout may be asked.
    /// </summary>
    public static class TrickParkLayout
    {
        /// <summary>True where scattered things must not stand: the park's features with their run-ups and landings, and its fences. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return false;
        }

        /// <summary>IsReserved with room round it: the mountain's own park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return false;
        }

        /// <summary>
        /// True where no pickup may go and no rider be put down: inside or on a feature or a fence.
        /// </summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return false;
        }

        /// <summary>
        /// Adds the park's long grind lines (a steel pipe) to output
        /// (not cleared first): those whose top end stands in the course rectangle [minX, maxX) x
        /// [minZ, maxZ), so neighbouring chunks never both have one.
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
        }
    }
}
