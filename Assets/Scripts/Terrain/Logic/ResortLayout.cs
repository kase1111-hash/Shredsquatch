using System.Collections.Generic;
using Shredsquatch.Npc;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Everything that has a place in the mountain resort (CourseSection.Resort), below the Alpine Lodge, and what
    /// the rest of the mountain asks about it. The snow is open and nothing stands on it.
    ///
    /// Course metres in doubles; pure in the seed, so every chunk and every system gets the same answer.
    /// SectionLayouts asks this and the other layouts of the sections, and is part of TerrainFeatures.IsReserved and
    /// BlocksPark, so nothing here may ask those, nor LiftLayout, RailLineLayout or CragLayout. Engine-free.
    /// Salts 560-589 are the resort's, 590-599 its hot springs'.
    /// </summary>
    public static partial class ResortLayout
    {
        /// <summary>
        /// Nothing of the resort may be reserved, blocked or built over its last metres (m): the top station of the gondolas
        /// above the next town stands on the moguls or there (LiftLayout.GondolaZoneAbove), and finds no place on
        /// reserved ground.
        /// </summary>
        public const double LiftRoom = 80;

        /// <summary>Nor over its first metres (m): THE RESORT signs stand there (PropLayout.ResortSignAfter, 8 m either way).</summary>
        public const double SignRoom = 22;

        #region Where

        /// <summary>Is the resort there at all with these settings?</summary>
        public static bool On(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        /// <summary>True when a resort, of any cycle, lies between minZ and maxZ: the first thing to ask for a chunk.</summary>
        public static bool Reaches(double minZ, double maxZ) => CourseMap.Reaches(CourseSection.Resort, minZ, maxZ);

        /// <summary>Which cycle's resort z is in, and v metres into it. False outside the section.</summary>
        public static bool TryGetPlace(double z, out int cycle, out double v)
        {
            cycle = 0;
            v = 0;
            if (!(z >= CourseMap.HighCountryZ + CourseMap.ResortOffset)) return false;
            cycle = CourseMap.CycleOf(z);
            v = z - CourseMap.SectionStart(CourseSection.Resort, cycle);
            return v >= 0 && v < CourseMap.ResortLength;
        }

        #endregion

        #region What the chunks lay

        /// <summary>
        /// The coins that stand in the course rectangle [minX, maxX) x [minZ, maxZ), added to output. Part of
        /// TerrainFeatures.CoinTrailsInRect, which lays them, on reserved ground too. None.
        /// </summary>
        public static void CoinsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TerrainFeatures.TrailCoin> output)
        {
        }

        /// <summary>
        /// The people who belong in the rectangle, added to output, fewer when light. PeopleDirector asks this near
        /// the resort and gives the nearest a body. Nobody.
        /// </summary>
        public static void PeopleInRect(int seed, double minX, double minZ, double maxX, double maxZ, bool light, List<PersonSpot> output)
        {
        }

        /// <summary>The long grind lines whose top end stands in the rectangle, added to output (part of SectionLayouts.RailLines). None.</summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<RailLineSpec> output)
        {
        }

        /// <summary>How packed the snow is at (x, z), 0 to 1: its streets (GroundTint). 0: fresh snow.</summary>
        public static double Packed(int seed, double x, double z) => 0;

        #endregion

        #region What the rest of the mountain asks

        /// <summary>
        /// True where scattered things must not stand. Part of TerrainFeatures.IsReserved. None is: the snow
        /// is open, and its first SignRoom and last LiftRoom metres have to stay so.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => false;

        /// <summary>The whole section: the mountain's own park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(z, out _, out _);
        }

        /// <summary>True where no pickup may go. Nowhere: the snow is open.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z) => false;

        /// <summary>True where a rider may not be stood up. Nowhere: the snow is open.</summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z) => false;

        /// <summary>
        /// The x nearest to x at z where a rider may be stood up (BlocksRider), for OpenSnow and SnowAhead to look
        /// round first: x itself on open snow and outside the section.
        /// </summary>
        public static double NearestOpenX(int seed, double x, double z) => x;

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ) and a solid stands on the straight line: true with a place
        /// beside it to run for first (as LakeLayout.TryWayRound, for SasquatchAI). False with (toX, toZ) itself when
        /// the way is free, as it is everywhere on open snow.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            return false;
        }

        #endregion
    }
}
