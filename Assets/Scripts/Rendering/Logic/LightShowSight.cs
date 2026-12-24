using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// How far the rider sees round the light show (CourseSection.LightShow). At night the fog closes to 80 m with
    /// the headlamp and 40 without (SkyModel), and nobody has the headlamp the first time they get there: the
    /// lights would come out of the dark one at a time. Over the show the air is clear instead, for
    /// everybody. It opens over OpensOver metres of the glacier and closes again over ClosesOver metres of the
    /// boulder field. Pure functions of the course position; EnvironmentController applies them.
    /// </summary>
    public static class LightShowSight
    {
        /// <summary>Metres the rider sees over the show, or as far as anywhere else if that is further.</summary>
        public const float Visibility = 220f;

        /// <summary>The air is as clear as it gets from this far above the show (m): the first of its lights are seen from up there.</summary>
        public const double FullBefore = 100;

        public const double OpensOver = 300, ClosesOver = 240;

        /// <summary>How much of the show's clear air there is at a course z: 0 (none) to 1 (all, through the whole of the show).</summary>
        public static double ShareAt(double courseZ)
        {
            if (!(courseZ >= CourseMap.HighCountryZ) || double.IsInfinity(courseZ)) return 0;
            CourseSpan show = CourseMap.Span(CourseSection.LightShow, CourseMap.CycleOf(courseZ));
            return TerrainFeatures.Smooth(show.Start - FullBefore - OpensOver, show.Start - FullBefore, courseZ)
                * (1 - TerrainFeatures.Smooth(show.End, show.End + ClosesOver, courseZ));
        }

        /// <summary>How far the rider sees (m) at a course z where the sky alone would let them see visibility metres.</summary>
        public static float Over(float visibility, double courseZ)
        {
            return visibility + (Math.Max(visibility, Visibility) - visibility) * (float)ShareAt(courseZ);
        }
    }
}
