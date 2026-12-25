using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Which rows of the scene's chunks (256 m, each centred on its row times that) a section of the course lies in,
    /// so that a test looks where the section is and not where it once was.
    /// </summary>
    internal static class CourseRows
    {
        private const double Chunk = 256;

        /// <summary>The row of the chunk that z is in.</summary>
        public static int At(double z) => (int)Math.Floor(z / Chunk + 0.5);

        /// <summary>The first and the last row that has some of a section in it.</summary>
        public static int First(CourseSection section, int cycle = 0) => At(CourseMap.SectionStart(section, cycle));
        public static int Last(CourseSection section, int cycle = 0) => At(CourseMap.SectionEnd(section, cycle) - 1e-6);
    }
}
