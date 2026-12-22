using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Lays a tiling texture on a part from the six sides of a box, by which way each triangle faces.
    /// It needs no thought from whoever drew the part: a wall, a log and a boulder all get a texture
    /// of the right size, the right way up.
    /// </summary>
    public static class ArtProjection
    {
        // A face at exactly 45 degrees must not change sides with the last bit of its normal
        private const float Bias = 1e-3f;

        /// <summary>
        /// One UV a vertex into the list (emptied first): a face looking up or down takes (x, z), one
        /// looking along x takes (z, y), one looking along z takes (x, y), over the tile's size in
        /// metres. All three corners of a triangle go by the triangle's own face, never by a smoothed
        /// normal, so that it is never torn between two sides.
        /// </summary>
        public static void Box(ArtPart part, float metres, List<Vec2> into)
        {
            into.Clear();
            List<Vec3> vertices = part.Vertices;
            if (into.Capacity < vertices.Count) into.Capacity = vertices.Count;
            float scale = metres > 0f ? 1f / metres : 1f;

            for (int i = 0; i + 2 < vertices.Count; i += 3)
            {
                Vec3 a = vertices[i], b = vertices[i + 1], c = vertices[i + 2];
                Vec3 face = Vec3.Cross(b - a, c - a);
                float x = MathF.Abs(face.X), y = MathF.Abs(face.Y) * (1f + 2f * Bias), z = MathF.Abs(face.Z) * (1f - Bias);
                int side = y >= x && y >= z ? 1 : (x >= z ? 0 : 2);

                into.Add(On(a, side, scale));
                into.Add(On(b, side, scale));
                into.Add(On(c, side, scale));
            }
            while (into.Count < vertices.Count) into.Add(default);
        }

        private static Vec2 On(Vec3 p, int side, float scale)
        {
            switch (side)
            {
                case 0: return new Vec2(p.Z * scale, p.Y * scale);
                case 1: return new Vec2(p.X * scale, p.Z * scale);
                default: return new Vec2(p.X * scale, p.Y * scale);
            }
        }
    }
}
