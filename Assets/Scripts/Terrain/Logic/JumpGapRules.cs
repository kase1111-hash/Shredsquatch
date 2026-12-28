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

        // The metres of the bank before a landing that count as the landing, and the metres of it to have under the board for its extra, in the same order
        private static readonly double[] Reach = { 0.0, 6.0, 0.0, 0.0 }, Ride = { 3.0, 0.0, 8.0, 10.0 };

        /// <summary>Off a landing for no longer than this is still on it (s): the hop from a block's top to its rail.</summary>
        public const float OffFor = 0.3f;

        // The board's own width counts at a landing's ends and sides, and no more: who rides past its wall is not on it (m)
        private const double Edge = 0.45;

        /// <summary>What clearing a gap so long pays.</summary>
        public static int PointsFor(double length) => length < Middle ? Small : length <= Wide ? Medium : Large;

        /// <summary>The metres a jump may be short of the far edge and still clear it: fewer the harder the mountain.</summary>
        public static double MetresForgiven(Difficulty difficulty)
        {
            return Of(Forgiven, difficulty);
        }

        /// <summary>How far down the bank before a landing a touch still counts as on it (m), never further than the bank is long.</summary>
        public static double LandingReach(Difficulty difficulty) => Of(Reach, difficulty);

        /// <summary>The metres of a landing to ride or grind for its extra: a touch is enough on Easy, and the harder the mountain the longer one has to stay on.</summary>
        public static double LandingRide(Difficulty difficulty) => Of(Ride, difficulty);

        private static double Of(double[] table, Difficulty difficulty)
        {
            int i = (int)difficulty;
            return table[i < 0 ? 0 : i >= table.Length ? table.Length - 1 : i];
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
            if (gap.Along(x, z) >= gap.Length - MetresForgiven(difficulty) && Math.Abs(gap.Across(x, z)) <= gap.HalfWidth + Drift + 0.1 * gap.Length) return true;
            // Up on what stands there is over it
            return gap.Landing.IsSolid && OnLanding(in gap, x, z, false, difficulty);
        }

        /// <summary>
        /// Is a rider who is on something at (x, z) on the gap's landing? Between its ends and its sides; on a rail, and on the rail of a block, only
        /// while it is ground (onRail).
        /// </summary>
        public static bool OnLanding(in JumpGap gap, double x, double z, bool onRail, Difficulty difficulty)
        {
            JumpGapLanding l = gap.Landing;
            if (!l.Exists) return false;
            double along = gap.Along(x, z), across = Math.Abs(gap.Across(x, z));
            if (along < l.Near - Math.Min(l.Bank, LandingReach(difficulty)) - Edge || along > l.Far + Edge) return false;
            if (!onRail && (!l.IsSolid || along > l.TopEnd + Edge)) return false;
            return across <= l.Half + Edge;
        }

        /// <summary>What is said of a gap that is cleared: its name, and what it was landed on.</summary>
        public static string Line(in JumpGap gap, bool landedOn)
        {
            if (!landedOn) return gap.Name;
            switch (gap.Landing.Kind)
            {
                case JumpGapLandingKind.Rail: return gap.Name + ", ON THE RAIL";
                case JumpGapLandingKind.House: return gap.Name + ", ON THE ROOF";
                case JumpGapLandingKind.Deck: return gap.Name + ", ON THE DECK";
                case JumpGapLandingKind.Block: return gap.Name + ", ON THE BLOCK";
                default: return gap.Name;
            }
        }
    }
}
