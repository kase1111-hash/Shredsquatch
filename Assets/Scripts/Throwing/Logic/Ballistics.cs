using System;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// Where a throw goes under gravity, and how to launch one so it lands where the rider aimed.
    /// Gravity is a strength in m/s² pulling down -Y. Everything here is exact for constant gravity,
    /// so a throw stepped frame by frame follows the arc it was solved on, whatever the frame rate.
    /// </summary>
    public static class Ballistics
    {
        /// <summary>The launch angle that carries furthest over level ground (radians).</summary>
        public const float MaxRangeAngle = MathF.PI / 4f;

        // The first moment a throw could arrive is found by stepping through the flight in small
        // slices and then halving the slice it falls in
        private const float ScanStep = 0.02f;
        private const int ScanSteps = 600;          // 12 s: longer than any throw stays in the air
        private const int RefineSteps = 30;

        // The steepest snow RidingVelocity follows: a normal at least this far up (about 78 degrees)
        private const float SteepestNormalY = 0.2f;

        /// <summary>How far a throw at this speed carries over level ground at best (at 45 degrees).</summary>
        public static float MaxRange(float speed, float gravity)
        {
            if (gravity <= 0f) return float.PositiveInfinity;
            return speed * speed / gravity;
        }

        /// <summary>
        /// The low launch angle (radians above the horizontal) that carries a throw distance metres
        /// across and rise metres up at speed. False when it cannot get there; the angle is then the
        /// 45-degree throw that carries furthest.
        /// </summary>
        public static bool SolveAngle(float distance, float rise, float speed, float gravity, out float angle)
        {
            angle = MaxRangeAngle;
            if (!(speed > 0f) || float.IsNaN(distance) || float.IsNaN(rise)) return false;

            if (gravity <= 0f)
            {
                // Nothing pulls it down: straight at it
                angle = MathF.Atan2(rise, MathF.Max(distance, 0f));
                return true;
            }

            if (distance < 1e-4f)
            {
                // Straight up (if it can climb that high) or straight down
                if (rise > 0f)
                {
                    if (speed * speed < 2f * gravity * rise) return false;
                    angle = MathF.PI / 2f;
                    return true;
                }
                angle = -MathF.PI / 2f;
                return true;
            }

            float v2 = speed * speed;
            float discriminant = v2 * v2 - gravity * (gravity * distance * distance + 2f * rise * v2);
            if (discriminant < 0f) return false;

            angle = MathF.Atan((v2 - MathF.Sqrt(discriminant)) / (gravity * distance));
            return true;
        }

        /// <summary>
        /// The velocity to launch a throw with so that it lands on target, by the lowest arc that
        /// gets there. speed is how hard the rider throws; carry is the velocity the throw keeps
        /// from the moving rider, added on top (it cannot help it); targetVelocity is how the target
        /// moves while the throw is on its way (zero for something standing still). False when the
        /// target is out of reach: the throw then goes at 45 degrees towards it, as far as it can.
        /// </summary>
        public static bool SolveLaunch(Float3 origin, Float3 target, Float3 targetVelocity, float speed, float gravity,
            Float3 carry, out Float3 velocity)
        {
            velocity = carry;
            Float3 offset = target - origin;
            Float3 drift = targetVelocity - carry;   // how the target moves as the throw sees it
            if (!(speed > 0f) || !IsFinite(offset) || !IsFinite(drift)) return false;

            float g = gravity > 0f ? gravity : 0f;
            if (FirstArrival(offset, drift, speed, g, out float time))
            {
                // Thrown at where the target will be, lifted by as much as it falls on the way
                float inverse = 1f / time;
                velocity = new Float3(
                    (offset.X + drift.X * time) * inverse,
                    (offset.Y + drift.Y * time + 0.5f * g * time * time) * inverse,
                    (offset.Z + drift.Z * time) * inverse) + carry;
                return true;
            }

            // Out of reach: the throw that carries furthest, towards where the target is now
            float distance = offset.FlatLength;
            SolveAngle(distance, offset.Y, speed, g, out float angle);
            Float3 heading = distance > 1e-4f ? new Float3(offset.X / distance, 0f, offset.Z / distance) : Float3.Zero;
            velocity = heading * (speed * MathF.Cos(angle)) + new Float3(0f, speed * MathF.Sin(angle), 0f) + carry;
            return false;
        }

        /// <summary>
        /// How fast something riding over the snow moves, for a throw to lead it: speed metres a
        /// second across the ground along heading (only its direction across the ground counts),
        /// and down or up the slope under it, whose normal is normal, as it goes. Zero when it
        /// has no speed or no direction across the ground.
        /// </summary>
        public static Float3 RidingVelocity(Float3 heading, float speed, Float3 normal)
        {
            float flat = heading.FlatLength;
            if (!(speed > 0f) || !(flat > 1e-5f) || float.IsInfinity(speed) || float.IsInfinity(flat)) return Float3.Zero;

            float x = heading.X / flat * speed;
            float z = heading.Z / flat * speed;

            // Along the snow, never into it or off it; a wall-steep or broken normal is held to
            // a steep slope rather than sending the lead off the scale
            float y = 0f;
            if (IsFinite(normal) && normal.Length > 1e-5f)
            {
                float up = MathF.Max(normal.Y, SteepestNormalY * normal.Length);
                y = -(normal.X * x + normal.Z * z) / up;
            }
            return new Float3(x, y, z);
        }

        /// <summary>Move a throw on by dt seconds under gravity.</summary>
        public static void Step(ref Float3 position, ref Float3 velocity, float gravity, float dt)
        {
            position = new Float3(
                position.X + velocity.X * dt,
                position.Y + velocity.Y * dt - 0.5f * gravity * dt * dt,
                position.Z + velocity.Z * dt);
            velocity = new Float3(velocity.X, velocity.Y - gravity * dt, velocity.Z);
        }

        /// <summary>
        /// The first time a throw at speed could meet the target: the smallest t with
        /// |offset + drift t + (0, g t²/2, 0)| no more than speed t.
        /// </summary>
        private static bool FirstArrival(Float3 offset, Float3 drift, float speed, float gravity, out float time)
        {
            time = 0f;
            if (Shortfall(offset, drift, speed, gravity, 0f) <= 1e-8f) return false;   // nowhere to go

            float before = 0f;
            for (int i = 1; i <= ScanSteps; i++)
            {
                float after = i * ScanStep;
                if (Shortfall(offset, drift, speed, gravity, after) > 0f)
                {
                    before = after;
                    continue;
                }

                for (int k = 0; k < RefineSteps; k++)
                {
                    float middle = 0.5f * (before + after);
                    if (Shortfall(offset, drift, speed, gravity, middle) > 0f) before = middle;
                    else after = middle;
                }

                time = after;
                return true;
            }

            return false;
        }

        // Positive while a throw at speed cannot yet have reached the target by time t
        private static float Shortfall(Float3 offset, Float3 drift, float speed, float gravity, float t)
        {
            float x = offset.X + drift.X * t;
            float y = offset.Y + drift.Y * t + 0.5f * gravity * t * t;
            float z = offset.Z + drift.Z * t;
            return x * x + y * y + z * z - speed * speed * t * t;
        }

        private static bool IsFinite(Float3 v)
        {
            return !float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsNaN(v.Z)
                && !float.IsInfinity(v.X) && !float.IsInfinity(v.Y) && !float.IsInfinity(v.Z);
        }
    }
}
