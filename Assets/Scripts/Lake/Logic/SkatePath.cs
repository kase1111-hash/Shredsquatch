using System;

namespace Shredsquatch.Lake
{
    /// <summary>
    /// A closed line on the ice that skaters go round, in metres about its own middle, known by the distance along
    /// it. Sampled once from its shape and read without trigonometry or allocation after.
    /// </summary>
    public sealed class SkatePath
    {
        private const int Samples = 192;

        private readonly float[] _x = new float[Samples + 1], _z = new float[Samples + 1];
        private readonly float[] _at = new float[Samples + 1], _yaw = new float[Samples + 1], _bend = new float[Samples + 1];

        public float Length { get; }

        /// <summary>How far it goes from its middle, across and along (m).</summary>
        public float HalfWidth { get; }
        public float HalfLength { get; }

        private SkatePath(Func<float, (float X, float Z)> shape)
        {
            for (int i = 0; i <= Samples; i++)
            {
                (_x[i], _z[i]) = shape(2f * MathF.PI * (i % Samples) / Samples);
                HalfWidth = Math.Max(HalfWidth, Math.Abs(_x[i]));
                HalfLength = Math.Max(HalfLength, Math.Abs(_z[i]));
                if (i > 0) _at[i] = _at[i - 1] + MathF.Sqrt((_x[i] - _x[i - 1]) * (_x[i] - _x[i - 1]) + (_z[i] - _z[i - 1]) * (_z[i] - _z[i - 1]));
            }
            Length = _at[Samples];
            for (int i = 0; i <= Samples; i++)
            {
                int a = (i + Samples - 1) % Samples, b = (i + 1) % Samples;
                _yaw[i] = MathF.Atan2(_x[b] - _x[a], _z[b] - _z[a]);
            }
            for (int i = 0; i <= Samples; i++)
            {
                int a = (i + Samples - 1) % Samples, b = (i + 1) % Samples;
                _bend[i] = SkaterRules.Wrap(_yaw[b] - _yaw[a]) / (2f * Length / Samples);
            }
        }

        /// <summary>A plain oval: once round, this far across and along.</summary>
        public static SkatePath Oval(float halfWidth, float halfLength)
        {
            return new SkatePath(t => (halfWidth * MathF.Sin(t), halfLength * MathF.Cos(t)));
        }

        /// <summary>A figure eight: two rings of this radius, one uphill of the other, crossing in the middle where the way along it starts.</summary>
        public static SkatePath Eight(float radius)
        {
            // The first ring clockwise from the crossing, the second the other way round
            return new SkatePath(t => t < MathF.PI
                ? (radius * MathF.Sin(2f * t), radius * (1f - MathF.Cos(2f * t)))
                : (radius * MathF.Sin(2f * t), -radius * (1f - MathF.Cos(2f * t))));
        }

        /// <summary>A snake that goes along and comes back: waves of this height either side of an oval.</summary>
        public static SkatePath Snake(float halfWidth, float halfLength, float wave)
        {
            return new SkatePath(t =>
            {
                float r = 1f + wave * MathF.Cos(4f * t);
                return (halfWidth * r / (1f + wave) * MathF.Sin(t), halfLength * r / (1f + wave) * MathF.Cos(t));
            });
        }

        /// <summary>The place this far along it: where, which way it goes there, and how it bends (1/m, positive to the right).</summary>
        public void At(float s, out float x, out float z, out float yaw, out float bend)
        {
            s %= Length;
            if (s < 0f) s += Length;
            int i = Math.Min(Samples - 1, (int)(s / Length * Samples));
            while (i > 0 && _at[i] > s) i--;
            while (i < Samples - 1 && _at[i + 1] < s) i++;
            float t = (s - _at[i]) / Math.Max(1e-5f, _at[i + 1] - _at[i]);
            x = _x[i] + (_x[i + 1] - _x[i]) * t;
            z = _z[i] + (_z[i + 1] - _z[i]) * t;
            yaw = SkaterRules.Wrap(_yaw[i] + SkaterRules.Wrap(_yaw[i + 1] - _yaw[i]) * t);
            bend = _bend[i] + (_bend[i + 1] - _bend[i]) * t;
        }
    }
}
