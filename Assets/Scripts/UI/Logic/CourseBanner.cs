using Shredsquatch.Terrain;

namespace Shredsquatch.UI
{
    /// <summary>
    /// When a course section's banner is due: once per section per cycle for the couloir, the
    /// tree line and the mogul field, from the point the section is a quarter there
    /// (CourseMap.Presence at least AnnounceAt: 67 m into the couloir, 41 m into the tree line,
    /// 27 m into the moguls) until GiveUpAfter metres in. A banner the HUD could not show (the
    /// Sasquatch's line was up) stays due, so the announcer tries again. No UnityEngine.
    /// </summary>
    public static class CourseBanner
    {
        /// <summary>How fully a section must be there before its banner shows.</summary>
        public const double AnnounceAt = 0.25;

        /// <summary>Metres into a section after which its banner is no longer worth showing.</summary>
        public const double GiveUpAfter = 400;

        /// <summary>How long a banner stays up (s).</summary>
        public const float Seconds = 2.5f;

        /// <summary>
        /// The key of a section in a cycle (cycle * 8 + section). Keys grow down the course, so a
        /// banner whose key is at or below the last one shown has been passed.
        /// </summary>
        public static int Key(CourseSection section, int cycle)
        {
            return cycle * 8 + (section == CourseSection.Town ? 0 : (int)section);
        }

        /// <summary>
        /// True when the banner of the section at z is due, given the key of the last banner shown
        /// (-1 for none): a section that has one, a quarter there, less than GiveUpAfter metres in,
        /// and further down the course than the last banner shown (so a rider put back up the
        /// slope never sees one twice).
        /// </summary>
        public static bool TryGetDue(double z, int lastShownKey, out CourseSection section, out int key)
        {
            CourseSpan span = CourseMap.SpanAt(z);
            section = span.Section;
            key = -1;
            if (section != CourseSection.Town && section != CourseSection.Couloir && section != CourseSection.TreeLine && section != CourseSection.Moguls) return false;

            key = Key(section, span.Cycle);
            return key > lastShownKey
                && z - span.Start < GiveUpAfter
                && CourseMap.Presence(section, z) >= AnnounceAt;
        }

        /// <summary>The line under a section's banner ("" for a section without one).</summary>
        public static string Subtitle(CourseSection section)
        {
            switch (section)
            {
                case CourseSection.Town: return "Mind the traffic.";
                case CourseSection.Couloir: return "Pick a gully and hold it.";
                case CourseSection.TreeLine: return "Stay in the lanes.";
                case CourseSection.Moguls: return "Soak up the bumps.";
                default: return "";
            }
        }
    }
}
