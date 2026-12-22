using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The cliff section (CourseSection.Cliffs): the lips, the ways down between them, the landing lanes
    /// and what stands beside those below. Empty until it is laid out.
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
    public static class CliffSectionLayout
    {
        /// <summary>True where scattered things must not stand: the lips and faces, the landing lanes, and the boulders', cabins' and trees' own ground. Part of TerrainFeatures.IsReserved.</summary>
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
        /// True where no pickup may go and no rider be put down: on or under a face, or inside a boulder,
        /// a cabin or a tree.
        /// </summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return false;
        }

        /// <summary>
        /// Adds the section's long grind lines (a broken fence down to a lip) to output
        /// (not cleared first): those whose top end stands in the course rectangle [minX, maxX) x
        /// [minZ, maxZ), so neighbouring chunks never both have one.
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
        }
    }
}
