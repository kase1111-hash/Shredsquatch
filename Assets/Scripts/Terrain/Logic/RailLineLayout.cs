using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where the long rails run (RailLineSpec, 80 to 120 m, and one in four or
    /// so about 250 m: LongRailSupers): split-rail fences down the open
    /// mountain, some along a groomed run's edge; rope lines and ice fins over the glacier; rows of
    /// fallen trees down every second lane of the tree line; and snow fences across the moguls. There
    /// is one to every ColumnWidth of x in every RowLength of z (the tree line: one in every second
    /// lane to every TreeRowLength), wherever the ground has room. The couloir, the sections built from
    /// layouts of their own and the lodge give theirs through Sources; the town's is TownLayout's
    /// joined ledges, and the lifts' cables are LiftDirector's.
    ///
    /// Pure: the same seed and settings always give the same lines, and a line belongs to the one
    /// rectangle its first point is in, half open. Lines are worked out once and kept (behind a lock).
    /// IsReserved and BlocksPark are part of TerrainFeatures' own, so nothing here ever asks those:
    /// only IsReservedByTerrain and the structure, town, lift, slalom and section layouts, none of which asks
    /// this one. Engine-free.
    /// </summary>
    public static class RailLineLayout
    {
        /// <summary>One line in every this many metres of x and of z.</summary>
        public const double ColumnWidth = 192, RowLength = 500;

        /// <summary>The tree line's rows, two of its segments long.</summary>
        public const double TreeRowLength = 2 * CourseMap.TreeSegmentLength;

        /// <summary>The first mountain line starts below this z (the bunny hill is above it).</summary>
        public const double FirstZ = 700;

        /// <summary>An ordinary line's length in plan is between these (m): with its falls it stays inside 80 to 120 m.</summary>
        public const double MinRun = 84, MaxRun = 112;

        /// <summary>Lines keep this far inside their section, above and below (m).</summary>
        public const double SectionTop = 80, SectionBottom = 80;

        /// <summary>Nothing stands this far either side of a line, or before and past its ends (m).</summary>
        public const double KeepHalf = 2.5, KeepBefore = 10, KeepAfter = 14;

        /// <summary>The same for the park's lines.</summary>
        public const double ParkHalf = 9, ParkBefore = 30, ParkAfter = 30;

        /// <summary>The ground must be free this far either side of a line and past its lower end (m).</summary>
        public const double ClearHalf = 4, ClearAfter = 30;

        /// <summary>A fence along a groomed run stands this far from the run's middle (GroundItemsLayout's fence line).</summary>
        public const double RunFenceOffset = RunLayout.HalfWidth + 1.6;

        /// <summary>The fall line's rails lean at most this far across it (m of x to a metre of z).</summary>
        public const double MostSlant = 0.10;

        /// <summary>Spots tried in a cell before it goes without.</summary>
        public const int Tries = 28;

        public const int SaltPlace = 235;
        public const int SaltShape = 236;
        public const int SaltLook = 237;
        public const int SaltTree = 238;

        /// <summary>A layout that gives long rails of its own: adds those whose first point lies in [minX, maxX) x [minZ, maxZ).</summary>
        public delegate void Source(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output);

        /// <summary>
        /// The layouts with long rails of their own (their RailLines methods), one entry each. None of
        /// them may ask TerrainFeatures.IsReserved, BlocksPark or this layout.
        /// </summary>
        private static readonly Source[] Sources = { SectionLayouts.RailLines };

        // The kinds of cell
        private const int Mountain = 0, Glacier = 1, Moguls = 2, TreeLine = 3;

        // Lines are kept by tiles this big, for IsReserved and BlocksPark
        private const double Tile = 256;
        private const int CellLimit = 6000, TileLimit = 4000;
        private const double Reach = RailLinePlan.MaxLength + ParkBefore + ParkAfter;

        private static readonly object Gate = new object();
        private static readonly Dictionary<Fingerprint, Memo> Memos = new Dictionary<Fingerprint, Memo>();
        private static readonly List<Fingerprint> MemoOrder = new List<Fingerprint>();
        private static readonly Area[] None = new Area[0];
        private static readonly List<TerrainFeatures.TrailCoin> TrailScratch = new List<TerrainFeatures.TrailCoin>();    // under Gate

        /// <summary>Whether the settings have long rails.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.RailLines;

        /// <summary>
        /// Adds every long rail whose first point lies in [minX, maxX) x [minZ, maxZ) to output (not
        /// cleared first), in a fixed order; returns how many. Their paths are shared: do not write to them.
        /// </summary>
        public static int LinesInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            if (!Enabled(s) || output == null || !(maxX > minX) || !(maxZ > minZ)) return 0;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return 0;

            int before = output.Count;
            lock (Gate)
            {
                Collect(MemoFor(Fingerprint.Of(seed, s)), seed, s, minX, minZ, maxX, maxZ, output);
            }
            return output.Count - before;
        }

        /// <summary>
        /// True on a long rail's strip (KeepHalf either side, KeepBefore above it to KeepAfter below):
        /// trees, rocks, coins, props and short rails keep off. Part of TerrainFeatures.IsReserved.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            return Covers(seed, s, wx, wz, KeepHalf, KeepBefore, KeepAfter);
        }

        /// <summary>IsReserved with a wider strip: park lines keep off. Part of TerrainFeatures.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            return Covers(seed, s, wx, wz, ParkHalf, ParkBefore, ParkAfter);
        }

        private static bool Covers(int seed, TerrainFeatureSettings s, double x, double z, double half, double above, double below)
        {
            if (!Enabled(s) || double.IsNaN(x) || double.IsNaN(z) || Math.Abs(x) > 1e7 || Math.Abs(z) > 1e7) return false;
            if (z < FirstZ - ParkBefore) return false;

            Area[] near;
            lock (Gate)
            {
                Memo memo = MemoFor(Fingerprint.Of(seed, s));
                int tx = (int)Math.Floor(x / Tile), tz = (int)Math.Floor(z / Tile);
                long key = ((long)tx << 32) ^ (uint)tz;
                if (!memo.Tiles.TryGetValue(key, out near))
                {
                    near = TileOf(memo, seed, s, tx * Tile, tz * Tile);
                    if (memo.Tiles.Count >= TileLimit) memo.Tiles.Clear();
                    memo.Tiles[key] = near;
                }
            }

            for (int i = 0; i < near.Length; i++)
            {
                if (near[i].Covers(x, z, half, above, below)) return true;
            }
            return false;
        }

        // Every line whose widest strip can reach into the tile from (x0, z0)
        private static Area[] TileOf(Memo memo, int seed, TerrainFeatureSettings s, double x0, double z0)
        {
            memo.Scratch.Clear();
            Collect(memo, seed, s, x0 - Reach, z0 - Reach, x0 + Tile + Reach, z0 + Tile + ParkBefore, memo.Scratch);
            if (memo.Scratch.Count == 0) return None;

            var found = new List<Area>();
            for (int i = 0; i < memo.Scratch.Count; i++)
            {
                var area = new Area(memo.Scratch[i]);
                if (area.Meets(x0, z0, x0 + Tile, z0 + Tile)) found.Add(area);
            }
            memo.Scratch.Clear();
            return found.Count == 0 ? None : found.ToArray();
        }

        #region Cells

        private static void Collect(Memo memo, int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            double mountainEnd = s.Sections ? CourseMap.HighCountryZ : 1e7;
            if (minZ < mountainEnd)
            {
                Rows(memo, seed, s, Mountain, 0, FirstZ, mountainEnd - SectionBottom, minX, minZ, maxX, maxZ, output);
            }

            if (s.Sections && maxZ > CourseMap.HighCountryZ)
            {
                int c0 = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)), c1 = CourseMap.CycleOf(maxZ);
                for (int c = c0; c <= c1; c++)
                {
                    if (s.Glacier)
                    {
                        Rows(memo, seed, s, Glacier, c, GlacierLayout.FieldStart(c) + SectionTop, GlacierLayout.FieldEnd(seed, c) - SectionBottom,
                            minX, minZ, maxX, maxZ, output);
                    }
                    Rows(memo, seed, s, Moguls, c, CourseMap.SectionStart(CourseSection.Moguls, c) + SectionTop,
                        CourseMap.SectionEnd(CourseSection.Moguls, c) - SectionBottom, minX, minZ, maxX, maxZ, output);
                    TreeRows(memo, seed, s, c, minX, minZ, maxX, maxZ, output);
                }
            }

            for (int i = 0; i < Sources.Length; i++) Sources[i](seed, s, minX, minZ, maxX, maxZ, output);
        }

        // One line to every column and row of [top, bottom), the rows an even share of it
        private static void Rows(Memo memo, int seed, TerrainFeatureSettings s, int kind, int cycle, double top, double bottom,
            double minX, double minZ, double maxX, double maxZ, List<RailLineSpec> output)
        {
            if (maxZ <= top || minZ >= bottom) return;
            int rows = Math.Max(1, (int)Math.Round((bottom - top) / RowLength));
            double pitch = (bottom - top) / rows;
            if (pitch < MaxRun) return;

            int r0 = Math.Max(0, (int)Math.Floor((minZ - top) / pitch)), r1 = Math.Min(rows - 1, (int)Math.Floor((maxZ - top) / pitch));
            int k0 = (int)Math.Floor(minX / ColumnWidth), k1 = (int)Math.Floor(maxX / ColumnWidth);
            for (int r = r0; r <= r1; r++)
            {
                for (int k = k0; k <= k1; k++)
                {
                    long key = Key(kind, cycle, r, k);
                    if (!memo.Cells.TryGetValue(key, out Cell cell))
                    {
                        cell = new Cell();
                        cell.Has = Place(seed, s, kind, cycle, r, k, top + r * pitch, pitch, out cell.Spec);
                        Keep(memo, key, cell);
                    }
                    Add(cell, minX, minZ, maxX, maxZ, output);
                }
            }
        }

        // One line to every second lane of the tree line in every two segments
        private static void TreeRows(Memo memo, int seed, TerrainFeatureSettings s, int cycle, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            double top = CourseMap.SectionStart(CourseSection.TreeLine, cycle), bottom = CourseMap.SectionEnd(CourseSection.TreeLine, cycle);
            if (maxZ <= top || minZ >= bottom) return;

            int rows = (int)Math.Floor((bottom - top) / TreeRowLength + 1e-6);
            int r0 = Math.Max(0, (int)Math.Floor((minZ - top) / TreeRowLength)), r1 = Math.Min(rows - 1, (int)Math.Floor((maxZ - top) / TreeRowLength));

            // The lanes sway together, up to a lane and a bit from their places: look two further each side
            int m0 = (int)Math.Floor(minX / CourseMap.TreeModuleWidth) - 2, m1 = (int)Math.Floor(maxX / CourseMap.TreeModuleWidth) + 2;
            for (int r = r0; r <= r1; r++)
            {
                for (int m = m0; m <= m1; m++)
                {
                    if (((m + r) & 1) != 0) continue;
                    long key = Key(TreeLine, cycle, r, m);
                    if (!memo.Cells.TryGetValue(key, out Cell cell))
                    {
                        cell = new Cell();
                        cell.Has = PlaceTrees(seed, s, cycle, r, m, top + r * TreeRowLength, out cell.Spec);
                        Keep(memo, key, cell);
                    }
                    Add(cell, minX, minZ, maxX, maxZ, output);
                }
            }
        }

        private static void Keep(Memo memo, long key, Cell cell)
        {
            if (memo.Cells.Count >= CellLimit) memo.Cells.Clear();
            memo.Cells[key] = cell;
        }

        private static void Add(Cell cell, double minX, double minZ, double maxX, double maxZ, List<RailLineSpec> output)
        {
            if (!cell.Has) return;
            double x = cell.Spec.X[0], z = cell.Spec.Z[0];
            if (x >= minX && x < maxX && z >= minZ && z < maxZ) output.Add(cell.Spec);
        }

        // A 250 m line in the cell, when it rolls for one: placed as the ordinary ones are, and none
        // where there is no room, so that the cell takes its ordinary line
        private static bool PlaceLong(int seed, TerrainFeatureSettings s, int kind, int a, int b, int column, double top, double pitch,
            out RailLineSpec spec)
        {
            spec = default;
            double share = kind == Glacier ? LongRailSupers.IceShare : kind == Moguls ? LongRailSupers.MogulShare : LongRailSupers.MountainShare;
            if (pitch < LongRailSupers.MaxRun || !LongRailSupers.Rolls(seed, a, b, share)) return false;

            const int Tries = LongRailSupers.Tries;
            RailLineLook look = kind == Glacier ? RailLineLook.IceFin : kind == Moguls ? RailLineLook.SnowFence : LongRailSupers.MountainLook(seed, a, b);
            double middle = (column + 0.5) * ColumnWidth;
            for (int i = 0; i < Tries; i++)
            {
                double u = TerrainFeatures.U01(seed, a, b * Tries + i, LongRailSupers.SaltLongRailPlace);
                double v = TerrainFeatures.U01(seed, unchecked(a + (1 << 24)), b * Tries + i, LongRailSupers.SaltLongRailPlace);
                double w = TerrainFeatures.U01(seed, a, b * Tries + i, LongRailSupers.SaltLongRailLean);
                double q = TerrainFeatures.U01(seed, unchecked(a + (1 << 24)), b * Tries + i, LongRailSupers.SaltLongRailLean);
                double run = LongRailSupers.MinRun + (LongRailSupers.MaxRun - LongRailSupers.MinRun) * w;
                double z0 = top + (pitch - run) * v, z1 = z0 + run;
                double spread = i < Tries / 3 ? 24 : ColumnWidth * 0.5 - 0.5 * LongRailSupers.MostSlant * LongRailSupers.MaxRun - ClearHalf;
                double x = middle + (2 * u - 1) * spread;

                bool along = kind == Mountain && (i & 1) == 1 && AlongRun(seed, s, x, z0, z1, q < 0.5 ? -1 : 1, middle, out spec);
                if (along)
                {
                    spec.Look = look;
                }
                else
                {
                    double lean = (2 * q - 1) * LongRailSupers.MostSlant * run * 0.5;
                    spec = RailLineSpec.Straight(look, x - lean, z0, x + lean, z1);
                }
                if (!Free(seed, s, spec, along)) continue;

                LongRailSupers.Dress(ref spec, (int)(TerrainFeatures.Hash(seed, a, b, LongRailSupers.SaltLongRailLook) & 0x7FFF));
                return true;
            }
            spec = default;
            return false;
        }

        // The first of the cell's tries with room for it: near the cell's middle first (so the
        // columns stay apart and a rider always has one near), then anywhere across it
        private static bool Place(int seed, TerrainFeatureSettings s, int kind, int cycle, int row, int column, double top, double pitch,
            out RailLineSpec spec)
        {
            int a = unchecked(column * 8 + kind), b = cycle * 64 + row;
            if (PlaceLong(seed, s, kind, a, b, column, top, pitch, out spec)) return true;

            for (int i = 0; i < Tries; i++)
            {
                double u = TerrainFeatures.U01(seed, a, b * Tries + i, SaltPlace), v = TerrainFeatures.U01(seed, unchecked(a + (1 << 24)), b * Tries + i, SaltPlace);
                double w = TerrainFeatures.U01(seed, a, b * Tries + i, SaltShape), q = TerrainFeatures.U01(seed, unchecked(a + (1 << 24)), b * Tries + i, SaltShape);
                double run = MinRun + (MaxRun - MinRun) * w;
                double z0 = top + (pitch - run) * v, z1 = z0 + run;

                // Its ends stay in the cell however it leans
                double spread = i < Tries / 3 ? 24 : ColumnWidth * 0.5 - 0.5 * MostSlant * MaxRun - ClearHalf;
                double x = (column + 0.5) * ColumnWidth + (2 * u - 1) * spread;

                // On the mountain, every other try stands its fence along an open run beside it
                if (kind == Mountain && (i & 1) == 1 && AlongRun(seed, s, x, z0, z1, q < 0.5 ? -1 : 1, (column + 0.5) * ColumnWidth, out spec))
                {
                    if (!Free(seed, s, spec, true)) continue;
                }
                else
                {
                    double lean = (2 * q - 1) * MostSlant * run * 0.5;
                    spec = RailLineSpec.Straight(LookOf(seed, kind, a, b), x - lean, z0, x + lean, z1);
                    if (!Free(seed, s, spec, false)) continue;
                }
                spec.Variant = (int)(TerrainFeatures.Hash(seed, a, b, SaltLook) & 0x7FFF);
                return true;
            }
            spec = default;
            return false;
        }

        private static RailLineLook LookOf(int seed, int kind, int a, int b)
        {
            switch (kind)
            {
                case Glacier: return TerrainFeatures.U01(seed, a, b, SaltLook) < 0.5 ? RailLineLook.RopeLine : RailLineLook.IceFin;
                case Moguls: return RailLineLook.SnowFence;
                default: return RailLineLook.SplitRailFence;
            }
        }

        // A fence down one side of the open run nearest x, where GroundItemsLayout stands its own
        // (which leaves off along it), when it is open all the way and the fence stays in the column
        private static bool AlongRun(int seed, TerrainFeatureSettings s, double x, double z0, double z1, int side, double middle, out RailLineSpec spec)
        {
            spec = default;
            if (!RunLayout.Enabled(s)) return false;
            int track = RunLayout.TrackOf(x);
            for (int g = RunLayout.SegmentOf(z0 - KeepBefore); g <= RunLayout.SegmentOf(z1 + KeepAfter); g++)
            {
                if (RunLayout.KindOf(seed, s, track, g) != RunKind.Open) return false;
            }

            double offset = side * RunFenceOffset;
            if (Math.Abs(RunLayout.BaseX(track) + offset - middle) > ColumnWidth * 0.5 - RunLayout.Meander - ClearHalf) return false;
            spec = RailLineSpec.Along(RailLineLook.SplitRailFence, z0, z1, z => RunLayout.CentreX(seed, track, z) + offset);
            return true;
        }

        // A row of fallen trees down the lane's clear line, in whichever of the row's two segments
        // is a tunnel with no coins down it, or among the glade's trees when neither is
        private static bool PlaceTrees(int seed, TerrainFeatureSettings s, int cycle, int row, int module, double top, out RailLineSpec spec)
        {
            spec = default;
            int b = cycle * 64 + row;
            int first = TerrainFeatures.U01(seed, module, b, SaltTree) < 0.5 ? 0 : 1;
            for (int i = 0; i < 4; i++)
            {
                int segment = (first + i) & 1;
                bool tunnel = i < 2;
                double start = top + segment * CourseMap.TreeSegmentLength + CourseMap.TreeClearing;
                double room = CourseMap.TreeSegmentLength - 2 * CourseMap.TreeClearing;
                double run = MinRun + (MaxRun - MinRun) * TerrainFeatures.U01(seed, module, b * 4 + i, SaltShape);
                double z0 = start + (room - run) * TerrainFeatures.U01(seed, unchecked(module + (1 << 24)), b * 4 + i, SaltTree), z1 = z0 + run;

                double middle = LaneMiddle(seed, module, z0);
                if (!CourseMap.TryGetLane(seed, middle, z0, out TreeLineLane lane) || lane.Module != module) continue;
                if (lane.Kind != (tunnel ? TreeLineLaneKind.Tunnel : TreeLineLaneKind.Glade)) continue;
                if (!CourseMap.TryGetLane(seed, LaneMiddle(seed, module, z1), z1, out TreeLineLane end) || end.Kind != lane.Kind) continue;

                // The lane's middle all the way down: a tunnel's corridor, or a glade's middle clear line
                spec = RailLineSpec.Along(RailLineLook.FallenTrees, z0, z1, z => LaneMiddle(seed, module, z));
                if (HasCoins(seed, spec) || !Free(seed, s, spec, true)) continue;
                spec.Variant = (int)(TerrainFeatures.Hash(seed, module, b, SaltLook) & 0x7FFF);
                return true;
            }
            return false;
        }

        // Whether a trail of coins runs down the strip the line would keep for itself
        private static bool HasCoins(int seed, in RailLineSpec spec)
        {
            int last = spec.X.Length - 1;
            double minX = Math.Min(spec.X[0], spec.X[last]) - CourseMap.TreeModuleWidth, maxX = Math.Max(spec.X[0], spec.X[last]) + CourseMap.TreeModuleWidth;
            TrailScratch.Clear();
            TerrainFeatures.CoinTrailsInRect(seed, minX, spec.Z[0] - 2 * KeepBefore, maxX, spec.Z[last] + 2 * KeepAfter, TrailScratch);
            if (TrailScratch.Count == 0) return false;

            var strip = new Area(spec);
            for (int i = 0; i < TrailScratch.Count; i++)
            {
                if (strip.Covers(TrailScratch[i].X, TrailScratch[i].Z, KeepHalf, KeepBefore, KeepAfter)) return true;
            }
            return false;
        }

        // The middle of a lane of the tree line at z. Every lane is moved across by the same sway, so
        // whichever lane is at the place asked about gives it.
        private static double LaneMiddle(int seed, int module, double z)
        {
            double place = (module + 0.5) * CourseMap.TreeModuleWidth;
            return CourseMap.TryGetLane(seed, place, z, out TreeLineLane lane)
                ? lane.CentreX + (module - lane.Module) * CourseMap.TreeModuleWidth
                : place;
        }

        // Room for the line: nothing of the terrain's, the structures', the town's, the lifts' or the
        // slalom's on it, beside it or where it lets the rider down; and off the runs, unless it
        // belongs to one
        private static bool Free(int seed, TerrainFeatureSettings s, in RailLineSpec spec, bool onRun)
        {
            const double Step = 5;
            int last = spec.X.Length - 1;
            for (int i = 1; i <= last; i++)
            {
                double dx = spec.X[i] - spec.X[i - 1], dz = spec.Z[i] - spec.Z[i - 1];
                double length = Math.Sqrt(dx * dx + dz * dz);
                double ux = dx / length, uz = dz / length;
                double from = i == 1 ? -KeepBefore : 0, to = i == last ? length + ClearAfter : length;
                for (double t = from; t < to + Step * 0.5; t += Step)
                {
                    for (int side = -1; side <= 1; side++)
                    {
                        double x = spec.X[i - 1] + ux * t + uz * side * ClearHalf, z = spec.Z[i - 1] + uz * t - ux * side * ClearHalf;
                        if (!onRun && RunLayout.IsOnRun(seed, s, x, z)) return false;
                        if (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || StructureLayout.IsReserved(seed, s, x, z)
                            || TownLayout.IsReserved(seed, s, x, z) || LiftLayout.IsReserved(seed, s, x, z)
                            || SlalomLayout.IsReserved(seed, s, x, z) || SectionLayouts.IsReserved(seed, s, x, z))
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        private static long Key(int kind, int cycle, int row, int column)
        {
            return ((long)column << 32) | (uint)(kind << 30 | (cycle * 64 + row) & 0x3FFFFFFF);
        }

        #endregion

        #region Memo

        // A cell's line, or that it has none
        private sealed class Cell
        {
            public bool Has;
            public RailLineSpec Spec;
        }

        private sealed class Memo
        {
            public readonly Dictionary<long, Cell> Cells = new Dictionary<long, Cell>();
            public readonly Dictionary<long, Area[]> Tiles = new Dictionary<long, Area[]>();
            public readonly List<RailLineSpec> Scratch = new List<RailLineSpec>();
        }

        private static Memo MemoFor(Fingerprint key)
        {
            if (Memos.TryGetValue(key, out Memo memo)) return memo;

            // Two runs' worth, the oldest dropped first (the menu's world and the run's)
            if (MemoOrder.Count >= 2)
            {
                Memos.Remove(MemoOrder[0]);
                MemoOrder.RemoveAt(0);
            }
            memo = new Memo();
            Memos[key] = memo;
            MemoOrder.Add(key);
            return memo;
        }

        // The ground a line keeps for itself
        private sealed class Area
        {
            private readonly double[] _x, _z;
            private readonly double _minX, _minZ, _maxX, _maxZ;

            public Area(in RailLineSpec spec)
            {
                _x = spec.X;
                _z = spec.Z;
                _minX = _maxX = _x[0];
                _minZ = _maxZ = _z[0];
                for (int i = 1; i < _x.Length; i++)
                {
                    _minX = Math.Min(_minX, _x[i]);
                    _maxX = Math.Max(_maxX, _x[i]);
                    _minZ = Math.Min(_minZ, _z[i]);
                    _maxZ = Math.Max(_maxZ, _z[i]);
                }
                const double Pad = ParkBefore + ParkHalf;
                _minX -= Pad;
                _minZ -= Pad;
                _maxX += Pad;
                _maxZ += Pad;
            }

            public bool Meets(double minX, double minZ, double maxX, double maxZ)
            {
                return _maxX >= minX && _minX <= maxX && _maxZ >= minZ && _minZ <= maxZ;
            }

            public bool Covers(double x, double z, double half, double above, double below)
            {
                if (x < _minX || x > _maxX || z < _minZ || z > _maxZ) return false;

                int last = _x.Length - 1;
                for (int i = 1; i <= last; i++)
                {
                    double dx = _x[i] - _x[i - 1], dz = _z[i] - _z[i - 1];
                    double length = Math.Sqrt(dx * dx + dz * dz);
                    if (length < 1e-9) continue;
                    double px = x - _x[i - 1], pz = z - _z[i - 1];
                    double along = (px * dx + pz * dz) / length, across = Math.Abs(px * dz - pz * dx) / length;
                    if (across > half) continue;
                    if (along >= (i == 1 ? -above : 0) && along <= (i == last ? length + below : length)) return true;

                    // The outside of a bend: near enough to the point the two stretches share
                    if (i < last)
                    {
                        double ex = x - _x[i], ez = z - _z[i];
                        if (ex * ex + ez * ez <= half * half) return true;
                    }
                }
                return false;
            }
        }

        // Everything a line depends on: the seed, every switch and every chance
        private struct Fingerprint : IEquatable<Fingerprint>
        {
            private int _seed, _flags, _chute, _dropForest, _dropExtreme, _cliffForest, _cliffExtreme, _park, _cabin, _lodge;

            public static Fingerprint Of(int seed, TerrainFeatureSettings s)
            {
                Fingerprint f;
                f._seed = seed;
                f._flags = (s.Rollers ? 1 : 0) | (s.Chutes ? 2 : 0) | (s.Drops ? 4 : 0) | (s.ParkLines ? 8 : 0) | (s.Cliffs ? 16 : 0)
                    | (s.Runs ? 32 : 0) | (s.Glacier ? 64 : 0) | (s.Structures ? 128 : 0) | (s.Relief ? 256 : 0) | (s.Sections ? 512 : 0)
                    | (s.RollerGrowth ? 1024 : 0) | (s.Lifts ? 2048 : 0) | (s.Slalom ? 4096 : 0) | (s.BigRides ? 8192 : 0) | (s.SnowTunnels ? 16384 : 0)
                    | (s.Hills ? 32768 : 0);
                f._chute = BitConverter.SingleToInt32Bits(s.ChuteLaneChance);
                f._dropForest = BitConverter.SingleToInt32Bits(s.DropChanceForest);
                f._dropExtreme = BitConverter.SingleToInt32Bits(s.DropChanceExtreme);
                f._cliffForest = BitConverter.SingleToInt32Bits(s.CliffChanceForest);
                f._cliffExtreme = BitConverter.SingleToInt32Bits(s.CliffChanceExtreme);
                f._park = BitConverter.SingleToInt32Bits(s.ParkLineChance);
                f._cabin = BitConverter.SingleToInt32Bits(s.CabinChance);
                f._lodge = BitConverter.SingleToInt32Bits(s.LodgeChance);
                return f;
            }

            public bool Equals(Fingerprint o)
            {
                return _seed == o._seed && _flags == o._flags && _chute == o._chute && _dropForest == o._dropForest
                    && _dropExtreme == o._dropExtreme && _cliffForest == o._cliffForest && _cliffExtreme == o._cliffExtreme
                    && _park == o._park && _cabin == o._cabin && _lodge == o._lodge;
            }

            public override bool Equals(object obj) => obj is Fingerprint o && Equals(o);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = _seed;
                    h = h * 397 ^ _flags;
                    h = h * 397 ^ _chute;
                    h = h * 397 ^ _dropForest;
                    h = h * 397 ^ _dropExtreme;
                    h = h * 397 ^ _cliffForest;
                    h = h * 397 ^ _cliffExtreme;
                    h = h * 397 ^ _park;
                    h = h * 397 ^ _cabin;
                    h = h * 397 ^ _lodge;
                    return h;
                }
            }
        }

        #endregion
    }
}
