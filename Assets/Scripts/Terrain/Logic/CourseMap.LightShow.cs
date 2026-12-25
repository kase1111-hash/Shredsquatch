namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- Light show ----------------------------------------------------------------------

        /// <summary>
        /// The base noise settles from this far above the light show (m), on the glacier's snow below its ice, to this
        /// far into it: a slope as gentle as the show's would lie nearly level where a hollow of the hills fell in
        /// with all of the settling.
        /// </summary>
        public const double LightShowNoiseAbove = 100;
        public const double LightShowNoiseFade = 240;

        /// <summary>
        /// The light show's own local shapes (m, added to the base slope) in a cycle, v metres into the section
        /// (0 to LightShowLength). A pure function of its arguments, called for every vertex, and exactly 0 at both
        /// ends of the section. The base noise is settled here (NoiseRoom), and the show stands on that plane
        /// as it is: 0 everywhere.
        /// </summary>
        public static double LightShowHeight(int seed, int cycle, double x, double v)
        {
            return 0;
        }
    }
}
