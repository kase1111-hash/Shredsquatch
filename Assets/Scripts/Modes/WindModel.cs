using System;

namespace Shredsquatch.Modes
{
    public enum GustPhase
    {
        Calm,       // only the steady wind
        Warning,    // a gust is about to hit: the rider is told which way it will push
        Blowing
    }

    /// <summary>
    /// Storm Mode's wind. A steady wind blows across the slope all the time, and gusts come on top of it,
    /// the same way. Both carry the rider sideways (Push) and turn the board's nose downwind (Turn), so
    /// going straight takes a hand on the stick. Each gust is announced a moment before it hits, builds,
    /// holds and fades. After two or three of them the wind dies down and comes back from the other side.
    /// It is stronger further down the mountain and on a harder difficulty (WindTuning), and what the
    /// rider is doing decides how much of it they catch. Engine-free and deterministic for a seed;
    /// StormDirector applies it.
    /// </summary>
    public sealed class WindModel
    {
        // The gusts, seconds
        public const float MinCalm = 4f;            // between two of them
        public const float MaxCalm = 8f;
        public const float WarningTime = 1.5f;      // of warning before one starts
        public const float MinGust = 3f;            // one blows
        public const float MaxGust = 5f;
        public const float GustRise = 0.8f;         // of that, building
        public const float GustFade = 1f;           // and dying down
        public const float MinRoll = 0.8f;          // the weakest gust, as a share of the strongest

        // The steady wind, seconds
        public const float StartStill = 3f;         // none at the start of a run
        public const float StartBuild = 5f;         // then it builds: all there when the first gust may come
        public const float Build = 2f;              // to build later on, after a lull or a turn of the wind
        public const float Die = 1.5f;              // to die down
        public const float TurnStill = 1f;          // still air before it comes from the other side
        public const int MinGustsOneWay = 2;        // gusts before the wind turns: this many, or one more
        private const float TurnCalm = Die + TurnStill + Build + 1f;    // the least calm a turn of the wind fits in

        // What the rider catches of it, as a share of standing up on the snow
        public const float TuckFactor = 0.8f;       // a tucked rider gives the wind less to push on
        public const float CarveFactor = 0.5f;      // a deep edge holds
        public const float BrakeFactor = 0.4f;      // so does a board set across: a rider can stop where they like
        public const float AirFactor = 0.6f;        // in the air nothing can be done about it
        public const float DownFactor = 0.1f;       // lying in the snow after a wipeout
        public const float ExposureRate = 1.5f;     // how fast the rider's share may change, per second

        // A slow board is not swept away: the most the wind pushes, m/s, and more for each m/s of the board's own
        public const float StillPush = 2.2f;
        public const float StillSteady = 0.5f;      // of the steady wind alone
        public const float PushPerSpeed = 0.33f;
        public const float TurnFullSpeed = 4f;      // m/s: below this it turns the nose less, and a standing board not at all

        // No gust starts on a rider who can do nothing about it, seconds
        public const float AfterAir = 0.4f;         // back on the snow before one that was announced starts
        public const float AfterDown = 2f;          // back up before the next is announced

        private readonly int _seed;
        private readonly WindTuning _tuning;
        private uint _rng;
        private float _timer;           // time left in the current phase
        private float _duration;        // length of the current gust
        private float _roll = 1f;       // its strength, MinRoll to 1
        private int _direction = 1;
        private int _gustsLeft;         // before the wind turns
        private bool _turning;          // it is dying down to come from the other side
        private float _level;           // the steady wind, 0-1, before it is smoothed
        private float _still;           // seconds of still air left before it builds
        private float _buildTime;
        private float _km;
        private float _pushShare = 1f;
        private float _turnShare = 1f;
        private float _sinceAir = AfterAir;
        private float _sinceDown = AfterDown;
        private WindRider _rider;

        /// <summary>A run's wind for its seed and its difficulty (Normal's when none is given).</summary>
        public WindModel(int seed, WindTuning tuning = null)
        {
            _seed = seed;
            _tuning = tuning ?? WindTuning.Normal;
            Reset();
        }

        public GustPhase Phase { get; private set; }

        /// <summary>-1 when the wind (and the coming gust) pushes left, +1 right.</summary>
        public int Direction => _direction;

        /// <summary>0-1 through the current gust: 0 in calm and warning, 1 at its height.</summary>
        public float Strength { get; private set; }

        /// <summary>The steady wind, 0-1: 0 in a lull and while the wind turns.</summary>
        public float Steady => Smooth(_level);

        /// <summary>True on the step a warning begins.</summary>
        public bool WarningStarted { get; private set; }

        /// <summary>True on the step the push begins.</summary>
        public bool GustStarted { get; private set; }

        /// <summary>The share of the push the rider catches: it eases toward PushShare for what they are doing.</summary>
        public float Exposure => _pushShare;

        public void Reset()
        {
            _rng = unchecked((uint)_seed * 2246822519u) | 1u;
            Phase = GustPhase.Calm;
            _timer = MaxCalm;       // a grace period at the start of the run
            Strength = 0f;
            _roll = 1f;
            _direction = Next01() < 0.5f ? -1 : 1;
            _gustsLeft = RollGusts();
            _turning = false;
            _level = 0f;
            _still = StartStill;
            _buildTime = StartBuild;
            _pushShare = 1f;
            _turnShare = 1f;
            _sinceAir = AfterAir;
            _sinceDown = AfterDown;
            _rider = WindRider.Standing(Fast);
            _km = 0f;
            WarningStarted = false;
            GustStarted = false;
        }

        // The rider of a wind stepped without one
        private const float Fast = 30f;

        /// <summary>
        /// The rider is sheltered: no wind at all, no gust and none on its way. The next is a whole calm
        /// spell and its warning after the wind is stepped again, and the steady wind builds up afresh.
        /// </summary>
        public void Lull()
        {
            EndGust();
            _level = 0f;
            if (_turning) Turned();
        }

        /// <summary>
        /// One frame in which no gust may start (a cliff's lip): the steady wind dies down over Die,
        /// and builds again when the wind is next stepped, a whole calm spell before the next gust.
        /// </summary>
        public void Hold(float dt, in WindRider rider)
        {
            EndGust();
            if (!(dt > 0f)) return;
            Watch(dt, rider);
            _level = Math.Max(0f, _level - dt / Die);
            if (_turning && _level <= 0f) Turned();
        }

        private void EndGust()
        {
            Phase = GustPhase.Calm;
            _timer = MinCalm;
            Strength = 0f;
            WarningStarted = false;
            GustStarted = false;
            _still = 0f;
            _buildTime = Build;
        }

        /// <summary>Advance the wind over a rider standing up at speed.</summary>
        public void Step(float dt, float distanceKm) => Step(dt, distanceKm, WindRider.Standing(Fast));

        /// <summary>
        /// Advance the wind, easing how much of it the rider catches: a change of stance in the middle of
        /// a gust, applied at once, would be a jolt sideways.
        /// </summary>
        public void Step(float dt, float distanceKm, in WindRider rider)
        {
            WarningStarted = false;
            GustStarted = false;
            if (!(dt > 0f)) return;

            _km = distanceKm;
            Watch(dt, rider);
            StepSteady(dt);
            _timer -= dt;

            switch (Phase)
            {
                case GustPhase.Calm:
                    if (_timer <= 0f && _sinceDown >= AfterDown)
                    {
                        Phase = GustPhase.Warning;
                        _timer = WarningTime;
                        _roll = Range(MinRoll, 1f);
                        _duration = Range(MinGust, MaxGust);
                        WarningStarted = true;
                    }
                    break;

                case GustPhase.Warning:
                    // It waits for a rider in the air
                    if (_timer <= 0f && _sinceAir >= AfterAir)
                    {
                        Phase = GustPhase.Blowing;
                        _timer = _duration;
                        GustStarted = true;
                    }
                    break;

                case GustPhase.Blowing:
                    if (_timer <= 0f)
                    {
                        Phase = GustPhase.Calm;
                        _timer = Range(MinCalm, MaxCalm);
                        if (--_gustsLeft <= 0)
                        {
                            _turning = true;
                            _timer = Math.Max(_timer, TurnCalm);
                        }
                    }
                    break;
            }

            Strength = Phase == GustPhase.Blowing ? Envelope(_duration - _timer, _timer) : 0f;
        }

        private void Watch(float dt, in WindRider rider)
        {
            _rider = rider;
            _sinceAir = rider.Airborne && !rider.Grinding ? 0f : _sinceAir + dt;
            _sinceDown = rider.Down ? 0f : _sinceDown + dt;

            // A rail holds the board at once, as it locks on to it; everything else comes by degrees
            _pushShare = rider.Grinding ? 0f : Toward(_pushShare, PushShare(rider), dt);
            _turnShare = rider.Grinding ? 0f : Toward(_turnShare, TurnShare(rider), dt);
        }

        private void StepSteady(float dt)
        {
            if (_turning)
            {
                _level = Math.Max(0f, _level - dt / Die);
                if (_level > 0f) return;
                Turned();
                _still = TurnStill;
                _buildTime = Build;
                return;
            }
            if (_still > 0f)
            {
                _still -= dt;
                return;
            }
            _level = Math.Min(1f, _level + dt / _buildTime);
        }

        private void Turned()
        {
            _turning = false;
            _direction = -_direction;
            _gustsLeft = RollGusts();
        }

        private int RollGusts() => MinGustsOneWay + (Next01() < 0.5f ? 0 : 1);

        // Builds, holds and dies down, with no corner anywhere
        private static float Envelope(float since, float left)
        {
            return Math.Min(Smooth(since / GustRise), Smooth(left / GustFade));
        }

        /// <summary>
        /// Sideways velocity (m/s, +X = right) the wind adds to the rider right now: no more than
        /// StillPush and PushPerSpeed allow at the board's speed, at the rider's eased share.
        /// </summary>
        public float Push()
        {
            float free = PushPerSpeed * Math.Max(0f, _rider.SpeedMs);
            Across(_tuning.SteadyPush, _tuning.GustPush, out float steady, out float gust);
            float push = Math.Min(Math.Min(steady, StillSteady + free) + gust, StillPush + free);
            return _direction * push * _pushShare;
        }

        /// <summary>
        /// The turn (+ = right) the wind gives the board right now, as a share of its turn at full steer
        /// (SnowboardPhysics.ExternalTurn): less as the nose nears WindTuning.NoseLimit downwind, where the
        /// wind stops turning it.
        /// </summary>
        public float Turn()
        {
            Across(_tuning.SteadyTurn, _tuning.GustTurn, out float steady, out float gust);
            float toGo = Clamp01((_tuning.NoseLimit - _rider.HeadingDeg * _direction) / _tuning.NoseLimit);
            float moving = Clamp01(_rider.SpeedMs / TurnFullSpeed);
            return _direction * (steady + gust) * toGo * moving * _turnShare;
        }

        // The steady wind and what the gust adds to it, for a peak of each
        private void Across(float steadyPeak, float gustPeak, out float steady, out float gust)
        {
            float share = WindTuning.Share(_km);
            steady = steadyPeak * share * Steady;
            gust = (gustPeak * _roll - steadyPeak) * share * Strength;
        }

        // How far the snow is blown for each m/s the rider is pushed by the steady wind and by the gust on it
        private const float SnowSteady = 2.8f;
        private const float SnowGust = 1.2f;

        /// <summary>
        /// Sideways drift (m/s) of the snowfall, whoever rides through it: well aslant in the steady wind,
        /// near flat in a gust, and straight down for a moment as the wind turns.
        /// </summary>
        public float SnowDrift
        {
            get
            {
                Across(_tuning.SteadyPush, _tuning.GustPush, out float steady, out float gust);
                return _direction * (steady * SnowSteady + gust * SnowGust);
            }
        }

        /// <summary>
        /// How much of the wind's push a rider catches doing this, as a share of standing on the snow. None
        /// on a rail, where the gust goes into the balance instead (RailGrindController.WindLean).
        /// </summary>
        public static float PushShare(in WindRider rider)
        {
            if (rider.Down) return DownFactor;
            if (rider.Grinding) return 0f;
            return rider.Airborne ? AirFactor : OnSnow(rider);
        }

        /// <summary>...and how much of its turn: none off the snow, where there is no edge to answer with.</summary>
        public static float TurnShare(in WindRider rider)
        {
            return rider.Down || rider.Grinding || rider.Airborne ? 0f : OnSnow(rider);
        }

        private static float OnSnow(in WindRider rider)
        {
            float share = rider.Tucking ? TuckFactor : 1f;
            share += (CarveFactor - share) * Clamp01(rider.Carve);
            return rider.Braking ? Math.Min(share, BrakeFactor) : share;
        }

        private static float Toward(float share, float target, float dt)
        {
            float most = ExposureRate * dt;
            return share + Math.Max(-most, Math.Min(most, target - share));
        }

        private static float Clamp01(float t) => t > 0f ? (t < 1f ? t : 1f) : 0f;

        private static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private float Next01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }

        private float Range(float min, float max)
        {
            return min + (max - min) * Next01();
        }
    }
}
