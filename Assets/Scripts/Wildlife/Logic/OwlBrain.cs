using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>What an owl is doing.</summary>
    public enum OwlState
    {
        Gone,
        Perched,
        Flying
    }

    /// <summary>What happened to an owl during one step of its brain (several may happen at once).</summary>
    [Flags]
    public enum OwlSignal
    {
        None = 0,
        Noticed = 1,    // it has seen the rider: its head comes round
        Hooted = 2,
        Flew = 4        // it has made up its mind, and opens its wings
    }

    /// <summary>What an owl on its seat knows of the world this frame.</summary>
    public struct OwlSenses
    {
        /// <summary>The rider seen from the owl, and the rider's velocity across the snow.</summary>
        public float RiderX, RiderY, RiderZ;
        public float RiderVelocityX, RiderVelocityZ;

        /// <summary>From the Sasquatch to the owl; float.MaxValue while it is not out.</summary>
        public float SasquatchDistance;

        /// <summary>Hit by a throw, or one landed close by, or its seat has gone from under it.</summary>
        public bool Startled;

        /// <summary>Dusk or night.</summary>
        public bool Dark;

        /// <summary>The run is over: it only sits and looks about.</summary>
        public bool Coasting;
    }

    /// <summary>
    /// One owl's mind on its seat: where it looks, when it blinks, hoots, shuffles round and goes.
    /// The head moves in quick turns with stillness between them, as an owl's does. Angles are
    /// radians about +Y from +Z in the world. Everything it rolls comes from its seed.
    /// </summary>
    public sealed class OwlBrain
    {
        private uint _random = 1u;
        private OwlKind _kind;
        private bool _noticed;
        private bool _callsByDay;
        private float _look;            // the head from the body's front, now and where it is turning to
        private float _lookTo;
        private float _tilt;
        private float _tiltTo;
        private float _pitch;
        private float _lookIn;
        private float _blinkIn;
        private float _blinkFor = -1f;
        private bool _again;
        private float _bodyTo;
        private bool _shuffling;
        private float _shuffledFor;
        private float _hootIn;
        private float _hootedFor = -1f;

        public OwlState State { get; private set; } = OwlState.Gone;
        public float StateTime { get; private set; }

        /// <summary>The way its body faces.</summary>
        public float Yaw { get; private set; }

        /// <summary>The way its face is turned, in the world.</summary>
        public float FaceYaw => Yaw + _look;

        /// <summary>It is watching the rider.</summary>
        public bool Watching => _noticed;

        public void Start(OwlKind kind, float yaw, uint seed)
        {
            _random = seed != 0u ? seed : 1u;
            _kind = kind;
            Yaw = Wrap(yaw);
            _noticed = false;
            _callsByDay = Next() < OwlRules.DayHootShare;
            _look = _lookTo = Range(-1.2f, 1.2f);
            _tilt = _tiltTo = _pitch = 0f;
            _lookIn = Range(0.3f, OwlRules.LookMax);
            _blinkIn = Range(0.5f, OwlRules.BlinkMax);
            _blinkFor = -1f;
            _again = false;
            _shuffling = false;
            _shuffledFor = 0f;
            _hootIn = Range(OwlRules.FirstHootMin, OwlRules.FirstHootMax);
            _hootedFor = -1f;
            State = OwlState.Perched;
            StateTime = 0f;
        }

        public void Leave()
        {
            State = OwlState.Gone;
            StateTime = 0f;
        }

        /// <summary>One frame. In the air it only keeps the time: OwlFlight does the rest.</summary>
        public OwlSignal Step(float dt, in OwlSenses senses)
        {
            if (State == OwlState.Gone || !(dt > 0f)) return OwlSignal.None;
            StateTime += dt;
            Blink(dt);
            if (State == OwlState.Flying) return OwlSignal.None;

            if (!senses.Coasting && Goes(senses))
            {
                State = OwlState.Flying;
                StateTime = 0f;
                return OwlSignal.Flew;
            }

            float distance = MathF.Sqrt(senses.RiderX * senses.RiderX + senses.RiderZ * senses.RiderZ);
            OwlSignal signal = OwlSignal.None;
            bool sees = !senses.Coasting && distance < OwlRules.WatchRange;
            if (sees && !_noticed)
            {
                signal |= OwlSignal.Noticed;
                _lookIn = 0f;
            }
            _noticed = sees;

            Look(dt, senses, distance);
            Shuffle(dt);
            if (!senses.Coasting && Hoot(dt, distance, senses.Dark)) signal |= OwlSignal.Hooted;
            return signal;
        }

        private static bool Goes(in OwlSenses senses)
        {
            return senses.Startled
                || senses.SasquatchDistance < OwlRules.SasquatchRange
                || OwlRules.RiderFlushes(-senses.RiderX, -senses.RiderZ, senses.RiderVelocityX, senses.RiderVelocityZ);
        }

        private void Look(float dt, in OwlSenses senses, float distance)
        {
            _lookIn -= dt;
            if (_lookIn <= 0f)
            {
                if (_noticed)
                {
                    float to = Wrap(MathF.Atan2(senses.RiderX, senses.RiderZ) - Yaw);
                    _lookIn = OwlRules.WatchStep;
                    if (MathF.Abs(to) > OwlRules.NeckMost && !_shuffling)
                    {
                        // Its neck goes no further: the feet follow
                        _shuffling = true;
                        _shuffledFor = 0f;
                        _bodyTo = Yaw + to * 0.85f;
                    }
                    _lookTo = Math.Clamp(to, -OwlRules.NeckMost, OwlRules.NeckMost);
                    _pitch = Math.Clamp(MathF.Atan2(senses.RiderY, Math.Max(distance, 1f)), -0.7f, 0.4f);
                    if (Next() < 0.12f) _tiltTo = _tiltTo != 0f ? 0f : Range(0.35f, 0.6f) * (Next() < 0.5f ? -1f : 1f);
                }
                else
                {
                    _lookIn = Range(OwlRules.LookMin, OwlRules.LookMax);
                    _lookTo = Range(-1.7f, 1.7f);
                    _tiltTo = Next() < 0.25f ? Range(-0.45f, 0.45f) : 0f;
                    _pitch = 0f;
                }
            }
            _look = Toward(_look, _lookTo, OwlRules.HeadSpeed * dt);
            _tilt = Toward(_tilt, _tiltTo, 4f * dt);
        }

        // Round on its seat in small steps; the face stays on what it was looking at
        private void Shuffle(float dt)
        {
            if (!_shuffling) return;
            _shuffledFor += dt;
            float left = Wrap(_bodyTo - Yaw);
            float step = Math.Clamp(left, -OwlRules.ShuffleSpeed * dt, OwlRules.ShuffleSpeed * dt);
            Yaw = Wrap(Yaw + step);
            _look = Math.Clamp(Wrap(_look - step), -OwlRules.NeckMost, OwlRules.NeckMost);
            _lookTo = Math.Clamp(Wrap(_lookTo - step), -OwlRules.NeckMost, OwlRules.NeckMost);
            if (MathF.Abs(left) < 0.02f) _shuffling = false;
        }

        private void Blink(float dt)
        {
            if (_blinkFor >= 0f)
            {
                _blinkFor += dt;
                if (_blinkFor < OwlRules.BlinkSeconds) return;
                _blinkFor = -1f;

                // Now and then twice
                _blinkIn = _again ? 0.12f : Range(OwlRules.BlinkMin, OwlRules.BlinkMax);
                _again = false;
                return;
            }

            _blinkIn -= dt;
            if (_blinkIn > 0f) return;
            _blinkFor = 0f;
            _again = !_again && Next() < 0.2f;
        }

        private bool Hoot(float dt, float distance, bool dark)
        {
            if (_hootedFor >= 0f && (_hootedFor += dt) > 1.1f) _hootedFor = -1f;
            if (_kind != OwlKind.Brown || (!dark && !_callsByDay)) return false;
            if (distance < OwlRules.HootNear || distance > OwlRules.HootFar) return false;

            _hootIn -= dt;
            if (_hootIn > 0f) return false;
            _hootIn = dark ? Range(OwlRules.DarkHootMin, OwlRules.DarkHootMax) : Range(OwlRules.DayHootMin, OwlRules.DayHootMax);
            _hootedFor = 0f;
            return true;
        }

        /// <summary>The pose of an owl on its seat, and of its first moment off it. Climb, bank and the wings are the flight's.</summary>
        public OwlMotion Motion
        {
            get
            {
                var motion = new OwlMotion
                {
                    LookYaw = _look,
                    LookTilt = _tilt,
                    LookPitch = _noticed ? _pitch : 0f,
                    Blink = _blinkFor < 0f ? 0f : MathF.Min(1f, 1.9f * MathF.Sin(MathF.PI * Math.Clamp(_blinkFor / OwlRules.BlinkSeconds, 0f, 1f)))
                };

                if (State == OwlState.Flying)
                {
                    motion.Fly = Math.Clamp((StateTime - 0.06f) / (OwlRules.SpreadSeconds - 0.06f), 0f, 1f);
                    motion.Crouch = Math.Clamp(1f - MathF.Abs(StateTime - 0.09f) / 0.09f, 0f, 1f);
                    return motion;
                }

                // Up and down on its feet as it shuffles, and a deep bow into every hoot
                if (_shuffling) motion.Crouch = 0.5f + 0.5f * MathF.Sin(_shuffledFor * 26f);
                else if (_hootedFor >= 0f) motion.Crouch = 0.8f * MathF.Sin(MathF.PI * Math.Clamp(_hootedFor / 1.1f, 0f, 1f));
                return motion;
            }
        }

        private static float Toward(float from, float to, float most)
        {
            float by = to - from;
            return MathF.Abs(by) <= most ? to : from + MathF.Sign(by) * most;
        }

        /// <summary>An angle as -pi to pi.</summary>
        public static float Wrap(float angle)
        {
            const float round = 2f * MathF.PI;
            angle %= round;
            if (angle > MathF.PI) angle -= round;
            else if (angle < -MathF.PI) angle += round;
            return angle;
        }

        private float Range(float from, float to)
        {
            return from + (to - from) * Next();
        }

        // xorshift32: the same seed, the same owl
        private float Next()
        {
            uint x = _random;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _random = x;
            return (x >> 8) * (1f / 16777216f);
        }
    }
}
