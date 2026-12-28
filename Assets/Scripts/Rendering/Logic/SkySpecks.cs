using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>Gathers small lights on the sky's sphere into one mesh: plain specks, and shining ones with a soft glow. For the stars and the villages' lamps.</summary>
    internal sealed class SkySpecks
    {
        private const float Deg = MathF.PI / 180f;
        private const int Rim = 8;

        private readonly List<Vec3> _vertices = new List<Vec3>();
        private readonly List<float> _alpha = new List<float>();
        private readonly List<SkyColor> _colors = new List<SkyColor>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>A four-cornered speck, half degrees from its middle to a corner, one brightness all over.</summary>
        public void AddSpeck(Vec3 at, float half, float brightness, SkyColor color)
        {
            Axes(at, out Vec3 right, out Vec3 up);
            float size = half * Deg;
            int v = _vertices.Count;
            Add(at + right * size, brightness, color);
            Add(at + up * size, brightness, color);
            Add(at - right * size, brightness, color);
            Add(at - up * size, brightness, color);
            Triangle(v, v + 1, v + 2);
            Triangle(v, v + 2, v + 3);
        }

        /// <summary>A star that shines out in four points, half degrees long, from a bright middle to nothing.</summary>
        public void AddShine(Vec3 at, float half, float brightness, SkyColor color) => Fan(at, half, 0.24f, brightness, color);

        /// <summary>A round glow, half degrees to its edge, from a bright middle to nothing.</summary>
        public void AddGlow(Vec3 at, float half, float brightness, SkyColor color) => Fan(at, half, 1f, brightness, color);

        private void Fan(Vec3 at, float half, float between, float brightness, SkyColor color)
        {
            Axes(at, out Vec3 right, out Vec3 up);
            int v = _vertices.Count;
            Add(at, brightness, color);
            for (int i = 0; i < Rim; i++)
            {
                float a = i * 2f * MathF.PI / Rim, size = half * Deg * (i % 2 == 0 ? 1f : between);
                Add(at + right * (MathF.Cos(a) * size) + up * (MathF.Sin(a) * size), 0f, color);
                Triangle(v, v + 1 + i, v + 1 + (i + 1) % Rim);
            }
        }

        private static void Axes(Vec3 at, out Vec3 right, out Vec3 up)
        {
            right = Vec3.Cross(Vec3.Up, at);
            right = right.Length > 1e-4f ? right.Normalized() : new Vec3(1f, 0f, 0f);
            up = Vec3.Cross(at, right).Normalized();
        }

        private void Add(Vec3 at, float alpha, SkyColor color)
        {
            _vertices.Add(at);
            _alpha.Add(alpha);
            _colors.Add(color);
        }

        private void Triangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }

        public SkyMesh ToMesh()
        {
            return new SkyMesh { Vertices = _vertices.ToArray(), Alpha = _alpha.ToArray(), Colors = _colors.ToArray(), Triangles = _triangles.ToArray() };
        }
    }
}
