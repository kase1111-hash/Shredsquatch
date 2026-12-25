using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// How far the rider sees along the ice river (CourseSection.IceRiver). It is met at the end of the night, when the
    /// fog has closed to 80 m with the headlamp and 40 without (SkyModel): too near to choose between the ice and the
    /// tunnel under it, or to go round a hole at speed. So the air over the river is clearer, for everybody, as over the
    /// light show (LightShowSight). It opens over OpensOver metres of the boulder field, and closes again over
    /// ClosesOver metres of the lake. Pure functions of the course position; EnvironmentController applies them.
    /// </summary>
    public static class IceRiverSight
    {
        /// <summary>Metres the rider sees along the river, or as far as anywhere else if that is further.</summary>
        public const float Visibility = 170f;

        public const double OpensOver = 240, ClosesOver = 240;

        /// <summary>How much of the river's clear air there is at a course z: 0 (none) to 1 (all, through the whole section).</summary>
        public static double ShareAt(double courseZ)
        {
            if (!(courseZ >= CourseMap.HighCountryZ) || double.IsInfinity(courseZ)) return 0;
            CourseSpan river = CourseMap.Span(CourseSection.IceRiver, CourseMap.CycleOf(courseZ));
            return TerrainFeatures.Smooth(river.Start - OpensOver, river.Start, courseZ)
                * (1 - TerrainFeatures.Smooth(river.End, river.End + ClosesOver, courseZ));
        }

        /// <summary>How far the rider sees (m) at a course z where the sky alone would let them see visibility metres.</summary>
        public static float Over(float visibility, double courseZ)
        {
            return visibility + (Math.Max(visibility, Visibility) - visibility) * (float)ShareAt(courseZ);
        }
    }
}
