namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- Resort --------------------------------------------------------------------------

        /// <summary>
        /// The resort's own local shapes (m, added to the base slope) in a cycle, v metres into the section
        /// (0 to ResortLength). A pure function of its arguments, called for every vertex, and exactly 0 at both
        /// ends of the section: the lodge's terrace goes on from its last metre. The base noise stays settled
        /// from the lodge down (NoiseRoom), and the resort stands on that plane as it is: 0 everywhere.
        /// </summary>
        public static double ResortHeight(int seed, int cycle, double x, double v)
        {
            return 0;
        }
    }
}
