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
        /// <summary>The yaw was further off than the tilt.</summary>
        public bool YawLed => YawError > TiltError;
    }

    /// <summary>
    /// Grades a landing: the worse of the yaw error (the board against the way of travel, folded to
    /// the nearest half turn, so landing switch is fine) and the tilt error (the flip's distance from
    /// upright). Stomp within StompLimit, clean within CleanLimit, sketchy within SketchyLimit, a
    /// crash past that; only a trick can be stomped. And what each grade does: points, the stomp's
    /// speed boost, the sketchy sway. No engine. Workstream B owns this file: the constants are
    /// final, the methods are stubs until it lands (Judge answers Clean, nothing pays more or less).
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

        /// <summary>Signed degrees of yaw from the nearest half turn (-90..90); NaN or infinite reads 90. Stub: 0.</summary>
        public static float SignedYawError(float rotation)
        {
            return 0f;
        }

        /// <summary>|SignedYawError(rotation)|. Stub: 0.</summary>
        public static float YawError(float rotation)
        {
            return 0f;
        }

        /// <summary>Signed degrees off upright (-180..180]: + nose down (past a front flip, or short of a back flip), - nose up; NaN or infinite reads 180. Stub: 0.</summary>
        public static float SignedTilt(float pitch)
        {
            return 0f;
        }

        /// <summary>|SignedTilt(pitch)|. Stub: 0.</summary>
        public static float TiltError(float pitch)
        {
            return 0f;
        }

        /// <summary>The grade for these errors (the worse counts; NaN is a crash). A plain air (isTrick false) is at best Clean. Stub: Clean.</summary>
        public static LandingGrade Grade(float yawError, float tiltError, bool isTrick)
        {
            return LandingGrade.Clean;
        }

        /// <summary>
        /// Judges a landing: rotation is the air's yaw (TrickController's rotation), pitch its flip;
        /// judgeYaw false for an air that never became a full spin air; ontoGrind true onto a box,
        /// rail, bench, ledge or cable (then Clean, Judged false, errors 0, Side 1). Stub: Clean,
        /// judged unless onto a grind, errors 0, Side 1.
        /// </summary>
        public static LandingResult Judge(float rotation, float pitch, bool judgeYaw, bool ontoGrind, bool isTrick)
        {
            return new LandingResult { Grade = LandingGrade.Clean, Judged = !ontoGrind, IsTrick = isTrick, Side = 1 };
        }

        /// <summary>The grade's points factor: Stomp 1.25, Clean 1, Sketchy 0.6, Crash 0. Stub: 1.</summary>
        public static float PointsFactor(LandingGrade g)
        {
            return 1f;
        }

        /// <summary>The grade's landing bonus: Stomp 750, Clean cleanBonus, else 0. Stub: cleanBonus.</summary>
        public static int Bonus(LandingGrade g, int cleanBonus)
        {
            return cleanBonus;
        }

        /// <summary>A trick's points as landed: its total times the grade's factor (rounded half away from zero), plus the grade's bonus; 0 for a crash or nothing. Stub: trickTotal + cleanBonus when trickTotal > 0, else 0.</summary>
        public static int Pay(int trickTotal, LandingGrade g, int cleanBonus)
        {
            return trickTotal > 0 ? trickTotal + cleanBonus : 0;
        }

        /// <summary>A plain air's points: the basic jump, times SketchyFactor when sketchy, none for a crash. Stub: basicJump.</summary>
        public static int PayPlain(int basicJump, LandingGrade g)
        {
            return basicJump;
        }

        /// <summary>The sway's roll (degrees) t seconds after a sketchy landing to side (-1/+1): side x 12 x e^(-4t) x sin(14t) for 0 &lt;= t &lt; SwaySeconds, else 0. Stub: 0.</summary>
        public static float SwayRoll(float t, int side)
        {
            return 0f;
        }

        /// <summary>The stomp's speed scale with remaining seconds left: StompScale, easing to 1 over the last StompFadeSeconds; 1 at or under 0 and for NaN. Stub: 1.</summary>
        public static float StompScaleAt(float remaining)
        {
            return 1f;
        }
    }
}
