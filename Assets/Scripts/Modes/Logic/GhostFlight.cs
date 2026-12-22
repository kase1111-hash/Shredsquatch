using System;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The ghost's height. It rides whatever is under it, is thrown up off a jump's lip as a rider is,
    /// flies off an edge the ground falls away from faster than it can, and comes down where the ground
    /// comes up to meet it. What stands in its way it goes through: a floor that is suddenly far over it
    /// is a wall. None of this ever holds it up; how far down the slope it is comes from its pace alone.
    /// Engine-free.
    /// </summary>
    public sealed class GhostFlight
    {
        /// <summary>The rider's own (SnowboardPhysics), m/s².</summary>
        public const double Gravity = 20.0;

        /// <summary>A floor this much higher than the ghost is not ridden up onto (m).</summary>
        public const double MostStepUp = 1.2;

        /// <summary>No jump goes higher than this over its lip (m): the ghost must not leave the view.</summary>
        public const double MostJump = 5.0;

        // Off the ground once a body thrown from the last of it would be this far over it (m). Less, and
        // it would hop over every ripple
        private const double LiftOff = 0.6;

        private const double MostFall = 40.0;       // m/s
        private const double FollowSeconds = 0.08;  // the ground's own rise and fall, smoothed over this
        private const double KerbStep = 0.1;        // m the floor steps by at once: it is drawn easing over it...
        private const double KerbSeconds = 0.07;    // ...in about twice this

        private double _speed;          // m/s up: its own in the air, the ground's under it on the snow
        private double _freeHeight;     // on the snow: where it would be, had it kept going the way the ground last went
        private double _freeSpeed;
        private double _kerb;           // m the ghost is drawn off its height while it eases over a step
        private double _rise;           // m/s the floor last went up by
        private bool _fresh;            // just put down on the snow: the way the ground goes is not known yet
        private bool _placed;

        /// <summary>The height of its board (m, in the world).</summary>
        public double Height { get; private set; }

        /// <summary>Where it is drawn (m): its height, but for the moment it takes to come up onto a deck's edge.</summary>
        public double Drawn => Height + _kerb;

        public bool Grounded { get; private set; } = true;

        /// <summary>Seconds in the air so far, or that the last flight took.</summary>
        public double AirTime { get; private set; }

        /// <summary>It left the ground this step.</summary>
        public bool TookOff { get; private set; }

        /// <summary>It came down this step.</summary>
        public bool Landed { get; private set; }

        /// <summary>The next Step stands it on the floor it is given.</summary>
        public void Reset()
        {
            _placed = false;
            _kerb = 0.0;
            Grounded = true;
            AirTime = 0.0;
            TookOff = false;
            Landed = false;
        }

        /// <summary>The world has moved up by this much, and the ghost with it.</summary>
        public void Shift(double up)
        {
            Height += up;
            _freeHeight += up;
        }

        /// <summary>How high a jump off a lip that adds this much to a plain hop's height goes (m).</summary>
        public static double JumpHeight(double hop, double bonus) => Math.Min(MostJump, hop + Math.Max(0.0, bonus));

        /// <summary>
        /// The floor to ride of the two there are at a place: the snow, and something built over it (a deck,
        /// a roof), when there is any and it is not a wall to a ghost at this height.
        /// </summary>
        public static double Floor(double height, double snow, bool anyBuilt, double built)
        {
            return anyBuilt && built > snow && built <= height + MostStepUp ? built : snow;
        }

        /// <summary>
        /// One frame on, over this floor (m, in the world). jump: it crossed a lip that throws it this
        /// high (m), or 0.
        /// </summary>
        public void Step(double floor, double jump, double dt)
        {
            TookOff = false;
            Landed = false;
            if (!_placed)
            {
                _placed = true;
                Stand(floor);
                return;
            }
            if (!(dt > 0.0)) return;
            _kerb *= Math.Exp(-dt / KerbSeconds);

            if (Grounded)
            {
                if (jump > 0.0)
                {
                    Height = Math.Max(Height, floor);
                    // Thrown no slower than the deck was already carrying it up
                    TakeOff(Math.Max(Math.Sqrt(2.0 * Gravity * jump), Math.Min(_speed, Math.Sqrt(2.0 * Gravity * MostJump))));
                    return;
                }

                _freeSpeed = Math.Max(-MostFall, _freeSpeed - Gravity * dt);
                _freeHeight += _freeSpeed * dt;
                double rise = Math.Abs(floor - Height) < MostStepUp ? (floor - Height) / dt : 0.0;
                if (!_fresh && _freeHeight - floor > LiftOff)
                {
                    // It goes on from where it was, no lower than the way it was going would have it
                    Height = Math.Max(floor, Math.Min(Height + _freeSpeed * dt, _freeHeight));
                    TakeOff(_freeSpeed);
                    return;
                }

                double step = floor - (Height + _speed * dt);
                if (!_fresh && Math.Abs(step) > KerbStep) _kerb -= step;

                // A step is not a slope: only what the ground does for two frames running throws it
                double lasting = rise * _rise > 0.0 ? (Math.Abs(rise) < Math.Abs(_rise) ? rise : _rise) : 0.0;
                _rise = rise;
                double ground = _fresh ? rise : _speed + (lasting - _speed) * (1.0 - Math.Exp(-dt / FollowSeconds));
                Height = floor;
                _speed = Math.Max(-MostFall, Math.Min(MostFall, ground));
                if (_fresh || floor >= _freeHeight)
                {
                    _freeHeight = floor;
                    _freeSpeed = _speed;
                }
                _fresh = false;
                return;
            }

            AirTime += dt;
            _speed = Math.Max(-MostFall, _speed - Gravity * dt);
            Height += _speed * dt;
            if (Height > floor) return;

            Landed = true;
            Stand(floor);
        }

        private void TakeOff(double speed)
        {
            Grounded = false;
            TookOff = true;
            AirTime = 0.0;
            _speed = speed;
        }

        private void Stand(double floor)
        {
            Grounded = true;
            Height = floor;
            _speed = 0.0;
            _rise = 0.0;
            _freeHeight = floor;
            _freeSpeed = 0.0;
            _fresh = true;
        }
    }
}
