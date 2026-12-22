using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The stretches of the course the animals live on: the mountain from WildlifeRules.StartZ to
    /// LimitZ, and then the tree line and the moguls of every high-country cycle (two that follow
    /// each other without a gap are one stretch). The town, the glacier, the couloir and whatever
    /// else the course has are not for them. An animal keeps to the stretch it is in: its snow
    /// ends where the stretch does. All z here are course z, metres down from the start.
    /// Engine-free.
    /// </summary>
    public static class WildlifeRange
    {
        /// <summary>Animals keep this far inside a high-country section (m): its signs and the change of snow are at its ends.</summary>
        public const double Margin = 60;

        // Two open sections can follow each other, and no more than that is worth looking for
        private const int MostJoined = 4;

        /// <summary>A section of the high country the animals live in.</summary>
        public static bool IsOpen(CourseSection section)
        {
            return section == CourseSection.TreeLine || section == CourseSection.Moguls;
        }

        /// <summary>May an animal be at z?</summary>
        public static bool Contains(double z)
        {
            if (z <= WildlifeRules.LimitZ) return z >= WildlifeRules.StartZ;
            return TryGetStretch(z, out double start, out double end) && z >= start && z <= end;
        }

        /// <summary>
        /// Where the snow of the animals' stretch round z ends. On the mountain that is LimitZ (also
        /// before StartZ); off every stretch it is z itself, or LimitZ where that is behind.
        /// </summary>
        public static double End(double z)
        {
            if (z <= WildlifeRules.LimitZ) return WildlifeRules.LimitZ;
            return TryGetStretch(z, out _, out double end) ? end : z;
        }

        /// <summary>Metres of snow left for an animal at z before its stretch ends (0 or less: none).</summary>
        public static double SnowLeft(double z)
        {
            return End(z) - z;
        }

        /// <summary>
        /// z as if its stretch were the mountain: as far short of LimitZ as z is short of its own
        /// stretch's end. For rules written against the mountain's end of the snow.
        /// </summary>
        public static float MountainZ(double z)
        {
            return z <= WildlifeRules.LimitZ ? (float)z : (float)(WildlifeRules.LimitZ - SnowLeft(z));
        }

        /// <summary>
        /// The high-country stretch z is in, Margin inside its sections' ends (z may be in the margin);
        /// false on the mountain and in every other section.
        /// </summary>
        public static bool TryGetStretch(double z, out double start, out double end)
        {
            start = z;
            end = z;
            if (z <= WildlifeRules.LimitZ || z < CourseMap.HighCountryZ) return false;

            CourseSpan span = CourseMap.SpanAt(z);
            if (!IsOpen(span.Section)) return false;

            start = span.Start;
            end = span.End;
            for (int i = 0; i < MostJoined; i++)
            {
                CourseSpan before = CourseMap.SpanAt(start - 0.5);
                if (!IsOpen(before.Section)) break;
                start = before.Start;
            }
            for (int i = 0; i < MostJoined; i++)
            {
                CourseSpan after = CourseMap.SpanAt(end + 0.5);
                if (!IsOpen(after.Section)) break;
                end = after.End;
            }
            start += Margin;
            end -= Margin;
            return true;
        }
    }
}
