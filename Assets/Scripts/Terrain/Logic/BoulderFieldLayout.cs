using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The boulder field below the glacier (CourseSection.Boulders): the boulders, the narrow icy creeks
    /// between them and the ice ramps from one creek to the next. Empty until it is laid out.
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
    public static class BoulderFieldLayout
    {
        /// <summary>True where scattered things must not stand: the creeks and their banks, the ramps with their landings, and the boulders' own ground. Part of TerrainFeatures.IsReserved.</summary>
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
        /// True where no pickup may go and no rider be put down: inside a boulder or under a ramp.
        /// </summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return false;
        }

        /// <summary>
        /// Adds the section's long grind lines (a line of logs laid across the boulders) to output
        /// (not cleared first): those whose top end stands in the course rectangle [minX, maxX) x
        /// [minZ, maxZ), so neighbouring chunks never both have one.
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
        }

        /// <summary>
        /// How icy the boulder field is at (x, z): 1 when the middle of the 4 m quad of the course that
        /// holds it (GlacierLayout.Quad) is in a creek, else 0. No fade, so the grip underfoot and the
        /// ice as drawn agree cell by cell. GlacierLayout.IceAmount asks this outside the glacier and
        /// checks the settings; 0 outside the section.
        /// </summary>
        public static double IceAt(int seed, double x, double z)
        {
            return 0;
        }
    }
}
