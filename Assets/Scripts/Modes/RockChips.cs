using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The splinters a rolling rock throws off as it breaks loose, lands or goes to pieces
    /// (RollingRockArt.Chip): a fixed number, reused oldest first, all in one mesh and so one draw however many are
    /// flying. Looks only. Nothing is allocated once the first burst has made it.
    /// </summary>
    internal sealed class RockChips
    {
        private const int Capacity = 40;
        private const float Gravity = 9.81f;
        private const float FadeShare = 0.3f;       // the last part of a chip's life it spends shrinking away

        private readonly RockTone _tone;
        private GameObject _root;
        private Mesh _mesh;
        private Vector3[] _corners, _facing;        // one chip's, in its own space
        private Vector3[] _vertices, _normals;      // all of them, in the world
        private Vector3[] _at, _velocity, _axis;
        private float[] _angle, _spin, _age, _life, _size, _floor;
        private int _next;
        private int _alive;
        private ArtRandom _random = new ArtRandom(0x3C91);

        public RockChips(RockTone tone)
        {
            _tone = tone;
        }

        /// <summary>count chips from about at (within radius of it), going with push and flung out at speed m/s, over snow at floorY.</summary>
        public void Burst(Transform owner, Vector3 at, float radius, Vector3 push, int count, float speed, float size, float floorY)
        {
            if (count <= 0 || !Ensure(owner)) return;
            for (int k = 0; k < count; k++)
            {
                int i = _next;
                _next = (_next + 1) % Capacity;
                if (_life[i] <= 0f) _alive++;

                Vector3 outward = new Vector3(_random.Range(-1f, 1f), _random.Range(0.15f, 1f), _random.Range(-1f, 1f)).normalized;
                _at[i] = at + outward * (0.7f * radius);
                _velocity[i] = push + outward * (speed * _random.Range(0.5f, 1f));
                Vector3 axis = new Vector3(_random.Range(-1f, 1f), _random.Range(-1f, 1f), _random.Range(-1f, 1f));
                _axis[i] = axis.sqrMagnitude > 0.01f ? axis.normalized : Vector3.right;
                _angle[i] = _random.Range(0f, 360f);
                _spin[i] = _random.Range(250f, 800f);
                _age[i] = 0f;
                _life[i] = _random.Range(0.8f, 1.4f);
                _size[i] = size * _random.Range(0.55f, 1f);
                _floor[i] = floorY;
            }
            if (!_root.activeSelf) _root.SetActive(true);
        }

        public void Step(float dt)
        {
            if (_alive == 0 || dt <= 0f) return;
            for (int i = 0; i < Capacity; i++)
            {
                if (_life[i] <= 0f) continue;
                _age[i] += dt;
                if (_age[i] >= _life[i])
                {
                    _life[i] = 0f;
                    _alive--;
                    continue;
                }

                _velocity[i].y -= Gravity * dt;
                _at[i] += _velocity[i] * dt;
                _angle[i] += _spin[i] * dt;
                if (_at[i].y < _floor[i] && _velocity[i].y < 0f)
                {
                    // Off the snow once or twice, ever lower
                    _at[i].y = _floor[i];
                    _velocity[i] = new Vector3(_velocity[i].x * 0.5f, -0.35f * _velocity[i].y, _velocity[i].z * 0.5f);
                    _spin[i] *= 0.5f;
                }
            }
            Draw();
        }

        /// <summary>The world moved by delta (CourseOrigin).</summary>
        public void Shift(Vector3 delta)
        {
            if (_alive == 0) return;
            for (int i = 0; i < Capacity; i++)
            {
                _at[i] += delta;
                _floor[i] += delta.y;
            }
            Draw();
        }

        public void Clear()
        {
            if (_root == null) return;
            for (int i = 0; i < Capacity; i++) _life[i] = 0f;
            _alive = 0;
            _root.SetActive(false);
        }

        public void Dispose()
        {
            if (_mesh != null) Object.Destroy(_mesh);
            _mesh = null;
            _alive = 0;
        }

        private void Draw()
        {
            if (_mesh == null || _root == null) return;
            if (_alive == 0)
            {
                _root.SetActive(false);
                return;
            }

            int each = _corners.Length;
            for (int i = 0; i < Capacity; i++)
            {
                int first = i * each;
                if (_life[i] <= 0f)
                {
                    // Nothing to see, and inside the bounds of the rest
                    Vector3 some = _at[_next > 0 ? _next - 1 : Capacity - 1];
                    for (int k = 0; k < each; k++) _vertices[first + k] = some;
                    continue;
                }

                float left = (_life[i] - _age[i]) / (_life[i] * FadeShare);
                float size = left < 1f ? _size[i] * left : _size[i];
                Quaternion turned = Quaternion.AngleAxis(_angle[i], _axis[i]);
                for (int k = 0; k < each; k++)
                {
                    _vertices[first + k] = _at[i] + turned * (_corners[k] * size);
                    _normals[first + k] = turned * _facing[k];
                }
            }
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
        }

        private bool Ensure(Transform owner)
        {
            if (_mesh != null) return _root != null;
            if (owner == null) return false;

            ArtPart part = RollingRockArt.Chip(_tone).Parts[0];
            int each = part.Vertices.Count;
            _corners = new Vector3[each];
            _facing = new Vector3[each];
            _vertices = new Vector3[each * Capacity];
            _normals = new Vector3[each * Capacity];
            var uvs = new Vector2[each * Capacity];
            var triangles = new int[each * Capacity];
            for (int k = 0; k < each; k++)
            {
                _corners[k] = new Vector3(part.Vertices[k].X, part.Vertices[k].Y, part.Vertices[k].Z);
                _facing[k] = new Vector3(part.Normals[k].X, part.Normals[k].Y, part.Normals[k].Z);
            }
            for (int v = 0; v < triangles.Length; v++)
            {
                triangles[v] = v;
                _normals[v] = _facing[v % each];
                if (part.Uvs.Count == each) uvs[v] = new Vector2(part.Uvs[v % each].X, part.Uvs[v % each].Y);
            }

            _mesh = new Mesh { name = "RockChips" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;

            _at = new Vector3[Capacity];
            _velocity = new Vector3[Capacity];
            _axis = new Vector3[Capacity];
            _angle = new float[Capacity];
            _spin = new float[Capacity];
            _age = new float[Capacity];
            _life = new float[Capacity];
            _size = new float[Capacity];
            _floor = new float[Capacity];

            // Its corners are written where they are in the world
            _root = new GameObject("RockChips");
            _root.transform.SetParent(owner, false);
            _root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = _root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ArtMeshFactory.GetMaterial(part, null);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _root.SetActive(false);
            return true;
        }
    }
}
