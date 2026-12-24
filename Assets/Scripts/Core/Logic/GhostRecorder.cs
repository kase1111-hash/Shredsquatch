using System;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Records a run's pace while it is ridden: given the run's clock and distance every frame, it keeps
    /// a mark every half second, on the half second (between two frames), of the furthest the run has
    /// come. It makes nothing while recording but, after a little over two hours, a longer list.
    /// </summary>
    public sealed class GhostRecorder
    {
        /// <summary>A tape ends here, twelve hours in.</summary>
        public const int MaxMarks = 86401;

        /// <summary>Metres in one frame that nobody rides: a rider put down somewhere else. The tape ends before it.</summary>
        public const double MostInAFrame = 500.0;

        private const int FirstMarks = 16384;

        private int[] _marks = new int[FirstMarks];
        private int _count;
        private double _seconds;
        private double _metres;
        private bool _stopped;

        public GhostRecorder()
        {
            Reset();
        }

        /// <summary>Marks taken so far, the one at the start included.</summary>
        public int Marks => _count;

        /// <summary>A new run starts.</summary>
        public void Reset()
        {
            _marks[0] = 0;
            _count = 1;
            _seconds = 0.0;
            _metres = 0.0;
            _stopped = false;
        }

        /// <summary>
        /// Record on from a run that was cut off and is ridden on, whose tape so far this is. Without one (it was
        /// damaged, or could not be kept) the run gets no tape: one that began in the middle would show a run
        /// nobody rode.
        /// </summary>
        public void Restore(GhostTape tape)
        {
            Reset();
            if (tape == null)
            {
                _stopped = true;
                return;
            }

            int count = Math.Min(tape.Count, MaxMarks);
            if (count > _marks.Length) Array.Resize(ref _marks, Math.Min(Math.Max(_marks.Length * 2, count), MaxMarks));
            for (int i = 0; i < count; i++) _marks[i] = tape.Mark(i);
            _count = count;
            _seconds = tape.Seconds;
            _metres = tape.Metres;
        }

        /// <summary>Where the run is now: its clock (s) and how far down it is (m).</summary>
        public void Add(double seconds, double metres)
        {
            if (_stopped || !(seconds > _seconds) || double.IsNaN(metres)) return;
            if (metres - _metres > MostInAFrame)
            {
                _stopped = true;
                return;
            }

            double furthest = Math.Max(_metres, metres);
            double next = _count * GhostTape.Step;
            while (next <= seconds)
            {
                if (_count >= MaxMarks)
                {
                    _stopped = true;
                    return;
                }

                double at = _metres + (furthest - _metres) * (next - _seconds) / (seconds - _seconds);
                if (_count == _marks.Length) Array.Resize(ref _marks, Math.Min(_marks.Length * 2, MaxMarks));
                _marks[_count] = Math.Max(_marks[_count - 1], Decimetres(at));
                _count++;
                next = _count * GhostTape.Step;
            }

            _seconds = seconds;
            _metres = furthest;
        }

        /// <summary>The run so far as a tape of its own; null when it went nowhere.</summary>
        public GhostTape Finish(GameMode mode)
        {
            // Rounding to the millisecond must not put the end before the last mark
            long milliseconds = Math.Max((long)Math.Round(_seconds * 1000.0), (_count - 1) * (long)(GhostTape.Step * 1000.0));
            int decimetres = Math.Max(_marks[_count - 1], Decimetres(_metres));
            if (!GhostTape.IsSound(_marks, _count, milliseconds, decimetres)) return null;

            var marks = new int[_count];
            Array.Copy(_marks, marks, _count);
            return new GhostTape(mode, marks, _count, milliseconds, decimetres);
        }

        private static int Decimetres(double metres) => (int)Math.Round(metres * 10.0);
    }
}
