using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The wands along a dogsled's way: pairs of them, orange on the left and blue on the right going down, either side of any line (x for
    /// a z of the course). Those from a little behind the rider to far ahead are drawn, all in one mesh that is written anew only when one
    /// comes or goes. They are pictures: nobody can run into one. Follow a line once, then Step each frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DogTeamMarkers : MonoBehaviour
    {
        /// <summary>The wands seen: from this far behind the rider to this far ahead (m), so many pairs at most.</summary>
        public const float Behind = 45f, Ahead = 330f;
        public const int MostPairs = 16;

        // What is not there yet (the snow under it is not built) is looked for again this often (s)
        private const float AgainSeconds = 0.4f;

        private Mesh _mesh;
        private MeshRenderer _drawn;
        private LightShowModel _left, _right;
        private Vector3[] _vertices, _normals;
        private int _each;

        private Func<double, double> _line;
        private Func<double, double, bool> _free;
        private double _from, _to;
        private float _spacing, _half, _again;
        private int _first = -1, _count;
        private bool _missing;

        /// <summary>A line is being followed.</summary>
        public bool IsOn => _line != null;

        /// <summary>How many wands stand on the snow now.</summary>
        public int Standing { get; private set; }

        /// <summary>material: LightShowBodies.MaterialOf(terrain.PlainMaterial).</summary>
        public static DogTeamMarkers Create(Transform parent, Material material, bool light)
        {
            var body = new GameObject("Dogsled markers");
            body.transform.SetParent(parent, false);
            DogTeamMarkers markers = body.AddComponent<DogTeamMarkers>();
            markers.Build(material, light);
            return markers;
        }

        private void Build(Material material, bool light)
        {
            _left = DogSledArt.Wand(false, light);
            _right = DogSledArt.Wand(true, light);
            _each = _left.Vertices.Length;
            int count = MostPairs * 2 * _each;
            _vertices = new Vector3[count];
            _normals = new Vector3[count];
            var uvs = new Vector2[count];
            var indices = new int[count];
            for (int i = 0; i < count; i++)
            {
                int wand = i / _each, own = i % _each;
                Vec2 uv = LightShowPalette.Uv(((wand & 1) == 0 ? _left : _right).Cells[own / 3]);
                uvs[i] = new Vector2(uv.X, uv.Y);
                _normals[i] = Vector3.up;
                indices[i] = i;
            }
            _mesh = new Mesh { name = "Dogsled markers" };
            _mesh.MarkDynamic();
            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            _mesh.SetUVs(0, uvs);
            _mesh.SetTriangles(indices, 0, false);

            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _drawn = gameObject.AddComponent<MeshRenderer>();
            _drawn.sharedMaterial = material;
            _drawn.shadowCastingMode = ShadowCastingMode.Off;
            _drawn.receiveShadows = false;
            _drawn.enabled = false;
        }

        private void Awake()
        {
            CourseOrigin.Shifted += HandleShifted;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_mesh != null) SleighBodies.Drop(_mesh);
        }

        private void HandleShifted(Vector3 delta)
        {
            transform.position += delta;
        }

        /// <summary>
        /// Mark this line from one place of the course to another (to: double.MaxValue for one without an end), a pair every spacing metres,
        /// each half metres off it. free: says where a wand may stand (course x and z); null for everywhere.
        /// </summary>
        public void Follow(Func<double, double> line, double from, double to, float spacing = DogTeamMarks.Spacing, float half = DogTeamMarks.Half, Func<double, double, bool> free = null)
        {
            _line = line;
            _from = from;
            _to = to;
            _spacing = Mathf.Max(spacing, (Behind + Ahead) / (MostPairs - 1));
            _half = half;
            _free = free;
            _first = -1;
            _count = 0;
            _missing = false;
            _again = 0f;
        }

        /// <summary>No more of them.</summary>
        public void Clear()
        {
            _line = null;
            _free = null;
            _first = -1;
            _count = Standing = 0;
            _missing = false;
            if (_drawn != null) _drawn.enabled = false;
        }

        /// <summary>One frame, with the rider at z on the course.</summary>
        public void Step(TerrainGenerator terrain, double riderZ, float now)
        {
            if (_line == null || terrain == null) return;
            int first = DogTeamMarks.FirstAfter(_from, riderZ - Behind, _spacing);
            int count = Mathf.Clamp(Math.Min(DogTeamMarks.Pairs(_from, _to, _spacing), DogTeamMarks.FirstAfter(_from, riderZ + Ahead, _spacing)) - first, 0, MostPairs);
            if (first == _first && count == _count && !(_missing && now >= _again)) return;
            _first = first;
            _count = count;
            _again = now + AgainSeconds;
            Write(terrain);
        }

        private void Write(TerrainGenerator terrain)
        {
            _missing = false;
            Standing = 0;
            Vector3 origin = Vector3.zero, low = Vector3.zero, high = Vector3.zero;
            for (int wand = 0; wand < MostPairs * 2; wand++)
            {
                int start = wand * _each;
                if (wand / 2 >= _count || !Place(terrain, wand, out Vector3 at, out float heading))
                {
                    // One that is not there is a dot of no size where another stands
                    for (int i = 0; i < _each; i++) _vertices[start + i] = Vector3.zero;
                    continue;
                }
                if (Standing == 0)
                {
                    origin = at;
                    low = high = Vector3.zero;
                }
                Standing++;
                at -= origin;
                low = Vector3.Min(low, at);
                high = Vector3.Max(high, at);
                float sin = Mathf.Sin(heading), cos = Mathf.Cos(heading);
                LightShowModel model = (wand & 1) == 0 ? _left : _right;
                for (int i = 0; i < _each; i++)
                {
                    Vec3 v = model.Vertices[i], n = model.Normals[i];
                    _vertices[start + i] = new Vector3(at.x + v.X * cos + v.Z * sin, at.y + v.Y, at.z + v.Z * cos - v.X * sin);
                    _normals[start + i] = new Vector3(n.X * cos + n.Z * sin, n.Y, n.Z * cos - n.X * sin);
                }
            }
            _drawn.enabled = Standing > 0;
            if (Standing == 0) return;
            transform.SetPositionAndRotation(origin, Quaternion.identity);
            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            var bounds = new Bounds();
            bounds.SetMinMax(low - Vector3.one, high + new Vector3(1f, 2f, 1f));
            _mesh.bounds = bounds;
        }

        private bool Place(TerrainGenerator terrain, int wand, out Vector3 at, out float heading)
        {
            DogTeamMark mark = DogTeamMarks.At(_line, _from, _first + wand / 2, (wand & 1) != 0, _spacing, _half);
            heading = mark.Heading;
            at = new Vector3((float)mark.X, 0f, CourseOrigin.WorldZ(mark.Z));
            if (_free != null && !_free(mark.X, mark.Z)) return false;
            if (terrain.TryGetSurfaceHeight(at.x, at.z, out at.y)) return true;
            _missing = true;
            return false;
        }
    }
}
