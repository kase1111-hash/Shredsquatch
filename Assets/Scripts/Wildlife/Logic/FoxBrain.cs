using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>What happened to a fox during one step of its brain (several may happen at once).</summary>
    [Flags]
    public enum FoxSignal
    {
        None = 0,
        Alerted = 1,    // it saw the rider (once per fox)
        Hidden = 2,     // it has lain down and blended in
        Bolted = 4,     // it broke cover, or ran before it could hide
        Trotted = 8     // it set off trotting a new way (WanderHeading)
    }

    /// <summary>What a fox can tell of the world this step.</summary>
    public struct FoxSenses
    {
        /// <summary>Metres across the snow to the rider (MaxValue: no rider to see).</summary>
        public float RiderDistance;

        /// <summary>The rider's speed, metres a second.</summary>
        public float RiderSpeed;

        /// <summary>Metres across the snow to the Sasquatch (MaxValue while it is not out).</summary>
        public float SasquatchDistance;

        /// <summary>Nothing near: the run is over, or there is nobody about.</summary>
        public static FoxSenses Nothing => new FoxSenses
        {
            RiderDistance = float.MaxValue,
            RiderSpeed = 0f,
            SasquatchDistance = float.MaxValue
        };
    }

    /// <summary>
    /// One snow fox's mind, as plain numbers: it stands or trots sniffing the snow until the rider
    /// comes within AlertRange, stops and stares (Alert), lies down and curls up while its coat
    /// takes on the snow (Hiding), and lies blended in and still (Hidden) while the rider goes by.
    /// The rider within BoltRange, a throw or a script makes it break cover and run (Bolting),
    /// its coat back to its own colour in a fifth of a second; so does the Sasquatch stomping
    /// close, but that does not count as the rider finding it. It never hides twice. The body's
    /// owner moves and poses the fox from what this says; Gone is set by the owner when it leaves.
    /// </summary>
    public sealed class FoxBrain
    {
        private uint _random = 1u;
        private bool _wanders;
        private float _legSeconds;
        private float _alertSeconds;
        private float _hideSeconds;
        private float _sniffPhase;

        /// <summary>What it is doing (Gone until Start).</summary>
        public FoxState State { get; private set; } = FoxState.Gone;

        /// <summary>Seconds since it started doing it.</summary>
        public float StateTime { get; private set; }

        /// <summary>How far its coat has taken on the snow: 0 its own white, 1 the slope's.</summary>
        public float Camouflage { get; private set; }

        /// <summary>How far it has lain down and curled up: 0 on its feet, 1 curled.</summary>
        public float Lie { get; private set; }

        /// <summary>How far its body is sunk into the snow, metres.</summary>
        public float Sink => FoxRules.SinkDepth * Lie;

        /// <summary>
        /// It broke cover blended into the snow and the rider found it (came within its bolt
        /// range, or a throw or a script made it run), rather than running before it hid or being
        /// flushed by the Sasquatch alone.
        /// </summary>
        public bool WasHidden { get; private set; }

        /// <summary>Its top speed once it runs, metres a second.</summary>
        public float RunSpeed { get; private set; }

        /// <summary>How long it stares at the rider before lying down, seconds.</summary>
        public float AlertSeconds => _alertSeconds;

        /// <summary>How long lying down and curling up takes it, seconds.</summary>
        public float HideSeconds => _hideSeconds;

        /// <summary>Which way it trots this leg, radians about +Y from +Z (across the slope).</summary>
        public float WanderHeading { get; private set; }

        /// <summary>The speed it wants now, metres a second.</summary>
        public float TargetSpeed
        {
            get
            {
                switch (State)
                {
                    case FoxState.Trotting: return FoxRules.TrotSpeed;
                    case FoxState.Bolting: return RunSpeed;
                    default: return 0f;
                }
            }
        }

        /// <summary>0..1: on guard, head up and ears pricked (staring at the rider, then lowering itself).</summary>
        public float Alertness
        {
            get
            {
                switch (State)
                {
                    case FoxState.Alert: return 1f;
                    case FoxState.Hiding: return 1f - Lie;
                    default: return 0f;
                }
            }
        }

        /// <summary>0..1: nose down at the snow, sniffing.</summary>
        public float Sniff
        {
            get
            {
                switch (State)
                {
                    case FoxState.Standing: return 0.4f + 0.4f * MathF.Sin(StateTime * 1.9f + _sniffPhase);
                    case FoxState.Trotting: return 0.45f;
                    default: return 0f;
                }
            }
        }

        /// <summary>
        /// A fox comes out onto the slope. seed picks its own small choices (how long it stares,
        /// how quickly it hides, how fast it runs). A fox that wanders stands and trots by turns;
        /// one that does not (placed by a script) stands sniffing where it was put.
        /// </summary>
        public void Start(uint seed, bool wanders)
        {
            _random = seed != 0u ? seed : 0x9E3779B9u;
            _wanders = wanders;
            Camouflage = 0f;
            Lie = 0f;
            WasHidden = false;
            StateTime = 0f;

            _alertSeconds = Range(FoxRules.AlertMinSeconds, FoxRules.AlertMaxSeconds);
            _hideSeconds = Range(FoxRules.HideMinSeconds, FoxRules.HideMaxSeconds);
            RunSpeed = Range(FoxRules.RunMinSpeed, FoxRules.RunMaxSpeed);
            _sniffPhase = Range(0f, 2f * MathF.PI);
            WanderHeading = NewWanderHeading();

            bool trot = wanders && Next() < 0.5f;
            State = trot ? FoxState.Trotting : FoxState.Standing;
            _legSeconds = trot
                ? Range(FoxRules.TrotMinSeconds, FoxRules.TrotMaxSeconds)
                : Range(FoxRules.StandMinSeconds, FoxRules.StandMaxSeconds);
        }

        /// <summary>One step of dt seconds. Returns what happened, for the owner to show and tell.</summary>
        public FoxSignal Step(float dt, in FoxSenses senses)
        {
            if (State == FoxState.Gone || !(dt > 0f)) return FoxSignal.None;

            StateTime += dt;
            FoxSignal signal = FoxSignal.None;

            // Too close for comfort: it breaks cover (or runs before it could hide). Only the
            // rider coming that close finds a hidden fox; the Sasquatch flushing it does not
            if (State != FoxState.Bolting)
            {
                bool riderClose = RiderTooClose(senses);
                if (riderClose || senses.SasquatchDistance <= FoxRules.SasquatchBoltRange) signal |= Bolt(riderClose);
            }

            switch (State)
            {
                case FoxState.Standing:
                case FoxState.Trotting:
                    if (senses.RiderDistance <= FoxRules.AlertRange)
                    {
                        Enter(FoxState.Alert);
                        signal |= FoxSignal.Alerted;
                    }
                    else if (_wanders && StateTime >= _legSeconds)
                    {
                        bool trot = State == FoxState.Standing;
                        Enter(trot ? FoxState.Trotting : FoxState.Standing);
                        if (trot)
                        {
                            _legSeconds = Range(FoxRules.TrotMinSeconds, FoxRules.TrotMaxSeconds);
                            WanderHeading = NewWanderHeading();
                            signal |= FoxSignal.Trotted;
                        }
                        else
                        {
                            _legSeconds = Range(FoxRules.StandMinSeconds, FoxRules.StandMaxSeconds);
                        }
                    }
                    break;

                case FoxState.Alert:
                    if (StateTime >= _alertSeconds) Enter(FoxState.Hiding);
                    break;

                case FoxState.Hiding:
                    Lie = Smooth(Math.Min(StateTime / _hideSeconds, 1f));
                    Camouflage = HidingCamouflage(StateTime, _hideSeconds);
                    if (StateTime >= _hideSeconds)
                    {
                        Lie = 1f;
                        Camouflage = 1f;
                        Enter(FoxState.Hidden);
                        signal |= FoxSignal.Hidden;
                    }
                    break;

                case FoxState.Bolting:
                    Camouflage = Toward(Camouflage, 0f, dt / FoxRules.CamouflageOutSeconds);
                    Lie = Toward(Lie, 0f, dt / FoxRules.RiseSeconds);
                    break;
            }

            return signal;
        }

        /// <summary>
        /// Break cover and run now (a throw, a near miss, a script). Returns Bolted when it starts
        /// running now; None when it is already running or gone.
        /// </summary>
        public FoxSignal Bolt()
        {
            return Bolt(true);
        }

        /// <summary>Off the slope: nothing more happens until the next Start.</summary>
        public void Leave()
        {
            Enter(FoxState.Gone);
            Camouflage = 0f;
            Lie = 0f;
        }

        /// <summary>How long the next leg of the zig-zag lasts, seconds (rolled).</summary>
        public float NextLegSeconds()
        {
            return Range(FoxRules.ZigZagMinSeconds, FoxRules.ZigZagMaxSeconds);
        }

        /// <summary>
        /// How far the coat has taken on the snow time seconds into lying down that takes
        /// hideSeconds: a ramp of CamouflageInSeconds that ends as the fox settles, so the colour
        /// changes while it is moving.
        /// </summary>
        public static float HidingCamouflage(float time, float hideSeconds)
        {
            float ramp = FoxRules.CamouflageInSeconds;
            float start = Math.Max(0f, hideSeconds - ramp);
            return Math.Clamp((time - start) / ramp, 0f, 1f);
        }

        // found: what made it run could find it hiding (the rider close by, a throw, a script);
        // the Sasquatch stomping by finds nothing
        private FoxSignal Bolt(bool found)
        {
            if (State == FoxState.Bolting || State == FoxState.Gone) return FoxSignal.None;

            WasHidden = found && Camouflage >= FoxRules.BlendedIn;
            Enter(FoxState.Bolting);
            return FoxSignal.Bolted;
        }

        private static bool RiderTooClose(in FoxSenses senses)
        {
            return senses.RiderDistance <= FoxRules.BoltRangeFor(senses.RiderSpeed);
        }

        private void Enter(FoxState state)
        {
            State = state;
            StateTime = 0f;
        }

        // Across the slope one way or the other, give or take 35 degrees
        private float NewWanderHeading()
        {
            float side = Next() < 0.5f ? -1f : 1f;
            return side * (0.5f * MathF.PI + Range(-0.6f, 0.6f));
        }

        private float Range(float from, float to)
        {
            return from + (to - from) * Next();
        }

        // xorshift32: the fox's own small choices, the same for the same seed
        private float Next()
        {
            uint x = _random;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _random = x;
            return (x >> 8) * (1f / 16777216f);
        }

        private static float Smooth(float t)
        {
            return t * t * (3f - 2f * t);
        }

        private static float Toward(float value, float target, float step)
        {
            if (value < target) return Math.Min(value + step, target);
            return Math.Max(value - step, target);
        }
    }
}
