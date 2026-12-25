using System;

namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- Frozen lake ----------------------------------------------------------------------

        /// <summary>
        /// The base noise settles over this many metres above the ice river (m), so that the river and the lake it
        /// runs out on are one plane each, with no hill between them, and the snow above still falls all the way where
        /// the hills it takes away stood in a hollow.
        /// </summary>
        public const double LakeNoiseFade = 240;

        /// <summary>How high the snowy points between two lanes' lakes stand over the ice (m).</summary>
        public const double LakePointRise = 0.9;

        /// <summary>
        /// A point rises between these distances from the lane's middle (m), clear of the most ragged
        /// shore, and is level from there to the line between the two lanes.
        /// </summary>
        public const double LakePointFoot = 214, LakePointTop = 238;

        /// <summary>
        /// Down the course a point rises and sinks again over these metres of the section, on the two
        /// banks, which are steep enough there to go on falling all the way (m into the section).
        /// </summary>
        public const double LakePointFrom = 16, LakePointFull = 76;
        public const double LakePointLast = 1204, LakePointGone = 1264;

        /// <summary>
        /// The frozen lake's own shape (m, added to the base slope), v metres into the section (0 to
        /// LakeLength): the low snowy points between one lane's lake and the next, and nothing at all on the
        /// ice, which is one plane from v LakeEntry to LakeLength - LakeExit. Every lane of every cycle has
        /// the same. Exactly 0 at both ends of the section.
        /// </summary>
        public static double LakePointHeight(double x, double v)
        {
            if (v <= LakePointFrom || v >= LakePointGone) return 0;
            double across = Smooth01((Math.Abs(x - LodgeLane(x)) - LakePointFoot) / (LakePointTop - LakePointFoot));
            if (across <= 0) return 0;
            return LakePointRise * across * Smooth01((v - LakePointFrom) / (LakePointFull - LakePointFrom))
                * (1 - Smooth01((v - LakePointLast) / (LakePointGone - LakePointLast)));
        }
    }
}
