using System;
using Shredsquatch.Art;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The rope from the rider to the rescue sled, as a thin tube of a few pieces: straight while it is tight,
    /// sagging while it is slack. Written into the same arrays every frame. Engine-free.
    /// </summary>
    public sealed class SledRope
    {
        public const int Pieces = 8, Sides = 4;
        public const float Thickness = 0.022f;

        /// <summary>From the rider's waist to the sled's ring (m): any nearer and it hangs.</summary>
        public const float Length = 3.2f;

        /// <summary>The most it hangs down in the middle (m).</summary>
        public const float MostSag = 0.55f;

        public readonly Vec3[] Points = new Vec3[(Pieces + 1) * Sides];
        public readonly Vec3[] Normals = new Vec3[(Pieces + 1) * Sides];

        /// <summary>Three corners each, facing out. The same for every rope.</summary>
        public static int[] Triangles()
        {
            var triangles = new int[Pieces * Sides * 6];
            int n = 0;
            for (int i = 0; i < Pieces; i++)
            {
                for (int s = 0; s < Sides; s++)
                {
                    int a = i * Sides + s, b = i * Sides + (s + 1) % Sides;
                    int c = a + Sides, d = b + Sides;
                    triangles[n++] = a;
                    triangles[n++] = b;
                    triangles[n++] = c;
                    triangles[n++] = b;
                    triangles[n++] = d;
                    triangles[n++] = c;
                }
            }
            return triangles;
        }

        /// <summary>Hang it between two points.</summary>
        public void Hang(Vec3 from, Vec3 to)
        {
            Vec3 way = to - from;
            float far = way.Length;
            float slack = MathF.Max(0f, Length - far);
            float sag = MathF.Min(MostSag, MathF.Sqrt(0.375f * Length * slack));

            Vec3 across = new Vec3(way.Z, 0f, -way.X);
            across = across.Length > 1e-4f ? across.Normalized() : new Vec3(1f, 0f, 0f);
            for (int i = 0; i <= Pieces; i++)
            {
                float t = (float)i / Pieces;
                Vec3 at = from + way * t - new Vec3(0f, 4f * sag * t * (1f - t), 0f);
                Vec3 along = way - new Vec3(0f, 4f * sag * (1f - 2f * t), 0f);
                along = along.Length > 1e-4f ? along.Normalized() : new Vec3(0f, 0f, 1f);
                Vec3 up = Vec3.Cross(along, across);
                for (int s = 0; s < Sides; s++)
                {
                    float turn = s * 2f * MathF.PI / Sides;
                    Vec3 out1 = across * MathF.Cos(turn) + up * MathF.Sin(turn);
                    Points[i * Sides + s] = at + out1 * Thickness;
                    Normals[i * Sides + s] = out1;
                }
            }
        }
    }
}
