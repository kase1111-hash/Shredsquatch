using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// How wide the first-person view opens with speed: from baseFov at rest towards maxFov by
    /// influence for each ReferenceKmh of speed, as it always has, but no further than MaxShare of
    /// ReferenceKmh (180 km/h). Faster boards (steep snow, gold skis, Nitro) no longer stretch the
    /// view past 82.5 degrees at the game's own numbers (75, 100, 0.2). Engine-free.
    /// </summary>
    public static class SpeedFov
    {
        /// <summary>The speed the curve is keyed on: the tuck's top speed before the boards got faster (Constants.Speed.TuckMax), km/h.</summary>
        public const float ReferenceKmh = 120f;

        /// <summary>The view stops widening at this share of ReferenceKmh.</summary>
        public const float MaxShare = 1.5f;

        /// <summary>
        /// The view's width (degrees) at speedKmh: baseFov at rest, opening towards maxFov by
        /// influence of the gap between them for each ReferenceKmh of speed, and no wider than it
        /// is at MaxShare of ReferenceKmh. A NaN speed counts as standing still, and going
        /// backwards does not narrow it.
        /// </summary>
        public static float Target(float baseFov, float maxFov, float influence, float speedKmh)
        {
            float kmh = float.IsNaN(speedKmh) ? 0f : speedKmh;
            float share = Math.Clamp(kmh / ReferenceKmh, 0f, MaxShare);
            float t = Math.Clamp(share * influence, 0f, 1f);
            return baseFov + (maxFov - baseFov) * t;
        }
    }
}
