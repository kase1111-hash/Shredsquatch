using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>What the player put on the Classic outfit's body. The default is what it has always worn.</summary>
    public readonly struct RiderClothes : IEquatable<RiderClothes>
    {
        public readonly JacketStyle Jacket;
        public readonly PantsStyle Pants;

        public RiderClothes(JacketStyle jacket, PantsStyle pants)
        {
            Jacket = Gear.Resolve(jacket);
            Pants = Gear.Resolve(pants);
        }

        /// <summary>The jacket goes into the pants, not over them.</summary>
        public bool Tucked => Pants == PantsStyle.Bibs;

        public bool Equals(RiderClothes other) => Jacket == other.Jacket && Pants == other.Pants;
        public override bool Equals(object obj) => obj is RiderClothes other && Equals(other);
        public override int GetHashCode() => (int)Jacket * 31 + (int)Pants;
        public override string ToString() => Jacket + "/" + Pants;
    }

    /// <summary>
    /// A piece of clothing in place of one of the body's own pieces, in the space of the socket it is
    /// worn on. The same key is always the same mesh.
    /// </summary>
    public sealed class RiderGarment
    {
        public readonly string Key;
        private readonly Func<BodyMesh> _build;

        public RiderGarment(string key, Func<BodyMesh> build)
        {
            Key = key;
            _build = build;
        }

        public BodyMesh Build() => _build();
    }

    /// <summary>
    /// Sews a garment: sheets of cloth, each smooth in itself, into one mesh. Every vertex knows its
    /// place on the garment's painted cloth (ClothesPaint).
    /// </summary>
    internal sealed class Tailor
    {
        private readonly BodyMesh _mesh = new BodyMesh();

        /// <summary>
        /// Cloth round a body: from ring to ring, which may turn inwards at a hem or a collar. The seam is
        /// at the back (-Z). Rings that rise face out. lift, where there is one, says how much higher than
        /// its ring a point is: a hem need not be level.
        /// </summary>
        public void Tube(IReadOnlyList<BodySection> rings, int sides, ClothArea area, Func<float, float, float> lift = null)
        {
            int first = _mesh.Vertices.Count, start = _mesh.Triangles.Count, row = sides + 1;
            for (int i = 0; i < rings.Count; i++)
            {
                BodySection ring = rings[i];
                for (int j = 0; j < row; j++)
                {
                    float turn = 2f * j / sides - 1f, angle = (j % sides) * 2f * MathF.PI / sides - MathF.PI;
                    float y = lift != null ? ring.Y + lift(turn, ring.Y) : ring.Y;
                    Add(new Vec3(ring.Cx + ring.A * MathF.Sin(angle), y, ring.Cz + ring.B * MathF.Cos(angle)), ClothesPaint.Place(area, turn, ring.Y));
                }
            }
            for (int i = 0; i + 1 < rings.Count; i++)
            {
                for (int j = 0; j < sides; j++)
                {
                    int a = first + i * row + j, b = a + 1, c = a + row, d = c + 1;
                    Face(a, b, c);
                    Face(b, d, c);
                }
            }
            Smooth(first, start);
        }

        /// <summary>
        /// A piece sewn on: at(s, t) is where it is, s from 0 to 1 the way the turn grows (on the chest, from
        /// the rider's left to the right) and t from low to high Y. It lies on one swatch, or where uv says.
        /// </summary>
        public void Patch(int across, int up, Func<float, float, Vec3> at, ClothSwatch swatch)
        {
            Patch(across, up, at, (s, t) => ClothesPaint.Place(swatch, s, t));
        }

        public void Patch(int across, int up, Func<float, float, Vec3> at, Func<float, float, Vec2> uv)
        {
            int first = _mesh.Vertices.Count, start = _mesh.Triangles.Count, row = across + 1;
            for (int i = 0; i <= up; i++)
            {
                for (int j = 0; j <= across; j++)
                {
                    float s = (float)j / across, t = (float)i / up;
                    Add(at(s, t), uv(s, t));
                }
            }
            for (int i = 0; i < up; i++)
            {
                for (int j = 0; j < across; j++)
                {
                    int a = first + i * row + j, b = a + 1, c = a + row, d = c + 1;
                    Face(a, b, c);
                    Face(b, d, c);
                }
            }
            Smooth(first, start);
        }

        public BodyMesh Finish() => _mesh;

        /// <summary>The same garment for the other side: right for left.</summary>
        public static BodyMesh Mirrored(BodyMesh mesh)
        {
            var other = new BodyMesh();
            for (int i = 0; i < mesh.Vertices.Count; i++)
            {
                Vec3 v = mesh.Vertices[i], n = mesh.Normals[i];
                other.Vertices.Add(new Vec3(-v.X, v.Y, v.Z));
                other.Normals.Add(new Vec3(-n.X, n.Y, n.Z));
            }
            other.Uvs.AddRange(mesh.Uvs);
            for (int i = 0; i < mesh.Triangles.Count; i += 3)
            {
                other.Triangles.Add(mesh.Triangles[i]);
                other.Triangles.Add(mesh.Triangles[i + 2]);
                other.Triangles.Add(mesh.Triangles[i + 1]);
            }
            return other;
        }

        private void Add(Vec3 position, Vec2 uv)
        {
            _mesh.Vertices.Add(position);
            _mesh.Normals.Add(Vec3.Up);
            _mesh.Uvs.Add(uv);
        }

        private void Face(int a, int b, int c)
        {
            Vec3 at = _mesh.Vertices[a];
            if (Vec3.Cross(_mesh.Vertices[b] - at, _mesh.Vertices[c] - at).Length < 1e-9f) return;    // a point, not a face
            _mesh.Triangles.Add(a);
            _mesh.Triangles.Add(b);
            _mesh.Triangles.Add(c);
        }

        // The normals of the vertices from first on, by the faces from start on: vertices in one place are
        // one, so that the seam does not show
        private void Smooth(int first, int start)
        {
            var sums = new Dictionary<(int, int, int), Vec3>();
            for (int i = start; i < _mesh.Triangles.Count; i += 3)
            {
                Vec3 a = _mesh.Vertices[_mesh.Triangles[i]], b = _mesh.Vertices[_mesh.Triangles[i + 1]], c = _mesh.Vertices[_mesh.Triangles[i + 2]];
                Vec3 face = Vec3.Cross(b - a, c - a);
                for (int k = 0; k < 3; k++)
                {
                    (int, int, int) at = Spot(_mesh.Vertices[_mesh.Triangles[i + k]]);
                    sums.TryGetValue(at, out Vec3 sum);
                    sums[at] = sum + face;
                }
            }
            for (int i = first; i < _mesh.Vertices.Count; i++)
            {
                if (sums.TryGetValue(Spot(_mesh.Vertices[i]), out Vec3 sum)) _mesh.Normals[i] = sum.Normalized();
            }
        }

        private static (int, int, int) Spot(Vec3 v)
        {
            return ((int)MathF.Round(v.X * 20000f), (int)MathF.Round(v.Y * 20000f), (int)MathF.Round(v.Z * 20000f));
        }
    }
}
