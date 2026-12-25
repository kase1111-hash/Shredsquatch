using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Rendering;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One chunk's piece of an ice river (TerrainGenerator.IceRiver.cs makes and fills it): its ice, frozen walls and light as children, each
    /// one mesh that is both seen and met. The meshes are this piece's own and go when it does, and nothing of it is drawn while
    /// the camera is too far off to see it through the river's air.
    /// </summary>
    public class IceRiverPiece : MonoBehaviour
    {
        public const string Name = "IceRiver", TopName = "IceRiverTop", PackedName = "IceRiverPacked", RimsName = "IceRiverRims", VaultName = "IceRiverVault",
            BendsName = "IceRiverBends", FallsName = "IceRiverFalls", WedgesName = "IceRiverWedges", LightName = "IceRiverLight", TunnelName = "IceRiverTunnel";

        private const float CheckInterval = 0.4f;

        /// <summary>What a part is to a rider.</summary>
        public enum Touch
        {
            /// <summary>The top of the ice, ridden on.</summary>
            Top,
            /// <summary>Snow or ice under it that is ridden on.</summary>
            Ridden,
            /// <summary>A wall or a vault nobody is hurt on.</summary>
            Soft
        }

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private float _show = 420f, _nextCheck, _half;
        private bool _shown = true;
        private Transform _viewer;

        /// <summary>show: how near the camera has to be to the chunk's edge for it to be drawn (m). half: half the chunk's side.</summary>
        public void Init(float show, float half)
        {
            _show = show;
            _half = half;
        }

        /// <summary>Adds a part as a child of its own, seen and met; nothing for an empty one.</summary>
        public GameObject Add(string name, ArtPart part, Material material, Touch touch, bool ice, bool shadows)
        {
            if (part.Vertices.Count == 0) return null;
            Mesh mesh = MeshOf(name, part);
            _meshes.Add(mesh);
            var child = new GameObject(name) { layer = ParkFeatureBuilder.GroundLayer };
            child.transform.SetParent(transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            Draw(child, material, shadows);

            // Everybody who looks for the ground from above looks through all of it: under it is the bed
            RoofDeck.Mark(child, 0f);
            if (touch == Touch.Soft) child.AddComponent<SoftWall>();
            else child.AddComponent<SignedDeck>();
            if (touch == Touch.Top) child.AddComponent<IceRiverSheet>();
            if (ice) child.AddComponent<IceDeck>();
            child.AddComponent<MeshCollider>().sharedMesh = mesh;
            return child;
        }

        /// <summary>Adds the light through the holes and the dark in the mouth, which nobody meets.</summary>
        public void AddLight(SoftMesh soft, Material material)
        {
            if (soft.IndexCount == 0 || material == null) return;
            var mesh = new Mesh { name = LightName };
            mesh.SetVertexBufferParams(soft.VertexCount,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3));
            mesh.SetVertexBufferData(soft.Vertices, 0, 0, soft.VertexCount);
            mesh.SetIndexBufferParams(soft.IndexCount, IndexFormat.UInt16);
            mesh.SetIndexBufferData(soft.Indices, 0, 0, soft.IndexCount);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, soft.IndexCount));
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            _meshes.Add(mesh);

            var child = new GameObject(LightName) { layer = gameObject.layer };
            child.transform.SetParent(transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            Draw(child, material, false).receiveShadows = false;
        }

        private MeshRenderer Draw(GameObject child, Material material, bool shadows)
        {
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (!shadows) renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = _shown;
            _renderers.Add(renderer);
            return renderer;
        }

        private static Mesh MeshOf(string name, ArtPart part)
        {
            var weld = new RiverWeld(part);
            int count = weld.Vertices.Count;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vec3 v = weld.Vertices[i], n = weld.Normals[i];
                vertices[i] = new Vector3(v.X, v.Y, v.Z);
                normals[i] = new Vector3(n.X, n.Y, n.Z);
            }
            // It stays readable: a player cannot make a collider of a mesh that is not (ArtMeshFactory.BuildMesh)
            var mesh = new Mesh { name = name, vertices = vertices, normals = normals };
            if (weld.Uvs.Count == count)
            {
                var uvs = new Vector2[count];
                for (int i = 0; i < count; i++) uvs[i] = new Vector2(weld.Uvs[i].X, weld.Uvs[i].Y);
                mesh.uv = uvs;
            }
            mesh.triangles = weld.Triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + CheckInterval;
            if (_viewer == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                _viewer = main.transform;
            }

            Vector3 at = _viewer.position - transform.position;
            float x = Mathf.Max(0f, Mathf.Abs(at.x) - _half), z = Mathf.Max(0f, Mathf.Abs(at.z) - _half);
            bool show = x * x + z * z < _show * _show;
            if (show == _shown) return;
            _shown = show;
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] != null) _renderers[i].enabled = show;
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _meshes.Count; i++)
            {
                if (_meshes[i] != null) Destroy(_meshes[i]);
            }
            _meshes.Clear();
        }
    }
}
