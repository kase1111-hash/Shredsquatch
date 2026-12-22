using System;
using Shredsquatch.Art;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A small weight on a spring, carried about by something that moves: the pom-pom on a hat. It is
    /// told where its anchor is, frame by frame, and says how far the weight lags behind. All in the
    /// world's directions, so that the head turning under it does not carry the swing round.
    /// </summary>
    /// <remarks>
    /// Only the anchor's changes of velocity are felt. Each is given to the weight whole, as a knock, and
    /// between knocks the swing is worked out exactly, so it is the same at any frame rate and no long
    /// frame can blow it up. A place alone says nothing until there is one before it.
    /// </remarks>
    public struct HatSpring
    {
        /// <summary>An anchor that is this far off a frame later was put there: no movement (metres).</summary>
        public const float Teleport = 10f;

        private readonly float _frequency;      // radians a second
        private readonly float _damping;        // of critical
        private readonly float _coupling;       // how much of the anchor's change of speed is felt
        private readonly float _maxSpeed;       // metres a second
        private readonly float _reach;          // metres

        private Vec3 _offset, _speed;
        private Vec3 _anchor, _anchorSpeed;
        private int _known;                     // 0 nothing of the anchor, 1 its place, 2 its velocity too

        /// <param name="hertz">Swings a second.</param>
        /// <param name="damping">1 comes to rest without a swing, 0 never does.</param>
        /// <param name="coupling">How much of the anchor's changes of velocity it feels, 0 to 1.</param>
        /// <param name="maxSpeed">The hardest knock it takes, in metres a second.</param>
        /// <param name="reach">How far it can go from its rest, in metres; it gets there ever more slowly.</param>
        public HatSpring(float hertz, float damping, float coupling, float maxSpeed, float reach)
        {
            _frequency = hertz * 2f * MathF.PI;
            _damping = Math.Clamp(damping, 0f, 0.99f);
            _coupling = coupling;
            _maxSpeed = maxSpeed;
            _reach = reach;
            _offset = _speed = _anchor = _anchorSpeed = Vec3.Zero;
            _known = 0;
        }

        /// <summary>How far the weight is from where it rests, never as far as its reach.</summary>
        public Vec3 Swing
        {
            get
            {
                float far = _offset.Length / _reach;
                return _offset * (1f / MathF.Sqrt(1f + far * far));
            }
        }

        /// <summary>The anchor's velocity as last seen; zero after a reset.</summary>
        public Vec3 AnchorSpeed => _anchorSpeed;

        /// <summary>The anchor is here now, dt seconds after the last time. No time moves nothing.</summary>
        public void Step(Vec3 anchor, float dt)
        {
            if (!(dt > 0f)) return;

            Vec3 moved = anchor - _anchor;
            _anchor = anchor;
            if (_known == 0)
            {
                _known = 1;
            }
            else if (moved.Length < Teleport)
            {
                Vec3 speed = moved * (1f / dt);
                if (_known == 2) Knock((_anchorSpeed - speed) * _coupling);
                _anchorSpeed = speed;
                _known = 2;
            }
            Swinging(dt);
        }

        /// <summary>A push, in metres a second.</summary>
        public void Knock(Vec3 speed)
        {
            _speed += speed;
            float fast = _speed.Length;
            if (fast > _maxSpeed) _speed *= _maxSpeed / fast;
        }

        /// <summary>At rest, with the anchor's past forgotten.</summary>
        public void Reset()
        {
            _offset = _speed = _anchorSpeed = Vec3.Zero;
            _known = 0;
        }

        // The damped swing's own solution, dt later
        private void Swinging(float dt)
        {
            float decay = _damping * _frequency, turn = _frequency * MathF.Sqrt(1f - _damping * _damping);
            float left = MathF.Exp(-decay * dt), cos = MathF.Cos(turn * dt), sin = MathF.Sin(turn * dt) / turn;
            Vec3 offset = _offset;
            _offset = (offset * (cos + decay * sin) + _speed * sin) * left;
            _speed = (_speed * (cos - decay * sin) - offset * (_frequency * _frequency * sin)) * left;
        }
    }
}
