using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Which way the nose goes when the board is in a corner, engine-free. Pushing on one face it turns along
    /// that face (TreeBump, WallRules); between two that meet ahead, each of them turns it onto the other, and
    /// the rider stood there for ever. Here both are remembered for a moment, the way out is picked, the one
    /// that slides further past the pair, and the nose is held to it until the board has left them.
    /// Headings are degrees from straight downhill (+z), + toward +x.
    /// </summary>
    public sealed class CornerSwing
    {
        /// <summary>Two faces touched within this many seconds of each other are touched together.</summary>
        public const float Together = 0.12f;
        /// <summary>The way out is kept until one of the two has not been touched for this long (seconds).</summary>
        public const float Keep = 0.4f;
        /// <summary>The nose never swings further than this from straight downhill (degrees).</summary>
        public const float MaxHeading = 80f;

        // Normals closer than this (cosine) are one face
        private const float Same = 0.9995f;

        // A way out that gets the board less of a metre than this for every metre pushed is none
        private const float Shut = 0.2f;

        private float _ax, _az, _bx, _bz;           // the last two faces' normals, a the newer
        private float _aTime = float.NegativeInfinity, _bTime = float.NegativeInfinity;
        private int _side;

        /// <summary>The way out of the corner the board is in: -1, 1, or 0 when it is in none.</summary>
        public int Side => _side;

        public void Reset()
        {
            _aTime = _bTime = float.NegativeInfinity;
            _side = 0;
        }

        /// <summary>
        /// The board at heading touches a face with this normal (toward the rider, any length) at time now
        /// (seconds). True when it is in a corner: turn it by Turn then, not along the one face.
        /// </summary>
        public bool Touch(float heading, float nx, float nz, float now)
        {
            float length = (float)Math.Sqrt(nx * nx + nz * nz);
            if (!(length > 1e-4f)) return _side != 0;
            nx /= length;
            nz /= length;
            if (now - _aTime > Keep || now < _aTime) Reset();

            if (now - _aTime <= Keep && nx * _ax + nz * _az < Same)
            {
                _bx = _ax;
                _bz = _az;
                _bTime = _aTime;
            }
            _ax = nx;
            _az = nz;
            _aTime = now;

            if (now - _bTime > Keep) _side = 0;
            else if (now - _bTime <= Together && (_side == 0 || Slid(_side * MaxHeading) < Shut)) _side = Pick(heading);
            return _side != 0;
        }

        /// <summary>Degrees to turn the board this step (+ clockwise from above), at most rate degrees a second.</summary>
        public float Turn(float heading, float rate, float dt)
        {
            if (_side == 0 || !(dt > 0f)) return 0f;
            float turn = _side * MaxHeading - heading, most = rate * dt;
            return Math.Max(-most, Math.Min(most, turn));
        }

        // The side the board gets further to, or 0 when the faces leave the way it points open
        private int Pick(float heading)
        {
            double yaw = heading * Math.PI / 180.0;
            float fx = (float)Math.Sin(yaw), fz = (float)Math.Cos(yaw);
            if (fx * _ax + fz * _az >= 0f || fx * _bx + fz * _bz >= 0f) return 0;

            float left = Slid(-MaxHeading), right = Slid(MaxHeading);
            if (Math.Abs(left - right) < 0.1f) return heading < 0f ? -1 : 1;
            return left > right ? -1 : 1;
        }

        // How far a step of one metre at heading gets past both faces, sliding along them
        private float Slid(float heading)
        {
            double yaw = heading * Math.PI / 180.0;
            float x = (float)Math.Sin(yaw), z = (float)Math.Cos(yaw);
            for (int k = 0; k < 4; k++)
            {
                float into = x * _ax + z * _az;
                if (into < 0f) { x -= into * _ax; z -= into * _az; }
                into = x * _bx + z * _bz;
                if (into < 0f) { x -= into * _bx; z -= into * _bz; }
            }
            return (float)Math.Sqrt(x * x + z * z);
        }
    }
}
