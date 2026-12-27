using System;

namespace Shredsquatch.Tricks
{
    /// <summary>How a landing went: graded by the worse of the yaw and the tilt off (LandingJudge).</summary>
    public enum LandingGrade
    {
        /// <summary>Within 25 degrees, or not judged (onto a box, a rail, a bench, a ledge or a cable): pays as it always has.</summary>
        Clean = 0,
        /// <summary>A trick landed within 10 degrees: x1.25 and a 750 bonus, "STOMPED!", a short speed boost.</summary>
        Stomp = 1,
        /// <summary>Within 45 degrees: x0.6 and no bonus, the board slows to 0.85 of its speed, the body sways 0.8 s.</summary>
        Sketchy = 2,
        /// <summary>Past 45 degrees: a wipeout (CrashHandler.LandingCrash); nothing pays; the combo ends.</summary>
        Crash = 3
    }

    /// <summary>What was wrong with a landing that crashed (LandingJudge.Reason).</summary>
    public enum BailReason
    {
        None = 0,
        /// <summary>Head down, or near it.</summary>
        UpsideDown = 1,
        /// <summary>A flip short of upright.</summary>
        UnderTurned = 2,
        /// <summary>A flip past upright.</summary>
        OverTurned = 3,
        /// <summary>A spin short of the next half turn.</summary>
        SpinShort = 4,
        /// <summary>A spin past the half turn it had made.</summary>
        OverSpun = 5,
        /// <summary>The board across the way of travel.</summary>
        Sideways = 6
    }

    /// <summary>What TrickController.OnLanded reports, once for every landing of an air it tracked.</summary>
    public struct LandingResult
    {
        public LandingGrade Grade;
        /// <summary>False onto a box deck, a rail, a bench, a ledge or a cable (graded Clean, never judged).</summary>
        public bool Judged;
        /// <summary>A spin, a grab or a flip (or rodeo) paid; a plain air is not a trick and is never stomped.</summary>
        public bool IsTrick;
        /// <summary>Degrees between the board and the way of travel, folded to the nearest half turn (0-90); 0 when the yaw was not judged (a short hop).</summary>
        public float YawError;
        /// <summary>Degrees the body was off upright from its flip or rodeo (0-180).</summary>
        public float TiltError;
        /// <summary>-1 or +1: the side the body sways or falls to (the yaw error's sign when the yaw led, else + nose down, - nose up).</summary>
        public int Side;
        /// <summary>Points the landing paid, every multiplier in; 0 for a crash, or an air that paid nothing.</summary>
        public int Points;
        /// <summary>Seconds of air.</summary>
        public float AirTime;
        /// <summary>The rider kept turning for most of the air (StyleMeter): the points have that bonus in them.</summary>
        public bool Smooth;
        /// <summary>The share paid of it, as a move done over and over (ComboRules.RepeatFactor): 1 in full. 0 when no trick was paid.</summary>
        public float Repeat;
        /// <summary>Marked down for being the same move again.</summary>
        public bool MarkedDown => Repeat > 0f && Repeat < 1f;
        /// <summary>Why it was a crash; None for any other grade.</summary>
        public BailReason Bail;
        /// <summary>The yaw was further off than the tilt.</summary>
        public bool YawLed => YawError > TiltError;
    }

    /// <summary>
    /// Grades a landing: the worse of the yaw error (the board against the way of travel, folded to
    /// the nearest half turn, so landing switch is fine) and the tilt error (the flip's distance from
    /// upright). Stomp within StompLimit, clean within CleanLimit, sketchy within SketchyLimit, a
    /// crash past that; only a trick can be stomped. And what each grade does: points, the stomp's
    /// speed boost, the sketchy sway. A short free air that never became a full spin air (a mogul
    /// hop) is judged on its tilt only; a landing onto a box, a rail, a bench, a ledge or a cable is
    /// not judged. No engine.
    /// </summary>
    public static class LandingJudge
    {
        /// <summary>Degrees within which a trick's landing is a stomp.</summary>
        public const float StompLimit = 10f;
        /// <summary>Degrees within which a landing is clean.</summary>
        public const float CleanLimit = 25f;
        /// <summary>Past this it is a crash (SpinRules.TierSlack: a landing that is not a crash faces the half turn its spin is paid as).</summary>
        public const float SketchyLimit = 45f;

        /// <summary>A stomp's points factor.</summary>
        public const float StompFactor = 1.25f;
        /// <summary>A sketchy landing's points factor.</summary>
        public const float SketchyFactor = 0.6f;
        /// <summary>A stomp's bonus in place of Constants.Score.CleanLandBonus (500).</summary>
        public const int StompBonus = 750;

        /// <summary>A sketchy landing: the board's speed times this (SnowboardPhysics.ApplyLandingSlow).</summary>
        public const float SketchySpeedFactor = 0.85f;
        /// <summary>Seconds the body sways after a sketchy landing (TrickController.SwayRoll).</summary>
        public const float SwaySeconds = 0.8f;
        /// <summary>The sway's first swing, degrees of roll.</summary>
        public const float SwayDegrees = 12f;
        /// <summary>How fast the sway dies away, per second.</summary>
        public const float SwayDecay = 4f;
        /// <summary>The sway's swing, radians a second (about 2.2 swings a second).</summary>
        public const float SwayAngular = 14f;

        /// <summary>The stomp boost: the top speed times this (SpeedSource.Stomp)...</summary>
        public const float StompScale = 1.08f;
        /// <summary>...for this many seconds in all...</summary>
        public const float StompSeconds = 1.5f;
        /// <summary>...easing back to 1 over the last this many...</summary>
        public const float StompFadeSeconds = 0.6f;
        /// <summary>...and this much speed at once (SnowboardPhysics.ApplyBoost), km/h.</summary>
        public const float StompKickKmh = 6f;

        /// <summary>Signed degrees of yaw from the nearest half turn (-90..90); NaN or infinite reads 90.</summary>
        public static float SignedYawError(float rotation)
        {
            if (float.IsNaN(rotation) || float.IsInfinity(rotation)) return 90f;
            float r = rotation % 180f;          // -180..180
            if (r > 90f) r -= 180f;
            else if (r < -90f) r += 180f;
            return r;
        }

        /// <summary>|SignedYawError(rotation)|.</summary>
        public static float YawError(float rotation)
        {
            return MathF.Abs(SignedYawError(rotation));
        }

        /// <summary>Signed degrees off upright (-180..180]: + nose down (past a front flip, or short of a back flip), - nose up; NaN or infinite reads 180.</summary>
        public static float SignedTilt(float pitch)
        {
            if (float.IsNaN(pitch) || float.IsInfinity(pitch)) return 180f;
            float r = pitch % 360f;
            if (r > 180f) r -= 360f;
            else if (r <= -180f) r += 360f;
            return r;
        }

        /// <summary>|SignedTilt(pitch)|.</summary>
        public static float TiltError(float pitch)
        {
            return MathF.Abs(SignedTilt(pitch));
        }

        /// <summary>The grade for these errors (the worse counts; NaN is a crash). A plain air (isTrick false) is at best Clean.</summary>
        public static LandingGrade Grade(float yawError, float tiltError, bool isTrick) => Grade(yawError, tiltError, isTrick, CleanLimit, SketchyLimit);

        /// <summary>The same for a ride with limits of its own (RideProfile).</summary>
        public static LandingGrade Grade(float yawError, float tiltError, bool isTrick, float cleanLimit, float sketchyLimit)
        {
            float worst = MathF.Max(yawError, tiltError);
            if (float.IsNaN(worst) || worst > sketchyLimit) return LandingGrade.Crash;
            if (worst > cleanLimit) return LandingGrade.Sketchy;
            if (worst > StompLimit || !isTrick) return LandingGrade.Clean;
            return LandingGrade.Stomp;
        }

        /// <summary>
        /// Judges a landing: rotation is the air's yaw (TrickController's rotation), pitch its flip;
        /// judgeYaw false for an air that never became a full spin air; ontoGrind true onto a box,
        /// rail, bench, ledge or cable (then Clean, Judged false, errors 0, Side 1). easy: every landing is
        /// ridden away (Difficulties.TricksCannotWreck), so nothing is graded under Clean; a stomp is still
        /// a stomp. cleanLimit, sketchyLimit: the ride's own (RideProfile).
        /// </summary>
        public static LandingResult Judge(float rotation, float pitch, bool judgeYaw, bool ontoGrind, bool isTrick, bool easy = false,
            float cleanLimit = CleanLimit, float sketchyLimit = SketchyLimit)
        {
            var r = new LandingResult { IsTrick = isTrick, Judged = !ontoGrind, Side = 1 };
            if (ontoGrind) { r.Grade = LandingGrade.Clean; return r; }
            float yaw = judgeYaw ? SignedYawError(rotation) : 0f;
            float tilt = SignedTilt(pitch);
            r.YawError = MathF.Abs(yaw);
            r.TiltError = MathF.Abs(tilt);
            r.Side = r.YawError >= r.TiltError ? (yaw < 0f ? -1 : 1) : (tilt < 0f ? -1 : 1);
            r.Grade = Grade(r.YawError, r.TiltError, isTrick, cleanLimit, sketchyLimit);
            if (r.Grade == LandingGrade.Crash && !easy) r.Bail = Reason(rotation, pitch, judgeYaw);
            if (easy && (r.Grade == LandingGrade.Sketchy || r.Grade == LandingGrade.Crash)) r.Grade = LandingGrade.Clean;
            return r;
        }

        /// <summary>Off upright by more than this it is upside down, whichever way it was turning.</summary>
        public const float UpsideDownFrom = 120f;
        /// <summary>Off the way of travel by more than this it is sideways, whichever way it was spinning.</summary>
        public const float SidewaysFrom = 75f;

        /// <summary>
        /// Why a landing crashed, by the angle that was worse: rotation is the air's yaw, pitch its flip, judgeYaw as for
        /// Judge. A flip under its first whole turn is under-turned however little there is of it, and a turn
        /// that never got half way to a 180 is no spin: sideways.
        /// </summary>
        public static BailReason Reason(float rotation, float pitch, bool judgeYaw)
        {
            float yaw = judgeYaw ? SignedYawError(rotation) : 0f;
            float tilt = SignedTilt(pitch);
            if (MathF.Abs(tilt) >= MathF.Abs(yaw))
            {
                if (MathF.Abs(tilt) >= UpsideDownFrom) return BailReason.UpsideDown;
                return MathF.Abs(pitch) > 360f && tilt * pitch > 0f ? BailReason.OverTurned : BailReason.UnderTurned;
            }
            if (MathF.Abs(yaw) >= SidewaysFrom || !(MathF.Abs(rotation) >= 90f)) return BailReason.Sideways;
            return yaw * rotation > 0f ? BailReason.OverSpun : BailReason.SpinShort;
        }

        /// <summary>The grade's points factor: Stomp 1.25, Clean 1, Sketchy 0.6, Crash 0.</summary>
        public static float PointsFactor(LandingGrade g)
        {
            return g switch
            {
                LandingGrade.Stomp => StompFactor,
                LandingGrade.Clean => 1f,
                LandingGrade.Sketchy => SketchyFactor,
                _ => 0f
            };
        }

        /// <summary>The grade's landing bonus: Stomp 750, Clean cleanBonus, else 0.</summary>
        public static int Bonus(LandingGrade g, int cleanBonus)
        {
            return g switch
            {
                LandingGrade.Stomp => StompBonus,
                LandingGrade.Clean => cleanBonus,
                _ => 0
            };
        }

        /// <summary>A trick's points as landed: its total times the grade's factor (rounded half away from zero), plus the grade's bonus; 0 for a crash or nothing. share: what a move done over and over still pays (ComboRules.RepeatFactor), which the total has been cut to already and the bonus is here.</summary>
        public static int Pay(int trickTotal, LandingGrade g, int cleanBonus, float share = 1f)
        {
            if (trickTotal <= 0 || g == LandingGrade.Crash) return 0;
            return (int)MathF.Round(trickTotal * PointsFactor(g), MidpointRounding.AwayFromZero)
                + (int)MathF.Round(Bonus(g, cleanBonus) * share, MidpointRounding.AwayFromZero);
        }

        /// <summary>A plain air's points: the basic jump, times SketchyFactor when sketchy, none for a crash.</summary>
        public static int PayPlain(int basicJump, LandingGrade g)
        {
            return g switch
            {
                LandingGrade.Crash => 0,
                LandingGrade.Sketchy => (int)MathF.Round(basicJump * SketchyFactor, MidpointRounding.AwayFromZero),
                _ => basicJump
            };
        }

        /// <summary>The sway's roll (degrees) t seconds after a sketchy landing to side (-1/+1): side x 12 x e^(-4t) x sin(14t) for 0 &lt;= t &lt; SwaySeconds, else 0.</summary>
        public static float SwayRoll(float t, int side)
        {
            if (!(t >= 0f) || t >= SwaySeconds) return 0f;
            return (side < 0 ? -1f : 1f) * SwayDegrees * MathF.Exp(-SwayDecay * t) * MathF.Sin(SwayAngular * t);
        }

        /// <summary>The stomp's speed scale with remaining seconds left: StompScale, easing to 1 over the last StompFadeSeconds; 1 at or under 0 and for NaN.</summary>
        public static float StompScaleAt(float remaining)
        {
            if (!(remaining > 0f)) return 1f;
            float k = remaining >= StompFadeSeconds ? 1f : remaining / StompFadeSeconds;
            return 1f + (StompScale - 1f) * k;
        }
    }
}
