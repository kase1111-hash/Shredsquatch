using System;

namespace Shredsquatch.Npc
{
    /// <summary>The strip of snow a rider carves down: a centre line and how far either side it may go.</summary>
    public struct NpcLane
    {
        public float Centre;
        public float HalfWidth;

        /// <summary>A groomed run (kept clear of trees), not open snow.</summary>
        public bool OnRun;

        public NpcLane(float centre, float halfWidth, bool onRun)
        {
            Centre = centre;
            HalfWidth = halfWidth;
            OnRun = onRun;
        }
    }

    /// <summary>
    /// How the riders steer, as plain numbers. Headings are radians from the fall line (+Z,
    /// straight downhill); positive turns toward +X. Lateral offsets are metres, positive toward +X.
    /// </summary>
    public static class NpcSteering
    {
        /// <summary>Furthest a rider ever points from the fall line: it never rides uphill.</summary>
        public const float MaxHeading = 1.0f;

        /// <summary>Sideways pull a hard turn may take (m/s^2): caps the turn rate at speed.</summary>
        public const float LateralGrip = 13f;

        /// <summary>Sideways pull the rhythm of the S-turns asks for (m/s^2): sets their length at speed.</summary>
        public const float CarveGrip = 7.5f;

        /// <summary>The carve keeps this far inside a lane's edges.</summary>
        public const float EdgeMargin = 3f;

        public const float MaxLean = 0.8f;
        public const float MinSpeed = 9f;
        public const float MaxSpeed = 38f;
        public const float Accel = 3.5f;
        public const float Brake = 6f;

        /// <summary>
        /// The probe that looks ahead for trees, rocks and park pieces is a sphere this big,
        /// its centre this high over the snow: it spans 0.1-1.5 m, from a knee-high rock to the
        /// lowest branches.
        /// </summary>
        public const float ProbeRadius = 0.7f;
        public const float ProbeHeight = 0.8f;

        /// <summary>
        /// The probe follows the snow in this many straight legs, each from snow height to snow
        /// height further down, so it neither flies over a steep pitch nor dives into a roller.
        /// </summary>
        public const int ProbeLegs = 3;

        private const float Gravity = 9.81f;
        private const float TwoPi = MathF.PI * 2f;

        /// <summary>How far ahead a rider aims along its line, metres.</summary>
        public static float LookAhead(float speed)
        {
            return Math.Max(9f, speed * 0.75f);
        }

        /// <summary>How far ahead a rider looks for things to steer round at this speed, metres.</summary>
        public static float ProbeRange(float speed)
        {
            return Clamp(speed * 1.1f, 8f, 30f);
        }

        /// <summary>Where leg (from 0) of the probe ends, metres ahead along the heading: equal legs out to range.</summary>
        public static float ProbeLegEnd(float range, int leg)
        {
            int end = Math.Min(Math.Max(leg + 1, 1), ProbeLegs);
            return range * end / ProbeLegs;
        }

        /// <summary>
        /// Metres down the hill for one full S (a left and a right turn): long enough at this
        /// speed that swinging amplitude metres either side asks no more than CarveGrip.
        /// </summary>
        public static float CarveWavelength(float speed, float amplitude)
        {
            float v = Math.Max(speed, 6f);
            float a = Math.Max(amplitude, 0.5f);
            return Clamp(TwoPi * v * MathF.Sqrt(a / CarveGrip), 28f, 220f);
        }

        /// <summary>The fastest a rider may change heading at this speed, radians per second.</summary>
        public static float MaxTurnRate(float speed)
        {
            return Math.Min(1.8f, LateralGrip / Math.Max(speed, 4f));
        }

        /// <summary>x kept within the lane, EdgeMargin inside its edges.</summary>
        public static float ClampToLane(float x, NpcLane lane)
        {
            float room = Math.Max(0.5f, lane.HalfWidth - EdgeMargin);
            return Clamp(x, lane.Centre - room, lane.Centre + room);
        }

        /// <summary>The heading that reaches targetX lookAhead metres further down the hill.</summary>
        public static float HeadingTo(float x, float targetX, float lookAhead)
        {
            return MathF.Atan2(targetX - x, Math.Max(1f, lookAhead));
        }

        /// <summary>How far a rider leans into a turn (radians, positive toward +X).</summary>
        public static float LeanFor(float speed, float turnRate)
        {
            return Clamp(MathF.Atan(speed * turnRate / Gravity), -MaxLean, MaxLean);
        }

        /// <summary>
        /// Heading change that steers clear of an obstacle hitDistance ahead and lateral metres to
        /// the side of the rider's line. Steers to the far side of it, harder the closer it is;
        /// preferSide (+1 or -1) picks the side when it is dead ahead.
        /// </summary>
        public static float AvoidObstacle(float hitDistance, float lateral, float range, float preferSide)
        {
            if (range <= 0f || hitDistance >= range) return 0f;

            float closeness = 1f - Math.Max(0f, hitDistance) / range;
            float side;
            if (Math.Abs(lateral) < 0.25f) side = preferSide >= 0f ? 1f : -1f;
            else side = lateral > 0f ? -1f : 1f;
            return side * (0.3f + 0.65f * closeness);
        }

        /// <summary>
        /// Heading change that keeps a rider off someone (the player, another rider) dx to the
        /// side and dz ahead: only for someone ahead within reach and close to its line.
        /// </summary>
        public static float GiveWay(float dx, float dz, float halfWidth, float reach, float preferSide)
        {
            if (dz < -1.5f || dz > reach || Math.Abs(dx) >= halfWidth) return 0f;

            float side;
            if (Math.Abs(dx) < 0.2f) side = preferSide >= 0f ? 1f : -1f;
            else side = dx > 0f ? -1f : 1f;

            float near = 1f - Math.Max(0f, dz) / reach;
            float overlap = 1f - Math.Abs(dx) / halfWidth;
            return side * 0.6f * near * overlap;
        }

        /// <summary>
        /// Heading change that runs from a threat lateral metres to the side and distance away:
        /// to the far side of it (preferSide when it is straight behind), harder the closer it is.
        /// </summary>
        public static float FleeBias(float threatLateral, float distance, float range, float preferSide)
        {
            if (range <= 0f || distance >= range) return 0f;

            float side;
            if (Math.Abs(threatLateral) < 1f) side = preferSide >= 0f ? 1f : -1f;
            else side = threatLateral > 0f ? -1f : 1f;

            float closeness = 1f - Math.Max(0f, distance) / range;
            return side * (0.2f + 0.4f * closeness);
        }

        /// <summary>
        /// Which way (+1 toward +X, -1 toward -X) a rider swerves when a shot hits it. It goes
        /// with the shot's push when the shot came from the side (shotLateral, the shot direction's
        /// x), else away from the shooter (shooterLateral, the shooter's x offset from the rider).
        /// </summary>
        public static float SwerveSide(float shotLateral, float shooterLateral, float fallback)
        {
            if (Math.Abs(shotLateral) > 0.2f) return shotLateral > 0f ? 1f : -1f;
            if (Math.Abs(shooterLateral) > 0.5f) return shooterLateral > 0f ? -1f : 1f;
            return fallback >= 0f ? 1f : -1f;
        }

        /// <summary>A target speed near the player's: the player's times factor, within the riders' range.</summary>
        public static float TargetSpeed(float playerSpeed, float factor)
        {
            return Clamp(playerSpeed * factor, MinSpeed, MaxSpeed);
        }

        /// <summary>The fastest a rider may go at z and still stop by stopZ braking at decel.</summary>
        public static float StoppingSpeed(float z, float stopZ, float decel)
        {
            float room = stopZ - z;
            return room <= 0f ? 0f : MathF.Sqrt(2f * decel * room);
        }

        public static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }

        public static float MoveTowards(float value, float target, float maxDelta)
        {
            if (Math.Abs(target - value) <= maxDelta) return target;
            return value + Math.Sign(target - value) * maxDelta;
        }
    }

    /// <summary>
    /// One rider's way down the hill: position on the snow (x, z), heading and speed, carving
    /// S-turns about a lane. Plain state with no engine, so the director moves it and tests can
    /// ride it down a whole run.
    /// </summary>
    public sealed class NpcCarver
    {
        private const float TwoPi = MathF.PI * 2f;

        public float X;
        public float Z;
        public float Heading;
        public float Speed;

        /// <summary>Where in the S-turn rhythm the rider is, radians.</summary>
        public float Phase;

        /// <summary>How far either side of the lane centre the S-turns swing, metres.</summary>
        public float Amplitude;

        /// <summary>Heading change of the last step, radians per second (drives the lean).</summary>
        public float TurnRate;

        public void Reset(float x, float z, float speed, float amplitude, float phase)
        {
            X = x;
            Z = z;
            Heading = 0f;
            Speed = Math.Max(0f, speed);
            Amplitude = Math.Max(0f, amplitude);
            Phase = phase;
            TurnRate = 0f;
        }

        public float LookAhead => NpcSteering.LookAhead(Speed);

        /// <summary>
        /// The heading that carves the S-turns down a lane; laneAhead is the lane where the rider
        /// aims, LookAhead metres further down (a run's centre line wanders).
        /// </summary>
        public float CarveHeading(NpcLane laneAhead)
        {
            return CarveHeading(laneAhead, 0f);
        }

        /// <summary>
        /// As above, with whatever else it wants to steer for (nudge, a change of heading in radians: giving way,
        /// fleeing, a swerve) kept inside the lane: down a line between trees or walls it moves over as far as
        /// the lane is wide and no further.
        /// </summary>
        public float CarveHeading(NpcLane laneAhead, float nudge)
        {
            float look = LookAhead;
            float wavelength = NpcSteering.CarveWavelength(Speed, Amplitude);
            float offset = Amplitude * MathF.Sin(Phase + TwoPi * look / wavelength);
            float aside = nudge == 0f ? 0f : look * MathF.Tan(NpcSteering.Clamp(nudge, -NpcSteering.MaxHeading, NpcSteering.MaxHeading));
            float target = NpcSteering.ClampToLane(laneAhead.Centre + offset + aside, laneAhead);
            return NpcSteering.HeadingTo(X, target, look);
        }

        /// <summary>The heading that heads for targetX (an overtaking line beside the player).</summary>
        public float HeadingToward(float targetX)
        {
            return NpcSteering.HeadingTo(X, targetX, LookAhead);
        }

        /// <summary>Turn toward desiredHeading as fast as the speed allows, change speed toward targetSpeed and move.</summary>
        public void Step(float dt, float desiredHeading, float targetSpeed)
        {
            if (dt <= 0f) return;

            // Turning needs way on: a rider standing still does not spin on the spot
            float desired = NpcSteering.Clamp(desiredHeading, -NpcSteering.MaxHeading, NpcSteering.MaxHeading);
            float maxTurn = NpcSteering.MaxTurnRate(Speed) * Math.Min(1f, Speed / 3f) * dt;
            float turn = NpcSteering.Clamp(desired - Heading, -maxTurn, maxTurn);
            Heading += turn;
            TurnRate = turn / dt;

            float target = Math.Max(0f, targetSpeed);
            float rate = target > Speed ? NpcSteering.Accel : NpcSteering.Brake;
            Speed = NpcSteering.MoveTowards(Speed, target, rate * dt);

            float dz = MathF.Cos(Heading) * Speed * dt;
            X += MathF.Sin(Heading) * Speed * dt;
            Z += dz;

            Phase += TwoPi * dz / NpcSteering.CarveWavelength(Speed, Amplitude);
            if (Phase > TwoPi) Phase -= TwoPi;
        }
    }
}
