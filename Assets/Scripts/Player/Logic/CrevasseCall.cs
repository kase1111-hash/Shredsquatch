namespace Shredsquatch.Player
{
    /// <summary>
    /// What the HUD is told of the crevasses ahead (CrevasseAhead), kept steady: an arrow, once up, stays for
    /// HoldSeconds, turns to the other side only after that and for a way round that is clearly quicker, and the
    /// alarm does not come up on the side it has just sent the rider to. Engine-free.
    /// </summary>
    public sealed class CrevasseCall
    {
        /// <summary>s: an arrow's least time up, and how long after it its side raises no alarm.</summary>
        public const float HoldSeconds = 0.5f;

        /// <summary>m: how much quicker the other way round must be to turn an arrow that is up.</summary>
        public const double TurnMargin = 2;

        private int _side;          // where the arrow points: -1 left, +1 right, 0 none up
        private float _since;       // when it came up or last turned
        private float _last;        // when it was last on the HUD, and where it pointed then (0: no arrow yet)
        private int _lastSide;

        /// <summary>The panels to show this frame, with arrows or as a plain alarm.</summary>
        public bool Left { get; private set; }
        public bool Right { get; private set; }
        public bool Arrows { get; private set; }

        public bool Any => Left || Right;

        public void Reset()
        {
            _side = _lastSide = 0;
            Left = Right = Arrows = false;
        }

        /// <summary>
        /// The call for this moment (now, seconds, only ever up). wayLeft is CrevasseAhead.WayOut of a warning
        /// dead ahead: how much quicker its left end is than its right, metres. Not asked for any other.
        /// </summary>
        public void Update(float now, in CrevasseWarning warning, double wayLeft)
        {
            Left = Right = Arrows = false;
            if (now - _last > HoldSeconds) _side = 0;     // not asked for a while: that ice is behind

            if (warning.OnLine)
            {
                int quicker = wayLeft >= 0 ? -1 : 1;
                if (_side == 0) Turn(quicker, now);
                else if (quicker != _side && now - _since >= HoldSeconds && System.Math.Abs(wayLeft) > TurnMargin) Turn(quicker, now);
            }
            else if (_side != 0 && now - _since >= HoldSeconds) _side = 0;

            if (_side != 0)
            {
                _last = now;
                _lastSide = _side;
                Arrows = true;
                Left = _side < 0;
                Right = _side > 0;
                return;
            }

            // Close beside the line: an alarm on its side, though not where the arrow pointed a moment ago
            int sent = now - _last < HoldSeconds ? _lastSide : 0;
            Left = warning.Left && sent >= 0;
            Right = warning.Right && sent <= 0;
        }

        private void Turn(int side, float now)
        {
            _side = side;
            _since = now;
        }
    }
}
