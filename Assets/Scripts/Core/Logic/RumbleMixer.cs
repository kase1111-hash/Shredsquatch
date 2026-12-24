using System;

namespace Shredsquatch.Core
{
    /// <summary>What to tell a pad that takes whole effects (RumbleMixer.NextEffect).</summary>
    public enum RumbleCall
    {
        None = 0,
        Play = 1,
        Stop = 2
    }

    /// <summary>
    /// What the pad's two motors should do: the short shots of the ride (a crash, a landing) over the hum of the
    /// chase, and the louder one wins, motor by motor. Each used to set the motors by itself, so the hum,
    /// told anew every frame, wiped out a crash the frame after it. Two ways of handing it on: a pad whose
    /// motors run until told otherwise hears of every change (TakeChange), a browser's pad is given whole effects of
    /// a set length, few of them (NextEffect). Engine-free, and it allocates nothing after it is made.
    /// </summary>
    public sealed class RumbleMixer
    {
        /// <summary>Shots at once; one more takes the place of the one nearest its end.</summary>
        public const int MaxShots = 4;

        /// <summary>The hum stops by itself this long (s) after it was last told: a Sasquatch that is gone tells nobody.</summary>
        public const float ChaseHold = 0.25f;

        /// <summary>
        /// A browser's hum: effects this long (s), sent again this often. They overlap, so there is no gap, and
        /// a game that hangs or is closed goes quiet by itself.
        /// </summary>
        public const float ChaseEffect = 0.3f, ChaseEvery = 0.2f;

        // What runs on after a shot is part of the shot's effect for this much longer, until its own is sent
        private const float Overlap = 0.1f;

        // Of the hum's clock, for one frame: a hitch is not a Sasquatch gone
        private const float LongestFrame = 0.1f;

        private struct Shot
        {
            public float Low, High, Left;
        }

        private readonly Shot[] _shots = new Shot[MaxShots];
        private float _chase, _chaseLeft;

        private float _toldLow, _toldHigh;      // TakeChange
        private float _sentLow, _sentHigh;      // NextEffect: the running effect,
        private float _sentLeft, _due;          // how long it still runs, and when the next one has to go out
        private bool _now;                      // not then but at once

        /// <summary>What the motors should do now, 0 to 1: low is the heavy left one, high the light right one.</summary>
        public float Low { get; private set; }
        public float High { get; private set; }

        /// <summary>A shot of so many seconds.</summary>
        public void Shoot(float low, float high, float seconds)
        {
            low = Level(low);
            high = Level(high);
            if (!(seconds > 0f) || (low <= 0f && high <= 0f)) return;

            int slot = 0;
            for (int i = 1; i < MaxShots; i++)
            {
                if (_shots[i].Left < _shots[slot].Left) slot = i;
            }
            _shots[slot] = new Shot { Low = low, High = high, Left = seconds };
            Mix();
            if (Low > _sentLow || High > _sentHigh) _now = true;
        }

        /// <summary>The chase's hum on the heavy motor: told every frame it is on, 0 to end it.</summary>
        public void Chase(float level)
        {
            level = Level(level);
            if (level <= 0f)
            {
                if (_chaseLeft > 0f) EndChase();
                return;
            }
            _chase = level;
            _chaseLeft = ChaseHold;
            Mix();
        }

        /// <summary>Everything off.</summary>
        public void Clear()
        {
            for (int i = 0; i < MaxShots; i++) _shots[i] = default;
            _chase = _chaseLeft = 0f;
            Mix();
        }

        /// <summary>Another pad: it has been told nothing yet.</summary>
        public void Forget()
        {
            _toldLow = _toldHigh = _sentLow = _sentHigh = _sentLeft = _due = 0f;
        }

        /// <summary>One frame, by a clock that no pause stops.</summary>
        public void Tick(float dt)
        {
            if (!(dt > 0f)) return;
            for (int i = 0; i < MaxShots; i++)
            {
                if (_shots[i].Left <= 0f) continue;
                _shots[i].Left -= dt;
                if (_shots[i].Left <= 0f) _shots[i] = default;
            }
            if (_chaseLeft > 0f)
            {
                _chaseLeft -= Math.Min(dt, LongestFrame);
                if (_chaseLeft <= 0f) EndChase();
            }
            _sentLeft = Math.Max(0f, _sentLeft - dt);
            _due -= dt;
            Mix();
        }

        /// <summary>For a pad whose motors run until they are told otherwise: true if there is something new to tell it.</summary>
        public bool TakeChange(out float low, out float high)
        {
            low = Low;
            high = High;
            if (low == _toldLow && high == _toldHigh) return false;
            _toldLow = low;
            _toldHigh = high;
            return true;
        }

        /// <summary>
        /// For a pad that is given whole effects, each in place of the last: what to send it now, if anything. A shot is one
        /// effect with the hum in it, sent at once if it is louder than what runs; the hum's own changes wait
        /// for its next effect.
        /// </summary>
        public RumbleCall NextEffect(out float low, out float high, out float seconds)
        {
            low = Low;
            high = High;
            seconds = 0f;
            if (low <= 0f && high <= 0f)
            {
                _now = false;
                _sentLow = _sentHigh = _due = 0f;
                if (_sentLeft <= 0f) return RumbleCall.None;      // it ran out by itself
                _sentLeft = 0f;
                return RumbleCall.Stop;
            }
            if (!_now && _due > 0f) return RumbleCall.None;

            // It is right until the first of the shots that are heard in it ends
            float until = float.MaxValue;
            for (int i = 0; i < MaxShots; i++)
            {
                Shot shot = _shots[i];
                bool heard = shot.Left > 0f && ((low > 0f && shot.Low >= low) || (high > 0f && shot.High >= high));
                if (heard) until = Math.Min(until, shot.Left);
            }

            if (until == float.MaxValue)
            {
                _due = ChaseEvery;
                seconds = ChaseEffect;
            }
            else
            {
                bool more = _chaseLeft > 0f;
                for (int i = 0; i < MaxShots; i++) more |= _shots[i].Left > until;
                _due = until;
                seconds = more ? until + Overlap : until;
            }
            _now = false;
            _sentLow = low;
            _sentHigh = high;
            _sentLeft = seconds;
            return RumbleCall.Play;
        }

        private void EndChase()
        {
            _chase = _chaseLeft = 0f;
            Mix();
            if (Low < _sentLow) _now = true;
        }

        private void Mix()
        {
            float low = _chase, high = 0f;
            for (int i = 0; i < MaxShots; i++)
            {
                low = Math.Max(low, _shots[i].Low);
                high = Math.Max(high, _shots[i].High);
            }
            Low = low;
            High = high;
        }

        // Not a number counts as off
        private static float Level(float level) => level > 0f ? Math.Min(1f, level) : 0f;
    }
}
