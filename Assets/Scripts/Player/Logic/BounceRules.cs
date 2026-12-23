using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The bounce off a springy roof (a RoofDeck with Bounce: a car, a van, a plow), engine-free. A
    /// rider coming down on one is thrown back up with a share of the speed they fell at, and then
    /// slides across it: each bounce is lower than the last, a slow drop does not bounce at all, and
    /// one roof bounces a rider once.
    /// </summary>
    public static class BounceRules
    {
        /// <summary>Share of the fall's speed that comes back.</summary>
        public const float Share = 0.4f;
        /// <summary>m/s down: a slower landing stays down.</summary>
        public const float LeastFall = 3f;
        /// <summary>m/s up: no bounce is lower or higher than these (0.16 m to 0.76 m of height).</summary>
        public const float Least = 2.5f, Most = 5.5f;
        /// <summary>One roof bounces again only after this long (s)...</summary>
        public const float AgainSeconds = 1.5f;
        /// <summary>...or this far on (m), the next car in the same row being a new roof.</summary>
        public const float AgainMetres = 5.5f;

        /// <summary>The speed up (m/s) off a full spring for a landing that came down at fall m/s; 0 for none.</summary>
        public static float Rebound(float fall)
        {
            if (!(fall >= LeastFall)) return 0f;
            return Math.Max(Least, Math.Min(Most, Share * fall));
        }

        /// <summary>
        /// Whether a landing bounces: always on a roof other than the last one, and on the same one only
        /// once it has been a while or the rider is that much further along it.
        /// </summary>
        public static bool MayBounce(bool sameRoof, float secondsSince, float metresOn)
        {
            return !sameRoof || secondsSince >= AgainSeconds || metresOn >= AgainMetres;
        }
    }
}
