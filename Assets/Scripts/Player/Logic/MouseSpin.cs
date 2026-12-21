using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Mouse X as a spin (decision 3): only while in the air for tricks, not aiming and not on the
    /// touch controls; read per second, not per frame, so it spins alike at any frame rate. FullSpeed
    /// pixels a second is a full-speed spin (360 degrees a second): 0.3 degrees of spin per pixel.
    /// </summary>
    public static class MouseSpin
    {
        /// <summary>Pixels a second of mouse X that spin at full speed.</summary>
        public const float FullSpeed = 1200f;

        /// <summary>The spin rate (-1..1) for px pixels of mouse X over a frame of dt seconds; 0 for a bad frame.</summary>
        public static float Rate(float px, float dt)
        {
            if (!(dt > 0f) || float.IsInfinity(dt) || float.IsNaN(px) || float.IsInfinity(px)) return 0f;
            float r = px / (FullSpeed * dt);
            return r > 1f ? 1f : (r < -1f ? -1f : r);
        }

        /// <summary>Mouse X spins (and then does not look) only in the air, not aiming, not on the touch controls.</summary>
        public static bool Spins(bool airborne, bool aiming, bool touch) => airborne && !aiming && !touch;
    }
}
