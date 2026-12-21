using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The board's top speed and the slope's pull, as plain arithmetic (decision 13). Steeper snow along
    /// the way the board goes raises its top speed a little: not at all up to the bunny slope's 0.15,
    /// about 5 % at the main 0.23, levelling off at 15 % on the steepest ground. The slope's pull is
    /// signed (a climbing face slows the board) and heading-aware (angled across a slope it pulls
    /// less). Speed perks (gold skis, Nitro) scale the top speed with the steepness, all together capped
    /// at MaxScale times the base. IceGrip.StepSpeed does the step itself, unchanged; with no scale and
    /// a slope that falls along the board, Step gives back exactly what IceGrip.StepSpeed does.
    /// Grades are drop per horizontal metre (positive downhill); speeds in m/s unless named Kmh.
    /// </summary>
    public static class BoardSpeed
    {
        /// <summary>Up to this grade (the bunny slope's) the top speed is the base.</summary>
        public const float FlatGrade = 0.15f;

        /// <summary>The most the steepness adds to the top speed, as a share (on the steepest ground).</summary>
        public const float TopGain = 0.15f;

        /// <summary>Grade above FlatGrade that gives 63 % of TopGain.</summary>
        public const float GainGrade = 0.21f;

        /// <summary>Seconds: the top speed follows the grade ridden over about this long.</summary>
        public const float GradeSmoothing = 1.0f;

        /// <summary>km/h per second: the most the top speed falls by (a steep pitch ending, Nitro running out).</summary>
        public const float TopFallKmh = 10f;

        /// <summary>km/h: a climb's pull never takes the board below this, and a slower board is pushed up to it.</summary>
        public const float ClimbFloorKmh = 15f;

        /// <summary>The steepness and every speed scale together never lift the top speed past this times the base (180 km/h).</summary>
        public const float MaxScale = 1.5f;

        /// <summary>One source's scale is kept within these.</summary>
        public const float MinSourceScale = 0.5f;
        public const float MaxSourceScale = 1.5f;

        /// <summary>Degrees per second a slow board on a sustained climb turns toward the fall line, at full strength.</summary>
        public const float SwingRate = 120f;

        /// <summary>km/h: no swing at or above this; full strength at or below SwingFullKmh.</summary>
        public const float SwingStartKmh = 25f;
        public const float SwingFullKmh = 15f;

        /// <summary>The smoothed grade along the way of travel must be below this (a climb held for a while) to begin a swing.</summary>
        public const float SwingGrade = -0.05f;

        /// <summary>Degrees: a swing ends once the heading is this close to the fall line.</summary>
        public const float SwingAlign = 5f;

        private const float KmhToMs = 1f / 3.6f;
        private const float RadToDeg = 180f / MathF.PI;

        /// <summary>
        /// The top speed's multiple on snow of this grade along the way of travel: 1 up to FlatGrade
        /// (and for climbs, NaN or level snow), then 1 + TopGain (1 - e^(-(grade - FlatGrade) / GainGrade)).
        /// 0.20: 1.032, 0.23: 1.0475, 0.30: 1.077, 0.40: 1.104, 0.556: 1.128, 1.0: 1.147.
        /// </summary>
        public static float TopScale(float grade)
        {
            if (!(grade > FlatGrade)) return 1f;
            return 1f + TopGain * (1f - MathF.Exp(-(grade - FlatGrade) / GainGrade));
        }

        /// <summary>
        /// The grade along the horizontal direction (fx, fz) of snow whose normal is (nx, ny, nz): drop
        /// per horizontal metre, positive downhill. Neither vector need be of unit length. 0 for no
        /// direction, no normal, or snow steeper than about 87 degrees (ny under 0.05 of the normal's length).
        /// </summary>
        public static float GradeAlong(float fx, float fz, float nx, float ny, float nz)
        {
            float along = MathF.Sqrt(fx * fx + fz * fz);
            float size = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
            if (!(along > 1e-6f) || !(size > 1e-6f) || float.IsInfinity(size) || !(ny > 0.05f * size)) return 0f;
            return (fx * nx + fz * nz) / (along * ny);
        }

        /// <summary>A grade as a signed slope angle in degrees (negative: climbing), as IceGrip.StepSpeed takes it.</summary>
        public static float SlopeAngle(float grade) => MathF.Atan(grade) * RadToDeg;

        /// <summary>The grade ridden over, smoothed over GradeSmoothing seconds. Unchanged for dt of 0 or less, or a NaN grade.</summary>
        public static float Smooth(float smoothed, float grade, float dt)
        {
            if (!(dt > 0f) || float.IsNaN(grade)) return smoothed;
            return smoothed + (grade - smoothed) * (1f - MathF.Exp(-dt / GradeSmoothing));
        }

        /// <summary>
        /// The top speed for a smoothed grade and the product of the speed scales: baseTop times
        /// TopScale(grade) times the scales, never more than MaxScale times baseTop.
        /// </summary>
        public static float Top(float baseTop, float smoothedGrade, float scaleProduct)
        {
            float scale = TopScale(smoothedGrade) * scaleProduct;
            if (!(scale < MaxScale)) scale = MaxScale;
            return baseTop * scale;
        }

        /// <summary>
        /// The top speed held (m/s): a rise to target at once, a fall by at most TopFallKmh per
        /// second. A frame of no time (dt 0 or less) and a NaN target leave it where it is.
        /// </summary>
        public static float HoldTop(float held, float target, float dt)
        {
            if (float.IsNaN(target)) return held;
            if (!(target < held)) return target;
            if (!(dt > 0f)) return held;
            float lowest = held - TopFallKmh * KmhToMs * dt;
            return target > lowest ? target : lowest;
        }

        /// <summary>One source's speed scale made safe: NaN or infinite reads 1, else within MinSourceScale..MaxSourceScale.</summary>
        public static float ClampSource(float scale)
        {
            if (float.IsNaN(scale) || float.IsInfinity(scale)) return 1f;
            if (scale < MinSourceScale) return MinSourceScale;
            if (scale > MaxSourceScale) return MaxSourceScale;
            return scale;
        }

        /// <summary>
        /// One frame of the board's speed (m/s) along its heading. slopeAngle is signed, in degrees
        /// (negative: the snow climbs along the board). A climb's pull never takes an unbraked board
        /// below ClimbFloorKmh, and a slower unbraked board on a climb is pushed up to it (no stalling
        /// on a face). Tucking neither helps nor hurts on a climb. top is the top speed (m/s);
        /// cruiseScale scales the speed an untucked board settles back to (1 for none: the step is then
        /// exactly IceGrip.StepSpeed's). The rest is as IceGrip.StepSpeed.
        /// </summary>
        public static float Step(float speed, float slopeAngle, float slopeAcceleration, bool tucking, float tuckBonus,
            bool braking, float brakeStrength, bool powder, float top, float cruiseScale, float dt, float grip)
        {
            float floor = ClimbFloorKmh * KmhToMs;
            bool climbing = slopeAngle < 0f;
            float angle = slopeAngle;
            if (climbing && !braking && speed < floor) angle = -angle;
            else if (climbing && tucking && tuckBonus > 0f) angle /= tuckBonus;

            float c = cruiseScale > 0f && !float.IsInfinity(cruiseScale) ? cruiseScale : 1f;
            float next = c == 1f
                ? IceGrip.StepSpeed(speed, angle, slopeAcceleration, tucking, tuckBonus, braking, brakeStrength, powder, top, dt, grip)
                : c * IceGrip.StepSpeed(speed / c, angle, slopeAcceleration / c, tucking, tuckBonus, braking, brakeStrength, powder, top / c, dt, grip);

            if (climbing && !braking && speed >= floor && next < floor) next = floor;
            return next;
        }

        /// <summary>
        /// Whether a board swings toward the fall line this frame: below SwingStartKmh, with the fall line
        /// inside the downhill arc (|fallYaw| at most maxHeading), and either already swinging or on a
        /// sustained climb (smoothed grade under SwingGrade); it stops within SwingAlign of the fall line.
        /// Yaws in degrees about +Y from +Z.
        /// </summary>
        public static bool Swinging(bool swinging, float smoothedGrade, float speedKmh, float yaw, float fallYaw, float maxHeading)
        {
            if (!(speedKmh < SwingStartKmh) || !(MathF.Abs(fallYaw) <= maxHeading)) return false;
            if (!swinging && !(smoothedGrade < SwingGrade)) return false;
            return MathF.Abs(DeltaAngle(yaw, fallYaw)) > SwingAlign;
        }

        /// <summary>Degrees per second of swing at this speed: SwingRate at or below SwingFullKmh, fading to 0 at SwingStartKmh.</summary>
        public static float SwingSpeed(float speedKmh)
        {
            float share = (SwingStartKmh - speedKmh) / (SwingStartKmh - SwingFullKmh);
            if (!(share > 0f)) return 0f;
            return SwingRate * (share > 1f ? 1f : share);
        }

        /// <summary>
        /// The Sasquatch's pace on snow of this base grade, as a multiple of its own (decision 13): it
        /// follows the board's top speed so a wipeout costs about what it does on the bunny slope's 0.15.
        /// </summary>
        public static float ChasePace(float grade) => TopScale(grade);

        private static float DeltaAngle(float from, float to)
        {
            float d = (to - from) % 360f;
            if (d > 180f) d -= 360f;
            else if (d < -180f) d += 360f;
            return d;
        }
    }
}
