using System;

namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- The lodge's lanes and valley --------------------------------------------------

        /// <summary>One Alpine Lodge, and one trick park above it, to every lane of this width across the slope (m).</summary>
        public const double LodgeLanePitch = 512;

        /// <summary>The valley's floor is level across this far either side of a lane's centre (m).</summary>
        public const double LodgeValleyFloor = 100;

        /// <summary>The valley's sides stand this high on the line between two lanes (m).</summary>
        public const double LodgeValleyRise = 10;

        /// <summary>The valley deepens over the park's first metres and runs out over the lodge section's last (m).</summary>
        public const double LodgeValleyIn = 300;
        public const double LodgeValleyOut = 100;

        /// <summary>
        /// The centre (x) of the lane x is in: a whole multiple of LodgeLanePitch. The line between two
        /// lanes belongs to the one on its right.
        /// </summary>
        public static double LodgeLane(double x)
        {
            return Math.Floor(x / LodgeLanePitch + 0.5) * LodgeLanePitch;
        }

        /// <summary>
        /// The valley that runs through the trick park and the Alpine Lodge below it (m, added to the base
        /// slope): in each lane 0 within LodgeValleyFloor of the centre, rising to LodgeValleyRise on the
        /// line between two lanes. It deepens from nothing over the park's first LodgeValleyIn metres,
        /// holds across the join of the two sections and is gone again by the lodge section's end. 0
        /// everywhere else. SectionHeight adds it in both sections, so no step can come between them.
        /// </summary>
        public static double LodgeValley(double x, double z)
        {
            if (z < HighCountryZ) return 0;

            const double length = TrickParkLength + LodgeLength;
            double v = z - CycleStart(CycleOf(z)) - TrickParkOffset;
            if (v <= 0 || v >= length) return 0;

            double across = Smooth01((Math.Abs(x - LodgeLane(x)) - LodgeValleyFloor) / (0.5 * LodgeLanePitch - LodgeValleyFloor));
            if (across <= 0) return 0;
            return LodgeValleyRise * across
                * Smooth01(v / LodgeValleyIn) * (1 - Smooth01((v - (length - LodgeValleyOut)) / LodgeValleyOut));
        }

        /// <summary>
        /// The Alpine Lodge's own local shapes (m, added to the base slope and the valley, LodgeValley) in a
        /// cycle, v metres into the section (0 to LodgeLength): its floors' treads and banks. A pure
        /// function of its arguments, called for every vertex, and exactly 0 at both ends of the section.
        /// The base noise is settled here (NoiseRoom), and the grade is LodgeGrade alone from v LodgeEntry
        /// to LodgeLength - LodgeExit. The shape itself is LodgeFloor's.
        /// </summary>
        public static double LodgeFloorHeight(int seed, int cycle, double x, double v)
        {
            double share = LodgeFloor.Share(x - LodgeLane(x));
            return share > 0 ? share * LodgeFloor.Offset(v) : 0;
        }
    }
}
