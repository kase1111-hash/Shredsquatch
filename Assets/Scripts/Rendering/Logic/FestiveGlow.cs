using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// What the light show throws on whoever rides through it. Its thousands of lamps only look bright (none is a
    /// light), so without this the rider and what is after them are black against them. Two soft lights go with the
    /// rider: a warm one behind and above, a cold one before them on the other side, both drifting from one colour of
    /// the show to the next as the metres go by. Pure functions of the course position; FestiveLamps hangs them up.
    /// </summary>
    public static class FestiveGlow
    {
        /// <summary>It comes up over the first metres of the show and goes out over the last ones.</summary>
        public const double RisesOver = 60, FadesOver = 90;

        /// <summary>One colour gives way to the next every so many metres.</summary>
        public const double ColourEvery = 45;

        // Linear, none of them so strong that a face is no longer a face
        private static readonly SkyColor[] Warm =
        {
            new SkyColor(1f, 0.72f, 0.38f), new SkyColor(1f, 0.52f, 0.46f), new SkyColor(1f, 0.80f, 0.50f), new SkyColor(1f, 0.55f, 0.75f)
        };

        private static readonly SkyColor[] Cold =
        {
            new SkyColor(0.50f, 0.72f, 1f), new SkyColor(0.45f, 0.95f, 0.80f), new SkyColor(0.72f, 0.62f, 1f)
        };

        /// <summary>How much of it there is at a course z: 0 outside the show, 1 through nearly all of it.</summary>
        public static float ShareAt(double courseZ)
        {
            if (!(courseZ >= CourseMap.HighCountryZ) || double.IsInfinity(courseZ)) return 0f;
            CourseSpan show = CourseMap.Span(CourseSection.LightShow, CourseMap.CycleOf(courseZ));
            return (float)(TerrainFeatures.Smooth(show.Start, show.Start + RisesOver, courseZ)
                * (1 - TerrainFeatures.Smooth(show.End - FadesOver, show.End, courseZ)));
        }

        /// <summary>The colour of the warm light, or of the cold one, at a course z.</summary>
        public static SkyColor ColourAt(double courseZ, bool warm)
        {
            SkyColor[] of = warm ? Warm : Cold;
            double at = courseZ / ColourEvery, step = Math.Floor(at);
            int i = (int)(((long)step % of.Length + of.Length) % of.Length);
            return SkyColor.Lerp(of[i], of[(i + 1) % of.Length], (float)TerrainFeatures.Smooth(0, 1, at - step));
        }
    }
}
