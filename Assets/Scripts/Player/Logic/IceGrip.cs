using System;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    /// <summary>
    /// What the glacier's ice does to the board, as plain arithmetic so the snow case can be
    /// pinned down in tests. Grip is 1 on snow and drops to BareIceGrip on bare ice: the edges
    /// barely bite, so the slope pulls harder, the brakes are weak, the board runs a little
    /// faster, turns more lazily, and the way it is going swings round to the way it points
    /// only slowly (turns slide wide). With grip 1 every function here gives back exactly what
    /// it was given, so snow rides exactly as it always has.
    /// </summary>
    public static class IceGrip
    {
        /// <summary>How much of the edge's hold is left on bare ice.</summary>
        public const float BareIceGrip = 0.2f;

        /// <summary>On bare ice the slope pulls this much harder: there is no snow to plough.</summary>
        public const float SlopePull = 1.3f;

        /// <summary>Braking left on bare ice, as a share of the snow's.</summary>
        public const float BrakeOnIce = 0.35f;

        /// <summary>How quickly the board turns on bare ice, as a share of the snow's.</summary>
        public const float TurnOnIce = 0.65f;

        /// <summary>Carve boost left on bare ice, as a share of the snow's.</summary>
        public const float CarveBoostOnIce = 0.2f;

        /// <summary>Where an untucked board settles on bare ice (Constants.Speed.Cruise on snow), km/h.</summary>
        public const float CruiseOnIceKmh = 70f;

        /// <summary>Top speed on bare ice, as a multiple of the snow's.</summary>
        public const float TopSpeedOnIce = 1.08f;

        /// <summary>
        /// How fast (per second) the board's motion swings round to its heading: SlideRate on
        /// bare ice, HoldRate at the last bit of grip before snow (snow itself never lags).
        /// </summary>
        public const float SlideRate = 2f;
        public const float HoldRate = 30f;

        private const float KmhToMs = 1f / 3.6f;

        /// <summary>The board's grip for how icy the ground is (0 snow .. 1 bare ice).</summary>
        public static float Grip(float iceAmount)
        {
            if (!(iceAmount > 0f)) return 1f;
            if (iceAmount >= 1f) return BareIceGrip;
            return 1f - (1f - BareIceGrip) * iceAmount;
        }

        /// <summary>0 on snow (grip 1) to 1 on bare ice (BareIceGrip).</summary>
        public static float Slip(float grip)
        {
            if (!(grip < 1f)) return 0f;
            float slip = (1f - grip) / (1f - BareIceGrip);
            return slip > 1f ? 1f : slip;
        }

        /// <summary>
        /// One frame of the board's speed (m/s) along its heading: the slope's pull, tuck, brake
        /// and powder, the top speed, and the drift back to cruising speed when not tucked.
        /// slopeAngle in degrees, maxSpeed in m/s.
        /// </summary>
        public static float StepSpeed(float speed, float slopeAngle, float slopeAcceleration,
            bool tucking, float tuckBonus, bool braking, float brakeStrength, bool powder,
            float maxSpeed, float dt, float grip)
        {
            // Base acceleration from slope steepness
            float slopeAccel = slopeAngle * slopeAcceleration * 0.01f;
            if (grip < 1f) slopeAccel *= 1f + (SlopePull - 1f) * Slip(grip);

            if (tucking) slopeAccel *= tuckBonus;
            if (braking) slopeAccel -= Brake(brakeStrength, grip) * speed;
            if (powder) slopeAccel *= Constants.Speed.PowderDrag;

            speed += slopeAccel * dt;
            speed = Clamp(speed, 0f, TopSpeed(maxSpeed, grip));

            // Untucked, the board settles back to cruising speed (constants are km/h)
            float target = (tucking ? Constants.Speed.TuckMax : CruiseKmh(Constants.Speed.Cruise, grip)) * KmhToMs;
            if (speed > target && !tucking)
            {
                speed = Lerp(speed, target, dt * 0.5f);
            }
            return speed;
        }

        /// <summary>Braking strength left at this grip.</summary>
        public static float Brake(float strength, float grip)
        {
            return grip < 1f ? strength * (1f + (BrakeOnIce - 1f) * Slip(grip)) : strength;
        }

        /// <summary>Turn rate (degrees per second at full steer) at this grip.</summary>
        public static float Turn(float turnSpeed, float grip)
        {
            return grip < 1f ? turnSpeed * (1f + (TurnOnIce - 1f) * Slip(grip)) : turnSpeed;
        }

        /// <summary>The carve boost (km/h per second held) at this grip.</summary>
        public static float CarveBoost(float boostKmh, float grip)
        {
            return grip < 1f ? boostKmh * (1f + (CarveBoostOnIce - 1f) * Slip(grip)) : boostKmh;
        }

        /// <summary>Cruising speed (km/h) at this grip.</summary>
        public static float CruiseKmh(float snowKmh, float grip)
        {
            return grip < 1f ? snowKmh + (CruiseOnIceKmh - snowKmh) * Slip(grip) : snowKmh;
        }

        /// <summary>Top speed at this grip (same units as given).</summary>
        public static float TopSpeed(float snowTop, float grip)
        {
            return grip < 1f ? snowTop * (1f + (TopSpeedOnIce - 1f) * Slip(grip)) : snowTop;
        }

        /// <summary>
        /// The share (0-1) of the angle between the way the board is going and the way it points
        /// that closes in dt seconds. 1 on snow: the board goes where it points.
        /// </summary>
        public static float Follow(float grip, float dt)
        {
            if (!(grip < 1f)) return 1f;
            if (!(dt > 0f)) return 0f;

            // From HoldRate at the first trace of ice down to SlideRate on bare ice, evenly in ratio
            float rate = SlideRate * MathF.Pow(HoldRate / SlideRate, 1f - Slip(grip));
            return 1f - MathF.Exp(-rate * dt);
        }

        /// <summary>
        /// Swing the way the board is going (a direction on the ground, x and z; it comes back
        /// one long) round toward the way it points by Follow(grip, dt) of the angle between them.
        /// Only the direction lags: the board's speed is its own. On snow it simply goes where it
        /// points; with nothing to go by (a zero vector) it does too.
        /// </summary>
        public static void Swing(ref float travelX, ref float travelZ, float headingX, float headingZ, float grip, float dt)
        {
            float follow = Follow(grip, dt);
            bool noTravel = travelX * travelX + travelZ * travelZ < 1e-12f;
            if (follow >= 1f || noTravel)
            {
                float length = MathF.Sqrt(headingX * headingX + headingZ * headingZ);
                if (length > 0f)
                {
                    travelX = headingX / length;
                    travelZ = headingZ / length;
                }
                return;
            }
            if (headingX * headingX + headingZ * headingZ < 1e-12f) return;

            // Angles measured from +Z (downhill) toward +X, the way the rider's yaw is
            float from = MathF.Atan2(travelX, travelZ);
            float to = MathF.Atan2(headingX, headingZ);
            float gap = to - from;
            if (gap > MathF.PI) gap -= 2f * MathF.PI;
            else if (gap < -MathF.PI) gap += 2f * MathF.PI;

            float angle = from + gap * follow;
            travelX = MathF.Sin(angle);
            travelZ = MathF.Cos(angle);
        }

        // Mathf.Lerp and Mathf.Clamp, operation for operation
        private static float Lerp(float a, float b, float t)
        {
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;
            return a + (b - a) * t;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) value = min;
            else if (value > max) value = max;
            return value;
        }
    }
}
