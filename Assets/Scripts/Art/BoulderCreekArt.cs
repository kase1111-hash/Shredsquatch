using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The edges of the boulder field's frozen creeks. The mountain's mesh gives a creek its ice in whole
    /// square cells, which along a winding creek would show as a staircase. Along every edge this lays a thin
    /// skin over the cells the edge runs through (BoulderCreeks.EdgeAt): snow over the ice that sticks out
    /// past it, ice over the snow that bites into it, so the creek is seen with the line it is laid out with. The
    /// skin lies in the drawn triangles themselves, Lift over them, with the snow's own smooth
    /// shading. Drawn only: the grip underfoot goes by the cells. Engine-free.
    /// </summary>
    public static class BoulderCreekArt
    {
        /// <summary>The skin lies this far over the mesh (m).</summary>
        public const float Lift = 0.01f;

        /// <summary>
        /// Adds the skin of a chunk of cells x cells mesh cells, chunkSize across, centred on course (originX,
        /// originZ), to b in the chunk's own frame, for the rows of cells from firstRow up to lastRow (not
        /// included), so the work can be spread over frames. ground is the snow as drawn (TerrainSurface) at a course x and z.
        /// </summary>
        public static void AddEdges(ModelBuilder b, int seed, double originX, double originZ, double chunkSize, int cells,
            int firstRow, int lastRow, Func<double, double, float> ground)
        {
            double minZ = originZ - chunkSize * 0.5, cell = chunkSize / cells;
            if (cells < 1 || firstRow >= lastRow || !BoulderFieldLayout.Reaches(minZ, minZ + chunkSize)) return;

            var skin = new Skin(b, originX, originZ, cell, ground);
            int across = cells + 1;
            var edge = new double[across * 2];      // this row of corners and the next
            Row(edge, 0, seed, originX - chunkSize * 0.5, minZ + firstRow * cell, cell, across);
            for (int j = firstRow; j < lastRow && j < cells; j++)
            {
                Row(edge, across, seed, originX - chunkSize * 0.5, minZ + (j + 1) * cell, cell, across);
                double z = minZ + j * cell;
                for (int i = 0; i < cells; i++)
                {
                    double e00 = edge[i], e10 = edge[i + 1], e01 = edge[across + i], e11 = edge[across + i + 1];
                    double least = Math.Min(Math.Min(e00, e10), Math.Min(e01, e11)), most = Math.Max(Math.Max(e00, e10), Math.Max(e01, e11));
                    if (least >= cell * 2 || most <= -cell * 2) continue;

                    double x = originX - chunkSize * 0.5 + i * cell;
                    bool ice = BoulderFieldLayout.IceAt(seed, x + cell * 0.5, z + cell * 0.5) > 0;
                    if (ice ? most <= 0 : least >= 0) continue;     // all of the cell is as it should be

                    // The two triangles as they are drawn (TerrainSurface)
                    skin.Cut(ice, x, z, e00, x, z + cell, e01, x + cell, z + cell, e11);
                    skin.Cut(ice, x, z, e00, x + cell, z + cell, e11, x + cell, z, e10);
                }
                Array.Copy(edge, across, edge, 0, across);
            }
        }

        // How far outside the ice each corner of a row is; far outside where there is no section
        private static void Row(double[] edge, int at, int seed, double minX, double z, double cell, int across)
        {
            CourseSection section = CourseMap.SectionAt(z);
            bool here = section == CourseSection.Boulders;
            int cycle = here ? CourseMap.CycleOf(z) : 0;
            double v = here ? z - CourseMap.SectionStart(CourseSection.Boulders, cycle) : 0;
            for (int i = 0; i < across; i++) edge[at + i] = here ? BoulderCreeks.EdgeAt(seed, cycle, minX + i * cell, v) : 1000;
        }

        // Cuts triangles along the edge and keeps the side that is drawn wrong
        private sealed class Skin
        {
            private readonly ModelBuilder _b;
            private readonly double _originX, _originZ, _step;
            private readonly Func<double, double, float> _ground;
            private readonly double[] _x = new double[4], _z = new double[4];
            private ArtPart _ice, _snow;

            public Skin(ModelBuilder b, double originX, double originZ, double step, Func<double, double, float> ground)
            {
                _b = b;
                _originX = originX;
                _originZ = originZ;
                _step = step;
                _ground = ground;
            }

            // Corners in the order they are wound, each with how far outside the ice it is
            public void Cut(bool ice, double ax, double az, double ae, double bx, double bz, double be, double cx, double cz, double ce)
            {
                // Ice: the part outside gets snow. Snow: the part inside gets ice
                double side = ice ? 1 : -1;
                int n = 0;
                Side(ax, az, ae * side, bx, bz, be * side, ref n);
                Side(bx, bz, be * side, cx, cz, ce * side, ref n);
                Side(cx, cz, ce * side, ax, az, ae * side, ref n);
                if (n < 3) return;

                ArtPart part = ice ? _snow ??= Part(BoulderRampArt.PaintSnow(_b), BoulderRampArt.SnowPart)
                    : _ice ??= Part(BoulderRampArt.PaintIce(_b), BoulderRampArt.IcePart);
                for (int k = 1; k + 1 < n; k++)
                {
                    double area = (_x[k] - _x[0]) * (_z[k + 1] - _z[0]) - (_x[k + 1] - _x[0]) * (_z[k] - _z[0]);
                    if (Math.Abs(area) < 0.02) continue;
                    Corner(part, 0);
                    Corner(part, k);
                    Corner(part, k + 1);
                }
            }

            // One side of the triangle: its first corner if kept, and where the edge crosses it
            private void Side(double ax, double az, double ae, double bx, double bz, double be, ref int n)
            {
                if (ae > 0) Add(ax, az, ref n);
                if (ae > 0 == be > 0) return;
                double t = ae / (ae - be);
                Add(ax + (bx - ax) * t, az + (bz - az) * t, ref n);
            }

            private void Add(double x, double z, ref int n)
            {
                _x[n] = x;
                _z[n++] = z;
            }

            private void Corner(ArtPart part, int k)
            {
                double x = _x[k], z = _z[k];
                part.Vertices.Add(new Vec3((float)(x - _originX), _ground(x, z) + Lift, (float)(z - _originZ)));
                part.Normals.Add(new Vec3(
                    (_ground(x - _step, z) - _ground(x + _step, z)) / (float)(2 * _step), 1f,
                    (_ground(x, z - _step) - _ground(x, z + _step)) / (float)(2 * _step)).Normalized());
            }

            private static ArtPart Part(ModelBuilder b, string name)
            {
                List<ArtPart> parts = b.Build().Parts;
                for (int i = 0; i < parts.Count; i++)
                {
                    if (parts[i].Name == name) return parts[i];
                }
                return null;
            }
        }
    }
}
