using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The slope the chase view leans with (FirstPersonCamera): the pitch of the line the rider
    /// is riding, positive downhill. Plain arithmetic, so it can be pinned down in tests.
    /// </summary>
    /// <remarks>
    /// On the snow SnowboardPhysics presses the rider down into the slope at a steady speed (its
    /// GroundStickSpeed) on top of the motion along it, so the raw velocity points far steeper
    /// than the line: straight down when the rider is stopped. The press is taken back out
    /// before the pitch is measured.
    /// </remarks>
    public static class ChaseSlope
    {
        private const float RadToDeg = 180f / MathF.PI;

        /// <summary>
        /// The slope pitch (degrees, positive downhill) the chase view heads for this frame.
        /// Grounded and moving faster than minSpeed over the ground: the pitch of the line ridden,
        /// from the physics velocity (vx, vy, vz) with groundStick m/s of press into the slope
        /// taken back out. Slower than that, or in the air (the arc would nod the view up and
        /// down): the slope it had, which is level after a cut (cut true) or when there was none.
        /// </summary>
        public static float Target(float current, bool cut, bool grounded,
            float vx, float vy, float vz, float groundStick, float minSpeed)
        {
            float slope = cut || float.IsNaN(current) || float.IsInfinity(current) ? 0f : current;
            if (!grounded) return slope;

            float flat = MathF.Sqrt(vx * vx + vz * vz);
            if (!(flat > minSpeed)) return slope;

            float pitch = MathF.Atan2(-(vy + groundStick), flat) * RadToDeg;
            return float.IsNaN(pitch) ? slope : pitch;
        }
    }
}
