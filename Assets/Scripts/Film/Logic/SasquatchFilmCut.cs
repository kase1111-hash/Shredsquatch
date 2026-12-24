using System;

namespace Shredsquatch.Film
{
    /// <summary>
    /// The card between two reels: snow white over the picture, held while the mountain is laid out
    /// underneath, and away again.
    /// </summary>
    public sealed class SasquatchFilmCut
    {
        public const double FadeSeconds = 0.35;

        /// <summary>However slowly the mountain comes, it is not held longer than this (s).</summary>
        public const double LongestHold = 8;

        private enum Phase
        {
            Off,
            Closing,
            Held,
            Opening
        }

        private Phase _phase;
        private double _time;

        /// <summary>0 no card, 1 nothing but the card.</summary>
        public double Alpha
        {
            get
            {
                switch (_phase)
                {
                    case Phase.Closing: return SasquatchFilmEase.Smooth(0, FadeSeconds, _time);
                    case Phase.Held: return 1;
                    case Phase.Opening: return 1 - SasquatchFilmEase.Smooth(0, FadeSeconds, _time);
                    default: return 0;
                }
            }
        }

        /// <summary>The picture is hidden: anything may move.</summary>
        public bool IsHeld => _phase == Phase.Held;

        /// <summary>Held longer than anybody should wait.</summary>
        public bool IsOverdue => _phase == Phase.Held && _time > LongestHold;

        public bool IsBusy => _phase != Phase.Off;

        public void Close()
        {
            if (_phase != Phase.Off) return;
            _phase = Phase.Closing;
            _time = 0;
        }

        /// <summary>Straight to the card, as at the very beginning.</summary>
        public void Hold()
        {
            _phase = Phase.Held;
            _time = 0;
        }

        public void Open()
        {
            if (_phase != Phase.Held) return;
            _phase = Phase.Opening;
            _time = 0;
        }

        public void Step(double dt)
        {
            if (_phase == Phase.Off) return;
            _time += Math.Max(0, dt);
            if (_phase == Phase.Held || _time < FadeSeconds) return;
            _phase = _phase == Phase.Closing ? Phase.Held : Phase.Off;
            _time = 0;
        }
    }
}
