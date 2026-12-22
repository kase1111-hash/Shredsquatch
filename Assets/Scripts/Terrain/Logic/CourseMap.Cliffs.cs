namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- Cliff section ----------------------------------------------------------------

        /// <summary>
        /// The cliff section's own shape (m, added to the base slope) in a cycle, v metres into the
        /// section (0 to CliffsLength): the terraces, which stand over the plane of Drop at each lip and
        /// under it at each foot (CliffTerraces). A pure function of its arguments, called for every vertex,
        /// and exactly 0 at both ends of the section, so the terraces never drift off Drop.
        /// </summary>
        public static double CliffTerraceHeight(int seed, int cycle, double x, double v)
        {
            return CliffTerraces.Height(seed, cycle, x, v);
        }
    }
}
