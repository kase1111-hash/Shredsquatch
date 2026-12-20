using System;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// How a stun plays out: a hit that lands while the target is neither dazed nor still shaking
    /// off the last daze stuns it for a while; once it comes round it cannot be stunned again for
    /// ImmunitySeconds. Hits in between do nothing (and are worth nothing).
    /// </summary>
    public sealed class StunWindow
    {
        /// <summary>How long the daze takes to show fully after a hit, seconds.</summary>
        public const float DazeIn = 0.12f;

        /// <summary>How long it takes to come round at the end of a stun, seconds.</summary>
        public const float DazeOut = 0.3f;

        private float _stunLeft;
        private float _guardLeft;   // stun plus immunity still to run
        private float _duration;

        public StunWindow(float immunitySeconds)
        {
            ImmunitySeconds = MathF.Max(0f, immunitySeconds);
        }

        /// <summary>Seconds after a stun ends during which hits cannot stun it again.</summary>
        public float ImmunitySeconds { get; }

        /// <summary>Dazed right now.</summary>
        public bool IsStunned => _stunLeft > 0f;

        /// <summary>Over the daze but still shaking it off: hits do nothing.</summary>
        public bool IsImmune => _stunLeft <= 0f && _guardLeft > 0f;

        /// <summary>A hit now would stun it.</summary>
        public bool CanStun => _stunLeft <= 0f && _guardLeft <= 0f;

        /// <summary>Seconds of daze left.</summary>
        public float StunLeft => MathF.Max(0f, _stunLeft);

        /// <summary>Seconds since the current daze began (0 when not dazed).</summary>
        public float Elapsed => IsStunned ? _duration - _stunLeft : 0f;

        /// <summary>
        /// How dazed it looks, 0 to 1: up quickly when hit, held, and eased off as it comes round.
        /// </summary>
        public float Daze
        {
            get
            {
                if (!IsStunned) return 0f;
                float rise = DazeIn > 0f ? Math.Clamp(Elapsed / DazeIn, 0f, 1f) : 1f;
                float fall = Math.Clamp(_stunLeft / MathF.Min(DazeOut, _duration), 0f, 1f);
                float t = MathF.Min(rise, fall);
                return t * t * (3f - 2f * t);
            }
        }

        /// <summary>
        /// A hit that would stun it for seconds. True when it did; false while it is dazed or
        /// immune (or for a hit with no stun in it).
        /// </summary>
        public bool TryStun(float seconds)
        {
            if (!(seconds > 0f) || !CanStun) return false;

            _duration = seconds;
            _stunLeft = seconds;
            _guardLeft = seconds + ImmunitySeconds;
            return true;
        }

        /// <summary>Let dt seconds pass.</summary>
        public void Tick(float dt)
        {
            if (!(dt > 0f)) return;
            if (_stunLeft > 0f) _stunLeft = MathF.Max(0f, _stunLeft - dt);
            if (_guardLeft > 0f) _guardLeft = MathF.Max(0f, _guardLeft - dt);
        }

        /// <summary>Not dazed, not immune (a new run).</summary>
        public void Reset()
        {
            _stunLeft = 0f;
            _guardLeft = 0f;
            _duration = 0f;
        }
    }
}
