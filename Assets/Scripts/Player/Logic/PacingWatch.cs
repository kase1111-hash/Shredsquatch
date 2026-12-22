using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Spots a rider who paces to and fro in a pocket closed on its downhill side, engine-free: a fair way
    /// covered, back and forth, and no further down the mountain. The nose is never more than 80 degrees from
    /// downhill, so a board that moves always gets down unless something shuts every way on, however wide the
    /// pocket is. Going one way along a long wall is not pacing: its end may be the way out.
    /// </summary>
    public struct PacingWatch
    {
        /// <summary>Pacing: at least this long (s)...</summary>
        public const float Seconds = 8f;
        /// <summary>...and this far (m) covered, turning back and forth...</summary>
        public const float Covered = 7f;
        /// <summary>...with less than this (m) of it downhill or up.</summary>
        public const float Down = 1f;

        // Further from where it began than this share of the way covered is going somewhere
        private const float Somewhere = 0.5f;

        private float _x, _z, _lastX, _lastZ, _time, _covered;
        private bool _on;

        public void Clear() => _on = false;

        /// <summary>The world moved: where the rider was moves with it.</summary>
        public void Shift(float dx, float dz)
        {
            _x += dx;
            _z += dz;
            _lastX += dx;
            _lastZ += dz;
        }

        /// <summary>One frame of a rider free to ride. True while they are pacing.</summary>
        public bool Tick(float x, float z, float dt)
        {
            if (!_on || !(Math.Abs(z - _z) < Down))
            {
                _on = true;
                _x = _lastX = x;
                _z = _lastZ = z;
                _time = _covered = 0f;
                return false;
            }

            _covered += Length(x - _lastX, z - _lastZ);
            _lastX = x;
            _lastZ = z;
            if (dt > 0f) _time += dt;
            return _time >= Seconds && _covered >= Covered && Length(x - _x, z - _z) < Somewhere * _covered;
        }

        private static float Length(float x, float z) => (float)Math.Sqrt(x * x + z * z);
    }
}
