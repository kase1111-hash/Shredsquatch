using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The arithmetic of the floating origin: when the world is moved back toward Unity's origin,
    /// and to which offsets. Both offsets are whole multiples of powers of two, so the delta every
    /// world position gets is exact in a float and nothing creeps from one move to the next. Both
    /// follow from the course z alone, so the same place on the course has the same world position
    /// however the rider came to it.
    /// </summary>
    public static class CourseOriginMath
    {
        /// <summary>The world moves in steps of this many metres down the course: a whole number of terrain chunks.</summary>
        public const double Step = 4096.0;

        /// <summary>The rider's world z after a move, at the least: the snow behind the rider still has world z of 0 or more.</summary>
        public const double LandAt = 256.0;

        /// <summary>The world moves once the rider's world z is this far, at the first quiet moment.</summary>
        public const double ShiftAt = LandAt + Step;

        /// <summary>The world moves now, quiet moment or not, once the rider's world z is this far.</summary>
        public const double ForceAt = 5376.0;

        /// <summary>The height offset is a multiple of this (metres).</summary>
        public const double StepY = 64.0;

        /// <summary>
        /// Should the world move, with the rider at worldZ? quiet: the rider is on the snow, riding,
        /// with nothing going on that spans two frames in the physics (a ramp's zone, a grind, a wipeout).
        /// </summary>
        public static bool ShouldShift(double worldZ, bool quiet)
        {
            if (double.IsNaN(worldZ) || double.IsInfinity(worldZ)) return false;
            return worldZ >= ForceAt || (quiet && worldZ >= ShiftAt);
        }

        /// <summary>
        /// The offset (course z minus world z) for a rider at courseZ: the multiple of Step that puts
        /// the rider at a world z of LandAt or more and less than ShiftAt. 0 near the start and behind it.
        /// </summary>
        public static double OffsetZFor(double courseZ)
        {
            if (!(courseZ >= ShiftAt) || double.IsInfinity(courseZ)) return 0.0;
            return Math.Floor((courseZ - LandAt) / Step) * Step;
        }

        /// <summary>
        /// The height offset that goes with offsetZ: how far the mountain has dropped by then
        /// (CourseMap.Drop), as a height, to the nearest StepY. 0 or less.
        /// </summary>
        public static double OffsetYFor(double offsetZ)
        {
            if (offsetZ <= 0.0) return 0.0;
            double steps = Math.Round(CourseMap.Drop(offsetZ) / StepY);
            return steps > 0.0 ? -steps * StepY : 0.0;
        }
    }
}
