using System;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Where the ghost is drawn, from the rider: beside them, as far down the slope as its pace has it
    /// (GhostGap), in sight whichever way the view faces (GhostView), and never on top of them. That comes
    /// last and always holds: there is an oval round the rider, longer than it is wide, that the ghost is
    /// not let into, so where it has to cross in front it goes well ahead. Engine-free.
    /// </summary>
    public sealed class GhostPlace
    {
        /// <summary>Half the width and half the length of the rider's own room (m).</summary>
        public const double ClearAcross = 2.6, ClearAhead = 6.5;

        /// <summary>The most it is ever drawn further ahead than its pace has it (m), to be seen or to keep clear.</summary>
        public const double MostExtra = 12.0;

        /// <summary>
        /// Never drawn further than this from the rider (m), across and ahead together: with the view turned
        /// across the hill, keeping in sight would carry a far ghost away to the side.
        /// </summary>
        public const double MostAway = GhostGap.Far + 1.0;

        private const double Settle = 0.3;          // seconds for a change of place to be most of the way there
        private const double SideSettle = 0.5;
        private const double LagSeconds = 0.12;     // it follows the rider's own moves across this much late...
        private const double MostLag = 0.8;         // ...by no more than this (m), or it would look bolted on
        private const double WeaveAcross = 0.22;    // it carves a little of its own (m)
        private const double WeaveRate = 1.5;       // radians a second
        private const double WeaveSpeed = 6.0;      // m/s at which it does so fully

        private double _across;
        private double _acrossSpeed;
        private double _extra;
        private double _extraSpeed;
        private double _riderX;
        private double _weave;
        private bool _placed;

        /// <summary>Metres across from the rider, + toward +x.</summary>
        public double Across { get; private set; }

        /// <summary>Metres down the slope from the rider.</summary>
        public double Ahead { get; private set; }

        /// <summary>The next Step puts it in its place at once.</summary>
        public void Reset()
        {
            _placed = false;
            _weave = 0.0;
        }

        /// <summary>
        /// One frame on. gap: the true one (m); across: where beside the rider it should ride (GhostSide);
        /// riderX: where the rider is, across the course; speed: the ghost's (m/s).
        /// </summary>
        public void Step(double gap, in GhostView view, double across, double riderX, double speed, double dt)
        {
            double drawn = GhostGap.Drawn(gap);
            Solve(drawn, view, across, out double wantAcross, out double wantAhead);
            double wantExtra = wantAhead - drawn;

            if (!_placed)
            {
                _placed = true;
                _across = wantAcross;
                _extra = wantExtra;
                _acrossSpeed = _extraSpeed = 0.0;
                _riderX = riderX;
            }
            else if (dt > 0.0)
            {
                Spring(ref _across, ref _acrossSpeed, wantAcross, SideSettle, dt);
                Spring(ref _extra, ref _extraSpeed, wantExtra, Settle, dt);
                _riderX += (riderX - _riderX) * (1.0 - Math.Exp(-dt / LagSeconds));
                _riderX = Clamp(_riderX, riderX - MostLag, riderX + MostLag);
                _weave += WeaveRate * dt;
            }

            double weave = WeaveAcross * Math.Sin(_weave) * Clamp(speed / WeaveSpeed, 0.0, 1.0);
            double x = _across + (_riderX - riderX) + weave;
            double ahead = drawn + _extra;
            KeepClear(ref x, ref ahead);
            Across = x;
            Ahead = ahead;
        }

        /// <summary>
        /// The place for a ghost this far ahead by its pace: across where it is wanted, moved in as far as
        /// it takes to be in sight, as far ahead as it takes to be clear of the rider there, and no
        /// further from them than MostAway (or than it takes to be seen under them, high in the air).
        /// </summary>
        public static void Solve(double drawn, in GhostView view, double across, out double x, out double ahead)
        {
            double seen = Math.Min(view.LeastAhead(), drawn + MostExtra);
            ahead = Math.Max(drawn, seen);
            x = InSight(view, across, ahead);
            if (IsClear(x, ahead))
            {
                Near(view, across, Math.Max(MostAway, seen), ref x, ref ahead);
                return;
            }

            // Straight ahead at the end of the oval it is always clear, so the nearest clear place is between
            double inside = ahead, outside = ClearAhead;
            for (int i = 0; i < 16; i++)
            {
                double middle = 0.5 * (inside + outside);
                if (IsClear(InSight(view, across, middle), middle)) outside = middle;
                else inside = middle;
            }
            ahead = outside;
            x = InSight(view, across, ahead);
        }

        // Back up the edge of the view until it is within reach: still in sight, and far outside the oval
        private static void Near(in GhostView view, double across, double most, ref double x, ref double ahead)
        {
            if (x * x + ahead * ahead <= most * most) return;
            double inside = 0.0, outside = ahead;
            for (int i = 0; i < 20; i++)
            {
                double middle = 0.5 * (inside + outside);
                double there = InSight(view, across, middle);
                if (there * there + middle * middle > most * most) outside = middle;
                else inside = middle;
            }
            ahead = inside;
            x = InSight(view, across, ahead);
        }

        /// <summary>Whether a place is outside the rider's own room.</summary>
        public static bool IsClear(double x, double ahead) => Room(x, ahead) >= 1.0 - 1e-9;

        // Out of the oval along the line from the rider, so nothing jumps
        private static void KeepClear(ref double x, ref double ahead)
        {
            double room = Room(x, ahead);
            if (room >= 1.0) return;
            if (room < 1e-6)
            {
                ahead = ClearAhead;
                return;
            }
            double k = 1.0 / Math.Sqrt(room);
            x *= k;
            ahead *= k;
        }

        private static double Room(double x, double ahead)
        {
            double a = x / ClearAcross, b = ahead / ClearAhead;
            return a * a + b * b;
        }

        private static double InSight(in GhostView view, double across, double ahead)
        {
            view.Across(ahead, out double left, out double right);
            return Clamp(across, left, right);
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
