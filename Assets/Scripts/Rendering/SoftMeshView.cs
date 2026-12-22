using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Puts a SoftMesh in the picture: one mesh, one material, one draw. Write into Mesh, then call
    /// Upload. In world space unless it is given a space to hang in; its object stays at that
    /// space's origin. The points are uploaded only while there are any, and nothing is allocated.
    /// </summary>
    public sealed class SoftMeshView : IDisposable
    {
        private const MeshUpdateFlags UploadFlags = MeshUpdateFlags.DontRecalculateBounds
            | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers
            | MeshUpdateFlags.DontResetBoneBounds;

        // Never culled: it is always round the rider, and one cheap draw
        private static readonly Bounds Everywhere = new Bounds(Vector3.zero, new Vector3(1e6f, 1e6f, 1e6f));

        private readonly SoftMesh _soft;
        private GameObject _root;
        private Mesh _mesh;
        private Material _material;
        private MeshRenderer _renderer;

        /// <summary>What is drawn after the next Upload.</summary>
        public SoftMesh Mesh => _soft;

        /// <summary>Whether anything is being drawn.</summary>
        public bool IsShown => _renderer != null && _renderer.enabled;

        /// <summary>What draws it (for tests).</summary>
        public MeshRenderer Renderer => _renderer;

        /// <summary>Throws when no shader for it is in the build: the caller goes without.</summary>
        public SoftMeshView(string name, int vertices, int indices, int queue, int layer, Transform space)
        {
            _soft = new SoftMesh(vertices, indices);
            _material = SoftTrailMaterial.Create(queue, name);
            if (_material == null) throw new InvalidOperationException("no shader to draw it with");

            _mesh = new Mesh { name = name };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(_soft.Vertices.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3));
            _mesh.SetIndexBufferParams(_soft.Indices.Length, IndexFormat.UInt16);
            _mesh.subMeshCount = 1;
            _mesh.bounds = Everywhere;

            _root = new GameObject(name) { layer = layer };
            if (space != null) _root.transform.SetParent(space, false);
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _root.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _renderer.enabled = false;
        }

        /// <summary>The camera as the soft effects need it, in space's own measure (null: the world's).</summary>
        public static SoftEye Eye(Camera camera, Transform space)
        {
            Transform view = camera.transform;
            Vector3 at = view.position, right = view.right, up = view.up, forward = view.forward;
            if (space != null)
            {
                at = space.InverseTransformPoint(at);
                right = space.InverseTransformDirection(right);
                up = space.InverseTransformDirection(up);
                forward = space.InverseTransformDirection(forward);
            }
            return new SoftEye
            {
                Position = new Vec3(at.x, at.y, at.z),
                Right = new Vec3(right.x, right.y, right.z),
                Up = new Vec3(up.x, up.y, up.z),
                Forward = new Vec3(forward.x, forward.y, forward.z),
                TanHalfFov = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad),
                Aspect = camera.aspect
            };
        }

        /// <summary>Draws what Mesh holds now, seen from eye.</summary>
        public void Upload(in SoftEye eye)
        {
            if (_mesh == null) return;
            if (_soft.IndexCount == 0)
            {
                Hide();
                return;
            }

            if (!SoftTrailMaterial.HasAdd) FadeByHand(eye);
            _mesh.SetIndexBufferData(_soft.Indices, 0, 0, _soft.IndexCount, UploadFlags);
            _mesh.SetVertexBufferData(_soft.Vertices, 0, 0, _soft.VertexCount, 0, UploadFlags);
            var range = new SubMeshDescriptor(0, _soft.IndexCount, MeshTopology.Triangles)
            {
                baseVertex = 0,
                firstVertex = 0,
                vertexCount = _soft.VertexCount,
                bounds = Everywhere
            };
            _mesh.SetSubMesh(0, range, UploadFlags);
            _renderer.enabled = true;
        }

        // The sprites' shader has no fog and no fade in front of the lens: both are taken off the alpha
        private void FadeByHand(in SoftEye eye)
        {
            float density = RenderSettings.fog ? RenderSettings.fogDensity : 0f;
            for (int i = 0; i < _soft.VertexCount; i++)
            {
                ref SoftVertex vertex = ref _soft.Vertices[i];
                float depth = eye.Depth(new Vec3(vertex.X, vertex.Y, vertex.Z));
                float thick = density * depth;
                vertex.A *= Mathf.Clamp01(depth - 1f) * Mathf.Exp(-thick * thick);
            }
        }

        /// <summary>The world has moved by delta: what is drawn goes with it until it is next written.</summary>
        public void Shift(Vector3 delta)
        {
            if (!IsShown) return;
            for (int i = 0; i < _soft.VertexCount; i++)
            {
                ref SoftVertex vertex = ref _soft.Vertices[i];
                vertex.X += delta.x;
                vertex.Y += delta.y;
                vertex.Z += delta.z;
            }
            _mesh.SetVertexBufferData(_soft.Vertices, 0, 0, _soft.VertexCount, 0, UploadFlags);
        }

        /// <summary>Nothing drawn until the next Upload.</summary>
        public void Hide()
        {
            _soft.Clear();
            if (_renderer != null) _renderer.enabled = false;
        }

        public void Dispose()
        {
            Destroy(_root);
            Destroy(_mesh);
            Destroy(_material);
            _root = null;
            _mesh = null;
            _material = null;
            _renderer = null;
        }

        private static void Destroy(UnityEngine.Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(thing);
            else UnityEngine.Object.DestroyImmediate(thing);
        }
    }
}
