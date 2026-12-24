using Shredsquatch.Core;

namespace Shredsquatch.Modes
{
    /// <summary>What just happened in the race, worth saying out loud.</summary>
    public enum GhostNews
    {
        None,
        RiderPassed,    // the rider has gone past the ghost
        GhostPassed,    // the ghost has gone past the rider
        Beaten          // the rider is further than the ghost ever came
    }

    /// <summary>
    /// How the race stands: who is ahead, when a change of that is worth a line (once it has held for a
    /// moment, and not again at once), and its end. The ghost stops where its run did and waits there. A
    /// rider who gets there first has beaten it; one who comes later has to go further than it did, and not
    /// only a few metres on along the same mat (GhostTape.SameEnd). Then, its time being up, it is gone.
    /// Engine-free.
    /// </summary>
    public sealed class GhostStanding
    {
        /// <summary>Seconds a new leader has to stay ahead.</summary>
        public const double Holds = 1.0;

        /// <summary>Seconds from one line to the next, and from the start to the first.</summary>
        public const double BetweenNews = 20.0;

        /// <summary>Seconds the ghost takes to fade away.</summary>
        public const double FadeSeconds = 1.5;

        private const double LevelMetres = 1.0;     // nearer than this nobody leads

        private int _leader;                // 1 the rider, -1 the ghost, 0 nobody yet
        private double _held;
        private double _sinceNews;
        private double _fade;

        /// <summary>The ghost really is this far ahead of the rider (m); less than 0 behind.</summary>
        public double GapMetres { get; private set; }

        /// <summary>The rider is this long behind it (s), at the place where the rider is; less than 0 ahead of it.</summary>
        public double GapSeconds { get; private set; }

        /// <summary>The rider was first where the ghost's run ended, or is further down than it ever came.</summary>
        public bool IsBeaten { get; private set; }

        /// <summary>How much further (m), once IsBeaten.</summary>
        public double BeatenBy { get; private set; }

        /// <summary>The ghost's run is over and the rider is past its end: there is nothing left to race.</summary>
        public bool IsOver { get; private set; }

        /// <summary>1 while the race is on, down to 0 as the ghost fades away after it.</summary>
        public double Presence => 1.0 - _fade;

        public void Reset()
        {
            _leader = 0;
            _held = 0.0;
            _sinceNews = 0.0;
            _fade = 0.0;
            GapMetres = 0.0;
            GapSeconds = 0.0;
            IsBeaten = false;
            BeatenBy = 0.0;
            IsOver = false;
        }

        /// <summary>
        /// A kept run is ridden on, its clock and its metres as they were: a ghost beaten before is not beaten
        /// again, and one whose time was up then stays gone.
        /// </summary>
        public void Restore(GhostTape tape, double seconds, double metres)
        {
            Reset();
            IsBeaten = IsPast(tape, seconds, metres);
            IsOver = IsBeaten && seconds >= tape.Seconds;
            if (IsOver) _fade = 1.0;
        }

        private static bool IsPast(GhostTape tape, double seconds, double metres)
            => metres - tape.Metres > (seconds < tape.Seconds ? 0.0 : tape.SameEnd);

        /// <summary>One frame on: the run's clock (s) and how far down the rider is (m).</summary>
        public GhostNews Step(GhostTape tape, double seconds, double metres, double dt)
        {
            GapMetres = tape.DistanceAt(seconds) - metres;
            GapSeconds = metres < tape.Metres ? seconds - tape.TimeAt(metres) : seconds - tape.Seconds;
            BeatenBy = metres - tape.Metres;
            _sinceNews += dt;

            if (!IsBeaten && IsPast(tape, seconds, metres))
            {
                IsBeaten = true;
                IsOver = seconds >= tape.Seconds;
                _sinceNews = 0.0;
                return GhostNews.Beaten;
            }
            if (IsBeaten && seconds >= tape.Seconds) IsOver = true;
            if (IsOver)
            {
                _fade = System.Math.Min(1.0, _fade + dt / FadeSeconds);
                return GhostNews.None;
            }
            return IsBeaten ? GhostNews.None : Lead(dt);
        }

        private GhostNews Lead(double dt)
        {
            int leader = GapMetres > LevelMetres ? -1 : GapMetres < -LevelMetres ? 1 : 0;
            if (leader == 0 || leader == _leader)
            {
                _held = 0.0;
                return GhostNews.None;
            }

            _held += dt;
            if (_held < Holds) return GhostNews.None;
            bool passed = _leader != 0;     // the first to be ahead has passed nobody
            _leader = leader;
            _held = 0.0;
            if (!passed || _sinceNews < BetweenNews) return GhostNews.None;

            _sinceNews = 0.0;
            return leader > 0 ? GhostNews.RiderPassed : GhostNews.GhostPassed;
        }
    }
}
