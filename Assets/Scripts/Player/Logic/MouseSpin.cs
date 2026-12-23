using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Mouse X as a spin (decision 3): only while in the air for tricks, not aiming and not on the
    /// touch controls; read per second, not per frame, so it spins alike at any frame rate. FullSpeed
    /// pixels a second is a full-speed spin (SpinRules.SpinRate, 270 degrees a second): 0.225 degrees of spin per pixel.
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

        /// <summary>
        /// Pixels past full speed that are kept for the next frames: what full speed takes in a 60th
        /// of a second. A mouse sends its movement in lumps, 125 a second for many, so at 240 frames
        /// a second a steady hand's pixels come all in one frame and none in the next.
        /// </summary>
        public const float MostCarried = FullSpeed / 60f;

        /// <summary>
        /// Rate, keeping what went past full speed in this frame for the next ones, up to a 60th of a
        /// second's worth, so a fast hand spins as far at 240 frames a second as at 60 (where nothing
        /// is left to keep). Start from a carried of 0 whenever the mouse starts to spin.
        /// </summary>
        public static float Take(ref float carried, float px, float dt)
        {
            if (!(dt > 0f) || float.IsInfinity(dt) || float.IsNaN(px) || float.IsInfinity(px)) return 0f;

            float all = carried + px;
            float most = FullSpeed * dt;
            float used = all > most ? most : (all < -most ? -most : all);
            float room = MostCarried - most;
            if (room < 0f) room = 0f;
            float left = all - used;
            carried = left > room ? room : (left < -room ? -room : left);
            return Rate(used, dt);
        }

        /// <summary>Mouse X spins (and then does not look) only in the air, not aiming, not on the touch controls.</summary>
        public static bool Spins(bool airborne, bool aiming, bool touch) => airborne && !aiming && !touch;
    }
}
