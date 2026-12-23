using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// Turns NpcArt's per-bone models into one skinned mesh per archetype: one submesh per
    /// surface (so a rider is one renderer with a handful of materials), every vertex bound
    /// rigidly to its bone, built in the bone's own space with identity bind poses. The mesh
    /// stays readable so WebGL can skin it on the CPU. Built on first use and kept until the
    /// director that owns the cache is destroyed. Past the archetypes come a slot for the
    /// business mogul without his skis (mugged) and one for every archetype on foot.
    /// </summary>
    public sealed class NpcBodyCache
    {
        private const int MuggedSlot = NpcArchetypes.Count;

        private const int FirstOnFootSlot = MuggedSlot + 1;
        private const int Slots = FirstOnFootSlot + NpcArchetypes.Count;

        private readonly Mesh[] _meshes = new Mesh[Slots];
        private readonly Material[][] _materials = new Material[Slots][];

        /// <summary>The body for an archetype; template is any URP/Lit material to copy (null: the shader by name).</summary>
        public bool TryGet(NpcArchetype archetype, Material template, out Mesh mesh, out Material[] materials)
        {
            int index = (int)archetype;
            if (index < 0 || index >= NpcArchetypes.Count) index = 0;

            if (_meshes[index] == null) Build(index, (NpcArchetype)index, NpcKit.Riding, template);

            mesh = _meshes[index];
            materials = _materials[index];
            return mesh != null && materials != null;
        }

        /// <summary>The business mogul's body without his skis (mugged): same surfaces, the same shared materials.</summary>
        public bool TryGetMugged(Material template, out Mesh mesh, out Material[] materials)
        {
            if (_meshes[MuggedSlot] == null) Build(MuggedSlot, NpcArchetype.BusinessMogul, NpcKit.NoSkis, template);

            mesh = _meshes[MuggedSlot];
            materials = _materials[MuggedSlot];
            return mesh != null && materials != null;
        }

        /// <summary>
        /// An archetype in its boots alone, no skis, poles, board or machine: for NpcStyle.OnFoot poses (standing,
        /// walking, sitting, lying). Its bones are NpcRig's, and the bounds hold every one of those poses.
        /// </summary>
        public bool TryGetOnFoot(NpcArchetype archetype, Material template, out Mesh mesh, out Material[] materials)
        {
            int index = (int)archetype;
            if (index < 0 || index >= NpcArchetypes.Count) index = 0;

            int slot = FirstOnFootSlot + index;
            if (_meshes[slot] == null) Build(slot, (NpcArchetype)index, NpcKit.OnFoot, template);

            mesh = _meshes[slot];
            materials = _materials[slot];
            return mesh != null && materials != null;
        }

        /// <summary>Destroy every mesh this cache made, the mugged mogul's too (the materials are shared art and stay).</summary>
        public void Clear()
        {
            for (int i = 0; i < _meshes.Length; i++)
            {
                if (_meshes[i] != null)
                {
                    // Outside play (an editor test) a mesh can only be destroyed at once
                    if (Application.isPlaying) Object.Destroy(_meshes[i]);
                    else Object.DestroyImmediate(_meshes[i]);
                }
                _meshes[i] = null;
                _materials[i] = null;
            }
        }

        private void Build(int slot, NpcArchetype archetype, NpcKit kit, Material template)
        {
            ArtModel[] bones = NpcArt.BuildBody(archetype, kit);

            // Surfaces in the order they first appear; each becomes one submesh and one material
            var surfaces = new List<ArtPart>();
            var names = new List<string>();
            int vertexCount = 0;
            for (int bone = 0; bone < bones.Length; bone++)
            {
                List<ArtPart> parts = bones[bone].Parts;
                for (int p = 0; p < parts.Count; p++)
                {
                    ArtPart part = parts[p];
                    if (part.Vertices.Count == 0) continue;
                    if (!names.Contains(part.Name))
                    {
                        names.Add(part.Name);
                        surfaces.Add(part);
                    }
                    vertexCount += part.Vertices.Count;
                }
            }

            if (vertexCount == 0 || names.Count == 0) return;

            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var weights = new BoneWeight[vertexCount];
            var triangles = new int[names.Count][];
            int next = 0;

            for (int s = 0; s < names.Count; s++)
            {
                int start = next;
                for (int bone = 0; bone < bones.Length; bone++)
                {
                    List<ArtPart> parts = bones[bone].Parts;
                    for (int p = 0; p < parts.Count; p++)
                    {
                        ArtPart part = parts[p];
                        if (part.Name != names[s]) continue;

                        for (int v = 0; v < part.Vertices.Count; v++)
                        {
                            Vec3 position = part.Vertices[v];
                            Vec3 normal = part.Normals[v];
                            vertices[next] = new Vector3(position.X, position.Y, position.Z);
                            normals[next] = new Vector3(normal.X, normal.Y, normal.Z);
                            weights[next] = new BoneWeight { boneIndex0 = bone, weight0 = 1f };
                            next++;
                        }
                    }
                }

                // Flat shaded: every triangle has its own three vertices, in order
                var indices = new int[next - start];
                for (int i = 0; i < indices.Length; i++) indices[i] = start + i;
                triangles[s] = indices;
            }

            var bindposes = new Matrix4x4[NpcRig.BoneCount];
            for (int i = 0; i < bindposes.Length; i++) bindposes[i] = Matrix4x4.identity;

            var mesh = new Mesh { name = "NpcBody " + archetype + (kit == NpcKit.Riding ? "" : " " + kit) };
            if (vertexCount > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.boneWeights = weights;
            mesh.bindposes = bindposes;
            mesh.subMeshCount = names.Count;
            for (int s = 0; s < names.Count; s++) mesh.SetTriangles(triangles[s], s, false);
            mesh.bounds = NpcRider.BodyBounds;

            var materials = new Material[names.Count];
            for (int s = 0; s < names.Count; s++) materials[s] = ArtMeshFactory.GetPlainMaterial(surfaces[s], template);

            _meshes[slot] = mesh;
            _materials[slot] = materials;
        }
    }
}
