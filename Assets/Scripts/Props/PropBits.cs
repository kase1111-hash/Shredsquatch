using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Props
{
    /// <summary>
    /// The little bits props throw off when they are hit: lumps of snow from a snowman, confetti
    /// from a balloon, sparks from a Christmas tree. A fixed pool of chips, made the first time
    /// one is wanted and reused oldest first, flown by the PropDirector. Nothing is allocated
    /// once the pool exists.
    /// </summary>
    internal sealed class PropBits
    {
        private const int Capacity = 96;
        private const float Gravity = 9.8f;
        private const float FadeShare = 0.3f;   // the last part of a bit's life it spends shrinking away

        private Transform _root;
        private Mesh _mesh;
        private Transform[] _transforms;
        private MeshRenderer[] _renderers;
        private Vector3[] _velocity;
        private Vector3[] _spinAxis;
        private float[] _spin;
        private float[] _age;
        private float[] _life;
        private float[] _size;
        private float[] _floor;
        private float[] _drag;
        private bool[] _alive;
        private int _next;
        private int _aliveCount;
        private ArtRandom _random = new ArtRandom(0x51AB);

        public void Burst(Transform owner, Vector3 position, Vector3 push, Material material, int count, float speed,
            float size, float floorY, float drag)
        {
            if (count <= 0 || !EnsurePool(owner)) return;

            for (int k = 0; k < count; k++)
            {
                int i = _next;
                _next = (_next + 1) % Capacity;

                Vector3 outward = new Vector3(_random.Range(-1f, 1f), _random.Range(0.2f, 1f), _random.Range(-1f, 1f));
                if (outward.sqrMagnitude < 0.01f) outward = Vector3.up;
                outward.Normalize();

                _velocity[i] = push + outward * (speed * _random.Range(0.5f, 1f));
                _spinAxis[i] = new Vector3(_random.Range(-1f, 1f), _random.Range(-1f, 1f), _random.Range(-1f, 1f));
                if (_spinAxis[i].sqrMagnitude < 0.01f) _spinAxis[i] = Vector3.right;
                _spinAxis[i].Normalize();
                _spin[i] = _random.Range(200f, 720f);
                _age[i] = 0f;
                _life[i] = _random.Range(0.7f, 1.3f);
                _size[i] = size * _random.Range(0.6f, 1f);
                _floor[i] = floorY;
                _drag[i] = drag;

                Transform bit = _transforms[i];
                bit.position = position + outward * (size * 0.5f);
                bit.rotation = Quaternion.AngleAxis(_random.Range(0f, 360f), _spinAxis[i]);
                bit.localScale = Vector3.one * _size[i];

                MeshRenderer renderer = _renderers[i];
                renderer.sharedMaterial = material;
                if (!_alive[i])
                {
                    _alive[i] = true;
                    _aliveCount++;
                    renderer.enabled = true;
                }
            }
        }

        public void Step(float dt)
        {
            if (_aliveCount == 0 || dt <= 0f) return;

            for (int i = 0; i < Capacity; i++)
            {
                if (!_alive[i]) continue;

                _age[i] += dt;
                if (_age[i] >= _life[i])
                {
                    Kill(i);
                    continue;
                }

                Transform bit = _transforms[i];
                Vector3 velocity = _velocity[i];
                velocity.y -= Gravity * dt;
                velocity *= Mathf.Max(0f, 1f - _drag[i] * dt);

                Vector3 position = bit.position + velocity * dt;
                if (position.y < _floor[i])
                {
                    // Into the snow: stop there, all but a little skid
                    position.y = _floor[i];
                    velocity = new Vector3(velocity.x * 0.3f, 0f, velocity.z * 0.3f);
                    _spin[i] *= 0.3f;
                }

                _velocity[i] = velocity;
                bit.position = position;
                bit.rotation = Quaternion.AngleAxis(_spin[i] * dt, _spinAxis[i]) * bit.rotation;

                float left = (_life[i] - _age[i]) / (_life[i] * FadeShare);
                if (left < 1f) bit.localScale = Vector3.one * (_size[i] * Mathf.Max(0f, left));
            }
        }

        /// <summary>The world moved by delta (CourseOrigin): the bits, and the snow they fall onto, go with it.</summary>
        public void Shift(Vector3 delta)
        {
            if (_aliveCount == 0) return;
            for (int i = 0; i < Capacity; i++)
            {
                if (!_alive[i]) continue;
                _transforms[i].position += delta;
                _floor[i] += delta.y;
            }
        }

        /// <summary>Put every bit away (a new run, or back to the title).</summary>
        public void Clear()
        {
            if (_alive == null) return;
            for (int i = 0; i < Capacity; i++)
            {
                if (_alive[i]) Kill(i);
            }
        }

        public void Dispose()
        {
            if (_mesh != null) Object.Destroy(_mesh);
            _mesh = null;
            _transforms = null;
            _aliveCount = 0;
        }

        private void Kill(int i)
        {
            _alive[i] = false;
            _aliveCount--;
            if (_renderers[i] != null) _renderers[i].enabled = false;
        }

        private bool EnsurePool(Transform owner)
        {
            if (_transforms != null) return _root != null;
            if (owner == null) return false;

            ArtModel model = PropArt.Bit();
            if (model.Parts.Count == 0) return false;
            _mesh = ArtMeshFactory.BuildMesh("PropBit", model.Parts[0]);

            var root = new GameObject("PropBits");
            root.transform.SetParent(owner, false);
            _root = root.transform;

            _transforms = new Transform[Capacity];
            _renderers = new MeshRenderer[Capacity];
            _velocity = new Vector3[Capacity];
            _spinAxis = new Vector3[Capacity];
            _spin = new float[Capacity];
            _age = new float[Capacity];
            _life = new float[Capacity];
            _size = new float[Capacity];
            _floor = new float[Capacity];
            _drag = new float[Capacity];
            _alive = new bool[Capacity];

            for (int i = 0; i < Capacity; i++)
            {
                var bit = new GameObject("Bit");
                bit.transform.SetParent(_root, false);
                bit.AddComponent<MeshFilter>().sharedMesh = _mesh;

                MeshRenderer renderer = bit.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;

                _transforms[i] = bit.transform;
                _renderers[i] = renderer;
            }
            return true;
        }
    }
}
