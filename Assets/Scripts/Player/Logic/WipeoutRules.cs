using System;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    /// <summary>Where a wipeout is: tumbling, lying still in the snow, getting up, or not down at all (CrashHandler.Phase).</summary>
    public enum WipeoutPhase
    {
        /// <summary>Not down.</summary>
        None = 0,
        /// <summary>Thrown and rolling.</summary>
        Tumble = 1,
        /// <summary>Lying still in the snow.</summary>
        Settle = 2,
        /// <summary>Getting back on the board.</summary>
        GetUp = 3
    }

    /// <summary>What put the rider down (append only).</summary>
    public enum WipeoutCause
    {
        /// <summary>A tree, a rock or another solid obstacle hit at crash speed.</summary>
        Obstacle = 0,
        /// <summary>Knocked down by something that never touches the rider's controller (a boulder, a car, a plow, a lift chair).</summary>
        Knockdown = 1,
        /// <summary>A landing too far off (CrashHandler.LandingCrash).</summary>
        Landing = 2,
        /// <summary>An edge caught on the snow.</summary>
        EdgeCatch = 3,
        /// <summary>Through the frozen lake's thin ice, too slow for it (CrashHandler.Dunk).</summary>
        Dunk = 4,
        /// <summary>Slipped on something lying on the snow (CrashHandler.Slip): down on the seat, spinning flat.</summary>
        Slip = 5
    }

    /// <summary>
    /// How the body turns in a tumble. Side 0: head over heels about the rig's right axis, Turn degrees
    /// (+ forward, - backward); every pitch tumble ends face down, head downhill (Turn is 80 more or 280
    /// less than a whole number of turns). Side +1/-1: rolled about the rig's forward axis onto its
    /// right/left side, |Turn| degrees (90, or 450 with a roll first). Seconds: the tumble's length.
    /// Sink over 0 is a dunk: no turn, the body drops in upright and bobs that many metres down.
    /// Spin other than 0 is a slip: no turn either, the body sits down and goes round flat on the snow that many
    /// degrees (whole turns, + clockwise from above).
    /// Settle and GetUp: seconds lying still and getting up; 0 for the usual (WipeoutRules).
    /// </summary>
    public struct TumblePlan
    {
        public int Side;
        public float Turn;
        public float Seconds;
        public float Sink;
        public float Spin;
        public float Settle;
        public float GetUp;

        /// <summary>Whole bounces off the snow the body makes (at least 1): one per whole turn, rounded.</summary>
        public int Bounces => Math.Max(1, (int)Math.Round(Math.Abs(Turn) / 360.0));

        /// <summary>Seconds lying still after the tumble.</summary>
        public float SettleFor => Settle > 0f ? Settle : WipeoutRules.SettleSeconds;

        /// <summary>Seconds getting up.</summary>
        public float GetUpFor => GetUp > 0f ? GetUp : WipeoutRules.GetUpSeconds;

        /// <summary>Seconds from the impact until the controls come back.</summary>
        public float LockedFor => Seconds + SettleFor + GetUpFor;
    }

    /// <summary>What happened in one WipeoutTimeline.Step. Several can happen in one long step.</summary>
    [Flags]
    public enum WipeoutStep
    {
        None = 0,
        SlideStopped = 1,   // the tumble ended: the body lies still where the slide stopped
        GetUpStarted = 2,   // the settle ended: getting up (IsRecovering from here)
        ControlsBack = 4,   // the get-up ended: riding again, invincible
        InvincibleOver = 8
    }

    /// <summary>
    /// Decision F's wipeout, engine-free: a sliding tumble of TumbleSeconds by the impact speed, a
    /// SettleSeconds beat lying still, an automatic GetUpSeconds get-up, then riding again at RestartKmh
    /// and invincible for InvincibleSeconds with the body flashing. The body slides down the slope during
    /// the tumble from a start speed set by the cause, slowing to a stop as the tumble ends.
    /// </summary>
    public static class WipeoutRules
    {
        // The timeline (seconds)
        public const float TumbleMinSeconds = 0.9f;     // at or under TumbleMinKmh
        public const float TumbleMaxSeconds = 1.4f;     // at or over TumbleMaxKmh
        public const float TumbleMinKmh = 50f;
        public const float TumbleMaxKmh = 120f;
        public const float SettleSeconds = 0.2f;
        public const float GetUpSeconds = 0.7f;
        public const float InvincibleSeconds = 1.5f;
        public const float RestartKmh = Constants.Speed.CrashRestart;      // 35 km/h along the fall line (relocations and respawns stay at WipeoutRecovery, 30)

        // A tumble that reaches AirHoldShare of its length off the snow waits there for the snow, at most AirHoldMaxSeconds
        public const float AirHoldShare = 0.9f;
        public const float AirHoldMaxSeconds = 3f;

        // The slide (m/s along the ground). Speed share at tumble progress u: (1 - u)^SlidePower
        public const float SlidePower = 1.5f;
        public const float MaxSlideSpeed = 18f;             // never faster (also caps the steering)
        public const float LandingCarry = 0.6f;             // landing: this share of the landing speed...
        public const float LandingMaxSpeed = 18f;           // ...up to this
        public const float ObstacleCarry = 0.25f;           // stopped dead: a small bounce aside...
        public const float ObstacleMaxSpeed = 6f;
        public const float ObstacleAside = 1.2f;            // ...mostly away from what was hit
        public const float ObstacleSideShare = 0.5f;        // a bounce left slower than this share by the never-uphill rule goes aside instead
        public const float KnockCarry = 0.3f;               // knocked down: this share of the rider's own speed...
        public const float KnockPushShare = 0.45f;          // ...plus this share of the impact speed along the push
        public const float KnockMaxSpeed = 14f;
        public const float KnockMinSpeed = 5f;              // a knockdown always throws the body at least this fast (aside, if the push was uphill)
        public const float EdgeCarry = 0.5f;
        public const float EdgeMaxSpeed = 12f;

        // Through thin ice: in, a bob or two with the arms up, and out again on thick ice (CrashHandler.Dunk)
        public const float DunkSeconds = 1.9f;
        public const float DunkDepth = 1.05f;              // metres: to the chest, the head and the arms out of it
        public const float DunkMaxSpeed = 2.2f;             // m/s: it is a drop, not a slide
        private const float DunkDrop = 0.16f;               // share of it: down by here
        private const float DunkBob = 0.14f;                // metres up and down after that
        private const float DunkBobs = 2.25f;

        // Slipped (CrashHandler.Slip): sat down, round and round on the seat, and up again. The shortest wipeout
        // there is: nobody has to be turned over first, so the get-up is quick
        public const float SlipSeconds = 1.3f;
        public const float SlipSettleSeconds = 0.05f;
        public const float SlipGetUpSeconds = 0.4f;
        public const float SlipMinKmh = 8f;                 // slower than this the board only wobbles
        public const float SlipCarry = 0.8f;                // of the rider's speed: it is a slide, not a stop
        public const float SlipMaxSpeed = 15f;
        public const int SlipTurns = 2;                     // whole turns, and one more from SecondRollKmh
        private const float SlipSit = 0.22f;                // share of it: sat down by here
        private const float SlipHop = 0.16f;                // metres the feet fly up as they go

        // While the old button sequence is on (SecretCode) every wipeout is over in this share of the time
        public const float HastenedShare = 0.5f;

        // The tumble's shape
        public const float SecondRollKmh = 95f;             // a second somersault from this speed
        public const float SideRollKmh = 60f;               // a side slam rolls over once first from this speed
        public const float PronePitch = 80f;                // degrees forward: lying face down, chest a little up
        public const float SideLie = 90f;                   // degrees rolled: lying on the side
        public const float BounceHeight = 0.3f;             // metres the body bounces off the snow per roll, fading

        // The get-up's stages, as shares of its length
        public const float KneesEnd = 0.35f;                // push (or roll) onto the knees
        public const float PushEnd = 0.6f;                  // push up off the hands into a crouch
        public const float StandEnd = 0.85f;                // stand and turn side-on
                                                            // 0.85-1: strap in, a small hop of the board under the feet

        // The flash while invincible: hidden for FlashHiddenShare of each FlashPeriod
        public const float FlashPeriod = 0.125f;
        public const float FlashHiddenShare = 0.4f;

        /// <summary>Seconds of tumble for an impact at kmh: 0.9 s up to 50 km/h, rising evenly to 1.4 s at 120 km/h.</summary>
        public static float TumbleSeconds(float kmh)
        {
            if (!(kmh > TumbleMinKmh)) return TumbleMinSeconds;   // NaN reads as slow
            float t = Math.Min(1f, (kmh - TumbleMinKmh) / (TumbleMaxKmh - TumbleMinKmh));
            return TumbleMinSeconds + (TumbleMaxSeconds - TumbleMinSeconds) * t;
        }

        /// <summary>Seconds down (IsInRagdoll): the tumble and the settle.</summary>
        public static float DownSeconds(float kmh) => TumbleSeconds(kmh) + SettleSeconds;

        /// <summary>Seconds from the impact until the controls come back.</summary>
        public static float LockedSeconds(float kmh) => DownSeconds(kmh) + GetUpSeconds;

        /// <summary>The slide's speed share at tumble progress u (1 at the impact, 0 at the end).</summary>
        public static float SlideShare(float u)
        {
            u = Clamp01(u);
            return (float)Math.Pow(1.0 - u, SlidePower);
        }

        /// <summary>The share of the slide's length covered by tumble progress u (0 to 1, rising).</summary>
        public static float SlideCovered(float u)
        {
            u = Clamp01(u);
            return 1f - (float)Math.Pow(1.0 - u, SlidePower + 1f);
        }

        /// <summary>Metres a slide starting at v0 m/s covers over a tumble of seconds.</summary>
        public static float SlideLength(float v0, float seconds) => v0 * seconds / (SlidePower + 1f);

        /// <summary>
        /// The slide's start velocity over the ground (m/s, x across, z downhill), never uphill (z >= 0)
        /// and never faster than the cause's cap. travel: the way the rider was going (unit or zero),
        /// riderKmh their speed; push: the way the hit throws them (any length; zero for none);
        /// impactKmh: how hard it hit.
        /// Obstacle: a small bounce, mostly away from what was hit (push = away from the contact): the
        /// travel reflected off the contact and turned aside; a head-on hit on the fall line goes aside.
        /// Knockdown: some of the rider's own speed plus a share of the impact along the push.
        /// Landing: on down the way of travel at most of the landing speed. Edge catch: half the speed on.
        /// Dunk: a metre or two on at most, to the middle of the hole. Slip: on, at most of the speed.
        /// </summary>
        public static void SlideStart(WipeoutCause cause, float travelX, float travelZ, float riderKmh,
            float pushX, float pushZ, float impactKmh, out float vx, out float vz)
        {
            float rider = Math.Max(0f, Finite(riderKmh)) / 3.6f;
            float impact = Math.Max(0f, Finite(impactKmh)) / 3.6f;
            Normalise(ref travelX, ref travelZ);
            Normalise(ref pushX, ref pushZ);
            float cap;
            float bounce = 0f;   // the obstacle bounce's speed; 0 for the other causes
            switch (cause)
            {
                case WipeoutCause.Knockdown:
                    vx = travelX * rider * KnockCarry + pushX * impact * KnockPushShare;
                    vz = travelZ * rider * KnockCarry + pushZ * impact * KnockPushShare;
                    cap = KnockMaxSpeed;
                    break;
                case WipeoutCause.Landing:
                    vx = travelX * rider * LandingCarry;
                    vz = travelZ * rider * LandingCarry;
                    cap = LandingMaxSpeed;
                    break;
                case WipeoutCause.Dunk:
                    vx = travelX * rider;
                    vz = travelZ * rider;
                    cap = DunkMaxSpeed;
                    break;
                case WipeoutCause.Slip:
                    vx = travelX * rider * SlipCarry;
                    vz = travelZ * rider * SlipCarry;
                    cap = SlipMaxSpeed;
                    break;
                case WipeoutCause.EdgeCatch:
                    vx = travelX * rider * EdgeCarry;
                    vz = travelZ * rider * EdgeCarry;
                    cap = EdgeMaxSpeed;
                    break;
                default:
                {
                    // Bounced off: the travel reflected off the contact (its part into what was hit
                    // turned back), then turned aside, away from the contact (push's part across the travel)
                    float into = travelX * pushX + travelZ * pushZ;
                    float back = into < 0f ? -2f * into : 0f;
                    float along = pushX * travelX + pushZ * travelZ;
                    float asideX = pushX - along * travelX, asideZ = pushZ - along * travelZ;
                    Normalise(ref asideX, ref asideZ);
                    float dx = travelX + back * pushX + ObstacleAside * asideX;
                    float dz = travelZ + back * pushZ + ObstacleAside * asideZ;
                    Normalise(ref dx, ref dz);
                    bounce = rider * ObstacleCarry;
                    vx = dx * bounce;
                    vz = dz * bounce;
                    cap = ObstacleMaxSpeed;
                    break;
                }
            }

            if (vz < 0f) vz = 0f;   // never uphill: a hit from below throws the body aside, not back up
            float speed = (float)Math.Sqrt(vx * vx + vz * vz);
            if (bounce > 0f && speed < ObstacleSideShare * bounce)
            {
                // Thrown back up the slope (a head-on hit on the fall line): that bounce is gone, so the
                // body is thrown aside at the bounce's speed, to the push's side (the right when
                // straight on), never on into what it hit
                float side = pushX > 1e-4f ? 1f : pushX < -1e-4f ? -1f : (vx < -1e-4f ? -1f : 1f);
                vx = side * bounce;
                vz = 0f;
                speed = bounce;
            }
            if (cause == WipeoutCause.Knockdown && speed < KnockMinSpeed)
            {
                // Hit head-on (or by something slow): thrown aside, to the push's side (the right when straight on)
                float side = vx > 1e-4f ? 1f : vx < -1e-4f ? -1f : (pushX < -1e-4f ? -1f : 1f);
                vx = side * (float)Math.Sqrt(Math.Max(0f, KnockMinSpeed * KnockMinSpeed - vz * vz));
                speed = KnockMinSpeed;
            }
            cap = Math.Min(cap, MaxSlideSpeed);
            if (speed > cap)
            {
                vx *= cap / speed;
                vz *= cap / speed;
            }
        }

        /// <summary>
        /// The tumble for a wipeout. side: -1/+1 to roll onto that side (the rig's left/right), 0 to go
        /// head over heels; pitchSign: +1 forward, -1 backward (pitch tumbles only). kmh sets the length and
        /// how many turns.
        /// </summary>
        public static TumblePlan PlanTumble(float kmh, int side, int pitchSign)
        {
            var plan = new TumblePlan { Seconds = TumbleSeconds(kmh) };
            bool fast = Finite(kmh) >= SecondRollKmh;
            if (side != 0)
            {
                plan.Side = side > 0 ? 1 : -1;
                float turn = Finite(kmh) >= SideRollKmh ? SideLie + 360f : SideLie;
                plan.Turn = plan.Side * turn;
            }
            else if (pitchSign < 0)
            {
                // Over backwards and on round onto the front: -280 is the face-down 80 the other way
                plan.Turn = (PronePitch - 360f) - (fast ? 360f : 0f);
            }
            else
            {
                plan.Turn = PronePitch + 360f + (fast ? 360f : 0f);
            }
            return plan;
        }

        /// <summary>
        /// The tumble for a landing crash: the larger error picks it. tiltErrorDeg (+ pitched forward) off
        /// upright tumbles head over heels that way; yawErrorDeg (+ nose turned clockwise from above) slams
        /// the rider onto that side (+ the right).
        /// </summary>
        public static TumblePlan PlanLanding(float kmh, float yawErrorDeg, float tiltErrorDeg)
        {
            float yaw = Finite(yawErrorDeg), tilt = Finite(tiltErrorDeg);
            if (Math.Abs(tilt) >= Math.Abs(yaw)) return PlanTumble(kmh, 0, tilt < 0f ? -1 : 1);
            return PlanTumble(kmh, yaw < 0f ? -1 : 1, 1);
        }

        /// <summary>
        /// The tumble for a knockdown, from the push seen from the rider (pushRight across the rider to
        /// their right, pushAhead along their facing): mostly across rolls the body that way; from behind
        /// goes head over heels forward; from in front goes over backwards.
        /// </summary>
        public static TumblePlan PlanKnockdown(float kmh, float pushRight, float pushAhead)
        {
            float r = Finite(pushRight), a = Finite(pushAhead);
            if (Math.Abs(r) > Math.Abs(a)) return PlanTumble(kmh, r < 0f ? -1 : 1, 1);
            return PlanTumble(kmh, 0, a < 0f ? -1 : 1);
        }

        /// <summary>The share of the tumble's turn made by progress u: quick at first, slowing as the slide does.</summary>
        public static float TurnShare(float u)
        {
            u = Clamp01(u);
            return 1f - (1f - u) * (1f - u);
        }

        /// <summary>Whether somebody on a board at kmh goes down on something slippery: at any speed over a crawl.</summary>
        public static bool Slips(float kmh) => kmh > SlipMinKmh;     // NaN reads as standing

        /// <summary>
        /// The tumble for a slip at kmh: down on the seat and round flat two or three times to the side given
        /// (0 or more clockwise from above, less the other way).
        /// </summary>
        public static TumblePlan PlanSlip(float kmh, int side)
        {
            int turns = SlipTurns + (Finite(kmh) >= SecondRollKmh ? 1 : 0);
            return new TumblePlan
            {
                Seconds = SlipSeconds,
                Settle = SlipSettleSeconds,
                GetUp = SlipGetUpSeconds,
                Spin = (side < 0 ? -360f : 360f) * turns
            };
        }

        /// <summary>The same wipeout in share of the time: the tumble, the beat lying still and the get-up alike.</summary>
        public static TumblePlan Hasten(TumblePlan plan, float share)
        {
            if (!(share > 0f) || share >= 1f) return plan;
            float settle = plan.SettleFor * share, getUp = plan.GetUpFor * share;
            plan.Seconds = (plan.Seconds > 0f ? plan.Seconds : TumbleMinSeconds) * share;
            plan.Settle = settle;
            plan.GetUp = getUp;
            return plan;
        }

        /// <summary>The share of a slip's spin made by progress u: quick at first, still going round for most of the slide.</summary>
        public static float SpinShare(float u) => 1f - (float)Math.Pow(1.0 - Clamp01(u), 1.4);

        /// <summary>How far the body has sat down at progress u of a slip: 0 on the feet, 1 on the seat.</summary>
        public static float Sat(float u) => Ease(Stage(u, 0f, SlipSit));

        /// <summary>Metres the body is off the snow at progress u of a slip: once, as the feet fly out ahead.</summary>
        public static float SlipBounce(float u)
        {
            float s = Stage(u, 0f, SlipSit * 1.4f);
            return SlipHop * (float)Math.Sin(Math.PI * s);
        }

        /// <summary>The tumble for a dunk: no turn, straight down into the water and a bob.</summary>
        public static TumblePlan PlanDunk() => new TumblePlan { Seconds = DunkSeconds, Sink = DunkDepth };

        /// <summary>Metres the body is down in the water at tumble progress u of a dunk depth deep: in at once, then bobbing, ever less.</summary>
        public static float Sink(float u, float depth)
        {
            u = Clamp01(u);
            if (u < DunkDrop)
            {
                float t = u / DunkDrop;
                return (depth + DunkBob) * t * t * (3f - 2f * t);
            }
            float s = (u - DunkDrop) / (1f - DunkDrop);
            return depth + DunkBob * (float)Math.Cos(2.0 * Math.PI * DunkBobs * s) * (1f - 0.6f * s);
        }

        /// <summary>Degrees the body turns side to side shaking the water off at get-up progress u after a dunk: a few quick ones, up on the knees.</summary>
        public static float ShakeOff(float u)
        {
            float s = Stage(u, 0.2f, 0.8f);
            return 15f * (float)(Math.Sin(Math.PI * s) * Math.Sin(2.0 * Math.PI * 4.0 * s));
        }

        /// <summary>Metres the body is off the snow at tumble progress u: a bounce per roll, fading out.</summary>
        public static float Bounce(float u, int bounces)
        {
            u = Clamp01(u);
            return BounceHeight * (float)Math.Abs(Math.Sin(Math.PI * Math.Max(1, bounces) * u)) * (1f - u);
        }

        /// <summary>Get-up stage weights at get-up progress u (each 0 to 1, rising through its stage).</summary>
        public static float Knees(float u) => Ease(Stage(u, 0f, KneesEnd));
        public static float Push(float u) => Ease(Stage(u, KneesEnd, PushEnd));
        public static float Stand(float u) => Ease(Stage(u, PushEnd, StandEnd));

        /// <summary>The strap-in hop: 0 until StandEnd, up and back to 0 at the end.</summary>
        public static float Strap(float u)
        {
            float s = Stage(u, StandEnd, 1f);
            return (float)Math.Sin(Math.PI * s);
        }

        /// <summary>True while the body is hidden in the invincibility flash, seconds after the controls came back.</summary>
        public static bool FlashHidden(float sinceControlsBack)
        {
            if (!(sinceControlsBack >= 0f) || sinceControlsBack >= InvincibleSeconds) return false;
            float phase = sinceControlsBack % FlashPeriod;
            return phase >= FlashPeriod * (1f - FlashHiddenShare);
        }

        // Share of the way from a to b (0..1)
        private static float Stage(float u, float a, float b) => Clamp01((Finite(u) - a) / (b - a));

        // Ease in and out (cubic)
        private static float Ease(float t) => t < 0.5f ? 4f * t * t * t : 1f - (float)Math.Pow(-2f * t + 2f, 3) / 2f;

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;   // NaN reads as 0
        private static float Finite(float v) => float.IsNaN(v) || float.IsInfinity(v) ? 0f : v;

        private static void Normalise(ref float x, ref float z)
        {
            x = Finite(x);
            z = Finite(z);
            float l = (float)Math.Sqrt(x * x + z * z);
            if (l < 1e-4f)
            {
                x = 0f;
                z = 0f;
                return;
            }
            x /= l;
            z /= l;
        }
    }

    /// <summary>
    /// One wipeout's clock (engine-free; CrashHandler steps it every frame): Tumble, Settle, GetUp,
    /// then None with the invincibility running. Off the snow the tumble waits at
    /// WipeoutRules.AirHoldShare of its length for the touchdown (at most AirHoldMaxSeconds).
    /// A step of 0 seconds (paused) changes nothing.
    /// </summary>
    public sealed class WipeoutTimeline
    {
        public WipeoutPhase Phase { get; private set; }

        /// <summary>The current wipeout's tumble (kept after it ends, until the next Begin or Clear).</summary>
        public TumblePlan Tumble { get; private set; }

        /// <summary>Seconds into the current phase (the tumble's clock holds while it waits in the air).</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Seconds since the controls came back, while invincible; -1 otherwise.</summary>
        public float SinceControlsBack { get; private set; } = -1f;

        private float _airHeld;

        public bool Down => Phase == WipeoutPhase.Tumble || Phase == WipeoutPhase.Settle;
        public bool GettingUp => Phase == WipeoutPhase.GetUp;
        public bool Invincible => SinceControlsBack >= 0f;

        /// <summary>0 to 1 through the current phase; 0 when riding.</summary>
        public float Progress
        {
            get
            {
                switch (Phase)
                {
                    case WipeoutPhase.Tumble: return Clamp01(PhaseTime / Tumble.Seconds);
                    case WipeoutPhase.Settle: return Clamp01(PhaseTime / Tumble.SettleFor);
                    case WipeoutPhase.GetUp: return Clamp01(PhaseTime / Tumble.GetUpFor);
                    default: return 0f;
                }
            }
        }

        /// <summary>Start a wipeout with this tumble (ends any invincibility).</summary>
        public void Begin(TumblePlan tumble)
        {
            if (!(tumble.Seconds > 0f)) tumble.Seconds = WipeoutRules.TumbleMinSeconds;
            Tumble = tumble;
            Phase = WipeoutPhase.Tumble;
            PhaseTime = 0f;
            _airHeld = 0f;
            SinceControlsBack = -1f;
        }

        /// <summary>Back to riding at once, no invincibility (a teleport, a run start).</summary>
        public void Clear()
        {
            Phase = WipeoutPhase.None;
            PhaseTime = 0f;
            _airHeld = 0f;
            SinceControlsBack = -1f;
        }

        /// <summary>
        /// Nothing knocks a rider down for WipeoutRules.InvincibleSeconds from now, as after a wipeout: they ride on
        /// after standing still. Does nothing to one who is down.
        /// </summary>
        public void Shield()
        {
            if (Phase == WipeoutPhase.None) SinceControlsBack = 0f;
        }

        /// <summary>Advance by dt seconds; grounded: the body is on the snow. Returns what happened.</summary>
        public WipeoutStep Step(float dt, bool grounded)
        {
            var happened = WipeoutStep.None;
            if (!(dt > 0f)) return happened;

            if (Invincible)
            {
                SinceControlsBack += dt;
                if (SinceControlsBack >= WipeoutRules.InvincibleSeconds)
                {
                    SinceControlsBack = -1f;
                    happened |= WipeoutStep.InvincibleOver;
                }
            }

            float left = dt;
            while (left > 0f && Phase != WipeoutPhase.None)
            {
                switch (Phase)
                {
                    case WipeoutPhase.Tumble:
                    {
                        float hold = Tumble.Seconds * WipeoutRules.AirHoldShare;
                        if (!grounded && _airHeld < WipeoutRules.AirHoldMaxSeconds && PhaseTime + left > hold)
                        {
                            // Off the snow: run up to the hold point, then wait there for the touchdown
                            float run = Math.Max(0f, hold - PhaseTime);
                            PhaseTime = Math.Max(PhaseTime, hold);
                            _airHeld += left - run;
                            left = 0f;
                            break;
                        }
                        float need = Tumble.Seconds - PhaseTime;
                        if (left < need)
                        {
                            PhaseTime += left;
                            left = 0f;
                            break;
                        }
                        left -= need;
                        Phase = WipeoutPhase.Settle;
                        PhaseTime = 0f;
                        happened |= WipeoutStep.SlideStopped;
                        break;
                    }
                    case WipeoutPhase.Settle:
                    {
                        float need = Tumble.SettleFor - PhaseTime;
                        if (left < need)
                        {
                            PhaseTime += left;
                            left = 0f;
                            break;
                        }
                        left -= need;
                        Phase = WipeoutPhase.GetUp;
                        PhaseTime = 0f;
                        happened |= WipeoutStep.GetUpStarted;
                        break;
                    }
                    case WipeoutPhase.GetUp:
                    {
                        float need = Tumble.GetUpFor - PhaseTime;
                        if (left < need)
                        {
                            PhaseTime += left;
                            left = 0f;
                            break;
                        }
                        left -= need;
                        Phase = WipeoutPhase.None;
                        PhaseTime = 0f;
                        SinceControlsBack = left;   // the rest of the step already counts
                        happened |= WipeoutStep.ControlsBack;
                        left = 0f;
                        break;
                    }
                }
            }
            return happened;
        }

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;
    }
}
