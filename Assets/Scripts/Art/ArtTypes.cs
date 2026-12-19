using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>A point or direction in a model's own space (metres, Y up, +Z forward).</summary>
    public struct Vec3
    {
        public float X, Y, Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static readonly Vec3 Zero = new Vec3(0f, 0f, 0f);
        public static readonly Vec3 Up = new Vec3(0f, 1f, 0f);

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float k) => new Vec3(a.X * k, a.Y * k, a.Z * k);

        public float Length => MathF.Sqrt(X * X + Y * Y + Z * Z);

        public Vec3 Normalized()
        {
            float length = Length;
            return length > 1e-9f ? new Vec3(X / length, Y / length, Z / length) : Up;
        }

        public static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vec3 Cross(Vec3 a, Vec3 b)
        {
            return new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        }

        public static Vec3 Lerp(Vec3 a, Vec3 b, float t) => a + (b - a) * t;
    }

    /// <summary>An RGB colour in 0-1 components, as UnityEngine.Color takes them.</summary>
    public struct ArtColor
    {
        public float R, G, B;

        public ArtColor(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static readonly ArtColor Black = new ArtColor(0f, 0f, 0f);

        public bool IsBlack => R <= 0f && G <= 0f && B <= 0f;

        public ArtColor Scaled(float k) => new ArtColor(R * k, G * k, B * k);

        public static ArtColor Lerp(ArtColor a, ArtColor b, float t)
        {
            return new ArtColor(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }
    }

    /// <summary>Small seeded generator, so a model is the same every time it is built.</summary>
    public struct ArtRandom
    {
        private uint _state;

        public ArtRandom(int seed)
        {
            _state = unchecked((uint)seed * 2654435761u) | 1u;
        }

        /// <summary>0 (inclusive) to 1 (exclusive).</summary>
        public float Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (_state >> 8) * (1f / 16777216f);
        }

        public float Range(float min, float max) => min + (max - min) * Next();

        public int Range(int min, int maxExclusive)
        {
            int span = maxExclusive - min;
            return span <= 0 ? min : min + (int)(Next() * span) % span;
        }
    }

    /// <summary>
    /// The triangles of a model that share one surface: one mesh and one material in the game.
    /// Flat shaded, so every triangle has its own three vertices and they share its normal.
    /// </summary>
    public sealed class ArtPart
    {
        public string Name;
        public ArtColor Color;
        public ArtColor Emission;
        public float Smoothness;
        public float Metallic;

        public readonly List<Vec3> Vertices = new List<Vec3>();
        public readonly List<Vec3> Normals = new List<Vec3>();

        public int TriangleCount => Vertices.Count / 3;
    }

    /// <summary>A model as plain data: nothing here needs the engine, so it can be built, tested and drawn anywhere.</summary>
    public sealed class ArtModel
    {
        public string Name;
        public readonly List<ArtPart> Parts = new List<ArtPart>();

        public int TriangleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Parts.Count; i++) count += Parts[i].TriangleCount;
                return count;
            }
        }

        /// <summary>The box the model fits in. False when it has no triangles.</summary>
        public bool Bounds(out Vec3 min, out Vec3 max)
        {
            min = new Vec3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = new Vec3(float.MinValue, float.MinValue, float.MinValue);
            bool any = false;

            for (int p = 0; p < Parts.Count; p++)
            {
                List<Vec3> vertices = Parts[p].Vertices;
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vec3 v = vertices[i];
                    if (v.X < min.X) min.X = v.X;
                    if (v.Y < min.Y) min.Y = v.Y;
                    if (v.Z < min.Z) min.Z = v.Z;
                    if (v.X > max.X) max.X = v.X;
                    if (v.Y > max.Y) max.Y = v.Y;
                    if (v.Z > max.Z) max.Z = v.Z;
                    any = true;
                }
            }

            if (!any) min = max = Vec3.Zero;
            return any;
        }
    }
}
