using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>What the dog beside the writing in the snow is doing.</summary>
    public enum DogState
    {
        /// <summary>Not on the slope.</summary>
        Gone,
        /// <summary>Standing beside it, wagging, looking at whoever comes.</summary>
        Waiting,
        /// <summary>It has said woof, and hops.</summary>
        Woofing,
        /// <summary>Off it trots, across the slope and away from the writing.</summary>
        Leaving,
        /// <summary>It runs along beside a rider who was looking for it, and barks.</summary>
        Running
    }

    /// <summary>
    /// The dog's few numbers (SnowDog, DogSpecies). It is there to be met: it pays nothing, and nobody can hurt it. A rider who
    /// has heard Chris in the lodge ask after it (DogStory) has found it, and it runs along for a little. No engine.
    /// </summary>
    public static class DogRules
    {
        /// <summary>It comes out when a rider is this near the writing beside and above it (m), and goes when they are this far from it.</summary>
        public const double ComesBeside = 130, ComesAbove = 190;
        public const float GoesAt = 260f;

        /// <summary>Nobody sees it appear: no nearer than this, unless it is out of their sight (m).</summary>
        public const float UnseenAt = 95f;

        /// <summary>It woofs when a rider is this near, or this many seconds off if they are quick, but no further off than the last (m).</summary>
        public const float WoofAt = 14f, WoofAhead = 1.1f, WoofFurthest = 34f;

        public const float WoofSeconds = 0.75f, HopSpeed = 1.9f;

        public const float TrotSpeed = 4.6f, Accel = 7f;

        /// <summary>It is on its way at least this long before it goes where nobody sees it (s).</summary>
        public const float LeavesAfter = 3f;

        /// <summary>It runs with the rider for so long (s), so far to one side of them and a little ahead (m).</summary>
        public const float RunSeconds = 6f, RunAside = 3f, RunAhead = 1.5f;

        /// <summary>Its fastest, and how it gets there (m/s, m/s2): it keeps up with a rider who is not in a hurry.</summary>
        public const float RunTop = 17f, RunAccel = 14f;

        /// <summary>Whoever is this far ahead of it is not to be caught up with (m).</summary>
        public const float RunGivesUp = 45f;

        /// <summary>A bark, with a hop, about this often as it runs (s).</summary>
        public const float BarkEvery = 1.15f;

        /// <summary>It keeps this far from the middle of a snow belt, outside the motor's cabin (m).</summary>
        public const float BeltAside = 8.4f;

        /// <summary>
        /// How fast it runs beside a rider: their pace, faster to make up ground (behind: how far it is behind its place
        /// beside them, m), and slower while they are still coming down to it.
        /// </summary>
        public static float RunSpeed(float riderSpeed, float behind)
        {
            if (float.IsNaN(riderSpeed) || float.IsNaN(behind)) return 0f;
            float wanted = riderSpeed + 1.1f * behind;
            // Never to a stop before a board that is under way: it sidles out of its line meanwhile
            return Math.Clamp(wanted, Math.Min(2f, riderSpeed), RunTop);
        }

        /// <summary>Which way it runs: the rider's, turned towards its own line beside them (aside: how far to the right of it that is, m). Radians.</summary>
        public static float RunHeading(float ridersWay, float aside, float speed)
        {
            return ridersWay + MathF.Atan2(aside, Math.Max(3f, 0.5f * speed));
        }

        public static float WoofDistance(float riderSpeed)
        {
            return float.IsNaN(riderSpeed) ? WoofAt : Math.Clamp(riderSpeed * WoofAhead, WoofAt, WoofFurthest);
        }

        /// <summary>The way it leaves (radians about +Y from +Z): out to its own side of the writing, and a little down the slope.</summary>
        public static float LeaveHeading(int side) => (side < 0 ? -1f : 1f) * 1.25f;
    }
}
