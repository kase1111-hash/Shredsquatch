using System;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// Footfalls from a gait's stride phase (radians, 0..2pi, only ever moving forward by less
    /// than a whole cycle a step): the left foot plants as the phase passes 0 (2pi), the right
    /// foot as it passes pi. SasquatchGait plants its feet that way.
    /// </summary>
    public static class Footfall
    {
        public const float TwoPi = 2f * MathF.PI;

        /// <summary>Which feet planted as the phase went from before to after.</summary>
        public static void Crossed(float before, float after, out bool left, out bool right)
        {
            left = false;
            right = false;

            float moved = after - before;
            if (moved < 0f) moved += TwoPi;
            if (moved <= 0f || moved >= TwoPi) return;

            float end = before + moved;
            left = end >= TwoPi;
            right = (before < MathF.PI && end >= MathF.PI) || end >= 3f * MathF.PI;
        }
    }
}
