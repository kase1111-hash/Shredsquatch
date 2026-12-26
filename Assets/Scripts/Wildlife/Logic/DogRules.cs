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
        Leaving
    }

    /// <summary>
    /// The dog's few numbers (SnowDog, DogSpecies). It is there to be met: it pays nothing, says nothing on the HUD, counts for
    /// nothing, and nobody can hurt it. No engine.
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

        /// <summary>Waiting at one writing, it is beside another instead once a rider is so much nearer to that (m).</summary>
        public const float ChangesFor = 20f;

        public const float WoofSeconds = 0.75f, HopSpeed = 1.9f;

        public const float TrotSpeed = 4.6f, Accel = 7f;

        /// <summary>It is on its way at least this long before it goes where nobody sees it (s).</summary>
        public const float LeavesAfter = 3f;

        public static float WoofDistance(float riderSpeed)
        {
            return float.IsNaN(riderSpeed) ? WoofAt : Math.Clamp(riderSpeed * WoofAhead, WoofAt, WoofFurthest);
        }

        /// <summary>The way it leaves (radians about +Y from +Z): out to its own side of the writing, and a little down the slope.</summary>
        public static float LeaveHeading(int side) => (side < 0 ? -1f : 1f) * 1.25f;
    }
}
