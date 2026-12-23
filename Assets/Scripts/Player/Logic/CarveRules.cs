using System;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    /// <summary>Why a deep carve let go (SnowboardPhysics.LastCarveEnd, OnDeepCarveEnd).</summary>
    public enum CarveEnd
    {
        /// <summary>No deep carve has ended yet.</summary>
        None = 0,
        /// <summary>The stick pushed hard the other way for long enough: the effort it takes to come out.</summary>
        CounterSteer = 1,
        /// <summary>The board turned as far as it goes across the slope.</summary>
        Pinned = 2,
        /// <summary>The rider braked out of it.</summary>
        Brake = 3,
        /// <summary>Too slow to hold an edge.</summary>
        Slow = 4,
        /// <summary>Bare ice: the edge will not bite.</summary>
        Ice = 5,
        /// <summary>The board left the snow.</summary>
        Air = 6,
        /// <summary>Ended from outside: a crash, a grind, a relocation or a reset.</summary>
        Cancelled = 7,
        /// <summary>The bumper (or the thumb at the rim) was let go: the ordinary way out.</summary>
        Released = 8
    }

    /// <summary>One frame's controls and board for CarveRules.Step.</summary>
    public struct CarveInput
    {
        /// <summary>The stick or keys across, -1 (left) to 1 (right): PlayerInput.SteerInput.</summary>
        public float Steer;
        /// <summary>+1 a right deep-carve press this frame, -1 a left one, 0 none (or both at once): PlayerInput.BumperPressed.</summary>
        public int Press;
        /// <summary>The edge still asked for: +1 right, -1 left, 0 none (PlayerInput.CarveHeld). A latched carve lasts while its own side is held.</summary>
        public int Hold;
        /// <summary>The brake held: PlayerInput.IsBraking.</summary>
        public bool Braking;
        /// <summary>The board's speed, km/h.</summary>
        public float SpeedKmh;
        /// <summary>SnowboardPhysics.Grip: 1 on snow, IceGrip.BareIceGrip on bare ice.</summary>
        public float Grip;
        /// <summary>The heading in degrees from straight downhill (+ = right), after the heading limit.</summary>
        public float Heading;
        /// <summary>The heading limit, degrees either side (SnowboardPhysics._maxHeadingAngle, 80).</summary>
        public float MaxHeading;
        /// <summary>The plain turn rate at full steer, degrees per second (SnowboardPhysics._turnSpeed, 100).</summary>
        public float TurnSpeed;
        /// <summary>Degrees a second less that the stick tightens a deep carve by than DeepTrim (RideProfile); 0 on the board.</summary>
        public float TrimLess;
        /// <summary>Seconds this frame.</summary>
        public float Dt;
    }

    /// <summary>What one frame of CarveRules.Step asks of the board.</summary>
    public struct CarveStep
    {
        /// <summary>Degrees to turn the board this frame (+ = right).</summary>
        public float Yaw;
        /// <summary>The lean the board eases toward, degrees (+ = carving right).</summary>
        public float TargetLean;
        /// <summary>Per second: the board's speed falls as e^(-Scrub t) (a deep carve's edge in the snow).</summary>
        public float Scrub;
        /// <summary>Per second: how fast the lean eases toward TargetLean (CarveRules.LeanRate, quicker coming out of a deep carve).</summary>
        public float LeanRate;
    }

    /// <summary>The carve's memory from frame to frame. A new (default) state is riding flat with no carve.</summary>
    public struct CarveState
    {
        /// <summary>The deep carve latched: +1 right, -1 left, 0 none (running out over the linger counts as none).</summary>
        public int Side;
        /// <summary>0..1: how far the deep carve has the board, before the ice's share (rises over DepthIn, falls over Linger).</summary>
        public float Depth;
        /// <summary>The side the deep arc runs out on while Linger is above 0.</summary>
        public int LingerSide;
        /// <summary>Seconds of run-out left after the bumper, a counter-steer or the heading limit let go.</summary>
        public float Linger;
        /// <summary>Seconds since the carve latched, or switched edge.</summary>
        public float Held;
        /// <summary>Seconds left of the board coming up off the edge quickly (SettleLeanRate).</summary>
        public float Settle;
        /// <summary>Seconds the stick has been held against the latched carve.</summary>
        public float Counter;
        /// <summary>Seconds the latched carve has been held on the heading limit.</summary>
        public float Pinned;
        /// <summary>The ordinary pull: seconds of hard steer held one way, and which way.</summary>
        public float HardTime;
        /// <summary>Which way the hard steer is held: +1 right, -1 left, 0 none.</summary>
        public int HardSide;
        /// <summary>Degrees of pull still to give, signed (+ = right). The pull turns the board by up to this much in all.</summary>
        public float Pull;
        /// <summary>Why the last deep carve let go.</summary>
        public CarveEnd LastEnd;
    }

    /// <summary>
    /// Carving on the snow, as plain arithmetic. Two things on top of the plain steer
    /// (steer times the turn rate, the lean steer times 44 degrees):
    /// <para>The deep carve. A bumper (Q or E on the keys, a stick held at the rim on touch) pressed
    /// and held sets the board deep on that edge for as long as it is held: it holds an arc of about
    /// DeepRadius metres on its own with the stick let go, the stick pushed into the turn tightens it
    /// a little, and the board leans further over (up to DeepLeanMax). It costs a little speed (Scrub)
    /// and gives no carve boost. Letting go of the bumper ends it: the arc runs out over Linger and
    /// the board comes up off its edge quickly (SettleLeanRate); a tap is a flick of at least MinHold,
    /// the same at any frame rate. The stick held against the turn for ExitHold ends it the same way
    /// with the bumper still down; the other bumper puts the board on its other edge at once; braking,
    /// a real air, a slow board, the ice, a box or a wipeout let go at once. Held on the heading
    /// limit for PinnedRelease, the carve lets go by itself. Only a fresh press latches: a bumper
    /// still held as the board lands, or after the carve has ended, does nothing.</para>
    /// <para>The pull. Steering hard (PullHard or more) one way for a while stores up to PullSpan
    /// degrees of turn; once the stick eases off, the board keeps turning that way at up to
    /// PullRate degrees a second, fading as the store is used. Steering the other way clears it.</para>
    /// Everything new is scaled by 1 - IceGrip.Slip(grip), and a deep carve cannot start (or
    /// stay) at IceCutoff or more, so on bare ice the board steers exactly as it always has.
    /// </summary>
    public static class CarveRules
    {
        // The deep carve
        /// <summary>Metres: the deep carve's arc, as a turn rate from the speed (within DeepMinRate..DeepMaxRate).</summary>
        public const float DeepRadius = 12f;
        /// <summary>Degrees per second the deep arc turns at least (slow boards) and at most (fast ones).</summary>
        public const float DeepMinRate = 70f;
        /// <summary>Degrees per second the deep arc turns at most (above about 100 km/h the arc widens past DeepRadius).</summary>
        public const float DeepMaxRate = 130f;
        /// <summary>Degrees per second the stick pushed fully into the turn adds.</summary>
        public const float DeepTrim = 30f;
        /// <summary>The deep carve's lean, degrees: DeepLeanMin at DeepLeanFromKmh, DeepLeanMax at DeepLeanToKmh and above.</summary>
        public const float DeepLeanMin = 44f;
        public const float DeepLeanMax = 56f;
        public const float DeepLeanFromKmh = 30f;
        public const float DeepLeanToKmh = 100f;
        /// <summary>Seconds for the board to go from flat to fully set on its edge.</summary>
        public const float DepthIn = 0.15f;
        /// <summary>Per second: the deep carve's speed cost (e^(-Scrub t)), a twelfth of a brake's at the same speed.</summary>
        public const float Scrub = 0.04f;
        /// <summary>km/h: a deep carve starts at or above StartKmh and lets go below EndKmh.</summary>
        public const float StartKmh = 20f;
        public const float EndKmh = 16f;
        /// <summary>The stick at least this far against the carve counts as a counter-steer.</summary>
        public const float ExitPush = 0.5f;
        /// <summary>Seconds a counter-steer must be held to leave the carve with the bumper still down.</summary>
        public const float ExitHold = 0.15f;
        /// <summary>Seconds a carve lasts at least, so a quick tap of a bumper is the same flick at any frame rate.</summary>
        public const float MinHold = 0.12f;
        /// <summary>Seconds the arc runs out over once the bumper, a counter-steer or the heading limit lets go.</summary>
        public const float Linger = 0.12f;
        /// <summary>Per second: how fast the board's lean eases (a time constant of 0.2 s), in plain steering and in a deep carve.</summary>
        public const float LeanRate = 5f;
        /// <summary>Per second: how fast it eases for SettleTime seconds after a deep carve lets go or is braked out of, so the board does not lie on its edge once the turn is over.</summary>
        public const float SettleLeanRate = 10f;
        public const float SettleTime = 0.25f;
        /// <summary>Degrees inside the heading limit that count as held on it.</summary>
        public const float PinSlack = 2f;
        /// <summary>Seconds held on the heading limit before the carve lets go by itself.</summary>
        public const float PinnedRelease = 0.6f;
        /// <summary>Seconds off the snow that a latched carve survives (a mogul hop); longer lets go.</summary>
        public const float AirKeep = 0.2f;
        /// <summary>IceGrip.Slip at or past which the edge will not hold a deep carve.</summary>
        public const float IceCutoff = 0.5f;

        // The pull in ordinary carving
        /// <summary>|steer| at or past this is a hard carve (the 30-degree carve zone starts at 0.68).</summary>
        public const float PullHard = 0.7f;
        /// <summary>Seconds of hard steer before any pull is stored, and by when all of it is.</summary>
        public const float PullStart = 0.4f;
        public const float PullFull = 1.0f;
        /// <summary>Degrees of turn a full store gives in all.</summary>
        public const float PullSpan = 20f;
        /// <summary>Degrees per second the pull turns at with a full store and the stick let go.</summary>
        public const float PullRate = 25f;
        /// <summary>Degrees of extra lean at a full store with the stick let go.</summary>
        public const float PullLean = 10f;
        /// <summary>The stick at least this far the other way clears the store at PullClear degrees per second.</summary>
        public const float PullCounter = 0.3f;
        public const float PullClear = 80f;
        /// <summary>Seconds: a store left unused (the stick a little the other way) fades with this time constant.</summary>
        public const float PullLeak = 0.5f;

        /// <summary>
        /// One grounded frame (not on a locked box, not in a wipeout). Updates the state and returns
        /// the turn, the lean to ease toward and the speed cost. With no deep carve and no pull (and
        /// always on bare ice) Yaw is exactly Steer * IceGrip.Turn(TurnSpeed, Grip) * Dt and
        /// TargetLean exactly Steer * Constants.Carving.CarveMaxAngle, as the board always steered.
        /// </summary>
        public static CarveStep Step(ref CarveState s, in CarveInput f)
        {
            float dt = f.Dt > 0f ? f.Dt : 0f;
            float slip = IceGrip.Slip(f.Grip);
            float edge = 1f - slip;
            float steer = f.Steer;

            // The plain steer, exactly as SnowboardPhysics.HandleCarving always did it
            float plainYaw = steer * IceGrip.Turn(f.TurnSpeed, f.Grip) * dt;
            float plainLean = steer * Constants.Carving.CarveMaxAngle;

            UpdateLatch(ref s, f, slip, dt);

            // The deep arc: latched, or running out on the side it was on
            int side = s.Side != 0 ? s.Side : (s.Linger > 0f ? s.LingerSide : 0);
            float w = side != 0 ? s.Depth * edge : 0f;

            var step = new CarveStep { Yaw = plainYaw, TargetLean = plainLean, Scrub = 0f, LeanRate = s.Settle > 0f ? SettleLeanRate : LeanRate };
            s.Settle = Math.Max(0f, s.Settle - dt);
            if (w > 0f)
            {
                float into = steer * side;
                float rate = DeepRate(f.SpeedKmh) + (s.Side != 0 && into > 0f ? Math.Min(into, 1f) * (DeepTrim - f.TrimLess) : 0f);
                float deepYaw = side * rate * dt;
                step.Yaw = plainYaw + (deepYaw - plainYaw) * w;
                step.TargetLean = plainLean + (side * DeepLean(f.SpeedKmh) - plainLean) * w;
                step.Scrub = Scrub * w;
            }

            // The pull: idle while a deep carve has the board
            if (side != 0)
            {
                s.Pull = 0f;
                s.HardTime = 0f;
                s.HardSide = 0;
            }
            else
            {
                float pullYaw = StepPull(ref s, steer, f.SpeedKmh, edge, dt, out float pullLean);
                if (pullYaw != 0f) step.Yaw += pullYaw;
                if (pullLean != 0f) step.TargetLean += pullLean;
            }
            return step;
        }

        /// <summary>Degrees per second the deep arc turns at this speed: v / DeepRadius, within DeepMinRate..DeepMaxRate.</summary>
        public static float DeepRate(float speedKmh)
        {
            float rate = speedKmh / 3.6f / DeepRadius * 57.29578f;
            if (!(rate > DeepMinRate)) return DeepMinRate;
            return rate > DeepMaxRate ? DeepMaxRate : rate;
        }

        /// <summary>The deep carve's lean at this speed, degrees (unsigned).</summary>
        public static float DeepLean(float speedKmh)
        {
            float t = (speedKmh - DeepLeanFromKmh) / (DeepLeanToKmh - DeepLeanFromKmh);
            if (!(t > 0f)) t = 0f;
            else if (t > 1f) t = 1f;
            return DeepLeanMin + (DeepLeanMax - DeepLeanMin) * t;
        }

        /// <summary>
        /// True while the board's edge is held by a deep carve (latched, running out, or its lean still
        /// above Constants.Carving.CarveMaxAngle): no edge catch and no carve boost then.
        /// </summary>
        public static bool HoldsEdge(in CarveState s, float leanDeg)
        {
            return s.Side != 0 || s.Linger > 0f || s.Depth > 0f || Math.Abs(leanDeg) > Constants.Carving.CarveMaxAngle;
        }

        /// <summary>The deep carve's share of the board now (0..1), after the ice's: what the tracks, spray and sound read.</summary>
        public static float Share(in CarveState s, float grip)
        {
            int side = s.Side != 0 ? s.Side : (s.Linger > 0f ? s.LingerSide : 0);
            return side != 0 ? s.Depth * (1f - IceGrip.Slip(grip)) : 0f;
        }

        /// <summary>The deep carve lets go at once (a launch, a box, a brake): no run-out. The pull is kept unless clearPull.</summary>
        public static void Release(ref CarveState s, CarveEnd why, bool clearPull)
        {
            if (s.Side != 0 || s.Linger > 0f)
            {
                s.LastEnd = why;
                s.Settle = why == CarveEnd.Brake ? SettleTime : 0f;
            }
            s.Side = 0;
            s.Depth = 0f;
            s.Linger = 0f;
            s.LingerSide = 0;
            s.Counter = 0f;
            s.Pinned = 0f;
            s.Held = 0f;
            if (clearPull)
            {
                s.Pull = 0f;
                s.HardTime = 0f;
                s.HardSide = 0;
            }
        }

        /// <summary>
        /// A frame off the snow (HandleCarving's early return): the carve is frozen, and lets go once the
        /// air has lasted AirKeep (airTime: SnowboardPhysics.AirTime).
        /// </summary>
        public static void InTheAir(ref CarveState s, float airTime)
        {
            if (airTime >= AirKeep) Release(ref s, CarveEnd.Air, true);
        }

        private static void UpdateLatch(ref CarveState s, in CarveInput f, float slip, float dt)
        {
            // Let go at once: braking, too slow, the ice
            if (s.Side != 0 || s.Linger > 0f)
            {
                if (f.Braking) { Release(ref s, CarveEnd.Brake, false); }
                else if (f.SpeedKmh < EndKmh) { Release(ref s, CarveEnd.Slow, false); }
                else if (slip >= IceCutoff) { Release(ref s, CarveEnd.Ice, false); }
            }

            // A fresh press: latch that edge, or switch to it from the other
            if (f.Press != 0 && !f.Braking && f.SpeedKmh >= StartKmh && slip < IceCutoff)
            {
                int side = f.Press > 0 ? 1 : -1;
                if (s.Side != side)
                {
                    s.Side = side;
                    s.Linger = 0f;
                    s.LingerSide = 0;
                    s.Counter = 0f;
                    s.Pinned = 0f;
                    s.Held = 0f;
                    s.Settle = 0f;
                    s.LastEnd = CarveEnd.None;
                }
            }

            if (s.Side != 0)
            {
                s.Depth = Math.Min(1f, s.Depth + dt / DepthIn);

                // The bumper let go ends it, with a short run-out: a tap still carves for MinHold
                s.Held += dt;
                bool released = f.Hold != s.Side && s.Held >= MinHold;

                // The stick held against the carve for ExitHold does too
                if (f.Steer * s.Side <= -ExitPush) s.Counter += dt;
                else s.Counter = 0f;

                // Held on the heading limit for PinnedRelease lets it go too
                if (f.Heading * s.Side >= f.MaxHeading - PinSlack) s.Pinned += dt;
                else s.Pinned = 0f;

                CarveEnd end = released ? CarveEnd.Released
                    : s.Counter >= ExitHold ? CarveEnd.CounterSteer
                    : s.Pinned >= PinnedRelease ? CarveEnd.Pinned : CarveEnd.None;
                if (end != CarveEnd.None)
                {
                    // The run-out begins in this very frame
                    s.LingerSide = s.Side;
                    s.Side = 0;
                    s.Linger = Linger;
                    RunOut(ref s, dt);
                    s.Settle = SettleTime;
                    s.Held = 0f;
                    s.Counter = 0f;
                    s.Pinned = 0f;
                    s.LastEnd = end;
                }
            }
            else if (s.Linger > 0f)
            {
                RunOut(ref s, dt);
            }
            else
            {
                s.Depth = 0f;
            }
        }

        // The run-out: the deep arc's share falls to nothing over Linger
        private static void RunOut(ref CarveState s, float dt)
        {
            s.Depth = Math.Max(0f, s.Depth - dt / Linger);
            s.Linger -= dt;
            if (s.Linger > 0f && s.Depth > 0f) return;
            s.Linger = 0f;
            s.LingerSide = 0;
            s.Depth = 0f;
        }

        private static float StepPull(ref CarveState s, float steer, float speedKmh, float edge, float dt, out float lean)
        {
            lean = 0f;
            if (speedKmh < StartKmh || !(edge > 0f))
            {
                s.Pull = 0f;
                s.HardTime = 0f;
                s.HardSide = 0;
                return 0f;
            }

            float abs = Math.Abs(steer);
            int pullSide = s.Pull > 0f ? 1 : (s.Pull < 0f ? -1 : 0);
            if (abs >= PullHard)
            {
                int hardSide = steer > 0f ? 1 : -1;
                if (hardSide == s.HardSide) s.HardTime += dt;
                else { s.HardSide = hardSide; s.HardTime = dt; }

                if (pullSide != 0 && pullSide != hardSide)
                {
                    s.Pull = MoveToZero(s.Pull, PullClear * dt);   // the other way: clear the old store first
                }
                else
                {
                    float charge = (s.HardTime - PullStart) / (PullFull - PullStart);
                    if (charge > 1f) charge = 1f;
                    if (charge > 0f) s.Pull = hardSide * Math.Max(Math.Abs(s.Pull), charge * PullSpan);
                }
                return 0f;
            }

            s.HardTime = 0f;
            s.HardSide = 0;
            if (pullSide == 0) return 0f;

            float along = steer * pullSide;
            if (along <= -PullCounter)
            {
                s.Pull = MoveToZero(s.Pull, PullClear * dt);
                return 0f;
            }
            if (along < 0f)
            {
                s.Pull *= MathF.Exp(-dt / PullLeak);
                return 0f;
            }

            // Easing off (or let go): the store turns the board on, used up as it turns
            float share = 1f - along / PullHard;
            float store = Math.Abs(s.Pull);
            float used = store * (1f - MathF.Exp(-(PullRate / PullSpan) * share * dt));
            s.Pull -= pullSide * used;
            lean = pullSide * PullLean * (store / PullSpan) * share * edge;
            return pullSide * used * edge;
        }

        private static float MoveToZero(float value, float by)
        {
            if (value > 0f) return value > by ? value - by : 0f;
            return value < -by ? value + by : 0f;
        }
    }
}
