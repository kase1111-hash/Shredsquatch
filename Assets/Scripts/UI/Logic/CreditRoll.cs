using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The credits moving up the screen. Counted in lines of text, not in pixels, so a phone turned
    /// half way through goes on from the same line whatever size the text has then. It starts with
    /// the first line in the middle of the screen and comes to rest with the middle of the last
    /// block (the names and the thank-you) there. Unscaled time, the same at any frame rate.
    /// Engine-free.
    /// </summary>
    public sealed class CreditRoll
    {
        public const float LinesPerSecond = 1.7f;

        /// <summary>How much faster it goes while the player holds it on.</summary>
        public const float FastTimes = 6f;

        /// <summary>The title stands still this long first.</summary>
        public const float HoldSeconds = 1.2f;

        private double _hold;
        private double _end;

        /// <summary>Lines gone by the middle of the screen.</summary>
        public double Line { get; private set; }

        /// <summary>At rest on the last block.</summary>
        public bool Done => Line >= _end;

        /// <summary>Begin a roll of this many lines, the last lastBlock of them to end up in the middle.</summary>
        public void Start(int lines, int lastBlock)
        {
            lines = Math.Max(0, lines);
            lastBlock = Math.Min(lines, Math.Max(0, lastBlock));
            _end = lines - lastBlock * 0.5;
            _hold = HoldSeconds;
            Line = 0.0;
        }

        public void Step(float dt, bool fast)
        {
            if (Done || !(dt > 0f)) return;

            double left = fast ? dt * FastTimes : dt;
            if (_hold > 0.0)
            {
                double held = Math.Min(_hold, left);
                _hold -= held;
                left -= held;
            }
            Line = Math.Min(_end, Line + left * LinesPerSecond);
        }

        /// <summary>Straight to the last block.</summary>
        public void Finish()
        {
            Line = _end;
        }
    }
}
