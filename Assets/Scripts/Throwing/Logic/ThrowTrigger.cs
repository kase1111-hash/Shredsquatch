using System;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// When the next throw can go: one throw per interval. A press a moment before the arm is
    /// ready is remembered and throws as soon as it is (so quick clicking never eats a throw),
    /// and an automatic trigger keeps firing while held, on the beat, whatever the frame rate.
    /// </summary>
    public sealed class ThrowTrigger
    {
        private float _wait;        // seconds until the arm is ready (below zero: ready for that long)
        private float _buffered;    // seconds a press is still remembered for
        private bool _wanted;       // a throw was already wanted last frame (held, or a press remembered)

        public ThrowTrigger(float interval, bool automatic, float pressBuffer)
        {
            Interval = MathF.Max(0.01f, interval);
            Automatic = automatic;
            PressBuffer = MathF.Max(0f, pressBuffer);
        }

        /// <summary>Seconds between throws.</summary>
        public float Interval { get; private set; }

        /// <summary>Keeps firing while held (toy pellets), rather than once per press (snowballs).</summary>
        public bool Automatic { get; private set; }

        /// <summary>How long a press made too early is remembered, seconds.</summary>
        public float PressBuffer { get; }

        /// <summary>True when a throw would go right now.</summary>
        public bool Ready => _wait <= 0f;

        /// <summary>0 just after a throw, rising to 1 when the next one is ready.</summary>
        public float ReadyFraction => 1f - Math.Clamp(_wait / Interval, 0f, 1f);

        /// <summary>Change how it fires (when the outfit changes). A wait already running is kept, never lengthened.</summary>
        public void Configure(float interval, bool automatic)
        {
            Interval = MathF.Max(0.01f, interval);
            Automatic = automatic;
            if (_wait > Interval) _wait = Interval;
        }

        /// <summary>
        /// Advance by dt seconds with this frame's input: pressed is true on the frame the button
        /// went down, held while it is down. Returns true when a throw goes this frame (at most one).
        /// </summary>
        public bool Update(float dt, bool pressed, bool held)
        {
            float step = dt > 0f ? dt : 0f;
            _wait -= step;

            if (pressed) _buffered = PressBuffer;
            else _buffered = MathF.Max(0f, _buffered - step);

            bool wants = pressed || _buffered > 0f || (Automatic && held);
            bool waitedForIt = _wanted;
            _wanted = wants;

            if (!wants)
            {
                // Idle: nothing is owed, and the next press throws at once
                if (_wait < 0f) _wait = 0f;
                return false;
            }

            if (_wait > 0f) return false;

            // A throw that was waiting on the arm is late by however far the wait ran over; taking
            // that off the next wait keeps a held trigger on the beat. A hitch never makes it owe
            // more than half a beat, so shots stay spaced out instead of bunching up.
            float late = waitedForIt ? MathF.Min(-_wait, 0.5f * Interval) : 0f;
            _wait = Interval - late;
            _buffered = 0f;
            return true;
        }

        /// <summary>Ready at once with nothing remembered (a new run).</summary>
        public void Reset()
        {
            _wait = 0f;
            _buffered = 0f;
            _wanted = false;
        }
    }
}
