using System;
using Shredsquatch.Core;

namespace Shredsquatch.Terrain
{
    /// <summary>What counts as clearing a jump gap and what it pays. Pure arithmetic.</summary>
    public static class JumpGapRules
    {
        /// <summary>Gaps shorter than Middle pay Small, up to Wide they pay Medium, longer ones pay Large (m, points).</summary>
        public const double Middle = 16, Wide = 30;
        public const int Small = 250, Medium = 400, Large = 600;

        /// <summary>A gap clears for a rider who comes down this far to the side of its line, past its half width (m): one drifts in the air.</summary>
        public const double Drift = 6;

        /// <summary>A jump this far past the take-off line still began before it (m): a frame at full speed is a metre long. And so far beside it.</summary>
        public const double Late = 1.6, Beside = 0.6;

        /// <summary>A take-off this far over or under the gap's own edge was another one's (m): the street under a roof.</summary>
        public const float TakeoffHeight = 3f;

        /// <summary>How long a landing has to stand before it pays (s): the fall that comes with a bad one is known by then.</summary>
        public const float Hold = 0.35f;

        /// <summary>A flight longer than this is not one jump (s).</summary>
        public const float LongestFlight = 14f;

        // The metres that may be missing from the far edge, by difficulty: normal, easy, hard and past it (Difficulty's own order)
        private static readonly double[] Forgiven = { 1.0, 2.0, 0.5, 0.0 };

        /// <summary>What clearing a gap so long pays.</summary>
        public static int PointsFor(double length) => length < Middle ? Small : length <= Wide ? Medium : Large;

        /// <summary>The metres a jump may be short of the far edge and still clear it: fewer the harder the mountain.</summary>
        public static double MetresForgiven(Difficulty difficulty)
        {
            int i = (int)difficulty;
            return Forgiven[i < 0 ? 0 : i >= Forgiven.Length ? Forgiven.Length - 1 : i];
        }

        /// <summary>Did a jump that left the ground at (x, z) leave it on this gap's take-off?</summary>
        public static bool LeftFrom(in JumpGap gap, double x, double z)
        {
            double along = gap.Along(x, z);
            return along >= -gap.Zone && along <= Late && Math.Abs(gap.Across(x, z)) <= gap.HalfWidth + Beside;
        }

        /// <summary>Is (x, z) past the far edge, and not too far off to a side?</summary>
        public static bool LandedPast(in JumpGap gap, double x, double z, Difficulty difficulty)
        {
            return gap.Along(x, z) >= gap.Length - MetresForgiven(difficulty) && Math.Abs(gap.Across(x, z)) <= gap.HalfWidth + Drift + 0.1 * gap.Length;
        }
    }
}
