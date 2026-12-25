using System;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The day the mountain lives through as the rider descends, over and over: dawn for the
    /// first 3 km of every day, midday to 6, dusk to 10, night to the end of it, and then a new dawn. A
    /// day is as long as a lap of the high country, so every section keeps its hour for ever: the
    /// light show is always ridden in full night. Pure functions of the distance down the mountain
    /// (km), so the sky, the music and the phase banners agree on the time of day without a scene.
    /// </summary>
    public static class DayCycle
    {
        /// <summary>
        /// A whole day, in km of descent: every this many km a new dawn begins. One lap of the course
        /// (CourseMap.CycleLength, 15.736 km); on any other length the sections would drift through the hours.
        /// </summary>
        public const float DayKm = (float)(CourseMap.CycleLength / 1000.0);

        // Where midday, dusk and night begin, in km from each day's dawn
        public const float MiddayStartKm = 3f;
        public const float DuskStartKm = 6f;
        public const float NightStartKm = 10f;

        /// <summary>
        /// How far into its own day a distance is, 0 (inclusive) to DayKm (exclusive). A distance
        /// that is not a number, negative or infinite counts as the start line.
        /// </summary>
        public static float DayKmAt(float distanceKm)
        {
            if (!(distanceKm > 0f) || float.IsInfinity(distanceKm)) return 0f;
            return distanceKm % DayKm;
        }

        /// <summary>Which day a distance falls in: 1 from the start line, 2 from the first new dawn (DayKm), and so on.</summary>
        public static int DayAt(float distanceKm)
        {
            if (!(distanceKm > 0f) || float.IsInfinity(distanceKm)) return 1;

            // Whole days already ridden, from the same remainder DayKmAt takes, so the two never
            // disagree about which side of a dawn a distance is on
            return 1 + (int)Math.Round((distanceKm - DayKmAt(distanceKm)) / DayKm);
        }

        /// <summary>The time of day at a distance.</summary>
        public static TimeOfDay PhaseAt(float distanceKm)
        {
            float km = DayKmAt(distanceKm);
            if (km < MiddayStartKm) return TimeOfDay.Dawn;
            if (km < DuskStartKm) return TimeOfDay.Midday;
            if (km < NightStartKm) return TimeOfDay.Dusk;
            return TimeOfDay.Night;
        }

        /// <summary>
        /// How many phases have begun since the start line, not counting the first dawn: 0 there,
        /// 1 at midday, 3 at night, 4 at the second dawn. It only ever goes up with the distance,
        /// so a change in it is a new phase.
        /// </summary>
        public static int PhasesBegunAt(float distanceKm)
        {
            return 4 * (DayAt(distanceKm) - 1) + (int)PhaseAt(distanceKm);
        }
    }
}
