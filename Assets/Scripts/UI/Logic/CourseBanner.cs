using Shredsquatch.Terrain;

namespace Shredsquatch.UI
{
    /// <summary>
    /// When a course section's banner is due: once per section per cycle for every section that is
    /// announced (SectionFlags.Banner), from the point the section is a quarter there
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
        /// The key of a section in a cycle: KeysPerCycle to a cycle, in ride order (CourseMap.OrderOf).
        /// Keys grow down the course, so a banner whose key is at or below the last one shown has
        /// been passed.
        /// </summary>
        public static int Key(CourseSection section, int cycle)
        {
            return cycle * KeysPerCycle + CourseMap.OrderOf(section);
        }

        /// <summary>The step from one cycle's keys to the next's: more than a cycle has sections.</summary>
        public const int KeysPerCycle = 16;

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
            if (!CourseMap.HasFlag(section, SectionFlags.Banner)) return false;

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
                case CourseSection.LightShow: return "Follow the lights.";
                case CourseSection.Boulders: return "Follow the icy creeks.";
                case CourseSection.IceRiver: return "Over the ice or under it.";
                case CourseSection.Lake: return "Keep moving on thin ice.";
                case CourseSection.Couloir: return "Pick a gully. Tunnels lead to the next.";
                case CourseSection.TreeLine: return "Stay in the lanes.";
                case CourseSection.Cliffs: return "Line up your landing.";
                case CourseSection.TrickPark: return "Show off a little.";
                case CourseSection.Lodge: return "Ride right on in.";
                case CourseSection.Resort: return "Mind the little signs.";
                case CourseSection.Moguls: return "Soak up the bumps.";
                default: return "";
            }
        }
    }
}
