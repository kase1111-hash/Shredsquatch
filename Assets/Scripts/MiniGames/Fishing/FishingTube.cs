using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// A thin round thing that bends: the fishing rod, and the line from it. One mesh of a few rings that are laid along
    /// its points anew each time. No garbage once it is made.
    /// </summary>
    internal sealed class FishingTube
    {
        private const int Sides = 5;

        private readonly Mesh _mesh;
        private readonly Vector3[] _vertices, _normals;
        private readonly Vec3[] _points;
        private readonly float _from, _to;

        public readonly Transform Transform;

        /// <summary>The points it goes through, for whoever bends it: change them, then Bend.</summary>
        public Vec3[] Points => _points;

        public FishingTube(string name, int points, float fromRadius, float toRadius, ArtModel dot, Transform parent, Material template)
        {
            _points = new Vec3[points];
            _from = fromRadius;
            _to = toRadius;
            _vertices = new Vector3[points * Sides];
            _normals = new Vector3[points * Sides];

            var triangles = new int[(points - 1) * Sides * 6];
            int t = 0;
            for (int i = 0; i + 1 < points; i++)
            {
                for (int s = 0; s < Sides; s++)
                {
                    int a = i * Sides + s, b = i * Sides + (s + 1) % Sides, c = a + Sides, d = b + Sides;
                    triangles[t++] = a;
                    triangles[t++] = c;
                    triangles[t++] = d;
                    triangles[t++] = a;
                    triangles[t++] = d;
                    triangles[t++] = b;
                }
            }

            _mesh = new Mesh { name = name };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.triangles = triangles;
            // It never leaves the hole's surroundings
            _mesh.bounds = new Bounds(new Vector3(0f, 0.8f, 0f), new Vector3(5f, 4f, 6f));

            var thing = new GameObject(name);
            thing.layer = parent.gameObject.layer;
            thing.transform.SetParent(parent, false);
            thing.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = thing.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ArtMeshFactory.GetPlainMaterial(dot.Parts[0], template);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Transform = thing.transform;
        }

        public void Bend()
        {
            int last = _points.Length - 1;
            for (int i = 0; i <= last; i++)
            {
                Vec3 along = (_points[i < last ? i + 1 : last] - _points[i > 0 ? i - 1 : 0]).Normalized();
                Vec3 u = Vec3.Cross(System.Math.Abs(along.Y) < 0.95f ? Vec3.Up : new Vec3(1f, 0f, 0f), along).Normalized(), v = Vec3.Cross(along, u), at = _points[i];
                float radius = _from + (_to - _from) * i / last;
                for (int s = 0; s < Sides; s++)
                {
                    float a = 2f * Mathf.PI * s / Sides, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                    var out1 = new Vector3(u.X * cos + v.X * sin, u.Y * cos + v.Y * sin, u.Z * cos + v.Z * sin);
                    _normals[i * Sides + s] = out1;
                    _vertices[i * Sides + s] = new Vector3(at.X, at.Y, at.Z) + out1 * radius;
                }
            }
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
        }

        public void Destroy()
        {
            if (_mesh != null) Object.Destroy(_mesh);
        }
    }
}
