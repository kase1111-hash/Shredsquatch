namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- Trick park ----------------------------------------------------------------------

        /// <summary>
        /// The trick park's own local shapes (m, added to the base slope and the valley, LodgeValley) in a
        /// cycle, v metres into the section (0 to TrickParkLength): its berms, pipe and landings. A pure
        /// function of its arguments, called for every vertex, and exactly 0 at both ends of the section:
        /// the lodge's forecourt goes on from its last metre. LodgeLane(x) gives the lane's centre.
        /// Flat until the park is laid out.
        /// </summary>
        public static double ParkBowlHeight(int seed, int cycle, double x, double v)
        {
            return 0;
        }
    }
}
