using Shredsquatch.Terrain;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The chase down the couloir, engine-free: the Sasquatch runs down the middle of the rider's gully and
    /// round its bends, not straight at the rider through the rock between them, and through the tunnels between two gullies after
    /// them. Close up it goes for the rider.
    /// Down a canyon it does the same (TrySteerCanyon).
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

        /// <summary>
        /// The same with the snow tunnels that lead from one gully to the next (SnowTunnelThrough). It keeps to the gully it is in, past the hoods that lean into it, and
        /// goes over to the rider's by a tunnel: the one the rider is in, or one they have taken, or could have, on the way down to them. Where there is none it runs on
        /// down its own gully (IsCutOff). under, riderUnder: who is under a tunnel's roof.
        /// </summary>
        public static bool TrySteer(int seed, TerrainFeatureSettings s, double x, double z, bool under, double riderX, double riderZ, bool riderUnder, out double toX, out double toZ)
        {
            if (!SnowTunnelLayout.On(s)) return TrySteer(seed, x, z, riderX, riderZ, out toX, out toZ);

            toX = riderX;
            toZ = riderZ;
            double dx = riderX - x, dz = riderZ - z, ahead = z + Ahead;
            if (CourseMap.SectionAt(ahead) != CourseSection.Couloir) return false;
            int cycle = CourseMap.CycleOf(ahead);
            bool close = dx * dx + dz * dz <= Close * Close || dz <= 0;

            bool riderIn = SnowTunnelThrough.TryIn(seed, riderX, riderZ, riderUnder, out SnowTunnel theirs);
            if (SnowTunnelThrough.TryIn(seed, x, z, under, out SnowTunnel own))
            {
                if (close) return false;
                toZ = riderIn && theirs.Key == own.Key ? ahead : System.Math.Min(ahead, own.FootZ + 2);
                toX = own.CentreX(toZ);
                return true;
            }

            if (!CourseMap.TryGetGully(seed, x, z, out CouloirGully gully) && !CourseMap.TryGetGully(seed, x, ahead, out gully)) return false;
            int to = Gully(seed, cycle, gully.Index, riderX, riderZ, riderIn, in theirs);
            if (to == gully.Index && close) return false;

            // Onto a tunnel's line well before its mouth: it starts from the gully's middle
            bool goes = SnowTunnelThrough.TryWayOut(seed, cycle, gully.Index, to, z - 1, riderZ, out SnowTunnel way);
            toZ = ahead;
            toX = goes && ahead > way.StartZ - LineIn ? way.CentreX(ahead)
                : SnowTunnelThrough.PastHoods(seed, CourseMap.GullyCentreX(seed, cycle, gully.Index, ahead), ahead);
            return true;
        }

        // A tunnel's line leaves the middle of the gully so far above its mouth (m)
        private const double LineIn = 48;

        // The gully a rider is in, or on the way to; the chaser's own where they are out of its couloir
        private static int Gully(int seed, int cycle, int own, double riderX, double riderZ, bool riderIn, in SnowTunnel theirs)
        {
            if (riderIn && theirs.Cycle == cycle) return theirs.ToGully;
            return CourseMap.TryGetGully(seed, riderX, riderZ, out CouloirGully gully) && gully.Cycle == cycle ? gully.Index : own;
        }

        /// <summary>
        /// True when the rider is in another gully of the couloir and no tunnel leads over to them from here on: there is a mountain between the two, so it has to come
        /// over it (SasquatchAI puts it back behind the rider, and nobody sees it go).
        /// </summary>
        public static bool IsCutOff(int seed, TerrainFeatureSettings s, double x, double z, bool under, double riderX, double riderZ, bool riderUnder)
        {
            if (!SnowTunnelLayout.On(s) || CourseMap.SectionAt(z) != CourseSection.Couloir || CourseMap.SectionAt(riderZ) != CourseSection.Couloir) return false;
            if (!CourseMap.TryGetGully(seed, x, z, out CouloirGully gully) || SnowTunnelThrough.TryIn(seed, x, z, under, out _)) return false;
            bool riderIn = SnowTunnelThrough.TryIn(seed, riderX, riderZ, riderUnder, out SnowTunnel theirs);
            if (riderIn && theirs.FromGully == gully.Index) return z > theirs.StartZ;
            int to = Gully(seed, gully.Cycle, gully.Index, riderX, riderZ, riderIn, in theirs);
            return to != gully.Index && !SnowTunnelThrough.TryWayOut(seed, gully.Cycle, gully.Index, to, z - 1, riderZ, out _);
        }

        private const double RimAt = 31, FloorRoom = 1.4;     // it keeps so far from a canyon's middle up on its rim, and so far off the rock on its floor (m)

        /// <summary>
        /// The same in and above a canyon, whose floor it follows after the rider: round the bends and the split rock, even close up when
        /// one of them stands between. On the rim with the rider below it runs along the rim, and meets them where the canyon
        /// comes up. False where it goes straight for the rider.
        /// </summary>
        public static bool TrySteerCanyon(int seed, TerrainFeatureSettings s, double x, double z, double riderX, double riderZ, out double toX, out double toZ)
        {
            toX = riderX;
            toZ = riderZ;
            double dx = riderX - x, dz = riderZ - z;
            if (dz <= 0 || !CanyonLayout.TryAt(seed, s, x, z, 3 * Ahead, out BigRide ride)) return false;

            CanyonShape.Canyon c = CanyonShape.Of(in ride);
            double v = ride.V(z), u = ride.U(x), riderV = ride.V(riderZ), riderU = ride.U(riderX);
            bool riderIn = CanyonShape.OnFloor(in c, riderU, riderV), riderPast = !CanyonShape.InWalls(riderV) && riderV > 0;
            if (!CanyonShape.InWalls(v))
            {
                // Above it: in at the mouth after a rider who is down there. Below the walls the way is free
                if (v > CanyonShape.LandV || !riderIn) return false;
                toX = ride.X;
                toZ = ride.Z + System.Math.Max(v + Ahead, CanyonShape.LipV);
                return true;
            }

            if (!CanyonShape.OnFloor(in c, u, v))
            {
                int side = u < CanyonShape.MiddleAt(in c, v) ? -1 : 1;
                bool same = !riderIn && !riderPast && (riderU < CanyonShape.MiddleAt(in c, riderV) ? -1 : 1) == side;
                if (same) return false;
                toX = ride.X + side * System.Math.Max(RimAt, side * u);
                toZ = z + Ahead;
                return true;
            }

            // Down on the floor: the first place on the straight line that rock stands on, or that is too near it
            double length = System.Math.Sqrt(dx * dx + dz * dz), reach = System.Math.Min(length, 2 * Ahead);
            bool free = riderIn || riderPast;
            for (double at = 2; free && at < reach; at += 2)
            {
                double lineU = u + dx * at / length, lineV = v + dz * at / length;
                free = System.Math.Abs(CanyonShape.NearestFloor(in c, lineU, lineV, FloorRoom) - lineU) < 0.5;
            }
            if (free) return false;

            // Then a stride's worth down the floor. Beside the split rock no further than its lower end, or it would cut across it
            double aheadV = v + 0.5 * Ahead, off = 0.5 * (u - CanyonShape.MiddleAt(in c, v));
            CanyonShape.Island(in c, out _, out double rockV);
            double below = rockV + CanyonShape.IslandLong + 0.9;
            if (v < below - 0.1) aheadV = System.Math.Min(aheadV, System.Math.Max(v + 1, below));
            double floorU = CanyonShape.NearestFloor(in c, CanyonShape.MiddleAt(in c, aheadV) + off, aheadV, 2 * FloorRoom);
            toX = ride.X + floorU;
            toZ = ride.Z + aheadV;
            return true;
        }

        /// <summary>Course x where it appears at z in a canyon up the course from a rider on its floor: on the floor, round the bends from them. x elsewhere.</summary>
        public static double SpawnXInCanyon(int seed, TerrainFeatureSettings s, double x, double riderZ, double z)
        {
            return CanyonLayout.NearestFloorX(seed, s, CanyonLayout.Along(seed, s, x, riderZ, z), z, WallRoom);
        }

        /// <summary>Course x where it appears at z, up the course from a rider at (riderX, riderZ): on the floor of their gully when z is in the couloir, else straight up the course from them.</summary>
        public static double SpawnX(int seed, double riderX, double riderZ, double z)
        {
            if (CourseMap.SectionAt(z) != CourseSection.Couloir) return riderX;
            return CourseMap.NearestFloorX(seed, CourseMap.AlongGully(seed, riderX, riderZ, z), z, WallRoom);
        }
    }
}
