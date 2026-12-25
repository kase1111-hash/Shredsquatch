using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What one cell of a chunk's mesh (the quad between four neighbouring vertices) is.</summary>
    public enum GlacierCell : byte
    {
        Snow = 0,
        Ice = 1,
        Hole = 2,
        /// <summary>The frozen lake's thin ice (LakeLayout.ThinAt): ice, but the dark kind that only carries who is fast.</summary>
        Thin = 3
    }

    /// <summary>
    /// How the glacier, and the course sections past it, change a chunk's mesh, as pure functions
    /// of world position: which cells are drawn as ice (the glacier, the boulder field's creeks and the frozen lake),
    /// which are left out altogether (the crevasses, and CourseMap.CellHole's), and the triangle
    /// lists that follow. Every cell is judged at its world centre, so the two chunks either side of an
    /// edge always agree and a rebuilt chunk gets the same mesh. Crevasse edges lie on the 4 m
    /// quad grid, so at 4 m and 2 m vertex spacing the holes are exactly GlacierLayout's crevasse
    /// quads.
    /// </summary>
    public static class GlacierMesh
    {
        /// <summary>Salts for the ragged line where the ice starts and stops (glacier detail: 67-69).</summary>
        public const int SaltEdgeWave = 67;
        public const int SaltEdgeGrain = 68;

        /// <summary>The ice edge wanders across the slope in waves this many 4 m quads long (32 m).</summary>
        public const int EdgeWaveQuads = 8;

        /// <summary>How far (in IceAmount) the edge wanders with the waves, and how ragged it is quad by quad.</summary>
        private const double WaveAmplitude = 0.3;
        private const double GrainAmplitude = 0.15;

        /// <summary>
        /// World X (for coordX) or Z (for coordZ) of vertex i of a chunk's mesh: the same sum
        /// TerrainGenerator uses for its heights, so both agree to the last bit.
        /// </summary>
        public static double VertexCoord(int coord, double chunkSize, int resolution, int i)
        {
            int span = Math.Max(1, resolution - 1);
            return (coord * span + i) * (chunkSize / span) - chunkSize * 0.5;
        }

        /// <summary>World X (or Z) of the middle of cell i.</summary>
        public static double CellCentre(int coord, double chunkSize, int resolution, int i)
        {
            int span = Math.Max(1, resolution - 1);
            return (coord * span + i + 0.5) * (chunkSize / span) - chunkSize * 0.5;
        }

        /// <summary>
        /// World X (or Z) of the middle of the cell that holds coordinate: CellCentre of whichever
        /// chunk and cell it falls in, to the bit.
        /// </summary>
        public static double CellCentreAt(double coordinate, double chunkSize, int resolution)
        {
            int span = Math.Max(1, resolution - 1);
            double spacing = chunkSize / span;
            double cell = Math.Floor((coordinate + chunkSize * 0.5) / spacing);
            return (cell + 0.5) * spacing - chunkSize * 0.5;
        }

        /// <summary>
        /// True when some ice may lie between minZ and maxZ (so the chunk there needs a plan): an ice
        /// field, the boulder field, whose creeks are ice, or the frozen lake.
        /// </summary>
        public static bool MayHoldIce(int seed, TerrainFeatureSettings s, double minZ, double maxZ)
        {
            if (!GlacierLayout.Enabled(s) || maxZ <= GlacierLayout.StartZ) return false;

            int first = GlacierLayout.BandOf(Math.Max(minZ, GlacierLayout.StartZ));
            int last = GlacierLayout.BandOf(maxZ);
            for (int band = first; band <= last; band++)
            {
                double start = GlacierLayout.FieldStart(band);
                double end = GlacierLayout.FieldEnd(seed, band);
                if (start < maxZ && end > minZ) return true;

                if (!s.Sections) continue;
                CourseSpan boulders = CourseMap.Span(CourseSection.Boulders, band);
                if (boulders.Start < maxZ && boulders.End > minZ) return true;
                CourseSpan lake = CourseMap.Span(CourseSection.Lake, band);
                if (lake.Start < maxZ && lake.End > minZ) return true;
            }
            return false;
        }

        /// <summary>
        /// True when some cells between minZ and maxZ may be left out by a course section
        /// (CourseMap.CellHole): wherever a section shapes its own ground.
        /// </summary>
        public static bool MayHoldHoles(TerrainFeatureSettings s, double minZ, double maxZ)
        {
            return s != null && s.Enabled && s.Sections && CourseMap.AnyHasFlag(minZ, maxZ, SectionFlags.OwnGround);
        }

        /// <summary>
        /// True when the cell centred on world (x, z) is drawn as ice. Where the ice is full, or
        /// there is none, that is IceAmount alone, but for the snow of a bridge over a crevasse
        /// (GlacierLayout.OnBridge) and of a snow tunnel's floor (SnowTunnelLayout.OnSnow). Across the fades at the ends of a field the edge is a ragged line: it wanders across the slope in long waves around IceAmount 0.5,
        /// and is decided quad by quad, so the snow gives way to the ice in bites, not along a ruler.
        /// A creek and the lake have no fade: their cells are ice or they are not.
        /// </summary>
        public static bool IsIce(int seed, TerrainFeatureSettings s, double x, double z)
        {
            double ice = GlacierLayout.IceUnderfoot(seed, s, x, z);
            if (ice <= 0) return false;
            if (ice >= 1) return true;
            return ice >= EdgeThreshold(seed, x, z);
        }

        /// <summary>
        /// True when the cell of a chunk's mesh that holds world (x, z) is drawn as ice, for chunks
        /// chunkSize metres across with resolution vertices a side. The cell is judged at its
        /// centre, as Plan judges it: in the fades the ice amount changes across a cell, so judged
        /// at the point itself, a mark near the cell's uphill or downhill edge could disagree with
        /// what is drawn under it.
        /// </summary>
        public static bool IsIceUnder(int seed, TerrainFeatureSettings s, double x, double z, double chunkSize,
            int resolution)
        {
            return IsIce(seed, s, CellCentreAt(x, chunkSize, resolution), CellCentreAt(z, chunkSize, resolution));
        }

        /// <summary>The IceAmount at which the quad holding (x, z) turns to ice: 0.05 to 0.95.</summary>
        public static double EdgeThreshold(int seed, double x, double z)
        {
            int qa = (int)Math.Floor(x / GlacierLayout.Quad);
            int qb = (int)Math.Floor(z / GlacierLayout.Quad);

            // The top and the bottom edge of every field wander in their own way
            int band = Math.Max(0, GlacierLayout.BandOf(z));
            int end = z - GlacierLayout.FieldStart(band) < GlacierLayout.MinIce * 0.5 ? 0 : 1;
            int edge = band * 2 + end;

            int wave = FloorDiv(qa, EdgeWaveQuads);
            double t = (qa - wave * EdgeWaveQuads + 0.5) / EdgeWaveQuads;
            t = t * t * (3 - 2 * t);
            double a = TerrainFeatures.U01(seed, wave, edge, SaltEdgeWave);
            double b = TerrainFeatures.U01(seed, wave + 1, edge, SaltEdgeWave);
            double along = a + (b - a) * t;

            double grain = TerrainFeatures.U01(seed, qa, qb, SaltEdgeGrain);
            return 0.5 + (along - 0.5) * 2 * WaveAmplitude + (grain - 0.5) * 2 * GrainAmplitude;
        }

        /// <summary>
        /// The plan for a chunk's mesh of resolution x resolution vertices: one cell per
        /// quad between vertices, row by row from the uphill edge (cells[j * (resolution - 1) + i]).
        /// Null when the chunk has no ice and no holes, which then is built exactly as before.
        /// </summary>
        public static GlacierCell[] Plan(int seed, TerrainFeatureSettings s, int coordX, int coordZ,
            double chunkSize, int resolution)
        {
            if (resolution < 2 || !(chunkSize > 0)) return null;

            int n = resolution - 1;
            double minZ = VertexCoord(coordZ, chunkSize, resolution, 0);
            double maxZ = VertexCoord(coordZ, chunkSize, resolution, n);
            bool mayIce = MayHoldIce(seed, s, minZ, maxZ);
            bool mayHoles = MayHoldHoles(s, minZ, maxZ);
            if (!mayIce && !mayHoles) return null;

            double minX = VertexCoord(coordX, chunkSize, resolution, 0);
            double maxX = VertexCoord(coordX, chunkSize, resolution, n);
            var crevasses = new List<Crevasse>(8);
            GlacierLayout.CrevassesInRect(seed, s, minX, minZ, maxX, maxZ, crevasses);

            bool bridges = GlacierLayout.CrevassesNear(seed, s, 0.5 * (minZ + maxZ), 0.5 * (maxZ - minZ));

            var cells = new GlacierCell[n * n];
            bool any = false;

            for (int j = 0; j < n; j++)
            {
                double z = CellCentre(coordZ, chunkSize, resolution, j);
                int qb = (int)Math.Floor(z / GlacierLayout.Quad);

                // On the glacier the ice is the same right along the row; in the boulder field each
                // cell has its own
                bool across = GlacierLayout.IceVariesAcross(s, z);
                double rowIce = across ? 0 : GlacierLayout.IceAmount(seed, s, minX, z);
                bool lake = across && LakeLayout.On(s) && CourseMap.SectionAt(z) == CourseSection.Lake;
                bool holes = mayHoles && CourseMap.HasFlagAt(z, SectionFlags.OwnGround);

                for (int i = 0; i < n; i++)
                {
                    double x = CellCentre(coordX, chunkSize, resolution, i);
                    int qa = (int)Math.Floor(x / GlacierLayout.Quad);
                    double ice = across ? GlacierLayout.IceAmount(seed, s, x, z) : rowIce;
                    GlacierCell cell = GlacierCell.Snow;

                    if ((crevasses.Count > 0 && InAny(crevasses, qa, qb)) || (holes && CourseMap.CellHole(seed, qa, qb)))
                    {
                        cell = GlacierCell.Hole;
                    }
                    else if ((ice >= 1 || (ice > 0 && ice >= EdgeThreshold(seed, x, z))) && !(bridges && GlacierLayout.OnBridge(seed, s, x, z)) && !(!across && SnowTunnelLayout.OnSnow(seed, s, x, z)))
                    {
                        cell = lake && LakeLayout.ThinAt(seed, x, z) ? GlacierCell.Thin : GlacierCell.Ice;
                    }

                    cells[j * n + i] = cell;
                    any |= cell != GlacierCell.Snow;
                }
            }

            return any ? cells : null;
        }

        private static bool InAny(List<Crevasse> crevasses, int qa, int qb)
        {
            for (int k = 0; k < crevasses.Count; k++)
            {
                if (crevasses[k].ContainsQuad(qa, qb)) return true;
            }
            return false;
        }

        /// <summary>
        /// The triangles to keep for a plan, as indices into the chunk's row-major vertices and
        /// wound like TerrainChunk's own (normals up): snow cells to snow, ice cells to ice, the lake's thin
        /// ice to thin, and holes in none, so they are missing from the drawn mesh and its collider alike.
        /// With no ice and no holes, snow is exactly the chunk's usual triangle list.
        /// </summary>
        public static void Triangles(GlacierCell[] cells, int resolution, out int[] snow, out int[] ice, out int[] thin)
        {
            int n = resolution - 1;
            int snowCells = 0;
            int iceCells = 0;
            int thinCells = 0;
            for (int c = 0; c < cells.Length; c++)
            {
                if (cells[c] == GlacierCell.Snow) snowCells++;
                else if (cells[c] == GlacierCell.Ice) iceCells++;
                else if (cells[c] == GlacierCell.Thin) thinCells++;
            }

            snow = new int[snowCells * 6];
            ice = new int[iceCells * 6];
            thin = new int[thinCells * 6];
            int s = 0;
            int k = 0;
            int t = 0;

            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    GlacierCell cell = cells[y * n + x];
                    int v = y * resolution + x;
                    if (cell == GlacierCell.Snow) s = PutQuad(snow, s, v, resolution);
                    else if (cell == GlacierCell.Ice) k = PutQuad(ice, k, v, resolution);
                    else if (cell == GlacierCell.Thin) t = PutQuad(thin, t, v, resolution);
                }
            }
        }

        // Rows advance toward +Z, so (v, v+width, v+width+1), (v+width+1, v+1, v) faces up
        private static int PutQuad(int[] list, int at, int v, int width)
        {
            list[at] = v;
            list[at + 1] = v + width;
            list[at + 2] = v + width + 1;
            list[at + 3] = v + width + 1;
            list[at + 4] = v + 1;
            list[at + 5] = v;
            return at + 6;
        }

        private static int FloorDiv(int a, int b)
        {
            int q = a / b;
            return (a % b != 0 && (a < 0) != (b < 0)) ? q - 1 : q;
        }
    }
}
