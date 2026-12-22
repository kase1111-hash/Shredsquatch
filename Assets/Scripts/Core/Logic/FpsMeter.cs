using System;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Counts the frames drawn a second, for the FPS counter: the average over each half second, so
    /// the number can be read, and says when it has changed, so the text is only written then. No
    /// UnityEngine, and nothing made per frame.
    /// </summary>
    public sealed class FpsMeter
    {
        /// <summary>Seconds each number is counted over.</summary>
        public const double Window = 0.5;

        /// <summary>A frame longer than this was no frame (a hidden page, a dragged window): the count starts over.</summary>
        public const double Pause = 1.0;

        /// <summary>The number shown at most, so the text always fits its box.</summary>
        public const int Most = 9999;

        private double _seconds;
        private int _frames;

        /// <summary>Frames a second over the last whole window, -1 before the first.</summary>
        public int Shown { get; private set; } = -1;

        /// <summary>Forget everything counted, and the number shown.</summary>
        public void Reset()
        {
            _seconds = 0.0;
            _frames = 0;
            Shown = -1;
        }

        /// <summary>One more frame, this many real seconds after the last. True when Shown has changed.</summary>
        public bool Add(double seconds)
        {
            if (!(seconds > 0.0)) return false;
            if (seconds > Pause)
            {
                _seconds = 0.0;
                _frames = 0;
                return false;
            }

            _seconds += seconds;
            _frames++;
            if (_seconds < Window) return false;

            int rate = (int)Math.Min(Most, Math.Round(_frames / _seconds));
            _seconds = 0.0;
            _frames = 0;
            if (rate == Shown) return false;
            Shown = rate;
            return true;
        }
    }
}
