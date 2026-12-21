using System;
using Shredsquatch.Player;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Where a bear goes: where it is placed ahead of the rider, the line it runs (down the fall
    /// line with a weave that dies away once the rider is close, drawn toward a groomed run,
    /// round the trees in its way), how it moves over the slope (the way the board does), the way
    /// it leaves once the chase is over, and when the snow drops away from under it. Headings are
    /// radians about +Y from +Z: 0 is straight downhill, + turns toward +X.
    /// </summary>
    public static class BearPath
    {
        // Placing it: out of sight ahead, on the rider's line

        /// <summary>Never placed nearer than this ahead of the rider (nothing pops up in view).</summary>
        public const float AheadMin = 120f;

        /// <summary>
        /// Placed just past the fog line (the clearest midday fog hides things at about 265 m), but
        /// never further ahead than this plus the spread (well inside WildlifeRules.DespawnDistance).
        /// </summary>
        public const float AheadFog = 300f;

        /// <summary>How far past the fog line it is placed, and the most a roll adds to that.</summary>
        public const float AheadPast = 10f;
        public const float AheadSpread = 25f;

        /// <summary>How far either side of the rider's line it may wait.</summary>
        public const float SideReach = 30f;

        /// <summary>The rider's line drifts across at most this many metres per metre down the slope.</summary>
        public const float LineDriftMax = 0.6f;

        /// <summary>The room it needs to stand: no tree or rock this close.</summary>
        public const float ClearRadius = 1.6f;

        // The line it runs

        /// <summary>The furthest it angles off the fall line while it is chased (45 degrees).</summary>
        public const float MaxHeading = 0.785f;

        /// <summary>The weave either side of its line (15 degrees), and how long one weave takes, seconds.</summary>
        public const float WeaveAmplitude = 0.26f;
        public const float WeavePeriod = 2.6f;

        /// <summary>
        /// The weave dies away over this many metres of gap as the rider closes to sprint range
        /// (BearChase.CloseGap): a sprinting bear runs straight, so a led throw can land.
        /// </summary>
        public const float WeaveFade = 10f;

        /// <summary>The fastest its heading swings, radians a second.</summary>
        public const float TurnRate = 2.4f;

        /// <summary>A groomed run whose centre line is this close draws it in...</summary>
        public const float RunReach = 45f;

        /// <summary>...until it runs within this of the centre line...</summary>
        public const float RunKeep = 8f;

        /// <summary>...angling toward it at most this much (radians), aiming this far down the slope.</summary>
        public const float RunPull = 0.3f;
        public const float RunLookAhead = 40f;

        // The trees in its way

        /// <summary>It looks this many seconds of running ahead for trees and rocks, within these limits (metres).</summary>
        public const float LookAheadTime = 0.5f;
        public const float LookAheadMin = 7f;
        public const float LookAheadMax = 16f;

        /// <summary>The radius of the room it looks for ahead.</summary>
        public const float ProbeRadius = 1.3f;

        /// <summary>Once round a tree it holds the new line this long before easing back.</summary>
        public const float AvoidHold = 0.6f;

        /// <summary>The ways round a tree it tries, radians off its line: the near way, then the wide way.</summary>
        public const float AvoidNear = 0.5f;
        public const float AvoidWide = 1f;

        // Leaving

        /// <summary>Once the chase is over without a tag it veers this far off the fall line (35 to 60 degrees).</summary>
        public const float VeerMin = 0.61f;
        public const float VeerMax = 1.05f;

        /// <summary>After a tag it lumbers off to the side (80 degrees off the fall line).</summary>
        public const float LumberVeer = 1.4f;

        // The air

        /// <summary>Its fall in the air, m/s squared.</summary>
        public const float Gravity = 20f;

        /// <summary>The snow this far below its arc over a frame: it has left the ground.</summary>
        public const float LiftOff = 0.12f;

        /// <summary>Move value toward target at rate per second (an exponential ease: the same whatever the frame rate).</summary>
        public static float Ease(float value, float target, float rate, float dt)
        {
            if (!(dt > 0f) || !(rate > 0f)) return value;
            return value + (target - value) * (1f - MathF.Exp(-rate * dt));
        }

        /// <summary>
        /// How far ahead of the rider (down the slope) a waiting bear is placed: just past the fog
        /// line (fogHidden, no further than AheadFog), never nearer than AheadMin, plus a roll in [0, 1).
        /// </summary>
        public static float PlaceAhead(float fogHidden, double roll)
        {
            float fog = float.IsNaN(fogHidden) ? AheadFog : Math.Min(fogHidden, AheadFog);
            float ahead = Math.Max(AheadMin, fog + AheadPast);
            return ahead + (float)Clamp01(roll) * AheadSpread;
        }

        /// <summary>How far to the side of the rider's line it waits, from a roll in [0, 1): -SideReach to +SideReach.</summary>
        public static float PlaceSide(double roll)
        {
            return (float)(Clamp01(roll) * 2.0 - 1.0) * SideReach;
        }

        /// <summary>
        /// Metres the rider's line drifts across per metre down the slope, from the way it is
        /// heading across the snow (none while it goes across or up the slope).
        /// </summary>
        public static float LineDrift(float forwardX, float forwardZ)
        {
            if (!(forwardZ > 0.2f)) return 0f;
            return Math.Clamp(forwardX / forwardZ, -LineDriftMax, LineDriftMax);
        }

        /// <summary>The weave about its line at time seconds into the chase (phase: where in a weave it starts, 0..1).</summary>
        public static float Weave(float time, float phase)
        {
            return WeaveAmplitude * MathF.Sin((time / WeavePeriod + phase) * 2f * MathF.PI);
        }

        /// <summary>
        /// How much of its weave it keeps with the rider gap metres up the slope: all of it from
        /// CloseGap + WeaveFade out, none once the rider is within sprint range (or past it).
        /// </summary>
        public static float WeaveShare(float gap)
        {
            if (float.IsNaN(gap)) return 1f;
            return Math.Clamp((gap - BearChase.CloseGap) / WeaveFade, 0f, 1f);
        }

        /// <summary>
        /// How far it goes across the snow (dx, dz) for each metre of its speed, heading at heading
        /// on snow whose normal is (nx, ny, nz): its heading laid onto the slope, the way the board
        /// goes (SnowboardPhysics projects the board's heading onto the snow the same way). So the
        /// slope takes the same share of its speed as of a rider's on the same heading, and steeper
        /// snow along its heading raises its pace as it raises a board's top speed
        /// (BoardSpeed.TopScale), so at a share of the rider's top speed it stays that much slower
        /// than a flawless tuck on any slope, however steep the snow and however wide it angles.
        /// </summary>
        public static void OnSnow(float heading, float nx, float ny, float nz, out float dx, out float dz)
        {
            float fx = MathF.Sin(heading);
            float fz = MathF.Cos(heading);
            dx = fx;
            dz = fz;

            float length = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
            if (!(length > 1e-4f) || float.IsInfinity(length)) return;

            float into = (fx * nx + fz * nz) / length;
            // Steeper snow along its heading raises a board's top speed (BoardSpeed.TopScale): the bear's pace with it
            float k = BoardSpeed.TopScale(BoardSpeed.GradeAlong(fx, fz, nx, ny, nz));
            dx = (fx - into * nx / length) * k;
            dz = (fz - into * nz / length) * k;
        }

        /// <summary>
        /// The angle that draws a bear at x toward a groomed run whose centre line is at centreX:
        /// none when the run is out of reach or it already runs near the middle.
        /// </summary>
        public static float TowardRun(double x, double centreX)
        {
            double off = centreX - x;
            double reach = Math.Abs(off);
            if (reach > RunReach || reach <= RunKeep) return 0f;

            double aim = off - Math.Sign(off) * RunKeep;
            return Math.Clamp((float)Math.Atan2(aim, RunLookAhead), -RunPull, RunPull);
        }

        /// <summary>A heading kept within MaxHeading of the fall line.</summary>
        public static float ClampHeading(float heading)
        {
            return Math.Clamp(heading, -MaxHeading, MaxHeading);
        }

        /// <summary>Swing heading toward target, at most TurnRate a second, the short way round.</summary>
        public static float TurnToward(float heading, float target, float dt)
        {
            if (!(dt > 0f)) return heading;
            float step = TurnRate * dt;
            float delta = WrapPi(target - heading);
            return WrapPi(heading + Math.Clamp(delta, -step, step));
        }

        /// <summary>An angle in radians brought into (-pi, pi].</summary>
        public static float WrapPi(float angle)
        {
            if (float.IsNaN(angle) || float.IsInfinity(angle)) return 0f;
            float twoPi = 2f * MathF.PI;
            angle %= twoPi;
            if (angle > MathF.PI) angle -= twoPi;
            else if (angle <= -MathF.PI) angle += twoPi;
            return angle;
        }

        /// <summary>
        /// The way round a tree to try on attempt (0, 1, 2, ...): the near way to side (+1 or
        /// -1), the near way to the other side, then the wide ways, round again.
        /// </summary>
        public static float AvoidOffset(int attempt, float side)
        {
            float first = side >= 0f ? 1f : -1f;
            int k = attempt & 3;
            float size = k < 2 ? AvoidNear : AvoidWide;
            return (k % 2 == 0 ? first : -first) * size;
        }

        /// <summary>How far ahead it looks for trees at speed m/s.</summary>
        public static float LookAhead(float speed)
        {
            return Math.Clamp(speed * LookAheadTime, LookAheadMin, LookAheadMax);
        }

        /// <summary>
        /// Which side it leaves by (+1 toward +X): away from fromX (the rider, or the Sasquatch it
        /// flees), or by the roll when it is right in line.
        /// </summary>
        public static float AwayFrom(float bearX, float fromX, double roll)
        {
            float off = bearX - fromX;
            if (Math.Abs(off) > 0.5f) return off > 0f ? 1f : -1f;
            return roll < 0.5 ? -1f : 1f;
        }

        /// <summary>
        /// The heading it leaves on, to side (+1 toward +X): VeerMin..VeerMax off the fall line
        /// by the roll, or straight off to the side after a tag.
        /// </summary>
        public static float LeaveHeading(float side, double roll, bool tagged)
        {
            float s = side >= 0f ? 1f : -1f;
            if (tagged) return s * LumberVeer;
            return s * (VeerMin + (float)Clamp01(roll) * (VeerMax - VeerMin));
        }

        /// <summary>
        /// The snow has dropped away from under it: a bear at height y rising at vy m/s would be
        /// more than LiftOff above the snow at groundY after dt seconds of falling.
        /// </summary>
        public static bool LeavesGround(float y, float vy, float groundY, float dt)
        {
            float arc = y + vy * dt - 0.5f * Gravity * dt * dt;
            return groundY < arc - LiftOff;
        }

        private static double Clamp01(double value)
        {
            if (double.IsNaN(value)) return 0.0;
            return value < 0.0 ? 0.0 : (value > 1.0 ? 1.0 : value);
        }
    }
}
