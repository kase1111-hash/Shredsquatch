using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The snow a carving board throws up: a small pool of bits (CarveSprayRules.Capacity) flown
    /// in world space and drawn as camera-facing quads in one mesh, one draw call, with the
    /// snowball's shared material. More bits the harder and deeper the board carves, flung to
    /// the outside of the turn. Owned by BoardTracks; not a component. Visual only: it draws from
    /// its own little random stream, never the world's. Nothing is allocated per frame.
    /// </summary>
    internal sealed class CarveSpray : System.IDisposable
    {
        private struct Bit
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public float Age;
            public float Life;
            public float Size;
        }

        /// <summary>Seconds between tries for a material while the rider's outfit is not made yet.</summary>
        private const float RetrySeconds = 1f;

        private readonly Bit[] _bits = new Bit[CarveSprayRules.Capacity];
        private readonly Vector3[] _vertices = new Vector3[CarveSprayRules.Capacity * 4];
        private int _next;
        private int _alive;
        private bool _collapsed = true;
        private float _due;
        private uint _random = 0x9E3779B9u;

        private GameObject _root;
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private float _retryAt = float.NegativeInfinity;
        private bool _failed;

        /// <summary>
        /// One frame: throws the bits due for a board at feet going along travel (flat, one long)
        /// with velocity boardVelocity, at kmh, leaning leanDeg, a deep carve's share deep, braking
        /// or not, on ice of iceAmount; flies and draws every live bit facing cam.
        /// </summary>
        public void Step(Vector3 feet, Vector3 travel, Vector3 boardVelocity, float kmh, float leanDeg, float deep,
            bool braking, float iceAmount, Camera cam, float dt)
        {
            if (_failed || cam == null || !(dt > 0f)) return;
            if (!Ready()) return;

            try
            {
                int count = CarveSprayRules.Due(ref _due, CarveSprayRules.Rate(kmh, leanDeg, deep, braking, iceAmount), dt);
                if (count > 0) Throw(count, feet, travel, boardVelocity, leanDeg);
                if (_alive == 0 && _collapsed) return;

                Fly(feet.y, dt);
                Draw(cam);
            }
            catch (System.Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>Every bit gone at once (a pause ends, a run restarts, the title).</summary>
        public void Clear()
        {
            _due = 0f;
            if (_alive == 0 && _collapsed) return;
            for (int i = 0; i < _bits.Length; i++) _bits[i].Life = 0f;
            _alive = 0;
            if (_failed || _mesh == null) return;
            try
            {
                Collapse();
            }
            catch (System.Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>The world moved by delta (CourseOrigin): the bits in the air, and where the dead ones lie folded, go with it.</summary>
        public void Shift(Vector3 delta)
        {
            if (_alive == 0 && _collapsed) return;
            for (int i = 0; i < _bits.Length; i++) _bits[i].Position += delta;
            for (int i = 0; i < _vertices.Length; i++) _vertices[i] += delta;
            if (_failed || _mesh == null) return;
            try
            {
                _mesh.SetVertices(_vertices);
                _mesh.RecalculateBounds();
            }
            catch (System.Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>Destroys the mesh and the object (not the shared material).</summary>
        public void Dispose()
        {
            Destroy(_mesh);
            Destroy(_root);
            _mesh = null;
            _root = null;
            _renderer = null;
        }

        private static void Destroy(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Object.Destroy(thing);
            else Object.DestroyImmediate(thing);
        }

        // The mesh, made once the rider's outfit has given the template for the shared material
        private bool Ready()
        {
            if (_mesh != null) return _root != null;
            if (Time.unscaledTime < _retryAt) return false;
            _retryAt = Time.unscaledTime + RetrySeconds;

            Material template = RiderAnimator.OutfitTemplate;
            if (template == null) return false;

            try
            {
                ArtModel snowball = ProjectileArt.Snowball();
                if (snowball.Parts.Count == 0) return false;
                Material material = ArtMeshFactory.GetMaterial(snowball.Parts[0], template);

                _root = new GameObject("CarveSpray");
                var filter = _root.AddComponent<MeshFilter>();
                _renderer = _root.AddComponent<MeshRenderer>();
                _renderer.sharedMaterial = material;
                _renderer.shadowCastingMode = ShadowCastingMode.Off;
                _renderer.receiveShadows = false;

                _mesh = new Mesh { name = "CarveSpray" };
                _mesh.MarkDynamic();
                var normals = new Vector3[_vertices.Length];
                var uv = new Vector2[_vertices.Length];
                var indices = new int[CarveSprayRules.Capacity * 6];
                for (int i = 0; i < CarveSprayRules.Capacity; i++)
                {
                    int v = i * 4;
                    for (int k = 0; k < 4; k++) normals[v + k] = Vector3.up;   // lit as snow lying in the sun
                    uv[v] = new Vector2(0f, 0f);
                    uv[v + 1] = new Vector2(1f, 0f);
                    uv[v + 2] = new Vector2(1f, 1f);
                    uv[v + 3] = new Vector2(0f, 1f);
                    int t = i * 6;
                    indices[t] = v;
                    indices[t + 1] = v + 2;
                    indices[t + 2] = v + 1;
                    indices[t + 3] = v;
                    indices[t + 4] = v + 3;
                    indices[t + 5] = v + 2;
                }
                _mesh.SetVertices(_vertices);
                _mesh.SetNormals(normals);
                _mesh.SetUVs(0, uv);
                _mesh.SetIndices(indices, MeshTopology.Triangles, 0);
                filter.sharedMesh = _mesh;
                _collapsed = true;
                return true;
            }
            catch (System.Exception e)
            {
                Fail(e);
                return false;
            }
        }

        private void Throw(int count, Vector3 feet, Vector3 travel, Vector3 boardVelocity, float leanDeg)
        {
            Vector3 right = new Vector3(travel.z, 0f, -travel.x);
            float side = CarveSprayRules.Side(leanDeg);
            Vector3 outward = right * side;
            Vector3 from = feet + Vector3.up * 0.08f - travel * 0.45f + outward * 0.2f;

            for (int n = 0; n < count; n++)
            {
                ref Bit bit = ref _bits[_next];
                if (!(bit.Life > 0f)) _alive++;
                _next = (_next + 1) % _bits.Length;

                Vector3 fling = side != 0f
                    ? outward * (CarveSprayRules.OutSpeed * Range(0.6f, 1f))
                    : travel * 0.5f;
                bit.Position = from;
                bit.Velocity = boardVelocity * CarveSprayRules.Carry + fling
                    + Vector3.up * (CarveSprayRules.UpSpeed * Range(0.6f, 1f));
                bit.Age = 0f;
                bit.Life = Range(CarveSprayRules.LifeMin, CarveSprayRules.LifeMax);
                bit.Size = Range(CarveSprayRules.SizeMin, CarveSprayRules.SizeMax);
            }
        }

        private void Fly(float floor, float dt)
        {
            float drag = Mathf.Exp(-CarveSprayRules.Drag * dt);
            float lowest = floor - 0.15f;
            for (int i = 0; i < _bits.Length; i++)
            {
                ref Bit bit = ref _bits[i];
                if (!(bit.Life > 0f)) continue;
                bit.Age += dt;
                bit.Velocity *= drag;
                bit.Velocity.y -= CarveSprayRules.Gravity * dt;
                bit.Position += bit.Velocity * dt;
                if (bit.Age >= bit.Life || bit.Position.y < lowest)
                {
                    bit.Life = 0f;
                    _alive--;
                }
            }
            if (_alive < 0) _alive = 0;
        }

        private void Draw(Camera cam)
        {
            Transform view = cam.transform;
            Vector3 right = view.right;
            Vector3 up = view.up;
            for (int i = 0; i < _bits.Length; i++)
            {
                int v = i * 4;
                Bit bit = _bits[i];
                if (!(bit.Life > 0f))
                {
                    // A dead bit folds to a point where it was: nothing drawn
                    Vector3 p = _vertices[v];
                    _vertices[v + 1] = p;
                    _vertices[v + 2] = p;
                    _vertices[v + 3] = p;
                    continue;
                }
                float half = 0.5f * bit.Size * (1f - 0.5f * bit.Age / bit.Life);
                Vector3 r = right * half;
                Vector3 u = up * half;
                _vertices[v] = bit.Position - r - u;
                _vertices[v + 1] = bit.Position + r - u;
                _vertices[v + 2] = bit.Position + r + u;
                _vertices[v + 3] = bit.Position - r + u;
            }
            _mesh.SetVertices(_vertices);
            _mesh.RecalculateBounds();
            _collapsed = _alive == 0;
        }

        private void Collapse()
        {
            for (int i = 0; i < _vertices.Length; i++) _vertices[i] = Vector3.zero;
            _mesh.SetVertices(_vertices);
            _mesh.RecalculateBounds();
            _collapsed = true;
        }

        private void Fail(System.Exception e)
        {
            _failed = true;
            Debug.LogWarning($"[CarveSpray] Turned off for this run: {e.Message}");
            if (_root != null) _root.SetActive(false);
        }

        // Xorshift: the spray's own stream, so the world's seeded draws are never touched
        private float Range(float min, float max)
        {
            uint x = _random;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _random = x;
            return min + (max - min) * ((x >> 8) * (1f / 16777216f));
        }
    }
}
