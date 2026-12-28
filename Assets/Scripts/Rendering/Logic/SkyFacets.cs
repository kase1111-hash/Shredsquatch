using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Distant land as a painter has it: a mesh of flat faces, each with one colour of its own and one way it faces, and
    /// a share of haze at every point. The faces' light is worked out for an hour once each (Paint), so a mountain has a
    /// lit side and a shaded one, and the haze then lies over them in a smooth veil. The faces are painted in the order
    /// they are added, the far ones first: the mesh writes no depth.
    /// </summary>
    public sealed class SkyFacets
    {
        /// <summary>How strong the sun is on land that far, at midday, of its light's colour.</summary>
        public const float SunShare = 0.60f;

        /// <summary>How much more of a low sun the high snow catches: the glow on the peaks at dawn and at dusk.</summary>
        public const float PeakGlow = 0.80f;

        /// <summary>How much of the haze over land that is half in it goes at night, twice over.</summary>
        public const float NightAir = 0.75f;

        // The midday sun's strength (SkyModel), which gives SunShare
        private const float FullSun = 1.1f;

        // A light ahead of the rider is behind the mountains there. Their flanks catch it all the same, a little less
        private const float FromBehind = 0.28f;

        private const float Deg = MathF.PI / 180f;

        private struct Face
        {
            public SkyColor Albedo;
            public float Right, Up, Toward;     // the way it faces, for a rider who looks at it
            public float Sin, Cos;              // of the azimuth it stands at
            public float Glow;                  // 0-1: how much of the peaks' glow it takes
        }

        private readonly List<Face> _faces = new List<Face>();
        private readonly List<Vec3> _vertices = new List<Vec3>();
        private readonly List<int> _faceOf = new List<int>();
        private readonly List<float> _haze = new List<float>();
        private readonly List<int> _triangles = new List<int>();
        private SkyMesh _mesh;

        public int VertexCount => _vertices.Count;
        public int TriangleCount => _triangles.Count / 3;
        public int FaceCount => _faces.Count;

        #region Building

        /// <summary>
        /// A face that stands at an azimuth and faces that much to the rider's right, up and toward them (any length).
        /// Returns its number, for Point.
        /// </summary>
        public int AddFace(SkyColor albedo, float azimuth, float right, float up, float toward, float glow = 0f)
        {
            float length = MathF.Sqrt(right * right + up * up + toward * toward);
            if (!(length > 1e-6f)) { up = length = 1f; right = toward = 0f; }
            _faces.Add(new Face
            {
                Albedo = albedo, Right = right / length, Up = up / length, Toward = toward / length,
                Sin = MathF.Sin(azimuth * Deg), Cos = MathF.Cos(azimuth * Deg), Glow = glow
            });
            return _faces.Count - 1;
        }

        /// <summary>A point of a face, degrees above the slope's horizon at an azimuth, with its share of haze. Returns its number.</summary>
        public int Point(int face, float above, float azimuth, float haze)
        {
            _vertices.Add(SkyDome.Direction(above, azimuth));
            _faceOf.Add(face);
            _haze.Add(Clamp01(haze));
            return _vertices.Count - 1;
        }

        public void Triangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }

        /// <summary>The mesh of all that was added.</summary>
        public SkyMesh Mesh => _mesh ??= new SkyMesh { Vertices = _vertices.ToArray(), Triangles = _triangles.ToArray() };

        /// <summary>How hazy a point of the mesh is, 0-1.</summary>
        public float HazeOf(int vertex) => _haze[vertex];

        /// <summary>The colour a point's face has of its own.</summary>
        public SkyColor AlbedoOf(int vertex) => _faces[_faceOf[vertex]].Albedo;

        #endregion

        #region Painting

        /// <summary>
        /// Every point's colour in an hour's light. A point that is all haze has the horizon's colour exactly, and in a
        /// storm (clear 0) all of them have. Allocates nothing after the first time.
        /// </summary>
        public void Paint(SkyState sky, float clear, SkyColor[] colors)
        {
            if (colors == null) return;
            clear = Clamp01(clear);
            if (_lit == null || _lit.Length != _faces.Count) _lit = new SkyColor[_faces.Count];

            Vec3 toward = SkyDome.TowardLight(sky);
            float strength = SunShare * MathF.Min(1.1f, MathF.Pow(Math.Max(0f, sky.LightIntensity) / FullSun, 0.7f));
            float low = 1f - Smooth((sky.LightElevation - 6f) / 26f);
            for (int i = 0; i < _faces.Count; i++) _lit[i] = Light(sky, _faces[i], toward, strength, low);

            // The air is clearer at night, or the moonlit snow would drown in the dark of the haze
            float night = Clamp01(sky.Night);
            SkyColor haze = sky.Horizon;
            int count = Math.Min(colors.Length, _vertices.Count);
            for (int v = 0; v < count; v++)
            {
                float seen = (1f - _haze[v] * (1f - NightAir * night * (1f - _haze[v]))) * clear;
                colors[v] = seen <= 0f ? haze : SkyColor.Lerp(haze, _lit[_faceOf[v]], seen);
            }
        }

        private SkyColor[] _lit;

        private static SkyColor Light(SkyState sky, Face face, Vec3 toward, float strength, float low)
        {
            // The light as it comes at a rider who looks at this face: from their right, and from behind the face
            float right = toward.X * face.Cos - toward.Z * face.Sin;
            float behind = toward.X * face.Sin + toward.Z * face.Cos;
            float direct = 1.15f * face.Right * right + face.Up * toward.Y - face.Toward * behind * (behind > 0f ? FromBehind : 1f);
            direct = Clamp01((direct + 0.10f) / 1.10f) * strength * (1f + PeakGlow * low * face.Glow);

            float sky01 = 0.74f + 0.26f * face.Up;
            return new SkyColor(
                Clamp01(face.Albedo.R * (sky.Ambient.R * sky01 + sky.LightColor.R * direct)),
                Clamp01(face.Albedo.G * (sky.Ambient.G * sky01 + sky.LightColor.G * direct)),
                Clamp01(face.Albedo.B * (sky.Ambient.B * sky01 + sky.LightColor.B * direct)));
        }

        #endregion

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        private static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
