using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The till printing a receipt line by line, on the clock it is given (unscaled time: the run is
    /// paused behind it). The paper starts to feed a moment after the page opens, then one line comes
    /// every LineSeconds. The same seconds print the same lines at any frame rate. Engine-free.
    /// </summary>
    public sealed class ReceiptPrinter
    {
        /// <summary>Before the first line, for the page to fade in.</summary>
        public const float LeadSeconds = 0.35f;

        public const float LineSeconds = 0.17f;

        /// <summary>Longer than this in one step is a hitch (a sound being made), not time to print in.</summary>
        public const float MaxStep = 0.1f;

        private int _lines;
        private double _clock;

        /// <summary>Lines printed so far.</summary>
        public int Printed { get; private set; }

        /// <summary>Everything is on the paper. Also true before the first Start.</summary>
        public bool Done => Printed >= _lines;

        /// <summary>
        /// How much paper has come out, in lines (0 to all of them, with fractions): it feeds up
        /// quickly for each line and waits for the next.
        /// </summary>
        public float Feed
        {
            get
            {
                if (Done) return _lines;
                double inLine = (_clock - LeadSeconds) / LineSeconds - Printed;
                double feeding = Math.Min(1.0, Math.Max(0.0, inLine * 2.0));
                return Printed + (float)feeding;
            }
        }

        /// <summary>A receipt of this many lines, none printed yet.</summary>
        public void Start(int lines)
        {
            _lines = Math.Max(0, lines);
            _clock = 0.0;
            Printed = 0;
        }

        /// <summary>One frame: how many lines came out in it (0 most frames).</summary>
        public int Step(float dt)
        {
            if (Done || !(dt > 0f)) return 0;

            _clock += Math.Min(dt, MaxStep);
            int due = (int)Math.Floor((_clock - LeadSeconds) / LineSeconds + 1e-6);
            due = Math.Min(_lines, Math.Max(0, due));
            int printed = due - Printed;
            if (printed <= 0) return 0;

            Printed = due;
            return printed;
        }

        /// <summary>Print the rest at once.</summary>
        public void Finish()
        {
            Printed = _lines;
        }
    }
}
