using System;

namespace Shredsquatch.Film
{
    /// <summary>
    /// How high over the mountain one of the two is. On the snow it goes with it, off a hop it goes up from
    /// however fast the snow was falling away already, and where the ground drops out from under it, it
    /// flies. A softer gravity than the game's: they have all the time in the world.
    /// </summary>
    public sealed class SasquatchFilmFlight
    {
        public const double Gravity = 13;

        // Off the ground once something thrown from the last of it would be this far over it (m)
        private const double LiftOff = 0.45;
        private const double MostRate = 30;         // m/s the snow is taken to rise or fall by
        private const double FollowSeconds = 0.1;

        private double _speed, _rate, _free, _freeSpeed;
        private bool _placed;
        private bool _fresh;            // just put down on the snow: the way it goes is not known yet

        public double Height { get; private set; }
        public bool Grounded { get; private set; } = true;
        public double AirTime { get; private set; }
        public bool TookOff { get; private set; }
        public bool Landed { get; private set; }

        /// <summary>m/s to be pushed up with to be this long in the air over snow that goes on as it is.</summary>
        public static double PushFor(double seconds) => 0.5 * Gravity * seconds;

        public void Reset()
        {
            _placed = false;
            _speed = _rate = 0;
            Grounded = true;
            AirTime = 0;
            TookOff = Landed = false;
        }

        /// <summary>The world has moved up by this much.</summary>
        public void Shift(double up)
        {
            Height += up;
            _free += up;
        }

        public void Step(double floor, double push, double dt)
        {
            TookOff = Landed = false;
            if (!_placed)
            {
                _placed = true;
                Height = _free = floor;
                _fresh = true;
                return;
            }
            if (!(dt > 0)) return;

            if (!Grounded)
            {
                AirTime += dt;
                _speed -= Gravity * dt;
                Height += _speed * dt;
                if (Height > floor) return;
                Landed = true;
                Grounded = true;
                Height = floor;
                _fresh = true;
                return;
            }

            double rate = Math.Max(-MostRate, Math.Min(MostRate, (floor - Height) / dt));
            if (_fresh)
            {
                _fresh = false;
                _rate = _freeSpeed = rate;
                Height = _free = floor;
            }
            _rate = SasquatchFilmEase.Toward(_rate, rate, 1 / FollowSeconds, dt);
            if (push > 0)
            {
                // Off the uphill side of a bump, no higher than off the flat
                TakeOff(Math.Min(_rate, 1) + push, floor);
                return;
            }

            _freeSpeed -= Gravity * dt;
            _free += _freeSpeed * dt;
            if (_free - floor > LiftOff)
            {
                TakeOff(_freeSpeed, Math.Max(floor, Math.Min(Height + _freeSpeed * dt, _free)));
                return;
            }
            Height = floor;
            if (floor < _free) return;
            _free = floor;
            _freeSpeed = _rate;
        }

        private void TakeOff(double speed, double from)
        {
            TookOff = true;
            Grounded = false;
            AirTime = 0;
            Height = from;
            _speed = speed;
        }
    }
}
