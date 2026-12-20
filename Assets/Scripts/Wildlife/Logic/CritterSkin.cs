using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Per-bone models laid out as one rigidly skinned body, ready to become a mesh: one run of
    /// vertices per surface (a submesh and a material each), surfaces in the order they first
    /// appear, and every vertex bound to the one bone whose model it came from. Built in the
    /// bones' own spaces, so the bind poses are all identity. Flat shaded: every triangle has
    /// its own three vertices, in order.
    /// </summary>
    public sealed class CritterSkin
    {
        /// <summary>The first part of each surface name met: its finish is the surface's material.</summary>
        public readonly List<ArtPart> Surfaces = new List<ArtPart>();

        /// <summary>Where each surface's vertices start, and how many it has.</summary>
        public readonly List<int> SurfaceStart = new List<int>();
        public readonly List<int> SurfaceCount = new List<int>();

        public Vec3[] Positions = new Vec3[0];
        public Vec3[] Normals = new Vec3[0];

        /// <summary>The bone every vertex is bound to (weight 1).</summary>
        public int[] Bones = new int[0];

        /// <summary>How many bones the body has (bind poses), used or not.</summary>
        public int BoneCount;

        public int VertexCount => Positions.Length;

        public int TriangleCount => Positions.Length / 3;

        /// <summary>A surface's submesh index by part name, or -1.</summary>
        public int SurfaceIndex(string name)
        {
            for (int i = 0; i < Surfaces.Count; i++)
            {
                if (Surfaces[i].Name == name) return i;
            }
            return -1;
        }

        /// <summary>
        /// The submeshes that take on the snow as the animal hides or fades away, in order: every
        /// surface but the dark ones (WildlifeArt.TakesOnSnow).
        /// </summary>
        public int[] SnowSurfaces()
        {
            var surfaces = new List<int>();
            for (int i = 0; i < Surfaces.Count; i++)
            {
                if (WildlifeArt.TakesOnSnow(Surfaces[i].Name)) surfaces.Add(i);
            }
            return surfaces.ToArray();
        }

        public static CritterSkin Build(IReadOnlyList<ArtModel> bones)
        {
            var skin = new CritterSkin { BoneCount = bones.Count };
            var names = new List<string>();
            int vertexCount = 0;

            for (int bone = 0; bone < bones.Count; bone++)
            {
                if (bones[bone] == null) continue;
                List<ArtPart> parts = bones[bone].Parts;
                for (int p = 0; p < parts.Count; p++)
                {
                    ArtPart part = parts[p];
                    if (part.Vertices.Count == 0) continue;
                    if (!names.Contains(part.Name))
                    {
                        names.Add(part.Name);
                        skin.Surfaces.Add(part);
                    }
                    vertexCount += part.Vertices.Count;
                }
            }

            skin.Positions = new Vec3[vertexCount];
            skin.Normals = new Vec3[vertexCount];
            skin.Bones = new int[vertexCount];

            int next = 0;
            for (int s = 0; s < names.Count; s++)
            {
                int start = next;
                for (int bone = 0; bone < bones.Count; bone++)
                {
                    if (bones[bone] == null) continue;
                    List<ArtPart> parts = bones[bone].Parts;
                    for (int p = 0; p < parts.Count; p++)
                    {
                        ArtPart part = parts[p];
                        if (part.Name != names[s]) continue;

                        for (int v = 0; v < part.Vertices.Count; v++)
                        {
                            skin.Positions[next] = part.Vertices[v];
                            skin.Normals[next] = part.Normals[v];
                            skin.Bones[next] = bone;
                            next++;
                        }
                    }
                }
                skin.SurfaceStart.Add(start);
                skin.SurfaceCount.Add(next - start);
            }
            return skin;
        }
    }
}
