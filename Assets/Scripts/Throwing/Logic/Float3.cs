using System;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// A point or a velocity for the throwing rules, which run without the engine: metres (or
    /// metres per second), +Y up, the same axes as the world.
    /// </summary>
    public readonly struct Float3
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        public Float3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static readonly Float3 Zero = new Float3(0f, 0f, 0f);

        public static Float3 operator +(Float3 a, Float3 b) => new Float3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Float3 operator -(Float3 a, Float3 b) => new Float3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Float3 operator *(Float3 a, float k) => new Float3(a.X * k, a.Y * k, a.Z * k);

        public float Length => MathF.Sqrt(X * X + Y * Y + Z * Z);

        /// <summary>Length across the ground, ignoring height.</summary>
        public float FlatLength => MathF.Sqrt(X * X + Z * Z);

        public static float Distance(Float3 a, Float3 b) => (a - b).Length;

        public override string ToString() => "(" + X.ToString("F2") + ", " + Y.ToString("F2") + ", " + Z.ToString("F2") + ")";
    }
}
