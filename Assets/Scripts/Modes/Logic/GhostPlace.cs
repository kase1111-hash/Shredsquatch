using System;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Where the ghost is drawn, from the rider. How far ahead is its true gap and nothing else (GhostGap);
    /// this only settles where it is across: beside the rider, moving with them, and moved in as far as it
    /// takes to be in sight (GhostView). While the two are level it keeps out of the rider's own room, an
    /// oval longer than it is wide, by staying on one hand of them. To change hands there it cannot go
    /// round, for that would put it ahead or behind: it fades out on the one and in on the other. Engine-free.
    /// </summary>
    public sealed class GhostPlace
    {
        /// <summary>Half the width and half the length of the rider's own room (m).</summary>
        public const double ClearAcross = 2.6, ClearAhead = 6.5;

        /// <summary>
        /// Never moved further than this across from the rider (m) to be in sight: with the view turned
        /// across the hill, a far ghost would be carried away to the side.
        /// </summary>
        public const double MostAcross = 12.0;

        private const double SideSettle = 0.5;      // seconds for a change of place to be most of the way there
        private const double SightFrom = 3.0;       // metres ahead at which it is fully moved into sight: behind the rider it is not
        private const double LagSeconds = 0.12;     // it follows the rider's own moves across this much late...
        private const double MostLag = 0.8;         // ...by no more than this (m), or it would look bolted on
        private const double WeaveAcross = 0.22;    // it carves a little of its own (m)
        private const double WeaveRate = 1.5;       // radians a second
        private const double WeaveSpeed = 6.0;      // m/s at which it does so fully
        private const double Patience = 0.6;        // seconds level and on the wrong hand before it changes over
        private const double FadeSeconds = 0.2;     // ...and it is gone, and back, in this long each

        private double _across;
        private double _acrossSpeed;
        private double _riderX;
        private double _weave;
        private double _wrong;
        private int _hand;          // while level: -1 it is on the rider's left, 1 on their right; 0 while not level
        private bool _changing;
        private bool _placed;

        /// <summary>Metres across from the rider, + toward +x.</summary>
        public double Across { get; private set; }

        /// <summary>Metres down the slope from the rider: what Step was given.</summary>
        public double Ahead { get; private set; }

        /// <summary>1, but for the moment it takes to change hands.</summary>
        public double Presence { get; private set; } = 1.0;

        /// <summary>The next Step puts it in its place at once.</summary>
        public void Reset()
        {
            _placed = false;
            _weave = 0.0;
            _wrong = 0.0;
            _hand = 0;
            _changing = false;
            Presence = 1.0;
        }

        /// <summary>
        /// One frame on. ahead: how far down the slope from the rider it is (m); across: where beside the
        /// rider it should ride (GhostSide); riderX: where the rider is, across the course; speed: the
        /// ghost's (m/s).
        /// </summary>
        public void Step(double ahead, in GhostView view, double across, double riderX, double speed, double dt)
        {
            Ahead = ahead;
            double want = Target(ahead, view, across);

            double room = RoomAt(ahead);
            if (room <= 0.0) _hand = 0;
            else if (_hand == 0) _hand = (_placed ? Across : across) < 0.0 ? -1 : 1;

            bool moved = ChangeHands(across, dt);
            if (_hand != 0) want = _hand * Math.Max(_hand * want, room);

            if (!_placed || moved)
            {
                _across = want;
                _acrossSpeed = 0.0;
                if (!_placed) _riderX = riderX;
                _placed = true;
            }
            else if (dt > 0.0)
            {
                Spring(ref _across, ref _acrossSpeed, want, SideSettle, dt);
                _riderX += (riderX - _riderX) * (1.0 - Math.Exp(-dt / LagSeconds));
                _riderX = Clamp(_riderX, riderX - MostLag, riderX + MostLag);
                _weave += WeaveRate * dt;
            }

            double weave = WeaveAcross * Math.Sin(_weave) * Clamp(speed / WeaveSpeed, 0.0, 1.0);
            double x = _across + (_riderX - riderX) + weave;
            Across = _hand != 0 ? _hand * Math.Max(_hand * x, room) : x;
        }

        /// <summary>
        /// Where across it would ride this far ahead, were the rider's room not there: where it is wanted, or
        /// as near to that as is in sight.
        /// </summary>
        public static double Target(double ahead, in GhostView view, double across)
        {
            if (ahead <= 0.0) return across;    // beside the rider and behind them no view goes round to it
            view.Across(ahead, out double left, out double right);
            double seen = Clamp(Clamp(across, left, right), -MostAcross, MostAcross);
            double u = Math.Min(1.0, ahead / SightFrom);
            return across + (seen - across) * u * u * (3.0 - 2.0 * u);
        }

        /// <summary>How far across from the rider it must be (m) to be out of their room this far ahead or behind: 0 past its ends.</summary>
        public static double RoomAt(double ahead)
        {
            double u = ahead / ClearAhead;
            return u * u < 1.0 ? ClearAcross * Math.Sqrt(1.0 - u * u) : 0.0;
        }

        /// <summary>Whether a place is outside the rider's own room.</summary>
        public static bool IsClear(double x, double ahead) => Math.Abs(x) >= RoomAt(ahead) - 1e-9;

        // Fades it out where it is on the wrong hand for long enough, and in again. True as it goes over
        private bool ChangeHands(double across, double dt)
        {
            bool wrong = _hand != 0 && _hand * across < 0.0;
            _wrong = wrong ? _wrong + dt : 0.0;
            if (_wrong >= Patience) _changing = true;
            if (!wrong) _changing = false;      // it was let past in front, or is wanted here after all

            double fade = dt / FadeSeconds;
            if (!_changing)
            {
                Presence = Math.Min(1.0, Presence + fade);
                return false;
            }
            Presence = Math.Max(0.0, Presence - fade);
            if (Presence > 0.0) return false;
            _hand = -_hand;
            _changing = false;
            _wrong = 0.0;
            return true;
        }

        // A critically damped spring, exact for any step
        private static void Spring(ref double value, ref double speed, double target, double settle, double dt)
        {
            double rate = 2.0 / settle;
            double off = value - target;
            double push = speed + rate * off;
            double fade = Math.Exp(-rate * dt);
            value = target + (off + push * dt) * fade;
            speed = (speed - rate * push * dt) * fade;
        }

        private static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;
    }
}
