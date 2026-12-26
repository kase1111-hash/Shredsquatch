using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The ridge's snow over a tunnel that goes through it. The chunk's own snow is cut down to the tunnel's floor there (SnowTunnelThrough.InSlot), so
    /// every square of the grid with a corner that was cut down gets the snow back that it had, as a lid of its own. Only at the foot of the
    /// rock there is none: the tunnel's hood stands there, and the step up behind the face is covered by the rock as everywhere in the couloir. Engine-free.
    /// </summary>
    public static class SnowTunnelLid
    {
        // A lid lies at least so much over a tunnel's hump (m)
        private const double Over = 1;

        /// <summary>
        /// How much of the ridge was cut away at each vertex of a grid (m): cut[x, y] is the one at course (firstX + x * spacing, firstZ + y * spacing). False, and cut left as it was, where nothing is.
        /// </summary>
        public static bool Cut(int seed, TerrainFeatureSettings s, double firstX, double firstZ, double spacing, float[,] cut)
        {
            int width = cut.GetLength(0), height = cut.GetLength(1);
            var tunnels = new List<SnowTunnel>();
            const double Past = SnowTunnelThrough.SlotPast + SnowTunnelThrough.SlotHalf;
            SnowTunnelLayout.InRect(seed, s, firstX - Past, firstZ - Past, firstX + width * spacing + Past, firstZ + height * spacing + Past, tunnels);
            tunnels.RemoveAll(t => t.Place != SnowTunnelPlace.Ridge);
            if (tunnels.Count == 0) return false;

            bool any = false;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    double deep = SnowTunnelThrough.CutAt(seed, s, firstX + x * spacing, firstZ + y * spacing);
                    cut[x, y] = (float)deep;
                    if (deep > 0) any = true;
                }
            }
            return any;
        }

        /// <summary>
        /// The squares that get a lid, by the vertex at their corner of least x and z. cut is one ring of vertices wider than the chunk's own grid (Cut), and so are the numbers: square (x, y)
        /// of the chunk goes from vertex cut[x + 1, y + 1] to cut[x + 2, y + 2].
        /// </summary>
        public static void Squares(int seed, double firstX, double firstZ, double spacing, float[,] cut, List<(int X, int Y)> output)
        {
            int across = cut.GetLength(0) - 3, down = cut.GetLength(1) - 3;
            for (int y = 0; y < down; y++)
            {
                for (int x = 0; x < across; x++)
                {
                    if (!(cut[x + 1, y + 1] > 0 || cut[x + 2, y + 1] > 0 || cut[x + 1, y + 2] > 0 || cut[x + 2, y + 2] > 0)) continue;
                    bool high = true;
                    for (int k = 0; k < 4 && high; k++)
                    {
                        double wx = firstX + (x + 1 + (k & 1)) * spacing, wz = firstZ + (y + 1 + (k >> 1)) * spacing;
                        high = CourseMap.CouloirWall(seed, wx, wz) >= Least(seed, wx, wz);
                    }
                    if (high) output.Add((x, y));
                }
            }
        }

        // Lower than this over the floor there is no lid
        private static double Least(int seed, double x, double z)
        {
            if (!SnowTunnelThrough.TryNearest(seed, x, z, SnowTunnelThrough.SlotPast + 8, out SnowTunnel t)) return Over;
            double u = Math.Abs(t.Across(x, z));
            return u >= t.Shape.Outer ? 0 : Over + t.Shape.HumpAt(Math.Max(0, u - SnowTunnelHood.RockWider));
        }
    }
}
