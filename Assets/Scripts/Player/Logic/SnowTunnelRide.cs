using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Riding the banks of a snow tunnel, engine-free. A board goes where it points, and nothing but the stick turns it: on a
    /// bank it would run on up until the wall stopped it, and a surface that leans two ways, down the hill and toward the middle, even
    /// carries it outward a little when it points straight along. So the bank turns the nose the way its slope would bend the
    /// board's path: up it, over the top of the curve and down again, as in a half pipe. Down again it lets go
    /// at a gentle slant, so every swing from bank to bank is smaller than the last, and a rider who does nothing ends up
    /// near the middle, or leaning into the bend. The stick is stronger at any speed.
    /// Headings are degrees from straight downhill (+z), + toward +x.
    /// </summary>
    public static class SnowTunnelRide
    {
        /// <summary>How much of the slope's pull turns the nose on the way up the bank and on the way down.</summary>
        public const float Climbing = 1.3f, Returning = 0.6f;

        /// <summary>How fast the nose makes up for being carried outward (a share a second).</summary>
        public const float Hold = 6f;

        /// <summary>A board comes down the bank slanting inward by this much for the bank's slope, and no more than the most (radians).</summary>
        public const float SlantForSlope = 0.2f, MostSlant = 0.15f;

        /// <summary>The nose turns no faster than this (degrees a second), and no faster than MostBack out of too steep a slant; the pull is reckoned for no less than LeastSpeed (m/s).</summary>
        public const float MostTurn = 75f, MostBack = 57f, LeastSpeed = 7f;

        /// <summary>A flatter bank than this (metres up for a metre) does not turn anybody.</summary>
        public const float LeastSlope = 0.05f;

        /// <summary>
        /// Degrees to turn the board this step. n: the bank's upward normal, length 1. wayX, wayZ: the tunnel's own way down
        /// there, any length. speed m/s, gravity m/s2. steered: the rider holds the stick over, and may cross as steeply as they like.
        /// </summary>
        public static float Turn(float heading, float nx, float ny, float nz, float wayX, float wayZ, float speed, float gravity, bool steered, float dt)
        {
            float length = (float)Math.Sqrt(wayX * wayX + wayZ * wayZ);
            if (!(dt > 0f) || !(ny > 0.1f) || !(length > 1e-4f)) return 0f;
            wayX /= length;
            wayZ /= length;

            // The bank's lean square to the tunnel's way (toward its middle): the hill's own fall along it is not the bank's
            float rightX = wayZ, rightZ = -wayX, lean = (nx * rightX + nz * rightZ) / ny, steep = Math.Abs(lean);
            if (!(steep > LeastSlope)) return 0f;

            double yaw = heading * Math.PI / 180;
            float fx = (float)Math.Sin(yaw), fz = (float)Math.Cos(yaw), along = fx * wayX + fz * wayZ;
            if (!(along > 0f)) return 0f;

            // Where the board really goes over the ground: its nose laid onto the bank (SnowboardPhysics)
            float into = fx * nx + fz * nz, goX = fx - nx * into, goZ = fz - nz * into, go = (float)Math.Sqrt(goX * goX + goZ * goZ);
            if (!(go > 1e-4f)) return 0f;
            goX /= go;
            goZ /= go;

            float side = Math.Sign(lean);                                   // the way to the middle, + to the right
            float outward = -(goX * rightX + goZ * rightZ) * side;          // + up the bank
            float pull = gravity * steep / (1f + steep * steep) * along / Math.Max(LeastSpeed, speed);
            float slant = Math.Min(MostSlant, SlantForSlope * steep), rate;
            if (outward > 0f) rate = Climbing * pull + Hold * Math.Max(0f, (goZ * fx - goX * fz) * side);
            else if (-outward < slant) rate = Returning * pull;
            else rate = steered ? 0f : -Math.Min(MostBack * (float)(Math.PI / 180), Hold * (-outward - slant));

            rate *= side * (180f / (float)Math.PI);
            return Math.Max(-MostTurn, Math.Min(MostTurn, rate)) * dt;
        }
    }
}
