using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What a tree-line tree is for. Append only.</summary>
    public enum TreeLineRole
    {
        /// <summary>Lines a tunnel's corridor and leans in over it.</summary>
        Edge = 0,
        /// <summary>The row behind an edge row: thickens the tunnel's walls.</summary>
        Backing = 1,
        /// <summary>Sparse forest between a tunnel's walls and the next lane.</summary>
        Filler = 2,
        /// <summary>One of a glade's close-set trees, to dodge.</summary>
        Glade = 3,
        /// <summary>A spruce green down to the snow, at the edge of the wood by the ice river (IceRiverWood).</summary>
        Bank = 4,
        /// <summary>A young tree green down to the snow, in that wood's understorey.</summary>
        Thicket = 5
    }

    /// <summary>The kind of lane at a point of the tree line. Append only.</summary>
    public enum TreeLineLaneKind
    {
        /// <summary>Not in the tree line (what TryGetLane leaves when it returns false).</summary>
        None = 0,
        /// <summary>A corridor between leaning edge rows, backed by dense forest.</summary>
        Tunnel = 1,
        /// <summary>Close-set trees in columns, with a clear line between every two columns.</summary>
        Glade = 2,
        /// <summary>The open strip across the whole slope where one segment hands over to the next.</summary>
        Clearing = 3
    }

    /// <summary>One tree of the tree line (world metres and degrees).</summary>
    public struct TreeLineTree
    {
        /// <summary>World position of the trunk's foot.</summary>
        public double X;
        public double Z;

        /// <summary>Length from the foot to the top along the trunk (m), 18-28; the ice river's young ones 10-17.</summary>
        public double Height;

        /// <summary>How far the trunk leans from upright (degrees, 0-MaxLean): the top stands Height * sin(Lean) across and Height * cos(Lean) up from the foot. Only edge trees lean.</summary>
        public double Lean;

        /// <summary>Which way the top leans: +1 toward +x, -1 toward -x, 0 upright. Edge trees lean over their corridor.</summary>
        public int LeanSide;

        /// <summary>What the tree is for: edge, backing, filler or glade.</summary>
        public TreeLineRole Role;

        /// <summary>0-7: which of the art's models to use.</summary>
        public int Variant;

        /// <summary>Turn about the vertical (degrees, 0-360).</summary>
        public double Yaw;

        /// <summary>0-1: when a budget cannot take every tree, the lowest Keep go first.</summary>
        public float Keep;
    }

    /// <summary>The lane plan at one point of the tree line.</summary>
    public struct TreeLineLane
    {
        /// <summary>Tunnel, glade or clearing at the point asked about.</summary>
        public TreeLineLaneKind Kind;

        /// <summary>The high-country cycle whose tree line the point is in.</summary>
        public int Cycle;

        /// <summary>The lane's module across the slope (any integer) and its segment down it (0-6).</summary>
        public int Module;
        public int Segment;

        /// <summary>World x of the module's middle line at the z asked about (a tunnel's corridor runs along it).</summary>
        public double CentreX;

        /// <summary>A tunnel's corridor half width; a glade's or clearing's half module width (m).</summary>
        public double HalfWidth;

        /// <summary>World x of the clear line nearest the point asked about: straight-down snow with no trunk on it for the rest of the segment.</summary>
        public double ClearX;
    }

    public static partial class CourseMap
    {
        // ---- Tree line: the lane plan -------------------------------------------------------

        /// <summary>The tree line is cut across the slope into modules this wide (m), one lane each.</summary>
        public const double TreeModuleWidth = 48;

        /// <summary>And down the slope into segments this long (m): a module keeps its kind for a segment.</summary>
        public const double TreeSegmentLength = 200;

        /// <summary>Where two segments meet, a clearing this long (m) crosses the whole slope: room to change lanes.</summary>
        public const double TreeClearing = 16;

        /// <summary>The lanes swing this far either way across the slope (m), once per TreeSwayWavelength.</summary>
        public const double TreeSway = 8;
        public const double TreeSwayWavelength = 640;

        /// <summary>The share of module segments that are tunnels; the rest are glades.</summary>
        public const double TunnelChance = 0.5;

        /// <summary>A tunnel's corridor is this wide (m).</summary>
        public const double CorridorMin = 8;
        public const double CorridorMax = 12;

        /// <summary>Edge trees stand this far outside the corridor's edge (m), EdgeStation apart along their row.</summary>
        public const double EdgeSetback = 1.5;
        public const double EdgeStation = 6.5;

        /// <summary>The backing row stands this far behind the edge row (m), BackingStation apart.</summary>
        public const double BackingOffset = 4;
        public const double BackingStation = 7;

        /// <summary>Filler trees stand in one column each side, halfway from the backing row to the module's edge, FillerStation apart.</summary>
        public const double FillerStation = 10;

        /// <summary>Glade trees stand in columns GladeColumn apart (6 per module), GladeStation apart down a column, neighbouring columns shifted by half.</summary>
        public const double GladeColumn = 8;
        public const double GladeStation = 10;

        /// <summary>How far each kind of tree may stray from its place: across (x) and down (z) the slope (m).</summary>
        public const double EdgeJitterX = 0.3;
        public const double EdgeJitterZ = 1.0;
        public const double BackingJitterX = 0.5;
        public const double BackingJitterZ = 1.5;
        public const double FillerJitterX = 1.5;
        public const double FillerJitterZ = 3.0;
        public const double GladeJitterX = 1.5;
        public const double GladeJitterZ = 2.5;

        /// <summary>Tree heights (m). Edge trees are the tallest so their crowns can meet over the corridor.</summary>
        public const double TreeHeightMin = 18;
        public const double TreeHeightMax = 28;
        public const double EdgeHeightMin = 22;
        public const double BackingHeightMin = 20;
        public const double GladeHeightMax = 26;

        /// <summary>
        /// Edge trees lean in so their tops come within CanopyGap / 2 of the corridor's middle line,
        /// but never more than MaxLean degrees.
        /// </summary>
        public const double MaxLean = 16;
        public const double CanopyGap = 1.0;

        /// <summary>Keep priorities by role: edge trees make the tunnels, glade trees the dodging.</summary>
        public const float EdgeKeep = 1.0f;
        public const float GladeKeep = 0.8f;
        public const float BackingKeep = 0.6f;
        public const float FillerKeep = 0.3f;

        public const int SaltTreeSway = 146;
        public const int SaltTreeOffset = 147;
        public const int SaltTreeKind = 148;
        public const int SaltTreeCorridor = 149;
        public const int SaltTreeJitterX = 150;
        public const int SaltTreeJitterZ = 151;
        public const int SaltTreeHeight = 152;
        public const int SaltTreeLook = 153;
        public const int SaltTreeThin = 154;

        // Rows of a block (hash keys)
        private const int EdgeRow = 0;      // 0 left, 1 right
        private const int BackingRow = 2;   // 2 left, 3 right
        private const int FillerRow = 4;    // 4 left, 5 right
        private const int GladeRows = 6;    // glade columns 0-5
        private const int SegmentsPerCycle = 7;

        /// <summary>
        /// The lane plan at (x, z): the module's kind for its segment, where its middle line is and the
        /// nearest clear line. False outside the tree line.
        /// </summary>
        public static bool TryGetLane(int seed, double x, double z, out TreeLineLane lane)
        {
            lane = default;
            if (z < HighCountryZ) return false;
            int cycle = CycleOf(z);
            double v = z - CycleStart(cycle) - TreeLineOffset;
            if (v < 0 || v >= TreeLineLength) return false;

            double shift = TreeShift(seed, cycle, v);
            double lattice = x - shift;
            int module = (int)Math.Floor(lattice / TreeModuleWidth);
            double centre = (module + 0.5) * TreeModuleWidth;
            int segment = Math.Min(SegmentsPerCycle - 1, (int)Math.Floor(v / TreeSegmentLength));

            lane.Cycle = cycle;
            lane.Module = module;
            lane.Segment = segment;
            lane.CentreX = centre + shift;

            if (InClearing(v))
            {
                lane.Kind = TreeLineLaneKind.Clearing;
                lane.HalfWidth = 0.5 * TreeModuleWidth;
                lane.ClearX = x;
                return true;
            }

            if (IsTunnel(seed, cycle, module, segment))
            {
                lane.Kind = TreeLineLaneKind.Tunnel;
                lane.HalfWidth = CorridorHalf(seed, cycle, module, segment);
                lane.ClearX = lane.CentreX;
            }
            else
            {
                // A clear line runs midway between every two glade columns (and along the module's edges)
                lane.Kind = TreeLineLaneKind.Glade;
                lane.HalfWidth = 0.5 * TreeModuleWidth;
                double k = Math.Round((lattice - centre) / GladeColumn);
                k = Math.Max(-3, Math.Min(3, k));
                lane.ClearX = centre + k * GladeColumn + shift;
            }

            // At a snow tunnel: down its middle, or down the lane's edge past its side
            if (SnowTunnelLayout.TryGet(seed, SnowTunnelPlace.TreeLine, cycle, module, out SnowTunnel tunnel) && z > tunnel.TopZ && z < tunnel.FootZ)
            {
                double across = lattice - centre, past = 3 * GladeColumn;
                lane.ClearX = lane.CentreX + (Math.Abs(across) < tunnel.Shape.Half ? 0 : across < 0 ? -past : past);
            }
            return true;
        }

        /// <summary>
        /// World x of the clear line nearest (x, z) in the tree line (a tunnel's corridor, or the line
        /// between two glade columns): where a rider is put back on their feet among the trees. x itself
        /// in a clearing or outside the tree line.
        /// </summary>
        public static double NearestClearX(int seed, double x, double z)
        {
            return TryGetLane(seed, x, z, out TreeLineLane lane) ? lane.ClearX : x;
        }

        /// <summary>Course x of the middle line of a cycle's lane number module at z. Valid at any z; it only means something inside that cycle's tree line.</summary>
        public static double LaneCentreX(int seed, int cycle, int module, double z)
        {
            return (module + 0.5) * TreeModuleWidth + TreeShift(seed, cycle, z - CycleStart(cycle) - TreeLineOffset);
        }

        /// <summary>The number of the lane that course x is in at z, for a cycle's tree line.</summary>
        public static int LaneAt(int seed, int cycle, double x, double z)
        {
            return (int)Math.Floor((x - TreeShift(seed, cycle, z - CycleStart(cycle) - TreeLineOffset)) / TreeModuleWidth);
        }

        /// <summary>
        /// The line between the two modules nearest to x, where both are tunnels for all of the length metres from z down:
        /// 25 m of forest that nobody's way leads through, for what is too big to stand in one. False where one of them is
        /// a glade, and in or against a clearing. seamX: the line's course x halfway down that length. module: the one on its right.
        /// </summary>
        public static bool TryGetSeam(int seed, double x, double z, double length, out int module, out double seamX)
        {
            seamX = x;
            module = 0;
            if (z < HighCountryZ) return false;
            int cycle = CycleOf(z);
            double v = z - CycleStart(cycle) - TreeLineOffset, end = v + length;
            int segment = (int)Math.Floor(v / TreeSegmentLength);
            double room = 0.5 * TreeClearing + SeamClear;
            if (v < 0 || segment >= SegmentsPerCycle || v < segment * TreeSegmentLength + room || end > (segment + 1) * TreeSegmentLength - room) return false;

            double shift = TreeShift(seed, cycle, v + 0.5 * length);
            module = (int)Math.Round((x - shift) / TreeModuleWidth);
            seamX = module * TreeModuleWidth + shift;
            return IsTunnel(seed, cycle, module - 1, segment) && IsTunnel(seed, cycle, module, segment);
        }

        /// <summary>What stands on a seam keeps this far from the clearings (m).</summary>
        public const double SeamClear = 6;

        /// <summary>
        /// Adds every tree-line tree whose foot lies in [minX, maxX) x [minZ, maxZ) to output (not cleared
        /// first), in a fixed order, and returns how many it added. Pure: the same rectangle always gives
        /// the same trees, and a tree is in exactly one of two rectangles that tile the plane.
        /// </summary>
        public static int TreesInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TreeLineTree> output)
        {
            if (output == null || maxZ <= HighCountryZ || maxX <= minX || maxZ <= minZ) return 0;

            int added = 0;
            int firstCycle = Math.Max(0, CycleOf(minZ - FillerJitterZ));
            int lastCycle = CycleOf(maxZ + FillerJitterZ);
            for (int cycle = firstCycle; cycle <= lastCycle; cycle++)
            {
                double start = SectionStart(CourseSection.TreeLine, cycle);
                double from = Math.Max(0, minZ - start - FillerJitterZ);
                double to = Math.Min(TreeLineLength, maxZ - start + FillerJitterZ);
                if (from >= to) continue;

                int firstSegment = Math.Max(0, (int)Math.Floor(from / TreeSegmentLength));
                int lastSegment = Math.Min(SegmentsPerCycle - 1, (int)Math.Floor(to / TreeSegmentLength));
                double offset = TreeOffset(seed, cycle);
                int firstModule = (int)Math.Floor((minX - offset - TreeSway - FillerJitterX) / TreeModuleWidth);
                int lastModule = (int)Math.Floor((maxX - offset + TreeSway + FillerJitterX) / TreeModuleWidth);

                for (int segment = firstSegment; segment <= lastSegment; segment++)
                {
                    for (int module = firstModule; module <= lastModule; module++)
                    {
                        added += Block(seed, cycle, module, segment, minX, minZ, maxX, maxZ, output);
                    }
                }
            }
            return added;
        }

        /// <summary>
        /// Distance from (x, z) to the nearest tree-line trunk foot within reach metres (reach if there is
        /// none that close, or outside the tree line). For keeping coins, props and recovered riders off trunks.
        /// </summary>
        public static double NearestTree(int seed, double x, double z, double reach, List<TreeLineTree> scratch)
        {
            scratch.Clear();
            TreesInRect(seed, x - reach, z - reach, x + reach, z + reach, scratch);
            double best = reach;
            for (int i = 0; i < scratch.Count; i++)
            {
                double dx = scratch[i].X - x;
                double dz = scratch[i].Z - z;
                double d = Math.Sqrt(dx * dx + dz * dz);
                if (d < best) best = d;
            }
            return best;
        }

        // ---- Tree line internals ---------------------------------------------------------

        private static bool InClearing(double v)
        {
            double k = Math.Round(v / TreeSegmentLength);
            return k >= 1 && k < SegmentsPerCycle && Math.Abs(v - k * TreeSegmentLength) < 0.5 * TreeClearing;
        }

        private static bool IsTunnel(int seed, int cycle, int module, int segment)
        {
            // A lane with a snow tunnel in it is all glade: there are ways past beside the hump, and they run on below it
            return TerrainFeatures.U01(seed, module, cycle * SegmentsPerCycle + segment, SaltTreeKind) < TunnelChance
                && !SnowTunnelLayout.TryGet(seed, SnowTunnelPlace.TreeLine, cycle, module, out _);
        }

        private static double CorridorHalf(int seed, int cycle, int module, int segment)
        {
            double width = CorridorMin + (CorridorMax - CorridorMin)
                * TerrainFeatures.U01(seed, module, cycle * SegmentsPerCycle + segment, SaltTreeCorridor);
            return 0.5 * width;
        }

        private static double TreeOffset(int seed, int cycle)
        {
            return TreeModuleWidth * TerrainFeatures.U01(seed, cycle, 0, SaltTreeOffset);
        }

        // World x minus lattice x, v metres into the cycle's tree line
        private static double TreeShift(int seed, int cycle, double v)
        {
            double phase = 2 * Math.PI * TerrainFeatures.U01(seed, cycle, 0, SaltTreeSway);
            return TreeOffset(seed, cycle) + TreeSway * Math.Sin(2 * Math.PI * v / TreeSwayWavelength + phase);
        }

        // One module's trees for one segment; adds those inside the rectangle
        private static int Block(int seed, int cycle, int module, int segment,
            double minX, double minZ, double maxX, double maxZ, List<TreeLineTree> output)
        {
            double sectionStart = SectionStart(CourseSection.TreeLine, cycle);
            double from = segment * TreeSegmentLength + (segment > 0 ? 0.5 * TreeClearing : 0);
            double to = (segment + 1) * TreeSegmentLength - (segment < SegmentsPerCycle - 1 ? 0.5 * TreeClearing : 0);
            double centre = (module + 0.5) * TreeModuleWidth;
            int key = (cycle * SegmentsPerCycle + segment) * 8;
            int added = 0;

            if (IsTunnel(seed, cycle, module, segment))
            {
                double half = CorridorHalf(seed, cycle, module, segment);
                double edge = half + EdgeSetback;
                double backing = edge + BackingOffset;
                double filler = 0.5 * (backing + 0.5 * TreeModuleWidth);
                for (int side = 0; side < 2; side++)
                {
                    double sign = side == 0 ? -1 : 1;
                    added += Row(seed, cycle, module, key + EdgeRow + side, sectionStart, from, to, side * 0.5 * EdgeStation, EdgeStation,
                        centre + sign * edge, EdgeJitterX, EdgeJitterZ, TreeLineRole.Edge, EdgeHeightMin, TreeHeightMax, EdgeKeep,
                        centre, minX, minZ, maxX, maxZ, output);
                    added += Row(seed, cycle, module, key + BackingRow + side, sectionStart, from, to, (0.5 - side * 0.5) * BackingStation, BackingStation,
                        centre + sign * backing, BackingJitterX, BackingJitterZ, TreeLineRole.Backing, BackingHeightMin, TreeHeightMax, BackingKeep,
                        centre, minX, minZ, maxX, maxZ, output);
                    added += Row(seed, cycle, module, key + FillerRow + side, sectionStart, from, to, side * 0.5 * FillerStation, FillerStation,
                        centre + sign * filler, FillerJitterX, FillerJitterZ, TreeLineRole.Filler, TreeHeightMin, TreeHeightMax, FillerKeep,
                        centre, minX, minZ, maxX, maxZ, output);
                }
            }
            else
            {
                for (int column = 0; column < 6; column++)
                {
                    double across = (column - 2.5) * GladeColumn;
                    double phase = (column % 2) * 0.5 * GladeStation;
                    added += Row(seed, cycle, module, key + column, sectionStart, from, to, phase, GladeStation,
                        centre + across, GladeJitterX, GladeJitterZ, TreeLineRole.Glade, TreeHeightMin, GladeHeightMax, GladeKeep,
                        centre, minX, minZ, maxX, maxZ, output);
                }
            }
            return added;
        }

        // One row of trees down the slope at lattice x across, stations step apart from from + jitter + phase
        private static int Row(int seed, int cycle, int module, int rowKey, double sectionStart, double from, double to,
            double phase, double step, double across, double jitterX, double jitterZ, TreeLineRole role,
            double heightMin, double heightMax, float keep, double centre,
            double minX, double minZ, double maxX, double maxZ, List<TreeLineTree> output)
        {
            int added = 0;
            double first = from + jitterZ + phase;
            int count = (int)Math.Floor((to - jitterZ - first) / step) + 1;
            for (int n = 0; n < count; n++)
            {
                int b = rowKey * 64 + n;
                double v = first + n * step + (2 * TerrainFeatures.U01(seed, module, b, SaltTreeJitterZ) - 1) * jitterZ;
                double z = sectionStart + v;
                if (z < minZ || z >= maxZ) continue;

                double lattice = across + (2 * TerrainFeatures.U01(seed, module, b, SaltTreeJitterX) - 1) * jitterX;
                double x = lattice + TreeShift(seed, cycle, v);
                if (x < minX || x >= maxX) continue;

                // Thin in over the entry ramp and out over the exit ramp
                double presence = PresenceOf(v, TreeLineLength, TreeLineEntry, TreeLineExit);
                if (presence < 1 && TerrainFeatures.U01(seed, module, b, SaltTreeThin) >= presence) continue;

                // Out of a snow tunnel's way, and out of the way past it
                if (SnowTunnelLayout.ClearsTree(seed, cycle, module, x, z)) continue;

                double height = heightMin + (heightMax - heightMin) * TerrainFeatures.U01(seed, module, b, SaltTreeHeight);
                uint look = TerrainFeatures.Hash(seed, module, b, SaltTreeLook);

                var tree = new TreeLineTree
                {
                    X = x,
                    Z = z,
                    Height = height,
                    Role = role,
                    Variant = (int)(look & 7u),
                    Yaw = (look >> 8) * (360.0 / 16777216.0),
                    Keep = keep
                };

                if (role == TreeLineRole.Edge)
                {
                    // Lean the top in over the corridor: within CanopyGap / 2 of its middle line, or MaxLean
                    double reach = Math.Max(0, Math.Abs(lattice - centre) - 0.5 * CanopyGap) / height;
                    tree.Lean = Math.Min(MaxLean, Math.Asin(Math.Min(1, reach)) * (180 / Math.PI));
                    tree.LeanSide = lattice > centre ? -1 : 1;
                }

                output.Add(tree);
                added++;
            }
            return added;
        }
    }
}
