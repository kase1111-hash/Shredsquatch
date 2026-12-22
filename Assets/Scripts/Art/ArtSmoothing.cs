using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Rounds a faceted part by its normals alone: where faces meet at less than the crease angle the
    /// light runs over the edge, and where they meet more sharply it stays an edge. No triangle or
    /// vertex is added or moved.
    /// </summary>
    public static class ArtSmoothing
    {
        // Corners this close (metres) are one point of the surface. The cells they are looked up in are
        // larger, so that only a corner near a cell's side has to look next door as well.
        private const float Weld = 1e-4f;
        private const float Cell = 2e-3f;

        /// <summary>
        /// Make every normal of the part again from its triangles: at each corner the mean of the faces
        /// that meet there within creaseDegrees of the corner's own, the larger ones counting for more.
        /// 0 (or less) makes the part flat. Doing it twice changes nothing.
        /// </summary>
        public static void Apply(ArtPart part, float creaseDegrees)
        {
            List<Vec3> vertices = part.Vertices, normals = part.Normals;
            int faces = vertices.Count / 3;
            while (normals.Count < vertices.Count) normals.Add(Vec3.Up);

            // Twice each face's area along its normal, and the normal itself
            var spans = new Vec3[faces];
            var flat = new Vec3[faces];
            for (int f = 0; f < faces; f++)
            {
                Vec3 a = vertices[f * 3];
                spans[f] = Vec3.Cross(vertices[f * 3 + 1] - a, vertices[f * 3 + 2] - a);
                flat[f] = spans[f].Length > 1e-12f ? spans[f].Normalized() : normals[f * 3];
            }

            if (creaseDegrees <= 0f)
            {
                for (int i = 0; i < faces * 3; i++) normals[i] = flat[i / 3];
                return;
            }

            // The corners at one point as a chain: first[point] is one of them, next[corner] the one after
            var pointOf = new int[faces * 3];
            var next = new int[faces * 3];
            var first = new List<int>();
            var points = new Dictionary<(int, int, int), int>();
            var nextPoint = new List<int>();
            for (int i = 0; i < pointOf.Length; i++)
            {
                Vec3 v = vertices[i];
                int point = Find(v, vertices, points, first, nextPoint);
                if (point < 0)
                {
                    point = first.Count;
                    first.Add(i);
                    next[i] = -1;
                    (int, int, int) cell = (CellOf(v.X), CellOf(v.Y), CellOf(v.Z));
                    nextPoint.Add(points.TryGetValue(cell, out int other) ? other : -1);
                    points[cell] = point;
                }
                else
                {
                    // Behind the first corner, which stays where the point is
                    next[i] = next[first[point]];
                    next[first[point]] = i;
                }
                pointOf[i] = point;
            }

            float least = MathF.Cos(MathF.Min(creaseDegrees, 180f) * (MathF.PI / 180f)) - 1e-5f;
            for (int i = 0; i < pointOf.Length; i++)
            {
                Vec3 own = flat[i / 3], sum = Vec3.Zero;
                for (int k = first[pointOf[i]]; k >= 0; k = next[k])
                {
                    if (Vec3.Dot(own, flat[k / 3]) >= least) sum = sum + spans[k / 3];
                }
                normals[i] = sum.Length > 1e-12f ? sum.Normalized() : own;
            }
        }

        private static int CellOf(float v) => (int)MathF.Floor(v / Cell);

        // The point already made within Weld of v, or -1
        private static int Find(Vec3 v, List<Vec3> vertices, Dictionary<(int, int, int), int> points, List<int> first, List<int> nextPoint)
        {
            int x0 = CellOf(v.X - Weld), x1 = CellOf(v.X + Weld);
            int y0 = CellOf(v.Y - Weld), y1 = CellOf(v.Y + Weld);
            int z0 = CellOf(v.Z - Weld), z1 = CellOf(v.Z + Weld);
            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= y1; y++)
                {
                    for (int z = z0; z <= z1; z++)
                    {
                        if (!points.TryGetValue((x, y, z), out int point)) continue;
                        for (; point >= 0; point = nextPoint[point])
                        {
                            if ((vertices[first[point]] - v).Length <= Weld) return point;
                        }
                    }
                }
            }
            return -1;
        }
    }
}
