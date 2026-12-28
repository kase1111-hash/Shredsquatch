using System;

namespace Shredsquatch.Sleighs
{
    /// <summary>One wand beside a dogsled's way: where it stands on the course, and the way that goes there (radians about up from +z).</summary>
    public struct DogTeamMark
    {
        public double X, Z;
        public float Heading;

        /// <summary>On the right going down.</summary>
        public bool Right;
    }

    /// <summary>
    /// The wands that mark a dogsled's way, in pairs either side of it. Pure functions of the line they stand along: x for a z of the
    /// course, going down it.
    /// </summary>
    public static class DogTeamMarks
    {
        /// <summary>From one pair to the next along the course, and how far off the line each stands (m).</summary>
        public const float Spacing = 25f, Half = 3f;

        /// <summary>How many pairs a way from one place to another has: the first at its start.</summary>
        public static int Pairs(double from, double to, float spacing = Spacing) => to < from ? 0 : (int)Math.Min(int.MaxValue / 2, Math.Floor((to - from) / spacing) + 1);

        /// <summary>The first pair at or after a place on the course.</summary>
        public static int FirstAfter(double from, double z, float spacing = Spacing) => Math.Max(0, (int)Math.Ceiling((z - from) / spacing));

        /// <summary>One wand: square across the line from where it is at from + pair * spacing.</summary>
        public static DogTeamMark At(Func<double, double> line, double from, int pair, bool right, float spacing = Spacing, float half = Half)
        {
            double z = from + pair * (double)spacing, slope = line(z + 0.5) - line(z - 0.5), length = Math.Sqrt(1 + slope * slope);
            double aside = right ? half : -half;
            return new DogTeamMark { X = line(z) + aside / length, Z = z - aside * slope / length, Heading = (float)Math.Atan(slope), Right = right };
        }
    }
}
