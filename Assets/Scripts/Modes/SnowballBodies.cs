using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// What the avalanche's snowballs look like (SnowballFlight): lumps of snow, all of them in one mesh and so one draw
    /// however many are in the air. Nothing is allocated once it is made.
    /// </summary>
    internal sealed class SnowballBodies
    {
        private readonly int _most;
        private GameObject _root;
        private Mesh _mesh;
        private Vector3[] _corners, _facing;
        private Vector3[] _vertices, _normals;
        private bool _shown;

        /// <summary>most: how many there can be at once.</summary>
        public SnowballBodies(int most)
        {
            _most = most;
            ArtPart part = SnowballArt.Build().Parts[0];
            int each = part.Vertices.Count;
            _corners = new Vector3[each];
            _facing = new Vector3[each];
            _vertices = new Vector3[each * most];
            _normals = new Vector3[each * most];
            var triangles = new int[each * most];
            for (int k = 0; k < each; k++)
            {
                _corners[k] = new Vector3(part.Vertices[k].X, part.Vertices[k].Y, part.Vertices[k].Z);
                _facing[k] = new Vector3(part.Normals[k].X, part.Normals[k].Y, part.Normals[k].Z);
            }
            for (int v = 0; v < triangles.Length; v++)
            {
                triangles[v] = v;
                _normals[v] = _facing[v % each];
            }

            _mesh = new Mesh { name = "Snowballs" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.uv = new Vector2[_vertices.Length];
            _mesh.triangles = triangles;

            // Its corners are written where they are in the world
            _root = new GameObject("Avalanche Snowballs");
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = _root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ArtMeshFactory.GetMaterial(part, null);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _root.SetActive(false);
        }

        /// <summary>For tests: some are being drawn.</summary>
        public bool IsShown => _shown;

        public void Show(SnowballFlight balls)
        {
            if (_mesh == null) return;
            if (balls.Alive == 0)
            {
                Hide();
                return;
            }

            // Those that are not there are points inside the bounds of the rest
            Vector3 some = Vector3.zero;
            for (int i = 0; i < balls.Count; i++)
            {
                if (!balls[i].Alive) continue;
                some = At(balls[i]);
                break;
            }

            int each = _corners.Length, place = 0;
            for (int i = 0; i < balls.Count && place < _most; i++)
            {
                ref readonly FlyingSnowball ball = ref balls[i];
                if (!ball.Alive) continue;
                int first = place++ * each;
                Vector3 at = At(ball);
                Quaternion turned = Quaternion.Euler(ball.Angle, i * 47f, 0f);
                for (int k = 0; k < each; k++)
                {
                    _vertices[first + k] = at + turned * (_corners[k] * ball.Radius);
                    _normals[first + k] = turned * _facing[k];
                }
            }
            for (int k = place * each; k < _vertices.Length; k++) _vertices[k] = some;

            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
            if (_shown) return;
            _shown = true;
            _root.SetActive(true);
        }

        public void Hide()
        {
            if (!_shown) return;
            _shown = false;
            if (_root != null) _root.SetActive(false);
        }

        public void Dispose()
        {
            if (_root != null) Object.Destroy(_root);
            if (_mesh != null) Object.Destroy(_mesh);
            _root = null;
            _mesh = null;
            _shown = false;
        }

        private static Vector3 At(in FlyingSnowball ball) => new Vector3(ball.At.X, ball.At.Y, ball.At.Z);
    }
}
