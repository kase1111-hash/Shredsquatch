namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- Boulder field ---------------------------------------------------------------

        /// <summary>
        /// The boulder field's own shape (m, added to the base slope) in a cycle, v metres into the
        /// section (0 to BouldersLength): the creeks' beds and banks (BoulderCreeks). A pure function of its
        /// arguments, 0 at both ends of the section, called for every vertex. Which cells are ice is
        /// BoulderFieldLayout.IceAt's to say.
        /// </summary>
        public static double BoulderHeight(int seed, int cycle, double x, double v)
        {
            return -BoulderCreeks.Depth(seed, cycle, x, v);
        }
    }
}
