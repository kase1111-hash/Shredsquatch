using System;

namespace Shredsquatch.Modes
{
    public enum GustPhase
    {
        Calm,
        Warning,    // a gust is about to hit: the rider is told which way it will push
        Blowing
    }

    /// <summary>
    /// Storm Mode's wind: calm spells broken by gusts that shove the rider sideways. Each gust is
    /// announced a moment before it hits, builds and fades smoothly, and gets stronger further
    /// down the mountain. Engine-free and deterministic for a seed; StormDirector applies the push.
    /// </summary>
    public sealed class WindModel
    {
        public const float MinCalm = 3.5f;          // s between gusts
        public const float MaxCalm = 8f;
        public const float WarningTime = 1.2f;      // s of warning before the push starts
        public const float MinGust = 2.2f;          // s a gust blows
        public const float MaxGust = 3.6f;
        public const float BasePush = 4f;           // m/s sideways at the peak of an early gust
        public const float MaxPush = 7.5f;          // ...and of a late one
        public const float FullStrengthKm = 8f;
        public const float BreezeSpeed = 1.2f;      // m/s of steady drift on the snowfall between gusts
        public const float TuckFactor = 0.6f;       // a tucked rider gives the wind less to push on
        public const float AirFactor = 1.4f;        // an airborne one has nothing to push back with
        public const float RailFactor = 0.5f;       // on a rail or box a full gust would just blow them off it
        public const float DownFactor = 0.2f;       // lying in the snow after a wipeout
        public const float ExposureRate = 4f;       // how fast the rider's exposure may change, per second

        private readonly int _seed;
        private uint _rng;
        private float _timer;       // time left in the current phase
        private float _duration;    // length of the current gust
        private float _peak;        // peak push of the current gust, m/s
        private int _direction = 1;
        private float _exposure = 1f;

        public WindModel(int seed)
        {
            _seed = seed;
            Reset();
        }

        public GustPhase Phase { get; private set; }

        /// <summary>-1 when the current (or coming) gust pushes left, +1 right.</summary>
        public int Direction => _direction;

        /// <summary>0-1 through the current gust's bell: 0 in calm and warning, 1 at its peak.</summary>
        public float Strength { get; private set; }

        /// <summary>True on the step a warning begins.</summary>
        public bool WarningStarted { get; private set; }

        /// <summary>True on the step the push begins.</summary>
        public bool GustStarted { get; private set; }

        public void Reset()
        {
            _rng = unchecked((uint)_seed * 2246822519u) | 1u;
            Phase = GustPhase.Calm;
            _timer = MaxCalm;       // a grace period at the start of the run
            Strength = 0f;
            _direction = 1;
            _exposure = 1f;
            WarningStarted = false;
            GustStarted = false;
        }

        /// <summary>
        /// The rider is sheltered: no gust blows and none is on its way. The next is a whole calm spell
        /// and its warning after the wind is stepped again.
        /// </summary>
        public void Lull()
        {
            Phase = GustPhase.Calm;
            _timer = MinCalm;
            Strength = 0f;
            WarningStarted = false;
            GustStarted = false;
        }

        /// <summary>Peak sideways push (m/s) of a gust at a distance down the mountain.</summary>
        public static float PeakPush(float distanceKm)
        {
            float t = distanceKm / FullStrengthKm;
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return BasePush + (MaxPush - BasePush) * t;
        }

        /// <summary>
        /// How much of the wind a rider catches, as a multiple of standing upright on the snow.
        /// </summary>
        public static float TargetExposure(bool tucking, bool airborne, bool down = false, bool grinding = false)
        {
            if (down) return DownFactor;
            if (grinding) return RailFactor;
            if (airborne) return AirFactor;
            return tucking ? TuckFactor : 1f;
        }

        /// <summary>The rider's current exposure: it eases toward the target given to Step.</summary>
        public float Exposure => _exposure;

        /// <summary>
        /// Advance the wind, easing the rider's exposure toward a target (see TargetExposure).
        /// Taking off from a tuck in the middle of a gust more than doubles the exposure, and
        /// applied at once that is a sideways jolt of several m/s in a single frame.
        /// </summary>
        public void Step(float dt, float distanceKm, float exposureTarget)
        {
            if (dt > 0f && !float.IsNaN(exposureTarget))
            {
                float change = exposureTarget - _exposure;
                float limit = ExposureRate * dt;
                _exposure += change > limit ? limit : (change < -limit ? -limit : change);
            }

            Step(dt, distanceKm);
        }

        public void Step(float dt, float distanceKm)
        {
            WarningStarted = false;
            GustStarted = false;
            if (dt <= 0f) return;

            _timer -= dt;

            switch (Phase)
            {
                case GustPhase.Calm:
                    if (_timer <= 0f)
                    {
                        Phase = GustPhase.Warning;
                        _timer = WarningTime;
                        _direction = Next01() < 0.5f ? -1 : 1;
                        _peak = PeakPush(distanceKm) * Range(0.8f, 1f);
                        _duration = Range(MinGust, MaxGust);
                        WarningStarted = true;
                    }
                    break;

                case GustPhase.Warning:
                    if (_timer <= 0f)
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
                    }
                    break;
            }

            if (Phase == GustPhase.Blowing && _duration > 0f)
            {
                // A sine bell: zero at both ends, so the push never starts or stops with a jolt
                float progress = 1f - _timer / _duration;
                progress = progress < 0f ? 0f : (progress > 1f ? 1f : progress);
                Strength = (float)Math.Sin(Math.PI * progress);
            }
            else
            {
                Strength = 0f;
            }
        }

        /// <summary>
        /// Sideways velocity (m/s, +X = right) the wind adds to the rider right now, at the eased
        /// exposure.
        /// </summary>
        public float Push()
        {
            return _direction * _peak * Strength * _exposure;
        }

        /// <summary>
        /// The push a rider in a given stance would settle at, with no easing.
        /// </summary>
        public float Push(bool tucking, bool airborne)
        {
            return _direction * _peak * Strength * TargetExposure(tucking, airborne);
        }

        /// <summary>Sideways drift (m/s) of the snowfall: a steady breeze plus the gust.</summary>
        public float SnowDrift => _direction * (BreezeSpeed + _peak * Strength * 1.5f);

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
