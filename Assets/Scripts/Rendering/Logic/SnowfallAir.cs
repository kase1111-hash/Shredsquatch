using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The air the flakes are in, engine-free: how far each kind has fallen and been blown, where that
    /// puts its box round the eye, and how fast it goes past. Everything is kept along the course and
    /// always within one box, so a run of any length, a world moved under the rider and a rider put
    /// down somewhere else all leave the air as full of snow as it was. Allocates nothing once made.
    /// </summary>
    public sealed class SnowfallAir
    {
        // How far each kind has drifted in all, kept within its own box
        private readonly double[] _x = new double[SnowfallRules.Kinds];
        private readonly double[] _y = new double[SnowfallRules.Kinds];
        private readonly double[] _z = new double[SnowfallRules.Kinds];
        private readonly float[] _side = new float[SnowfallRules.Kinds];
        private readonly float[] _height = new float[SnowfallRules.Kinds];
        private readonly float[] _ahead = new float[SnowfallRules.Kinds];
        private readonly Vec3[] _past = new Vec3[SnowfallRules.Kinds];

        private double _eyeX, _eyeY, _eyeZ;
        private bool _hasEye;
        private double _clock;

        /// <summary>The eye's own speed, m/s along the course; none after it has been put down somewhere else.</summary>
        public Vec3 EyeVelocity { get; private set; }

        /// <summary>The clock the flakes sway and turn by, 0 to 1 of SnowfallRules.ClockSeconds.</summary>
        public float Clock => (float)(_clock / SnowfallRules.ClockSeconds);

        /// <summary>The boxes for a screen of this aspect. Call it before the first Step, and when the screen changes.</summary>
        public void Shape(float aspect)
        {
            for (int i = 0; i < SnowfallRules.Kinds; i++)
                SnowfallRules.Box(aspect, SnowfallRules.Of((SnowKind)i).Depth, out _side[i], out _height[i], out _ahead[i]);
        }

        public float Side(int kind) => _side[kind];
        public float Height(int kind) => _height[kind];

        /// <summary>From the eye to the middle of a kind's box, m, for a view along forward.</summary>
        public Vec3 Offset(int kind, Vec3 forward) => forward * _ahead[kind];

        /// <summary>How a kind goes past the eye, m/s: its fall and the wind, less what the eye does.</summary>
        public Vec3 Past(int kind) => _past[kind];

        /// <summary>The next Step's eye has not travelled there from the last: a run starts, the title.</summary>
        public void Cut() => _hasEye = false;

        /// <summary>
        /// dt seconds on, with the eye at a place along the course, the wind blowing windX m/s to the
        /// right and so much of a storm (0-1). With dt 0 nothing falls and the eye may still move.
        /// </summary>
        public void Step(float dt, double eyeX, double eyeY, double eyeZ, float windX, float storm)
        {
            if (!(dt > 0f)) dt = 0f;
            if (!_hasEye) EyeVelocity = Vec3.Zero;
            else if (dt > 0f)
            {
                var speed = new Vec3((float)((eyeX - _eyeX) / dt), (float)((eyeY - _eyeY) / dt), (float)((eyeZ - _eyeZ) / dt));
                const float Fastest = SnowfallRules.FastestCamera;
                EyeVelocity = speed.X * speed.X + speed.Y * speed.Y + speed.Z * speed.Z < Fastest * Fastest ? speed : Vec3.Zero;
            }
            if (dt > 0f || !_hasEye)
            {
                _eyeX = eyeX;
                _eyeY = eyeY;
                _eyeZ = eyeZ;
                _hasEye = true;
            }

            _clock = (_clock + dt) % SnowfallRules.ClockSeconds;
            for (int i = 0; i < SnowfallRules.Kinds; i++)
            {
                ref readonly SnowfallRules.Kind kind = ref SnowfallRules.Of((SnowKind)i);
                float fall = kind.Fall + (kind.StormFall - kind.Fall) * storm;
                float vx = windX + EyeVelocity.X * kind.Drag;
                float vy = -fall + EyeVelocity.Y * kind.Drag;
                float vz = EyeVelocity.Z * kind.Drag;
                _x[i] = Keep(_x[i] + (double)vx * dt, _side[i]);
                _y[i] = Keep(_y[i] + (double)vy * dt, _height[i]);
                _z[i] = Keep(_z[i] + (double)vz * dt, _side[i]);
                _past[i] = new Vec3(vx - EyeVelocity.X, vy - EyeVelocity.Y, vz - EyeVelocity.Z);
            }
        }

        /// <summary>How far round its box a kind has come, each 0-1, for the box's middle at offset from an eye at a place along the course.</summary>
        public Vec3 Phase(int kind, double eyeX, double eyeY, double eyeZ, Vec3 offset)
        {
            return new Vec3(
                SnowfallRules.Phase(_x[kind], eyeX + offset.X, _side[kind]),
                SnowfallRules.Phase(_y[kind], eyeY + offset.Y, _height[kind]),
                SnowfallRules.Phase(_z[kind], eyeZ + offset.Z, _side[kind]));
        }

        private static double Keep(double drift, double side) => side > 0.0 ? drift - Math.Floor(drift / side) * side : 0.0;
    }
}
