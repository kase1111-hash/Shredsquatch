using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One crevasse: a long hole in the ice, lined up with the fall line, on the world grid of
    /// 4 m quads. Quad (qa, qb) covers x in [4 qa, 4 qa + 4) and z in [4 qb, 4 qb + 4).
    /// The two rows at each end are one quad narrower, so a crevasse closes to a point like a crack.
    /// </summary>
    public struct Crevasse
    {
        public int Column;      // 64 m column of the grid it belongs to
        public int Row;         // 160 m row of the grid it belongs to
        public int Left;        // first quad across (x)
        public int Width;       // quads across: 2 or 3 (8 or 12 m)
        public int Top;         // first quad down the slope (z)
        public int Bottom;      // one past the last quad down the slope

        public double MinX => Left * GlacierLayout.Quad;
        public double MaxX => (Left + Width) * GlacierLayout.Quad;
        public double MinZ => Top * GlacierLayout.Quad;
        public double MaxZ => Bottom * GlacierLayout.Quad;

        /// <summary>The quads [first, end) across that are open in row qb; false when row qb is not in it.</summary>
        public bool TryGetSpan(int qb, out int first, out int end)
        {
            first = end = 0;
            if (qb < Top || qb >= Bottom) return false;

            bool tip = qb < Top + 2 || qb >= Bottom - 2;
            int width = tip ? Math.Max(1, Width - 1) : Width;

            // The top tip hangs to the left, the bottom one to the right: a crack, not a slot
            first = tip && qb >= Bottom - 2 ? Left + Width - width : Left;
            end = first + width;
            return true;
        }

        public bool ContainsQuad(int qa, int qb)
        {
            return TryGetSpan(qb, out int first, out int end) && qa >= first && qa < end;
        }

        /// <summary>Distance from a point to the crevasse's bounding box (0 inside it), metres.</summary>
        public double Distance(double x, double z)
        {
            double dx = x < MinX ? MinX - x : (x > MaxX ? x - MaxX : 0);
            double dz = z < MinZ ? MinZ - z : (z > MaxZ ? z - MaxZ : 0);
            return Math.Sqrt(dx * dx + dz * dz);
        }
    }

    /// <summary>
    /// The glacier at the bottom of the mountain, as pure functions of world position (plus the
    /// seed and settings), like TerrainFeatures: every chunk agrees on where the ice and the
    /// crevasses are, and a rebuilt chunk gets the same ones.
    ///
    /// One band of ice and snow at the head of every course cycle (CourseMap): the glacier
    /// section's first 1160-1300 m are ice, then snow until the boulder field. BandOf and FieldStart
    /// follow CourseMap's cycle. Ice fades in and out over Edge metres at each end of a field.
    /// Crevasses open only well inside a field: long holes on the 4 m quad grid, 8-12 m across
    /// and 104-128 m down the slope, in 64 m columns, so between them there is always at least
    /// 24 m of solid ice to ride down, and at least 32 m of ice bridges each one from the next in
    /// its column.
    /// </summary>
    public static class GlacierLayout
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
        public const int ColumnQuads = 16;      // 64 m
        public const int RowQuads = 40;         // 160 m

        /// <summary>Crevasses keep this far inside the ends of an ice field.</summary>
        public const double CrevasseInset = 96;

        /// <summary>Nothing is scattered (rocks, coins, props) within this distance of a crevasse.</summary>
        public const double KeepOut = 6;

        public const int SaltBand = 61;
        public const int SaltOn = 62;
        public const int SaltWidth = 63;
        public const int SaltLeft = 64;
        public const int SaltTop = 65;
        public const int SaltBottom = 66;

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
        /// glacier's own ice field; in the boulder field, whatever its creeks say (BoulderFieldLayout.IceAt:
        /// 0 or 1, cell by cell). 0 everywhere else, and when the glacier is off.
        /// </summary>
        public static double IceAmount(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || z < StartZ) return 0;
            if (IceVariesAcross(s, z)) return BoulderFieldLayout.IceAt(seed, x, z);

            int band = BandOf(z);
            double start = FieldStart(band);
            double end = FieldEnd(seed, band);
            if (z >= end) return 0;

            return TerrainFeatures.Smooth(start, start + Edge, z) * (1 - TerrainFeatures.Smooth(end - Edge, end, z));
        }

        /// <summary>
        /// True where the ice at z depends on x (the boulder field, whose creeks are ice). Elsewhere
        /// IceAmount is the same for every x, so a row of points need ask it only once.
        /// </summary>
        public static bool IceVariesAcross(TerrainFeatureSettings s, double z)
        {
            return s != null && s.Sections && CourseMap.SectionAt(z) == CourseSection.Boulders;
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
        /// True when z is within reach of a stretch that can hold crevasses (from FieldStart + CrevasseInset to
        /// FieldEnd - CrevasseInset of this cycle's field or the next one's). Cheap: CrevasseWatcher asks it every frame.
        /// </summary>
        public static bool CrevassesNear(int seed, TerrainFeatureSettings s, double z, double reach)
        {
            if (!Enabled(s) || z + reach < StartZ + CrevasseInset) return false;
            int band = Math.Max(0, BandOf(z - reach));
            for (int b = band; b <= band + 1; b++)
            {
                double from = FieldStart(b) + CrevasseInset - reach, to = FieldEnd(seed, b) - CrevasseInset + reach;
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

        /// <summary>The crevasse of grid cell (column, row), if it has one.</summary>
        public static bool TryGetCrevasse(int seed, TerrainFeatureSettings s, int column, int row, out Crevasse c)
        {
            c = default;
            if (!Enabled(s)) return false;

            double rowTop = row * (double)RowQuads * Quad;
            if (rowTop < StartZ + CrevasseInset) return false;

            // Rarer near the top of the glacier, commoner the further down it goes
            double p = 0.35 + 0.25 * TerrainFeatures.Smooth(StartZ, StartZ + 4000, rowTop);
            if (TerrainFeatures.U01(seed, column, row, SaltOn) >= p) return false;

            c.Column = column;
            c.Row = row;
            c.Width = TerrainFeatures.U01(seed, column, row, SaltWidth) < 0.5 ? 2 : 3;

            // At least 3 quads (12 m) of ice either side within the column: 24 m between columns
            int slack = ColumnQuads - 6 - c.Width + 1;
            c.Left = column * ColumnQuads + 3 + (int)Math.Floor(TerrainFeatures.U01(seed, column, row, SaltLeft) * slack);

            // 4-7 quads of ice at each end of the row: at least 32 m bridges between crevasses
            c.Top = row * RowQuads + 4 + (int)Math.Floor(TerrainFeatures.U01(seed, column, row, SaltTop) * 4);
            c.Bottom = row * RowQuads + RowQuads - 4 - (int)Math.Floor(TerrainFeatures.U01(seed, column, row, SaltBottom) * 4);

            // The whole crevasse lies on full ice, well inside one field
            int band = BandOf(rowTop);
            double fieldStart = FieldStart(band);
            double fieldEnd = FieldEnd(seed, band);
            return c.MinZ >= fieldStart + CrevasseInset && c.MaxZ <= fieldEnd - CrevasseInset;
        }

        /// <summary>True when the 4 m quad (qa, qb) is open: part of a crevasse.</summary>
        public static bool IsCrevasseQuad(int seed, TerrainFeatureSettings s, int qa, int qb)
        {
            if (!Enabled(s) || (qb + 1) * Quad < StartZ + CrevasseInset) return false;
            return TryGetCrevasse(seed, s, FloorDiv(qa, ColumnQuads), FloorDiv(qb, RowQuads), out Crevasse c)
                && c.ContainsQuad(qa, qb);
        }

        /// <summary>True when world (x, z) is over a crevasse (the quad it is in is open).</summary>
        public static bool IsCrevasse(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || z < StartZ + CrevasseInset) return false;
            return IsCrevasseQuad(seed, s, (int)Math.Floor(x / Quad), (int)Math.Floor(z / Quad));
        }

        /// <summary>True within margin metres of a crevasse's bounding box (inside it too).</summary>
        public static bool NearCrevasse(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            if (!Enabled(s) || z < StartZ + CrevasseInset - margin) return false;

            double columnWidth = ColumnQuads * Quad;
            double rowLength = RowQuads * Quad;
            int c0 = (int)Math.Floor((x - margin) / columnWidth);
            int c1 = (int)Math.Floor((x + margin) / columnWidth);
            int r0 = (int)Math.Floor((z - margin) / rowLength);
            int r1 = (int)Math.Floor((z + margin) / rowLength);

            for (int column = c0; column <= c1; column++)
            {
                for (int row = r0; row <= r1; row++)
                {
                    if (TryGetCrevasse(seed, s, column, row, out Crevasse c) && c.Distance(x, z) < margin) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Adds every crevasse whose bounding box overlaps the world rectangle to output (not
        /// cleared first) and returns how many it added. For building walls and marker wands per
        /// chunk, placing warning signs and finding the nearest one to warn about.
        /// </summary>
        public static int CrevassesInRect(int seed, TerrainFeatureSettings s, double minX, double minZ,
            double maxX, double maxZ, List<Crevasse> output)
        {
            if (!Enabled(s) || maxZ < StartZ + CrevasseInset) return 0;

            double columnWidth = ColumnQuads * Quad;
            double rowLength = RowQuads * Quad;
            int c0 = (int)Math.Floor(minX / columnWidth);
            int c1 = (int)Math.Floor(maxX / columnWidth);
            int r0 = (int)Math.Floor(minZ / rowLength);
            int r1 = (int)Math.Floor(maxZ / rowLength);

            int added = 0;
            for (int row = r0; row <= r1; row++)
            {
                for (int column = c0; column <= c1; column++)
                {
                    if (!TryGetCrevasse(seed, s, column, row, out Crevasse c)) continue;
                    if (c.MaxX <= minX || c.MinX >= maxX || c.MaxZ <= minZ || c.MinZ >= maxZ) continue;
                    output.Add(c);
                    added++;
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
