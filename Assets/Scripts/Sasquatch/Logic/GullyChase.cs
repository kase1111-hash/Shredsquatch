using Shredsquatch.Terrain;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The chase down the couloir, engine-free: the Sasquatch runs down the middle of the rider's gully and
    /// round its bends, not straight at the rider through the rock between them. Close up it goes for the rider.
    /// Course space.
    /// </summary>
    public static class GullyChase
    {
        /// <summary>It steers for the gully's middle this far ahead of itself (m)...</summary>
        public const double Ahead = 20;

        /// <summary>...unless it is within this of the rider (m).</summary>
        public const double Close = 25;

        private const double WallRoom = 3;     // it appears at least this far from the foot of a wall (m)

        /// <summary>
        /// Where it runs to from (x, z) with the rider at (riderX, riderZ). False where it goes straight for the
        /// rider: outside the couloir, or close to them.
        /// </summary>
        public static bool TrySteer(int seed, double x, double z, double riderX, double riderZ, out double toX, out double toZ)
        {
            toX = riderX;
            toZ = riderZ;
            double dx = riderX - x, dz = riderZ - z;
            if (dx * dx + dz * dz <= Close * Close || dz <= 0) return false;

            double ahead = z + Ahead;
            if (CourseMap.SectionAt(ahead) != CourseSection.Couloir) return false;

            // A rider already out of the couloir left it by some gully: it runs on down its own
            int cycle = CourseMap.CycleOf(ahead);
            if (!CourseMap.TryGetGully(seed, riderX, riderZ, out CouloirGully gully) || gully.Cycle != cycle)
            {
                if (!CourseMap.TryGetGully(seed, x, ahead, out gully)) return false;
            }

            toX = CourseMap.GullyCentreX(seed, cycle, gully.Index, ahead);
            toZ = ahead;
            return true;
        }

        /// <summary>Course x where it appears at z, up the course from a rider at (riderX, riderZ): on the floor of their gully when z is in the couloir, else straight up the course from them.</summary>
        public static double SpawnX(int seed, double riderX, double riderZ, double z)
        {
            if (CourseMap.SectionAt(z) != CourseSection.Couloir) return riderX;
            return CourseMap.NearestFloorX(seed, CourseMap.AlongGully(seed, riderX, riderZ, z), z, WallRoom);
        }
    }
}
