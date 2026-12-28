using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The glacier at the bottom of the mountain, as pure functions of world position (plus the
    /// seed and settings), like TerrainFeatures: every chunk agrees on where the ice and the
    /// crevasses are, and a rebuilt chunk gets the same ones.
    ///
    /// One band of ice and snow at the head of every course cycle (CourseMap): the glacier
    /// section's first 1160-1300 m are ice, then snow until the boulder field. BandOf and FieldStart
    /// follow CourseMap's cycle. Ice fades in and out over Edge metres at each end of a field.
    /// Crevasses (Crevasse) open only well inside a field, on the 4 m quad grid. Most are slots: long holes
    /// 12-24 m across and 152-208 m down the slope that wander by whole quads as they go, four in ten with
    /// one lip 1.5-4 m higher than the other (LipRise, which the terrain adds to its height). The rest are
    /// of other kinds (GlacierLayout.Kinds.cs), some of them several holes. They stand in 96 m
    /// columns and in four rows 240 m apart, counted from the head of the field, so every field has the
    /// same room for them, with a shorter row of short ones on what ice is left at its foot. Above the first of them,
    /// where the ice begins, one long crack in every column lies right across the slope (CrevasseKind.Schrund). Between two
    /// columns there is always at least 24 m of solid ice to ride down, and at least 32 m between one cell's and the next's
    /// in its column.
    /// </summary>
    public static partial class GlacierLayout
    {
        /// <summary>Where the first ice field begins: late in a run, at dusk.</summary>
        public const double StartZ = 9000;

        public const double BandLength = CourseMap.GlacierLength;
        public const double MinIce = 1160;
        public const double MaxIce = 1300;
        public const double Edge = 64;

        /// <summary>Drops, cliffs, park lines and runs keep this far uphill of the first ice.</summary>
        public const double FeatureMargin = 200;

        /// <summary>The world quad grid crevasses are cut on (a multiple of every vertex spacing used).</summary>
        public const double Quad = 4;
        public const int ColumnQuads = 24;      // 96 m
        public const int RowQuads = 60;         // 240 m

        /// <summary>Rows of crevasses in every ice field: the shortest field (MinIce) has room for all of them.</summary>
        public const int RowsPerField = 4;

        /// <summary>No cell of the grid is torn open in more holes than this.</summary>
        public const int MostPieces = 8;

        /// <summary>Quads of solid ice a crevasse keeps on each side within its column, and at each end within its row.</summary>
        public const int SideQuads = 3;
        public const int EndQuads = 4;

        /// <summary>The longest any crevasse is, and a slot's length at least and its widest place, in quads.</summary>
        public const int MinLength = 38;
        public const int MaxLength = RowQuads - 2 * EndQuads;
        public const int MinWidth = 3;
        public const int MaxWidth = 6;

        /// <summary>The share of the grid's cells that open, at the top of a field and at its foot; FillShare of the others get a short ladder.</summary>
        public const double TopChance = 0.64;
        public const double FootChance = 0.76;

        /// <summary>The share of slots with one lip higher than the other, and by how much (m).</summary>
        public const double RaisedShare = 0.4;
        public const double MinLipRise = 1.5;
        public const double MaxLipRise = 4;

        /// <summary>The grid's first row begins this far inside the head of an ice field. Its last crevasses keep FootInset. It only places the grid: what asks where there is none yet asks SchrundInset.</summary>
        public const double CrevasseInset = 96;

        /// <summary>From where on down a field there can be any crack at all: the bergschrund's upper edge, on the first ice that is whole.</summary>
        public const double SchrundInset = Edge;

        /// <summary>Nothing is scattered (rocks, coins, props) within this distance of a crevasse.</summary>
        public const double KeepOut = 6;

        /// <summary>
        /// How much of their height the rollers keep over the crevassed ice, and how far from its first and
        /// last crevasse row they give the rest up (m). At their full height a roller's back and the
        /// end of a raised lip together would climb the slope.
        /// </summary>
        public const double RollersKept = 0.35;
        public const double RollerEase = 90;

        public const int SaltBand = 61;
        public const int SaltOn = 62;
        public const int SaltWidth = 63;
        public const int SaltLeft = 64;
        public const int SaltTop = 65;
        public const int SaltBottom = 66;
        public const int SaltBend = 290;
        public const int SaltEdge = 291;
        public const int SaltRise = 292;

        // Its middle line is bent at a knot every this many rows, by up to this many quads either way
        private const int BendRows = 11;
        private const double MaxBend = 3;

        // Rows over which it opens from its tips to its full width
        private const double TipRows = 9;

        // Crevasses worked out lately, whoever asked: an entry never changes once it is made, so no lock is needed
        private const int KeptCells = 512;
        private static readonly Kept[] Lately = new Kept[KeptCells];

        // One cell of the crevasse grid and its crevasses
        private sealed class Kept
        {
            public int Seed, Column, Row;
            public Crevasse[] Pieces;
        }

        private static readonly Crevasse[] Whole = new Crevasse[0];

        public static bool Enabled(TerrainFeatureSettings s)
        {
            return s != null && s.Enabled && s.Glacier;
        }

        /// <summary>The band z falls in (the course's cycle, CourseMap.CycleOf), or -1 above the glacier.</summary>
        public static int BandOf(double z)
        {
            return CourseMap.CycleOf(z);
        }

        /// <summary>Where band b's ice field begins: the start of cycle b's glacier section.</summary>
        public static double FieldStart(int band)
        {
            return CourseMap.CycleStart(band) + CourseMap.GlacierOffset;
        }

        /// <summary>Where band b's ice field ends and the snow before the next band begins.</summary>
        public static double FieldEnd(int seed, int band)
        {
            return FieldStart(band) + MinIce + (MaxIce - MinIce) * TerrainFeatures.U01(seed, band, 0, SaltBand);
        }

        /// <summary>
        /// How icy the slope is at (x, z): 0 (snow) to 1 (bare ice). The same all the way across on the
        /// glacier's own ice field; in the boulder field, whatever its creeks say (BoulderFieldLayout.IceAt), and
        /// on the frozen lake, whatever its plan says (LakeLayout.IceAt): 0 or 1, cell by cell. 0 everywhere else,
        /// and when the glacier is off.
        /// </summary>
        public static double IceAmount(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || z < StartZ) return 0;
            if (IceVariesAcross(s, z)) return CourseMap.SectionAt(z) == CourseSection.Lake ? LakeLayout.IceAt(seed, x, z) : BoulderFieldLayout.IceAt(seed, x, z);

            int band = BandOf(z);
            double start = FieldStart(band);
            double end = FieldEnd(seed, band);
            if (z >= end) return 0;

            return TerrainFeatures.Smooth(start, start + Edge, z) * (1 - TerrainFeatures.Smooth(end - Edge, end, z));
        }

        /// <summary>
        /// True where the ice at z depends on x (the boulder field, whose creeks are ice, and the frozen lake). Elsewhere
        /// IceAmount is the same for every x, so a row of points need ask it only once.
        /// </summary>
        public static bool IceVariesAcross(TerrainFeatureSettings s, double z)
        {
            if (s == null || !s.Sections) return false;
            CourseSection section = CourseMap.SectionAt(z);
            return section == CourseSection.Boulders || section == CourseSection.Lake;
        }

        /// <summary>True where the surface is ice rather than snow (drawn as ice, slippery to ride).</summary>
        public static bool IceAt(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return IceAmount(seed, s, x, z) >= 0.5;
        }

        /// <summary>
        /// The ice field that contains z, or else the next one down the slope: its start and end.
        /// False when the glacier is off.
        /// </summary>
        public static bool TryGetField(int seed, TerrainFeatureSettings s, double z, out double start, out double end)
        {
            start = end = 0;
            if (!Enabled(s)) return false;

            int band = Math.Max(0, BandOf(z));
            start = FieldStart(band);
            end = FieldEnd(seed, band);
            if (z >= end)
            {
                start = FieldStart(band + 1);
                end = FieldEnd(seed, band + 1);
            }
            return true;
        }

        /// <summary>
        /// True when z is within reach of a stretch that can hold crevasses (from FieldStart + SchrundInset to
        /// FieldEnd - FootInset of this cycle's field or the next one's). Cheap: CrevasseWatcher asks it every frame.
        /// </summary>
        public static bool CrevassesNear(int seed, TerrainFeatureSettings s, double z, double reach)
        {
            if (!Enabled(s) || z + reach < StartZ + SchrundInset) return false;
            int band = Math.Max(0, BandOf(z - reach));
            for (int b = band; b <= band + 1; b++)
            {
                double from = FieldStart(b) + SchrundInset - reach, to = FieldEnd(seed, b) - FootInset + reach;
                if (z >= from && z <= to) return true;
            }
            return false;
        }

        /// <summary>True from FeatureMargin above the first ice on: no drops, cliffs, park lines or runs.</summary>
        public static bool BlocksFeatures(TerrainFeatureSettings s, double z)
        {
            return Enabled(s) && z > StartZ - FeatureMargin;
        }

        /// <summary>Chutes fill in above the glacier: 1 well above it, 0 from 100 m above the first ice.</summary>
        public static double ChuteFade(TerrainFeatureSettings s, double z)
        {
            if (!Enabled(s)) return 1;
            return 1 - TerrainFeatures.Smooth(StartZ - 400, StartZ - 100, z);
        }

        /// <summary>
        /// The holes of grid cell (column, row), none where its ice is whole. Rows are counted down the fields one
        /// after the other, RowsPerField to each: row 4 b + r is band b's r-th, and its first metre is RowTop. The short
        /// row at the foot of band b's field is FootRow + b, and the crack at its head SchrundRow + b.
        /// The array is shared by everyone who asks: never write to it.
        /// </summary>
        public static Crevasse[] PiecesOf(int seed, TerrainFeatureSettings s, int column, int row)
        {
            if (!Enabled(s) || row < 0) return Whole;

            int slot = unchecked((int)(((uint)column * 73856093u) ^ ((uint)row * 19349663u)) & (KeptCells - 1));
            Kept kept = Lately[slot];
            if (kept == null || kept.Column != column || kept.Row != row || kept.Seed != seed)
            {
                kept = new Kept
                {
                    Seed = seed, Column = column, Row = row,
                    Pieces = Tear(seed, column, row)
                };
                Lately[slot] = kept;
            }
            return kept.Pieces;
        }

        /// <summary>World z where a row of the crevasse grid begins.</summary>
        public static double RowTop(int row)
        {
            if (row >= SchrundRow) return FieldStart(row - SchrundRow) + SchrundInset;
            int band = BandOfRow(row), place = row >= FootRow ? RowsPerField : row - band * RowsPerField;
            return FieldStart(band) + CrevasseInset + place * (RowQuads * Quad);
        }

        // Band b's row at a place down its field: -1 its head, 0 to RowsPerField - 1, then its foot
        private static int RowOf(int band, int place)
        {
            if (place < 0) return SchrundRow + band;
            return place < RowsPerField ? band * RowsPerField + place : FootRow + band;
        }

        // The row of the crevasse grid z falls in, which from the grid's first metre on up is the head's; false between the fields' rows
        private static bool TryGetRow(double z, out int row)
        {
            row = 0;
            int band = BandOf(z);
            if (band < 0 || !RowsOfBand(band, z, z, out int place, out _)) return false;
            row = RowOf(band, place);
            return true;
        }

        // Tears open a slot
        private static Crevasse Slot(int seed, int column, int row)
        {
            int width = MinWidth + (int)Math.Floor(TerrainFeatures.U01(seed, column, row, SaltWidth) * (MaxWidth - MinWidth + 1));
            int length = MinLength + (int)Math.Floor(TerrainFeatures.U01(seed, column, row, SaltBottom) * (MaxLength - MinLength + 1));
            int top = (int)Math.Round(RowTop(row) / Quad) + EndQuads
                + (int)Math.Floor(TerrainFeatures.U01(seed, column, row, SaltTop) * (MaxLength - length + 1));

            // The middle line stands anywhere its bends and its width leave it room for
            int left = column * ColumnQuads + SideQuads, right = (column + 1) * ColumnQuads - SideQuads;
            double reach = width * 0.5 + MaxBend;
            double middle = left + reach + TerrainFeatures.U01(seed, column, row, SaltLeft) * (right - left - 2 * reach);

            var spans = new int[2 * length];
            for (int k = 0; k < length; k++)
            {
                double centre = middle + MaxBend * Wave(seed, column, row, k, BendRows, SaltBend, 0);

                // Closing toward both tips, and pinched a little here and there
                double tip = Math.Min(1, (Math.Min(k, length - 1 - k) + 1.5) / TipRows);
                double open = width * tip - 0.6 * (1 + Wave(seed, column, row, k, 6, SaltEdge, 1)) * tip;
                int first = (int)Math.Floor(centre - open * 0.5 + 0.5);
                int end = (int)Math.Floor(centre + open * 0.5 + 0.5);
                Put(spans, k, first, end, left, right);
            }

            double rise = 0;
            int high = 0;
            double raised = TerrainFeatures.U01(seed, column, row, SaltRise);
            if (raised < RaisedShare)
            {
                rise = MinLipRise + (MaxLipRise - MinLipRise) * raised / RaisedShare;
                high = (TerrainFeatures.Hash(seed, column, ~row, SaltRise) & 1) == 0 ? -1 : 1;
            }

            return new Crevasse(column, row, top, spans, rise, high);
        }

        /// <summary>The share of their height the rollers keep at z: 1 off the crevassed ice, RollersKept on it.</summary>
        public static double RollerRoom(TerrainFeatureSettings s, double z)
        {
            int band = BandOf(z);
            if (band < 0 || !Enabled(s)) return 1;
            double top = FieldStart(band) + SchrundInset, bottom = FieldStart(band) + MaxIce - FootInset;
            double here = TerrainFeatures.Smooth(top - RollerEase, top, z) * (1 - TerrainFeatures.Smooth(bottom, bottom + RollerEase, z));
            return 1 - (1 - RollersKept) * here;
        }

        // -1 to 1, easing from one hashed knot to the next every so many rows down a crevasse
        private static double Wave(int seed, int column, int row, int k, int every, int salt, int set)
        {
            int knot = k / every;
            double t = (k - knot * every) / (double)every;
            t = t * t * (3 - 2 * t);
            double a = TerrainFeatures.U01(seed, column, row * 64 + knot * 2 + set, salt), b = TerrainFeatures.U01(seed, column, row * 64 + (knot + 1) * 2 + set, salt);
            return 2 * (a + (b - a) * t) - 1;
        }

        /// <summary>
        /// How much the raised lips of the crevasses about lift the ice at (x, z), metres
        /// (Crevasse.LipRiseAt, and SchrundRise at a field's head). TerrainFeatures.HeightOffset adds it, so the snow, everything
        /// that stands on it and the crevasse's walls all follow. 0 off the ice fields.
        /// </summary>
        public static double LipRise(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || z < StartZ) return 0;
            double head = SchrundRise(z);
            if (head > 0) return head;
            if (z < StartZ + CrevasseInset || !TryGetRow(z, out int row)) return 0;

            const double reach = Crevasse.LipShelf + Crevasse.LipEaseAcross;
            int c0 = (int)Math.Floor((x - reach) / (ColumnQuads * Quad)), c1 = (int)Math.Floor((x + reach) / (ColumnQuads * Quad));
            double rise = 0;
            for (int column = c0; column <= c1; column++)
            {
                // Only the first hole of a cell may have a raised lip
                Crevasse[] pieces = PiecesOf(seed, s, column, row);
                if (pieces.Length > 0 && pieces[0].LipRise > 0) rise += pieces[0].LipRiseAt(x, z);
            }
            return rise;
        }

        /// <summary>True when the 4 m quad (qa, qb) is open: part of a crevasse.</summary>
        public static bool IsCrevasseQuad(int seed, TerrainFeatureSettings s, int qa, int qb)
        {
            if (!Enabled(s) || !TryGetRow((qb + 0.5) * Quad, out int row)) return false;
            foreach (Crevasse c in PiecesOf(seed, s, FloorDiv(qa, ColumnQuads), row))
            {
                if (c.ContainsQuad(qa, qb)) return true;
            }
            return false;
        }

        /// <summary>True when world (x, z) is over a crevasse (the quad it is in is open).</summary>
        public static bool IsCrevasse(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || z < StartZ + SchrundInset) return false;
            return IsCrevasseQuad(seed, s, (int)Math.Floor(x / Quad), (int)Math.Floor(z / Quad));
        }

        /// <summary>True within margin metres of an open crevasse (and over one).</summary>
        public static bool NearCrevasse(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            if (!Enabled(s) || z < StartZ + SchrundInset - margin) return false;

            double columnWidth = ColumnQuads * Quad;
            int c0 = (int)Math.Floor((x - margin) / columnWidth);
            int c1 = (int)Math.Floor((x + margin) / columnWidth);
            for (int band = Math.Max(0, BandOf(z - margin)); band <= BandOf(z + margin); band++)
            {
                if (!RowsOfBand(band, z - margin, z + margin, out int first, out int last)) continue;
                for (int place = first; place <= last; place++)
                {
                    for (int column = c0; column <= c1; column++)
                    {
                        foreach (Crevasse c in PiecesOf(seed, s, column, RowOf(band, place)))
                        {
                            if (c.BoxDistance(x, z) < margin && c.Distance(x, z) < margin) return true;
                        }
                    }
                }
            }
            return false;
        }

        // Which of band b's rows reach into [minZ, maxZ], first and last place down the field; false when none does
        private static bool RowsOfBand(int band, double minZ, double maxZ, out int first, out int last)
        {
            const double length = RowQuads * Quad;
            double top = FieldStart(band) + CrevasseInset;
            first = (int)Math.Max(-1, Math.Floor((minZ - top) / length));
            last = (int)Math.Min(RowsPerField, Math.Floor((maxZ - top) / length));
            return last >= first;
        }

        /// <summary>
        /// Adds every crevasse whose bounding box overlaps the world rectangle to output (not
        /// cleared first) and returns how many it added. For building walls and marker wands per
        /// chunk, placing warning signs and finding the nearest one to warn about.
        /// </summary>
        public static int CrevassesInRect(int seed, TerrainFeatureSettings s, double minX, double minZ,
            double maxX, double maxZ, List<Crevasse> output)
        {
            if (!Enabled(s) || maxZ < StartZ + SchrundInset) return 0;

            double columnWidth = ColumnQuads * Quad;
            int c0 = (int)Math.Floor(minX / columnWidth);
            int c1 = (int)Math.Floor(maxX / columnWidth);
            int added = 0;
            for (int band = Math.Max(0, BandOf(minZ)); band <= BandOf(maxZ); band++)
            {
                if (!RowsOfBand(band, minZ, maxZ, out int first, out int last)) continue;
                for (int place = first; place <= last; place++)
                {
                    for (int column = c0; column <= c1; column++)
                    {
                        foreach (Crevasse c in PiecesOf(seed, s, column, RowOf(band, place)))
                        {
                            if (c.MaxX <= minX || c.MinX >= maxX || c.MaxZ <= minZ || c.MinZ >= maxZ) continue;
                            output.Add(c);
                            added++;
                        }
                    }
                }
            }
            return added;
        }

        private static int FloorDiv(int a, int b)
        {
            int q = a / b;
            return (a % b != 0 && (a < 0) != (b < 0)) ? q - 1 : q;
        }
    }
}
