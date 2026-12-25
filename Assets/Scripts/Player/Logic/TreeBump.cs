using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A tree or a rock ridden into too slowly for a wipeout, engine-free: it costs some speed, never
    /// all of it, and while the board pushes on it the nose swings round to the open side, so the rider
    /// slides past instead of standing against it.
    /// </summary>
    public static class TreeBump
    {
        /// <summary>km/h a bump costs.</summary>
        public const float CostKmh = 20f;
        /// <summary>km/h a bump always leaves (a slower rider keeps what they have).</summary>
        public const float KeepKmh = 14f;
        /// <summary>Degrees a second the nose swings round.</summary>
        public const float SwingRate = 220f;
        /// <summary>The nose never swings further than this from straight downhill (degrees).</summary>
        public const float MaxHeading = 80f;

        // A way along the side that leads further than this (degrees) from downhill is none: held to MaxHeading
        // the board would make less than half a metre of it for every metre it pushes, and none at all where the
        // side runs nearly down the slope
        private const float NoWay = MaxHeading + 60f;

        /// <summary>The speed after a bump at kmh.</summary>
        public static float SpeedAfter(float kmh) => SpeedAfter(kmh, CostKmh);

        /// <summary>The same for a ride a bump costs less or more (RideProfile.BumpCostKmh).</summary>
        public static float SpeedAfter(float kmh, float costKmh)
        {
            return Math.Max(kmh - costKmh, Math.Min(kmh, KeepKmh));
        }

        /// <summary>
        /// Degrees to turn the board this step (+ clockwise from above) while it touches something.
        /// heading: degrees from straight downhill (+z), + toward +x. awayX, awayZ: from the thing
        /// toward the rider, any length. 0 once the board points along it or away from it.
        /// </summary>
        public static float Turn(float heading, float awayX, float awayZ, float dt)
        {
            float length = (float)Math.Sqrt(awayX * awayX + awayZ * awayZ);
            if (!(length > 1e-4f) || !(dt > 0f)) return 0f;

            double yaw = heading * Math.PI / 180.0;
            float fx = (float)Math.Sin(yaw), fz = (float)Math.Cos(yaw);
            float ax = awayX / length, az = awayZ / length;
            if (fx * ax + fz * az >= 0f) return 0f;

            // The way along its side that the board already leans to; dead ahead, the +x side
            float tx = -az, tz = ax;
            float along = fx * tx + fz * tz;
            if (Math.Abs(along) < 1e-3f ? tx < 0f : along < 0f)
            {
                tx = -tx;
                tz = -tz;
            }

            float target = (float)(Math.Atan2(tx, tz) * 180.0 / Math.PI);
            if (Math.Abs(target) > NoWay) target -= Math.Sign(target) * 180f;       // the other way along it, downhill
            target = Math.Max(-MaxHeading, Math.Min(MaxHeading, target));
            float turn = target - heading;
            float most = SwingRate * dt;
            return Math.Max(-most, Math.Min(most, turn));
        }
    }
}
