using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The points and triangles of a see-through effect, written anew every frame into arrays made
    /// once. Full arrays take no more: what does not fit is left out, and nothing is allocated.
    /// Engine-free, so the look can be drawn and tested without Unity; SoftMeshView uploads it.
    /// </summary>
    public sealed class SoftMesh
    {
        public readonly SoftVertex[] Vertices;
        public readonly ushort[] Indices;

        public int VertexCount { get; private set; }
        public int IndexCount { get; private set; }
        public int Triangles => IndexCount / 3;

        public SoftMesh(int vertices, int indices)
        {
            Vertices = new SoftVertex[Math.Min(vertices, ushort.MaxValue)];
            Indices = new ushort[indices];
        }

        public void Clear()
        {
            VertexCount = 0;
            IndexCount = 0;
        }

        /// <summary>True while that many more points and corners fit: ask before a thing is begun, so none is half drawn.</summary>
        public bool HasRoom(int vertices, int indices)
        {
            return VertexCount + vertices <= Vertices.Length && IndexCount + indices <= Indices.Length;
        }

        /// <summary>A new point; its number, or -1 when there is no more room.</summary>
        public int Add(Vec3 at, ArtColor linear, float alpha, float u, float v, float add)
        {
            if (VertexCount >= Vertices.Length) return -1;
            ref SoftVertex vertex = ref Vertices[VertexCount];
            vertex.X = at.X;
            vertex.Y = at.Y;
            vertex.Z = at.Z;
            vertex.R = linear.R;
            vertex.G = linear.G;
            vertex.B = linear.B;
            vertex.A = alpha;
            vertex.U = u;
            vertex.V = v;
            vertex.Add = add;
            return VertexCount++;
        }

        /// <summary>Two triangles between four points, in order round the edge.</summary>
        public void Quad(int a, int b, int c, int d)
        {
            if (a < 0 || b < 0 || c < 0 || d < 0 || IndexCount + 6 > Indices.Length) return;
            Indices[IndexCount++] = (ushort)a;
            Indices[IndexCount++] = (ushort)b;
            Indices[IndexCount++] = (ushort)c;
            Indices[IndexCount++] = (ushort)a;
            Indices[IndexCount++] = (ushort)c;
            Indices[IndexCount++] = (ushort)d;
        }

        /// <summary>The strip between two rows of points that were added one after the other, across points in each.</summary>
        public void Join(int earlier, int later, int across)
        {
            if (earlier < 0 || later < 0) return;
            for (int i = 0; i + 1 < across; i++) Quad(earlier + i, earlier + i + 1, later + i + 1, later + i);
        }

        /// <summary>A display (sRGB) channel as linear light.</summary>
        public static float Linear(float display)
        {
            if (!(display > 0f)) return 0f;
            return display <= 0.04045f ? display / 12.92f : MathF.Pow((display + 0.055f) / 1.055f, 2.4f);
        }

        /// <summary>A display colour as linear light.</summary>
        public static ArtColor Linear(float r, float g, float b) => new ArtColor(Linear(r), Linear(g), Linear(b));
    }
}
