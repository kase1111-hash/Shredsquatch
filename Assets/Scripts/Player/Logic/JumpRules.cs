using System;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    /// <summary>
    /// How high a jump off the snow, a box or a rail goes, by how long the button was held. A tap is a
    /// small hop measured off the slope itself, the same size on every grade and at every speed: high
    /// enough to come down on top of any rail on the mountain, short enough not to sail over it. The
    /// longer the hold, the higher the jump and the less it follows the slope, up to the full jump,
    /// which leaves level and flies out over the hill. Kickers, lips and other ramps have their own
    /// heights (JumpController.LaunchHeight). Pure arithmetic, no engine.
    /// </summary>
    public static class JumpRules
    {
        /// <summary>A press this long or shorter is a tap: the smallest hop (s).</summary>
        public const float TapSeconds = 0.15f;
        /// <summary>A hold this long is the full jump (s).</summary>
        public const float FullSeconds = Constants.Jump.ChargeTimeMax;
        /// <summary>A tap's height over the slope (m).</summary>
        public const float HopHeight = 1.25f;
        /// <summary>The full jump's height over the take-off (m), as it has always been.</summary>
        public const float FullHeight = Constants.Jump.BaseHeight * FullScale;
        /// <summary>However steep the slope climbs ahead, a jump leaves it at least this fast (m/s).</summary>
        public const float LeastRise = 2f;

        // What a full charge multiplies the base height and a ramp's bonus by
        private const float FullScale = 1f + Constants.Jump.ChargeBonus;

        /// <summary>
        /// How big a jump held for this many seconds is: 0 for a tap, 1 for the full jump. It rises
        /// quickly at first and eases in at the end, so a short hold already shows. The rider's crouch
        /// is this deep.
        /// </summary>
        public static float Share(float held)
        {
            float c = (held - TapSeconds) / (FullSeconds - TapSeconds);
            if (!(c > 0f)) return 0f;
            if (c >= 1f) return 1f;
            return 1f - (1f - c) * (1f - c);
        }

        /// <summary>The jump's height (m) at a share: HopHeight for a tap, up to the full jump's. bonus: metres a box or a rail adds to a full one's base.</summary>
        public static float PlainHeight(float share, float bonus) => PlainHeight(share, bonus, 1f);

        /// <summary>The same for a ride whose full jump is only this share of the board's (RideProfile.JumpShare); a tap hops as high.</summary>
        public static float PlainHeight(float share, float bonus, float fullShare)
        {
            float full = (Constants.Jump.BaseHeight + Math.Max(0f, bonus)) * FullScale * fullShare;
            return HopHeight + (full - HopHeight) * Clamp01(share);
        }

        /// <summary>How much of the slope's fall the jump goes down with: all of it for a tap, none for the full jump.</summary>
        public static float Follow(float share) => 1f - Clamp01(share);

        /// <summary>
        /// The slope's fall (m/s) a jump at this share follows: what ApplyJumpForce is told, so that the
        /// board counts as rising until it stops rising off the slope.
        /// </summary>
        public static float FollowedFall(float slopeRise, float share) => Follow(share) * Math.Max(0f, -slopeRise);

        /// <summary>
        /// The upward speed (m/s) at take-off, which on a steep slope may be downward. slopeRise: m/s the
        /// slope climbs under the flight (negative downhill); faceRise: the same for the snow right under
        /// the board, which the jump always leaves by LeastRise.
        /// </summary>
        public static float RiseSpeed(float height, float gravity, float slopeRise, float faceRise, float share)
        {
            float off = (float)Math.Sqrt(2f * gravity * Math.Max(0f, height)) - FollowedFall(slopeRise, share);
            return Math.Max(off, faceRise + LeastRise);
        }

        /// <summary>Seconds a tap's hop is in the air.</summary>
        public static float HopSeconds(float gravity) => gravity > 0f ? 2f * (float)Math.Sqrt(2f * HopHeight / gravity) : 0f;

        /// <summary>
        /// The slope a hop follows, from three measures of it (each m/s of climb along the flight, negative
        /// downhill): face, the snow right under the board; average, the slope ridden over the last second;
        /// ahead, from here to the snow where a hop comes down. A mogul's own faces are not the slope, so
        /// the steeper of the first two counts, but never steeper than the snow ahead really falls.
        /// </summary>
        public static float SlopeRise(float face, float average, float ahead)
        {
            return Math.Max(Math.Min(face, average), ahead);
        }

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;
    }
}
