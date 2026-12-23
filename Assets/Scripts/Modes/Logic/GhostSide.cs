namespace Shredsquatch.Modes
{
    /// <summary>
    /// Which side of the rider the ghost keeps to. On the left, where the view has more room, until that
    /// side has been no good (a wall of rock, a drop) for a moment and the other one is better. With
    /// nothing on either side it keeps in closer, on the side it was on, and goes through what is there.
    /// It thinks before it moves and never moves twice in a hurry. Engine-free.
    /// </summary>
    public sealed class GhostSide
    {
        /// <summary>Metres beside the rider.</summary>
        public const double Beside = 3.25;

        /// <summary>...and with no room on either side: not quite straight ahead, where the rider would hide it.</summary>
        public const double Between = 1.3;

        /// <summary>Snow this much higher or lower than the rider's is no place to ride beside them (m).</summary>
        public const double MostStep = 2.5;

        private const double Patience = 0.4;        // seconds a side is no good before it is left
        private const double Trust = 1.0;           // seconds a side is good again before it is gone back to
        private const double BetweenMoves = 3.0;    // seconds

        private int _side = -1;
        private bool _between;
        private double _bad;
        private double _good;
        private double _sinceMove = BetweenMoves;

        /// <summary>-1 on the left, 1 on the right.</summary>
        public int Side => _side;

        /// <summary>There is no room on either side.</summary>
        public bool IsBetween => _between;

        /// <summary>Where that is, metres across from the rider.</summary>
        public double Across => _side * (_between ? Between : Beside);

        public void Reset()
        {
            _side = -1;
            _between = false;
            _bad = 0.0;
            _good = 0.0;
            _sinceMove = BetweenMoves;
        }

        /// <summary>One frame on, with whether there is room to ride on each side.</summary>
        public void Step(bool leftIsGood, bool rightIsGood, double dt)
        {
            _sinceMove += dt;

            if (_between)
            {
                _good = leftIsGood || rightIsGood ? _good + dt : 0.0;
                if (_good < Trust || _sinceMove < BetweenMoves) return;
                bool here = _side < 0 ? leftIsGood : rightIsGood;
                Move(here ? _side : -_side, false);
                return;
            }

            _bad = (_side < 0 ? leftIsGood : rightIsGood) ? 0.0 : _bad + dt;
            if (_bad < Patience || _sinceMove < BetweenMoves) return;
            bool other = _side < 0 ? rightIsGood : leftIsGood;
            Move(other ? -_side : _side, !other);
        }

        private void Move(int side, bool between)
        {
            _side = side;
            _between = between;
            _bad = 0.0;
            _good = 0.0;
            _sinceMove = 0.0;
        }
    }
}
