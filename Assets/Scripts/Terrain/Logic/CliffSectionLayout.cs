using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>A pole that marks one side of a landing lane on the approach to a lip.</summary>
    public struct CliffPole
    {
        /// <summary>Course position.</summary>
        public double X, Z;

        /// <summary>-1 on the lane's -x side, +1 on its +x side: the way its pennant flies is away from the lane.</summary>
        public int Side;
    }

    /// <summary>
    /// The cliff section (CourseSection.Cliffs): what marks its landing lanes, what is kept clear, and its
    /// long rails. The ground, the lips and the ways down them are CliffTerraces'; what stands between
    /// the lanes is CliffField's; a jump lane of the last lip in every 512 m is a ski jump (SkiJumpLayout), which has
    /// no fence and nothing of the fields on its hill.
    /// Pure functions of the seed, the settings and the course position (metres, doubles), so
    /// every chunk agrees and a rebuilt chunk gets the same ones. Every question is asked for the whole
    /// mountain, so each turns away what is outside the section by z first, and answers for nothing
    /// when the settings are missing or switch the course's sections off.
    ///
    /// SectionLayouts asks all of these layouts at once and is part of TerrainFeatures.IsReserved
    /// and BlocksPark and of LiftLayout's own clear test: nothing here may ask any of those, nor
    /// the long rails' layout. The terrain's own rules (TerrainFeatures.IsReservedByTerrain), StructureLayout
    /// and TownLayout may be asked.
    /// </summary>
    public static class CliffSectionLayout
    {
        /// <summary>
        /// A jump lane's pairs of poles stand this far above its lip (m), and a channel's above its head, which
        /// lies nearer to the fields under the lip before it.
        /// </summary>
        public static readonly double[] PolesAbove = { 100, 60, 20 };
        public static readonly double[] ChannelPolesAbove = { 48, 28, 8 };

        /// <summary>A lane's coins, CoinSpacing apart, the last CoinLast above its edge (m).</summary>
        public const int CoinCount = 6;
        public const int ChannelCoinCount = 4;
        public const double CoinSpacing = 10;
        public const double CoinLast = 12;

        /// <summary>From this far above a lip, until the rider is down again below it, no gust starts and the wind drops (m).</summary>
        public const double CalmAbove = 120;

        /// <summary>Reserved ground reaches this far above a lip and past the end of the fields (m).</summary>
        private const double LipRoom = 10;
        private const double FieldRoom = 6;

        // The snow on and under a face, where nothing may be put: from a step above the lip to the end of the rubble at the foot
        private const double FaceAbove = 3, FaceBelow = 9.5;

        // The broken fence: how far it runs down to the lip, how fast it closes on the lane, and where it ends beside its middle
        private const double FenceShort = 84, FenceLong = 100;
        private const double FenceLean = 0.2;
        private const double FenceBeside = 4;

        public const int SaltFence = 333;
        public const int SaltFenceShape = 334;

        private static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        // The cycle and v of a course z in the section
        private static bool Inside(double z, out int cycle, out double v)
        {
            cycle = 0;
            v = 0;
            if (!(z >= CourseMap.HighCountryZ) || CourseMap.SectionAt(z) != CourseSection.Cliffs) return false;
            cycle = CourseMap.CycleOf(z);
            v = z - CourseMap.SectionStart(CourseSection.Cliffs, cycle);
            return true;
        }

        /// <summary>
        /// The lip a place belongs to: the first whose fields end below it. Rows when it is past the
        /// last one's.
        /// </summary>
        private static int RowAt(double v)
        {
            double most = CliffTerraces.MaxShift * CliffTerraces.Cell;
            for (int r = 0; r < CliffTerraces.Rows; r++)
            {
                if (v < CliffTerraces.RowV(r) + most + CliffField.FarEnd + FieldRoom) return r;
            }
            return CliffTerraces.Rows;
        }

        /// <summary>
        /// True where scattered things must not stand: the lips and faces, everything below them as far
        /// as the boulders, cabins and trees reach, and the lanes and channels above them. Part of TerrainFeatures.IsReserved.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || !Inside(z, out int cycle, out double v)) return false;
            return Reserved(seed, cycle, x, v, 0);
        }

        /// <summary>IsReserved with room round it: the mountain's own park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || !Inside(z, out int cycle, out double v)) return false;
            return Reserved(seed, cycle, x, v, 8);
        }

        private static bool Reserved(int seed, int cycle, double x, double v, double room)
        {
            if (SkiJumpLayout.Reserves(seed, cycle, x, v, room)) return true;

            int row = RowAt(v);
            if (row >= CliffTerraces.Rows) return false;

            int column = (int)Math.Round(x / CliffTerraces.Cell);
            CliffTerraces.LipColumn lip = CliffTerraces.Column(seed, cycle, row, column);
            if (v >= lip.Edge - LipRoom - room) return true;

            // On the approach, the lane between its poles, and a channel's banks
            CliffWay way = lip.Way;
            double above = way.Lip - v;
            if (above > (way.Kind == CliffWayKind.Channel ? ChannelPolesAbove[0] : PolesAbove[0]) + 10 + room) return false;
            double half = way.Kind == CliffWayKind.Channel
                ? ((way.Last - way.First) * 0.5 + CliffTerraces.ChannelBank) * CliffTerraces.Cell
                : CliffTerraces.LaneAtLip * 0.5 + 2;
            return Math.Abs(x - way.X) <= half + room;
        }

        /// <summary>
        /// True where no pickup may go and no rider be put down: on or under a face, or inside a boulder,
        /// a cabin or a tree, on a ski jump's table or in what is built beside it.
        /// </summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || !Inside(z, out int cycle, out double v)) return false;
            if (OnFace(seed, cycle, x, v) || SkiJumpLayout.Blocks(seed, cycle, x, z, 0.8)) return true;

            for (int r = 0; r < CliffTerraces.Rows; r++)
            {
                double below = v - CliffTerraces.RowV(r);
                if (below < 0 || below > CliffField.FarEnd + 20) continue;
                if (SkiJumpLayout.Clears(seed, cycle, r, x, v, 6)) continue;
                int index = CliffTerraces.WayBefore(seed, cycle, r, x);
                if (CliffField.At(seed, cycle, r, index).Meets(x, z, 0.8)) return true;
            }
            return false;
        }

        /// <summary>True on the snow a face stands on, hangs over or drops its rubble on: at any lip, a channel's step and its side walls.</summary>
        private static bool OnFace(int seed, int cycle, double x, double v)
        {
            int row = -1;
            for (int r = 0; r < CliffTerraces.Rows && row < 0; r++)
            {
                double from = CliffTerraces.RowV(r) - CliffTerraces.MostChannel - 16, to = CliffTerraces.RowV(r) + 24;
                if (v >= from && v <= to) row = r;
            }
            if (row < 0) return false;

            int column = (int)Math.Floor(x / CliffTerraces.Cell);
            for (int c = column - 1; c <= column + 2; c++)
            {
                CliffTerraces.LipColumn lip = CliffTerraces.Column(seed, cycle, row, c);
                if (v > lip.Lip - FaceAbove && v < lip.Lip + FaceBelow) return true;

                // Between a channel's floor and the bank beside it
                CliffTerraces.LipColumn next = CliffTerraces.Column(seed, cycle, row, c + 1);
                if (c < column + 2 && lip.Channel != next.Channel && v > Math.Min(lip.Lip, next.Lip) && v < Math.Max(lip.Edge, next.Edge) + CliffTerraces.Cell) return true;
            }
            return false;
        }

        // ---- The lanes' markers -----------------------------------------------------------------

        /// <summary>
        /// Adds the ways down whose edge (CliffWay.LipZ) stands in the course rectangle [minX, maxX) x
        /// [minZ, maxZ) to output (not cleared first). A way belongs to one rectangle of any that share a border.
        /// </summary>
        public static void WaysInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<CliffWay> output)
        {
            if (output == null || !Reaches(s, minX, minZ, maxX, maxZ, out int c0, out int c1)) return;
            for (int cycle = c0; cycle <= c1; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Cliffs, cycle);
                for (int row = 0; row < CliffTerraces.Rows; row++)
                {
                    double nominal = start + CliffTerraces.RowV(row);
                    if (nominal + 16 < minZ || nominal - CliffTerraces.MostChannel - 16 >= maxZ) continue;
                    int last = CliffTerraces.WayBefore(seed, cycle, row, maxX);
                    for (int index = CliffTerraces.WayBefore(seed, cycle, row, minX); index <= last; index++)
                    {
                        CliffWay way = CliffTerraces.Way(seed, cycle, row, index);
                        if (way.X >= minX && way.X < maxX && way.LipZ >= minZ && way.LipZ < maxZ) output.Add(way);
                    }
                }
            }
        }

        // Whether the rectangle reaches the section in any cycle, and which cycles to look at
        private static bool Reaches(TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, out int first, out int last)
        {
            first = 0;
            last = -1;
            if (!Enabled(s) || !(maxX > minX) || !(maxZ > minZ) || maxZ <= CourseMap.HighCountryZ) return false;
            first = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ));
            last = CourseMap.CycleOf(maxZ);
            while (first <= last && CourseMap.SectionEnd(CourseSection.Cliffs, first) <= minZ) first++;
            while (last >= first && CourseMap.SectionStart(CourseSection.Cliffs, last) >= maxZ) last--;
            return first <= last;
        }

        private static bool In(double x, double z, double minX, double minZ, double maxX, double maxZ) => x >= minX && x < maxX && z >= minZ && z < maxZ;

        /// <summary>The three pairs of poles of a way down, as wide as its lane at the lip and exactly on its line. Adds to output.</summary>
        public static void Poles(in CliffWay way, List<CliffPole> output)
        {
            double[] above = way.Kind == CliffWayKind.Channel ? ChannelPolesAbove : PolesAbove;
            for (int i = 0; i < above.Length; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    output.Add(new CliffPole { X = way.X + side * CliffTerraces.LaneAtLip * 0.5, Z = way.LipZ - above[i], Side = side });
                }
            }
        }

        /// <summary>The coins down the middle of a way's lane to its edge. Adds to output.</summary>
        public static void Coins(in CliffWay way, List<TerrainFeatures.TrailCoin> output)
        {
            for (int i = (way.Kind == CliffWayKind.Channel ? ChannelCoinCount : CoinCount) - 1; i >= 0; i--)
            {
                output.Add(new TerrainFeatures.TrailCoin { X = way.X, Z = way.LipZ - CoinLast - i * CoinSpacing });
            }
        }

        /// <summary>
        /// Adds the poles and the coins that stand in the course rectangle [minX, maxX) x [minZ, maxZ) to the two lists
        /// (not cleared first; either may be null). Each belongs to the rectangle it stands in.
        /// </summary>
        public static void MarkersInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<CliffPole> poles, List<TerrainFeatures.TrailCoin> coins)
        {
            var ways = new List<CliffWay>();
            WaysInRect(seed, s, minX - 16, minZ, maxX + 16, maxZ + PolesAbove[0] + 1, ways);
            var standing = new List<CliffPole>();
            var line = new List<TerrainFeatures.TrailCoin>();
            for (int i = 0; i < ways.Count; i++)
            {
                CliffWay way = ways[i];
                Poles(in way, standing);
                Coins(in way, line);
            }
            for (int i = 0; poles != null && i < standing.Count; i++)
            {
                if (In(standing[i].X, standing[i].Z, minX, minZ, maxX, maxZ)) poles.Add(standing[i]);
            }
            for (int i = 0; coins != null && i < line.Count; i++)
            {
                if (In(line[i].X, line[i].Z, minX, minZ, maxX, maxZ)) coins.Add(line[i]);
            }
        }

        /// <summary>
        /// Adds the trees, boulders and cabins between the landing lanes whose middles stand in the course rectangle
        /// [minX, maxX) x [minZ, maxZ) to the three lists (not cleared first).
        /// </summary>
        public static void PiecesInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<TreeLineTree> trees, List<CliffBoulder> boulders, List<CliffCabin> cabins)
        {
            if (!Reaches(s, minX, minZ, maxX, maxZ, out int c0, out int c1)) return;
            for (int cycle = c0; cycle <= c1; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Cliffs, cycle);
                for (int row = 0; row < CliffTerraces.Rows; row++)
                {
                    double nominal = start + CliffTerraces.RowV(row);
                    if (nominal >= maxZ || nominal + CliffField.FarEnd + 16 < minZ) continue;
                    int last = CliffTerraces.WayBefore(seed, cycle, row, maxX);
                    for (int index = CliffTerraces.WayBefore(seed, cycle, row, minX); index <= last; index++)
                    {
                        CliffField field = CliffField.At(seed, cycle, row, index);
                        foreach (TreeLineTree t in field.Trees) if (In(t.X, t.Z, minX, minZ, maxX, maxZ) && Stands(t.X, t.Z)) trees.Add(t);
                        foreach (CliffBoulder b in field.Boulders) if (In(b.X, b.Z, minX, minZ, maxX, maxZ) && Stands(b.X, b.Z)) boulders.Add(b);
                        foreach (CliffCabin c in field.Cabins) if (In(c.X, c.Z, minX, minZ, maxX, maxZ) && Stands(c.X, c.Z)) cabins.Add(c);
                    }

                    // Not on the hill of a ski jump, nor before its gate
                    bool Stands(double x, double z) => !SkiJumpLayout.Clears(seed, cycle, row, x, z - start);
                }
            }
        }

        // ---- Calm air ------------------------------------------------------------------------

        /// <summary>
        /// True from CalmAbove metres above a lip down to the end of the drop below it. A gust there would push a
        /// rider who has lined up off the line, with nothing to be done about it in the air.
        /// </summary>
        public static bool NearLip(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || !Inside(z, out int cycle, out double v)) return false;
            int column = (int)Math.Round(x / CliffTerraces.Cell);
            for (int r = 0; r < CliffTerraces.Rows; r++)
            {
                double row = CliffTerraces.RowV(r);
                if (v < row - CalmAbove - CliffTerraces.MostChannel - 16 || v > row + 24) continue;
                CliffTerraces.LipColumn lip = CliffTerraces.Column(seed, cycle, r, column);
                if (v >= lip.Lip - CalmAbove && v <= lip.Edge + FaceBelow) return true;
            }
            return false;
        }

        // ---- The broken fence ----------------------------------------------------------------

        /// <summary>
        /// Adds the section's long grind lines (a broken fence down to a lip) to output
        /// (not cleared first): those whose top end stands in the course rectangle [minX, maxX) x
        /// [minZ, maxZ), so neighbouring chunks never both have one. Every other jump lane of a lip has one, and
        /// the lanes between them one row on.
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            if (output == null || !Reaches(s, minX, minZ, maxX, maxZ, out int c0, out int c1)) return;
            for (int cycle = c0; cycle <= c1; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Cliffs, cycle);
                for (int row = 0; row < CliffTerraces.Rows; row++)
                {
                    double nominal = start + CliffTerraces.RowV(row);
                    if (nominal < minZ || nominal - 130 >= maxZ) continue;
                    int last = CliffTerraces.WayBefore(seed, cycle, row, maxX + 40) + 1;
                    for (int index = CliffTerraces.WayBefore(seed, cycle, row, minX - 40); index <= last; index++)
                    {
                        CliffWay way = CliffTerraces.Way(seed, cycle, row, index);
                        if (!TryGetFence(seed, in way, out RailLineSpec spec)) continue;
                        if (spec.X[0] >= minX && spec.X[0] < maxX && spec.Z[0] >= minZ && spec.Z[0] < maxZ) output.Add(spec);
                    }
                }
            }
        }

        /// <summary>
        /// The fence that comes down to a jump lane, from outside its poles to the edge of its lip: ridden off
        /// its end it drops the rider down the lane. False for the lanes that have none, as the ski jumps have.
        /// </summary>
        public static bool TryGetFence(int seed, in CliffWay way, out RailLineSpec spec)
        {
            spec = default;
            if (way.Kind != CliffWayKind.Jump || SkiJumpLayout.Is(seed, in way)) return false;

            // Jump lanes are the odd ways: every other one of them, by turns down the rows
            int lane = (way.Index - 1) / 2;
            if (((lane + way.Row) & 1) != 0) return false;

            int key = unchecked(way.Cycle * 16 + way.Row);
            double side = TerrainFeatures.U01(seed, way.Index, key, SaltFence) < 0.5 ? -1 : 1;
            double run = FenceShort + (FenceLong - FenceShort) * TerrainFeatures.U01(seed, way.Index, key, SaltFenceShape);
            double end = way.LipZ;
            spec = RailLineSpec.Straight(RailLineLook.SplitRailFence,
                way.X + side * (FenceBeside + FenceLean * run), end - run, way.X + side * FenceBeside, end);
            spec.High = true;
            spec.Variant = (int)(TerrainFeatures.Hash(seed, way.Index, key, SaltFenceShape) & 0x7FFF);
            return true;
        }
    }
}
