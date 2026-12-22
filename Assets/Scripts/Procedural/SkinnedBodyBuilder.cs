using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Procedural
{
    /// <summary>
    /// Turns per-bone art models into one rigidly skinned mesh and its materials: one submesh
    /// per surface (so a body is one renderer with a handful of materials), every vertex bound
    /// to its bone, built in the bone's own space with identity bind poses. The mesh stays
    /// readable so WebGL can skin it on the CPU. The caller owns the mesh; the materials are
    /// the shared art materials (ArtMeshFactory.GetMaterial).
    /// </summary>
    public static class SkinnedBodyBuilder
    {
        /// <summary>
        /// Build the mesh for bones (bones[i] is skinned to bone i) with these render bounds.
        /// False, with nothing made, when the models have no triangles.
        /// </summary>
        public static bool Build(string name, IReadOnlyList<ArtModel> bones, Material template, Bounds bounds,
            out Mesh mesh, out Material[] materials)
        {
            return Build(name, CritterSkin.Build(bones), template, bounds, out mesh, out materials);
        }

        /// <summary>The same, from a layout already made (it says which submesh is which surface).</summary>
        public static bool Build(string name, CritterSkin skin, Material template, Bounds bounds,
            out Mesh mesh, out Material[] materials)
        {
            mesh = null;
            materials = null;
            int count = skin.VertexCount;
            int surfaces = skin.Surfaces.Count;
            if (count == 0 || surfaces == 0) return false;

            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                Vec3 p = skin.Positions[i];
                Vec3 n = skin.Normals[i];
                vertices[i] = new Vector3(p.X, p.Y, p.Z);
                normals[i] = new Vector3(n.X, n.Y, n.Z);
                weights[i] = new BoneWeight { boneIndex0 = skin.Bones[i], weight0 = 1f };
            }

            var bindposes = new Matrix4x4[skin.BoneCount];
            for (int i = 0; i < bindposes.Length; i++) bindposes[i] = Matrix4x4.identity;

            mesh = new Mesh { name = name };
            if (count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.boneWeights = weights;
            mesh.bindposes = bindposes;
            mesh.subMeshCount = surfaces;
            for (int s = 0; s < surfaces; s++)
            {
                // Flat shaded: every triangle has its own three vertices, in order
                int start = skin.SurfaceStart[s];
                var indices = new int[skin.SurfaceCount[s]];
                for (int i = 0; i < indices.Length; i++) indices[i] = start + i;
                mesh.SetTriangles(indices, s, false);
            }
            mesh.bounds = bounds;

            materials = new Material[surfaces];
            for (int s = 0; s < surfaces; s++) materials[s] = ArtMeshFactory.GetPlainMaterial(skin.Surfaces[s], template);
            return true;
        }

        /// <summary>
        /// The bones (empty transforms named as given, under a "Rig" child of body) and the one
        /// renderer that draws the skin over them, set up as every skinned body in the game is:
        /// one bone per vertex, culled by its bounds (not updated off screen), no motion vectors.
        /// </summary>
        public static SkinnedMeshRenderer CreateRenderer(Transform body, string[] boneNames, bool shadows, out Transform rig,
            out Transform[] bones)
        {
            int layer = body.gameObject.layer;
            rig = new GameObject("Rig").transform;
            rig.gameObject.layer = layer;
            rig.SetParent(body, false);

            bones = new Transform[boneNames.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                var bone = new GameObject(boneNames[i]).transform;
                bone.gameObject.layer = layer;
                bone.SetParent(rig, false);
                bones[i] = bone;
            }

            var skinObject = new GameObject("Body");
            skinObject.layer = layer;
            skinObject.transform.SetParent(body, false);
            var skin = skinObject.AddComponent<SkinnedMeshRenderer>();
            skin.bones = bones;
            skin.rootBone = rig;
            skin.updateWhenOffscreen = false;
            skin.quality = SkinQuality.Bone1;
            skin.skinnedMotionVectors = false;
            skin.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            skin.receiveShadows = shadows;
            return skin;
        }
    }
}
