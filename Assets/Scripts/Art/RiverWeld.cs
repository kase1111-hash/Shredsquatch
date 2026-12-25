using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A part with every corner that several of its triangles share kept once: the ice river's meshes are smooth and large and stay in memory for
    /// their colliders, and this leaves a fifth of them. Corners are shared only where place, normal and picture are all the same. Engine-free.
    /// </summary>
    public sealed class RiverWeld
    {
        public readonly List<Vec3> Vertices = new List<Vec3>(), Normals = new List<Vec3>();

        /// <summary>Empty for a part that has no picture.</summary>
        public readonly List<Vec2> Uvs = new List<Vec2>();
        public readonly int[] Triangles;

        private readonly struct Corner : IEquatable<Corner>
        {
            private readonly Vec3 _at, _normal;
            private readonly Vec2 _uv;

            public Corner(Vec3 at, Vec3 normal, Vec2 uv)
            {
                _at = at;
                _normal = normal;
                _uv = uv;
            }

            public bool Equals(Corner o)
            {
                return _at.X == o._at.X && _at.Y == o._at.Y && _at.Z == o._at.Z && _normal.X == o._normal.X && _normal.Y == o._normal.Y && _normal.Z == o._normal.Z
                    && _uv.X == o._uv.X && _uv.Y == o._uv.Y;
            }

            public override bool Equals(object other) => other is Corner corner && Equals(corner);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = _at.X.GetHashCode() * 397 ^ _at.Z.GetHashCode();
                    return (hash * 397 ^ _at.Y.GetHashCode()) * 397 ^ _normal.X.GetHashCode();
                }
            }
        }

        public RiverWeld(ArtPart part)
        {
            int count = part.Vertices.Count;
            bool pictured = part.Uvs.Count == count;
            Triangles = new int[count];
            var known = new Dictionary<Corner, int>(count / 3);
            for (int i = 0; i < count; i++)
            {
                Vec2 uv = pictured ? part.Uvs[i] : default;
                var corner = new Corner(part.Vertices[i], part.Normals[i], uv);
                if (!known.TryGetValue(corner, out int at))
                {
                    at = Vertices.Count;
                    known.Add(corner, at);
                    Vertices.Add(part.Vertices[i]);
                    Normals.Add(part.Normals[i]);
                    if (pictured) Uvs.Add(uv);
                }
                Triangles[i] = at;
            }
        }
    }
}
