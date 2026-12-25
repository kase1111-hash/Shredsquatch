using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>What is below an owl in the air and in its way.</summary>
    public struct OwlAir
    {
        /// <summary>The snow under it and a little way ahead (false: not loaded, it holds its height).</summary>
        public bool HasGround;
        public float Ground;
        public float GroundAhead;

        /// <summary>Something solid on the way it flies, and to its left and its right.</summary>
        public bool Blocked;
        public bool LeftBlocked;
        public bool RightBlocked;
    }

    /// <summary>
    /// An owl's flight: off its seat with a few deep slow beats, down to just over the snow, and
    /// away in long glides with a beat or two between them, round what is in its way. Positions
    /// are the world's, in metres; Heading is radians about +Y from +Z. No engine, no sound.
    /// </summary>
    public sealed class OwlFlight
    {
        private float _phase;
        private float _strength;
        private float _turn;
        private int _dodge;

        public float X { get; private set; }
        public float Y { get; private set; }
        public float Z { get; private set; }
        public float Heading { get; private set; }

        /// <summary>Its pace across the snow and up (+) or down.</summary>
        public float Speed { get; private set; }
        public float Rise { get; private set; }

        /// <summary>Seconds since it let go.</summary>
        public float Time { get; private set; }

        /// <summary>The wings over level, the way it climbs, and how far over it leans (+ right), radians.</summary>
        public float Wing { get; private set; }
        public float Climb => Math.Clamp(MathF.Atan2(Rise, Math.Max(Speed, 4f)), -0.7f, 0.6f);
        public float Bank { get; private set; }

        public float VelocityX => MathF.Sin(Heading) * Speed;
        public float VelocityZ => MathF.Cos(Heading) * Speed;

        public void Start(float x, float y, float z, float heading)
        {
            X = x;
            Y = y;
            Z = z;
            Heading = OwlBrain.Wrap(heading);
            Speed = OwlRules.StartSpeed;
            Rise = 0.6f;
            Time = 0f;
            Bank = 0f;
            Wing = 0.5f;
            _phase = 0.2f;
            _strength = 1f;
            _turn = 0f;
            _dodge = 0;
        }

        /// <summary>The world moved (CourseOrigin): so does the owl.</summary>
        public void Shift(float dy, float dz)
        {
            Y += dy;
            Z += dz;
        }

        public void Step(float dt, in OwlAir air)
        {
            if (!(dt > 0f)) return;
            Time += dt;
            Speed = Math.Min(OwlRules.TopSpeed, Speed + OwlRules.Accel * dt);

            Steer(dt, air);
            Height(dt, air);
            Beat(dt);

            X += VelocityX * dt;
            Y += Rise * dt;
            Z += VelocityZ * dt;

            // Never into the snow, whatever the slope does
            if (air.HasGround && Y < air.Ground + 0.5f) Y = air.Ground + 0.5f;
        }

        // Straight on; round a tree by the side that is free, and the same side until it is past
        private void Steer(float dt, in OwlAir air)
        {
            float want = 0f;
            if (air.Blocked)
            {
                if (_dodge == 0) _dodge = air.RightBlocked && !air.LeftBlocked ? -1 : 1;
                want = _dodge * OwlRules.TurnRate;
            }
            else
            {
                _dodge = 0;
            }
            _turn += (want - _turn) * (1f - MathF.Exp(-7f * dt));
            Heading = OwlBrain.Wrap(Heading + _turn * dt);
            Bank = 0.55f * _turn / OwlRules.TurnRate;
        }

        private void Height(float dt, in OwlAir air)
        {
            float want = 0f;
            if (air.HasGround)
            {
                float over = Time < OwlRules.LaterAfter ? OwlRules.LowHeight : OwlRules.LaterHeight;
                float ground = Math.Max(air.Ground, air.GroundAhead);

                // The slope falls away under it: it keeps its height over the snow, not over the sea
                float slope = (air.GroundAhead - air.Ground) / Math.Max(1f, OwlRules.LookAhead) * Speed;
                want = slope + (ground + over - Y) * 1.3f;
                if (air.Blocked && air.LeftBlocked && air.RightBlocked) want = OwlRules.ClimbMost;

                // Nothing sinks faster than the hill does and a good dive besides
                want = Math.Clamp(want, slope - OwlRules.SinkMost, slope + OwlRules.ClimbMost);
            }
            Rise += (want - Rise) * (1f - MathF.Exp(-4.5f * dt));
        }

        // Deep beats leaving, then glides with a few beats between them; it beats while it climbs too
        private void Beat(float dt)
        {
            bool beats = Time < OwlRules.FirstBeats || Rise > 1.5f;
            if (!beats)
            {
                float along = (Time - OwlRules.FirstBeats) % (OwlRules.GlideSeconds + OwlRules.BeatSeconds);
                beats = along > OwlRules.GlideSeconds;
            }

            _strength += ((beats ? 1f : 0f) - _strength) * (1f - MathF.Exp(-6f * dt));
            _phase += OwlRules.BeatRate * dt;
            _phase -= MathF.Floor(_phase);

            // Down quicker than up
            float turn = _phase < 0.42f ? _phase / 0.42f * 0.5f : 0.5f + (_phase - 0.42f) / 0.58f * 0.5f;
            Wing = OwlRules.GlideAngle + (OwlRules.BeatAngle * MathF.Cos(2f * MathF.PI * turn) + 0.05f) * _strength;
        }
    }
}
