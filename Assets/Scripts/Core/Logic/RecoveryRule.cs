using System.Collections.Generic;

namespace Shredsquatch.Core
{
    /// <summary>
    /// When exceptions are bad enough to give the run up and start clean. A recovery ends the run,
    /// so it takes a fault that goes on: a handful at one moment is not one, and a fault that comes
    /// back after each recovery is let be in the end, since starting over does not cure it.
    /// Times are real seconds that only go up.
    /// </summary>
    public sealed class RecoveryRule
    {
        /// <summary>Exceptions it takes within the window.</summary>
        public const int DefaultCount = 5;

        /// <summary>Seconds the exceptions are counted over.</summary>
        public const double DefaultWindow = 10.0;

        /// <summary>Seconds that must lie between the first and the last of them.</summary>
        public const double LeastSpread = 2.0;

        /// <summary>Seconds after a recovery before there can be another.</summary>
        public const double Rest = 60.0;

        /// <summary>Recoveries in one session.</summary>
        public const int Most = 3;

        private readonly int _count;
        private readonly double _window;
        private readonly Queue<double> _times = new Queue<double>();
        private double _last = double.NegativeInfinity;

        public RecoveryRule(int count = DefaultCount, double window = DefaultWindow)
        {
            _count = count > 1 ? count : 1;
            _window = window;
        }

        /// <summary>Recoveries asked for so far.</summary>
        public int Recoveries { get; private set; }

        /// <summary>Exceptions within the window, as of the last one.</summary>
        public int Recent => _times.Count;

        /// <summary>One more exception. True when it is time to recover, and then the count starts over.</summary>
        public bool Add(double now)
        {
            _times.Enqueue(now);
            while (_times.Count > 0 && now - _times.Peek() > _window) _times.Dequeue();

            if (_times.Count < _count || now - _times.Peek() < LeastSpread) return false;
            if (Recoveries >= Most || now - _last < Rest) return false;

            Recoveries++;
            _last = now;
            _times.Clear();
            return true;
        }

        /// <summary>Forget the exceptions counted, but not the recoveries.</summary>
        public void Forget() => _times.Clear();
    }
}
