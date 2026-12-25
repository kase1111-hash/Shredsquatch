namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- Ice river -----------------------------------------------------------------------

        /// <summary>
        /// The ice river's own shape (m, added to the base slope) in a cycle, v metres into the section (0 to
        /// IceRiverLength): the valley that leads riders to the river and the bed the water has left, twelve metres
        /// down, which is the floor of the tunnel under the ice. The ice itself stands on top of this and is
        /// not in it. A pure function of its arguments, called for every vertex, and exactly 0 at both ends of
        /// the section. The base noise is settled here (NoiseRoom). The shape itself is IceRiverLayout's.
        /// </summary>
        public static double IceRiverHeight(int seed, int cycle, double x, double v)
        {
            return IceRiverLayout.BedOffset(seed, cycle, x, v);
        }
    }
}
