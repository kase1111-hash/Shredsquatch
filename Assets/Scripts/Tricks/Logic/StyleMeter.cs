using System;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Whether a rider kept turning, smoothly, for most of a jump: the SMOOTH bonus. It is fed with the
    /// turning that was done each frame, not with the push for it, so a key, a stick, a mouse and a thumb
    /// are all measured alike. Smooth is turning for LeastShare of the air, the last moments before the
    /// snow left out, without a break: no stopping and starting again, and no turning back. TrickController
    /// keeps one for each air. No engine.
    /// </summary>
    public struct StyleMeter
    {
        /// <summary>Seconds over which the turning is smoothed: a mouse comes in lumps, and a tapped key turns slowly.</summary>
        public const float Blur = 0.06f;
        /// <summary>Share of full speed from which the rider counts as turning.</summary>
        public const float TurningFrom = 0.2f;
        /// <summary>Seconds without turning after which more of it is a new start.</summary>
        public const float PauseSeconds = 0.12f;
        /// <summary>The last seconds of an air are for spotting the landing: they are not asked for, and a touch of the stick to square up is no break.</summary>
        public const float SpotSeconds = 0.3f;
        /// <summary>The share of the rest of the air to be spent turning. A key held once for the biggest spin that fits makes it at nearly every length of air.</summary>
        public const float LeastShare = 0.7f;
        /// <summary>A shorter air is no jump to be smooth in.</summary>
        public const float LeastAir = 0.8f;
        /// <summary>What a smooth trick's points are times, before the landing's grade.</summary>
        public const float Factor = 1.25f;

        /// <summary>Seconds spent turning so far.</summary>
        public float Turning;
        /// <summary>Times the turning stopped and started again, or turned back.</summary>
        public int Breaks;

        private float _yaw, _pitch;             // smoothed, in shares of full speed
        private int _yawWay, _pitchWay;         // the way each axis turned last: a rodeo turns about both at once
        private float _clock, _helped, _still;
        private float _firstBreak;              // on the clock

        /// <summary>
        /// One frame of the air: the degrees turned in it about each axis, and the degrees a second that are
        /// full speed for what is ridden (a snow bike's are lower).
        /// </summary>
        public void Feed(float dt, float yaw, float pitch, float spinRate = SpinRules.SpinRate, float flipRate = FlipRules.FlipRate)
        {
            if (!(dt > 0f)) return;
            float ease = 1f - MathF.Exp(-dt / Blur);
            _yaw += (Share(yaw, spinRate * dt) - _yaw) * ease;
            _pitch += (Share(pitch, flipRate * dt) - _pitch) * ease;
            _clock += dt;

            bool spins = MathF.Abs(_yaw) >= TurningFrom, flips = MathF.Abs(_pitch) >= TurningFrom;
            if (!spins && !flips)
            {
                _still += dt;
                return;
            }

            bool again = Turning > 0f && _still >= PauseSeconds;
            bool back = (spins && TurnsBack(ref _yawWay, _yaw)) | (flips && TurnsBack(ref _pitchWay, _pitch));
            if (again || back)
            {
                if (Breaks == 0) _firstBreak = _clock;
                Breaks++;
            }
            _still = 0f;
            Turning += dt;
        }

        /// <summary>A frame in which the rider had no say: Easy brings them round to the snow (LandingSettle).</summary>
        public void Rest(float dt)
        {
            if (!(dt > 0f)) return;
            _clock += dt;
            _helped += dt;
        }

        /// <summary>The share of an air of this many seconds that was spent turning, the spotting of the landing left out: 0 to 1.</summary>
        public float ShareOf(float air)
        {
            float open = MathF.Max(air - MathF.Max(SpotSeconds, _helped), SpotSeconds);
            return open > 0f ? MathF.Min(1f, Turning / open) : 0f;
        }

        /// <summary>The turning alone: long enough an air, filled well enough, in one go.</summary>
        public bool Flows(float air)
        {
            if (!(air >= LeastAir)) return false;
            if (Breaks > 0 && _firstBreak < _clock - SpotSeconds) return false;
            return ShareOf(air) >= LeastShare;
        }

        /// <summary>
        /// Whether a trick is one to be smooth in. A flip finishes itself after a single tap, so one alone
        /// is smooth by itself and earns nothing: it takes two of them, or a spin of the rider's own as well.
        /// spins: a spin's half turns that were the rider's own (not a rodeo's).
        /// </summary>
        public static bool Counts(int flips, int spins) => flips >= 2 || spins >= 1;

        /// <summary>The whole rule. A sketchy landing is not smooth, whatever came before it.</summary>
        public bool Smooth(float air, int flips, int spins, LandingGrade grade)
        {
            return (grade == LandingGrade.Clean || grade == LandingGrade.Stomp) && Counts(flips, spins) && Flows(air);
        }

        /// <summary>A trick's total with the bonus in it (half a point goes up).</summary>
        public static int Pay(int total) => total <= 0 ? 0 : (int)MathF.Round(total * Factor, MidpointRounding.AwayFromZero);

        private static float Share(float degrees, float full)
        {
            float share = full > 0f ? degrees / full : 0f;
            return float.IsNaN(share) || float.IsInfinity(share) ? 0f : share;
        }

        private static bool TurnsBack(ref int way, float rate)
        {
            int now = rate > 0f ? 1 : -1;
            bool back = way != 0 && way != now;
            way = now;
            return back;
        }
    }
}
