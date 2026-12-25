using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The meshes of the two outfits, Santa's and the rides': each a sleigh and its team in one skin, built the first time
    /// one is out and kept, as there is only ever one of each on the slope.
    /// </summary>
    public sealed class SleighBodies
    {
        public sealed class Set
        {
            public LightShowModel Model;
            public Mesh Sleigh, Team;
            public int Pairs;
        }

        private readonly Set[] _sets = new Set[2];

        /// <summary>
        /// An outfit's meshes, one of them made a call (they are asked for once a frame, far ahead of the rider): null until
        /// both are there.
        /// </summary>
        public Set Get(bool santa, bool light)
        {
            int index = santa ? 1 : 0;
            Set set = _sets[index];
            string name = santa ? "SantaSleigh" : "Sleigh";
            if (set == null)
            {
                LightShowModel model = SleighArt.Sleigh(santa, light);
                _sets[index] = new Set { Model = model, Pairs = SleighRig.Pairs(santa, light), Sleigh = ArtMeshFactory.BuildMesh(name, LightShowArt.AsArt(name, model).Parts[0]) };
                return null;
            }
            if (set.Team != null) return set;
            set.Team = Skin(name + "Team", SleighArt.Team(set.Pairs, santa, light));
            return null;
        }

        // As SkinnedBodyBuilder's: a bone a vertex, bound where it is. Painted from one picture, so one surface, and left
        // readable, as a browser skins it on the processor
        private static Mesh Skin(string name, SleighSkin skin)
        {
            int count = skin.Vertices.Length;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uvs = new Vector2[count];
            var weights = new BoneWeight[count];
            var indices = new int[count];
            for (int i = 0; i < count; i++)
            {
                Vec3 p = skin.Vertices[i], n = skin.Normals[i];
                Vec2 uv = LightShowPalette.Uv(skin.Cells[i]);
                vertices[i] = new Vector3(p.X, p.Y, p.Z);
                normals[i] = new Vector3(n.X, n.Y, n.Z);
                uvs[i] = new Vector2(uv.X, uv.Y);
                weights[i] = new BoneWeight { boneIndex0 = skin.Bones[i], weight0 = 1f };
                indices[i] = i;
            }

            var binds = new Matrix4x4[skin.BoneCount];
            for (int i = 0; i < binds.Length; i++) binds[i] = Matrix4x4.identity;

            var mesh = new Mesh { name = name };
            if (count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.boneWeights = weights;
            mesh.bindposes = binds;
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = TeamBounds(skin.BoneCount / SleighRig.BoneCount(1));
            return mesh;
        }

        /// <summary>The room a team takes from the sleigh's middle, whichever way it goes.</summary>
        public static Bounds TeamBounds(int pairs)
        {
            float reach = SleighRig.Front(pairs) + 1f;
            return new Bounds(Vector3.zero, new Vector3(2f * reach, 2f * reach, 2f * reach));
        }

        public void Clear()
        {
            for (int i = 0; i < _sets.Length; i++)
            {
                if (_sets[i] == null) continue;
                Drop(_sets[i].Sleigh);
                Drop(_sets[i].Team);
                _sets[i] = null;
            }
        }

        private static void Drop(Mesh mesh)
        {
            if (mesh == null) return;
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }
    }
}
