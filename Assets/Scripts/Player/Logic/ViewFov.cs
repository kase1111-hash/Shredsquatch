using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A wider view on narrow screens. Unity's field of view is the vertical one, so a phone held
    /// upright would see a sliver of the slope across: the view widens until it shows at least
    /// MinAcross degrees across at the base field of view. Whatever field of view is in force
    /// (wider at speed, narrower while aiming) widens by the same factor, so aiming still zooms.
    /// Landscape screens are left as they are. Engine-free.
    /// </summary>
    public static class ViewFov
    {
        /// <summary>The least the view shows across at the base field of view, degrees.</summary>
        public const float MinAcross = 50f;

        /// <summary>No widening goes past this vertical field of view, degrees.</summary>
        public const float MaxFov = 105f;

        private const double Deg2Rad = Math.PI / 180.0;

        /// <summary>
        /// How much to widen the vertical field of view for a screen of this aspect (width over
        /// height) so the base field of view shows at least MinAcross degrees across; 1 when it
        /// already does (every landscape screen) or when the numbers make no sense.
        /// </summary>
        public static float Factor(float aspect, float baseFov)
        {
            if (!(aspect > 0f) || !(baseFov > 0f) || float.IsInfinity(aspect)) return 1f;

            // tan(across / 2) = aspect * tan(vertical / 2)
            double vertical = 2.0 * Math.Atan(Math.Tan(0.5 * MinAcross * Deg2Rad) / aspect) / Deg2Rad;
            return (float)Math.Max(1.0, vertical / baseFov);
        }

        /// <summary>
        /// The field of view in force, widened by the factor, no wider than MaxFov (and never
        /// narrower than it was).
        /// </summary>
        public static float Widen(float fov, float factor)
        {
            if (!(factor > 1f)) return fov;
            return Math.Min(fov * factor, Math.Max(MaxFov, fov));
        }

        /// <summary>The field of view to give a camera of this aspect for the one in force.</summary>
        public static float Apply(float fov, float aspect, float baseFov)
        {
            return Widen(fov, Factor(aspect, baseFov));
        }
    }
}
