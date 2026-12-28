using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The kinds of crevasse (CrevasseKind), and how each is torn open within its cell. Every kind keeps to the
    /// room a slot has (SideQuads and EndQuads), so between two columns there is a way of 24 m or more straight
    /// down every field whatever stands in the cells, and no hole ends in a pocket that is open up the slope.
    ///
    /// Snakes and forks take the place of some slots. Ladders and bowls do too, and being short they also fill
    /// some of the cells whose ice would have stayed whole and the foot of the field, below the last whole row.
    /// </summary>
    public static partial class GlacierLayout
    {
        /// <summary>
        /// Which row the crevasses at the foot of band b's field have: FootRow + b. The row begins where the field's last
        /// whole one ends and is as long as the ice is there.
        /// </summary>
        public const int FootRow = 1 << 20;

        /// <summary>
        /// The bergschrund: the crack along the head of band b's field, where the moving ice pulls away from the ice above it, is row
        /// SchrundRow + b. One hole lies in every column, so many quads across and RungDepth down the slope, with ice to ride round it at both
        /// ends. All the snow above it is higher, by SchrundLip at its edge, up to which it rises over SchrundEase metres (SchrundRise).
        /// </summary>
        public const int SchrundRow = 1 << 21;
        public const int SchrundMinWidth = 11;
        public const int SchrundMaxWidth = 13;
        public const double SchrundLip = 1.6;
        public const double SchrundEase = 48;

        /// <summary>The holes at the foot keep this far inside the end of the field (m): clear of where the ice fades.</summary>
        public const double FootInset = Edge + 8;

        /// <summary>How the cells that open are shared out: slots take the rest.</summary>
        public const double SnakeShare = 0.16;
        public const double ForkShare = 0.16;
        public const double LadderShare = 0.14;
        public const double BowlShare = 0.14;

        /// <summary>The share of the cells left whole that get a short ladder after all, and of the foot's cells that open.</summary>
        public const double FillShare = 0.45;
        public const double FootShare = 0.8;

        /// <summary>A snake's length at least, and its width, in quads.</summary>
        public const int SnakeMinLength = 44;
        public const int SnakeMinWidth = 3;
        public const int SnakeMaxWidth = 4;

        /// <summary>A fork's length at least, the rows down to where it parts and the ice between its two arms at the foot, in quads.</summary>
        public const int ForkMinLength = 44;
        public const int StemMin = 16;
        public const int StemMax = 20;
        public const int ForkMinGap = 5;
        public const int ForkMaxGap = 6;

        /// <summary>
        /// A ladder's rungs: quads across, quads down the slope anywhere along one (8 m: one hop), and rows from the top of one to the
        /// top of the next, of which a rung that steps takes RungMostRows.
        /// </summary>
        public const int RungMinWidth = 10;
        public const int RungMaxWidth = 13;
        public const int RungDepth = 2;
        public const int RungMostRows = 3;
        public const int RungPitch = 11;

        /// <summary>A bowl's length, the width of the hole on each side of its bridge, and the bridge's own, in quads (the bridge is 12 m wide).</summary>
        public const int BowlMinLength = 24;
        public const int BowlMaxLength = 28;
        public const int BowlMinSide = 5;
        public const int BowlMaxSide = 7;
        public const int BridgeWidth = 3;

        /// <summary>Rows of the bridge's snow that lie on the ice above and below the bowl, so its way in is seen from up the slope.</summary>
        public const int BridgeApron = 3;

        /// <summary>The coins down a bridge, and how far apart (m).</summary>
        public const int BridgeCoins = 10;
        public const double BridgeCoinSpacing = 8;

        public const int SaltKind = 302;
        public const int SaltShape = 303;
        public const int SaltSway = 304;

        // Across a cell, the quads that may open
        private const int RoomAcross = ColumnQuads - 2 * SideQuads;

        // A snake's middle line goes from one side to the other in this many rows, by this far either way (quads):
        // never more than a quad a row, or its bends would close off the ice beside them
        private const double SnakeSwingRows = 18;
        private const double SnakeMinSwing = 4.4;
        private const double SnakeMaxSwing = 5.6;

        private const double ForkSway = 1.2;

        // How many of the foot's open cells hold a bowl, where there is room for one
        private const double FootBowls = 0.35;

        /// <summary>The band a row of the crevasse grid belongs to, the foot rows and the heads' included.</summary>
        public static int BandOfRow(int row)
        {
            return row >= SchrundRow ? row - SchrundRow : row >= FootRow ? row - FootRow : FloorDiv(row, RowsPerField);
        }

        // Tears open a cell of the grid, or leaves it whole
        private static Crevasse[] Tear(int seed, int column, int row)
        {
            if (row >= SchrundRow) return new[] { Schrund(seed, column, row) };
            int top = (int)Math.Round(RowTop(row) / Quad) + EndQuads;
            if (row >= FootRow) return TearFoot(seed, column, row, top);

            int place = row - FloorDiv(row, RowsPerField) * RowsPerField;
            double chance = TopChance + (FootChance - TopChance) * place / (RowsPerField - 1);
            double kind = TerrainFeatures.U01(seed, column, row, SaltKind);
            if (TerrainFeatures.U01(seed, column, row, SaltOn) >= chance)
            {
                return kind < FillShare ? Ladder(seed, column, row, top, MaxLength, Dice(seed, column, row, 0) < 0.5 ? 2 : 3) : Whole;
            }

            if ((kind -= SnakeShare) < 0) return new[] { Snake(seed, column, row, top) };
            if ((kind -= ForkShare) < 0) return Fork(seed, column, row, top);
            if ((kind -= LadderShare) < 0) return Ladder(seed, column, row, top, MaxLength, Dice(seed, column, row, 0) < 0.5 ? 4 : 5);
            if (kind - BowlShare < 0) return Bowl(seed, column, row, top, MaxLength);
            return new[] { Slot(seed, column, row) };
        }

        // The head of a field: a rung as wide as they come, a quad shorter at both ends on its lower side
        private static Crevasse Schrund(int seed, int column, int row)
        {
            int width = Dice(seed, column, row, 0, SchrundMinWidth, SchrundMaxWidth);
            int first = column * ColumnQuads + SideQuads + Dice(seed, column, row, 1, 0, RoomAcross - width), end = first + width;
            return new Crevasse(column, row, (int)Math.Round(RowTop(row) / Quad), new[] { first, end, first + 1, end - 1 }, 0, 0, CrevasseKind.Schrund);
        }

        /// <summary>
        /// How much higher the slope is built up at z above a field's first crack (m), the same all the way across, so that there is no step beside a
        /// hole: up over SchrundEase metres to SchrundLip at its upper edge, and down again over the hole's own length.
        /// </summary>
        public static double SchrundRise(double z)
        {
            int band = BandOf(z);
            if (band < 0) return 0;
            const double drop = RungDepth * Quad;
            double v = z - FieldStart(band) - SchrundInset;
            if (v <= -SchrundEase || v >= drop) return 0;
            return SchrundLip * (v <= 0 ? TerrainFeatures.Smooth(-SchrundEase, 0, v) : 1 - TerrainFeatures.Smooth(0, drop, v));
        }

        // The foot of a field: whatever short kind the ice left there has room for
        private static Crevasse[] TearFoot(int seed, int column, int row, int top)
        {
            int rows = (int)Math.Floor((FieldEnd(seed, row - FootRow) - FootInset) / Quad) - top;
            double kind = TerrainFeatures.U01(seed, column, row, SaltKind) / FootShare;
            if (kind >= 1 || rows < RungMostRows) return Whole;
            if (kind < FootBowls && rows >= BowlMaxLength) return Bowl(seed, column, row, top, rows);
            return Ladder(seed, column, row, top, rows, Math.Min(3, 1 + (rows - RungMostRows) / RungPitch));
        }

        // A cell's n-th roll for its kind's shape
        private static double Dice(int seed, int column, int row, int n)
        {
            return TerrainFeatures.U01(seed, column, row * 32 + n, SaltShape);
        }

        private static int Dice(int seed, int column, int row, int n, int least, int most)
        {
            return least + (int)Math.Floor(Dice(seed, column, row, n) * (most - least + 1));
        }

        private static Crevasse Snake(int seed, int column, int row, int from)
        {
            int length = Dice(seed, column, row, 1, SnakeMinLength, MaxLength);
            int top = from + Dice(seed, column, row, 2, 0, MaxLength - length);
            int width = Dice(seed, column, row, 3, SnakeMinWidth, SnakeMaxWidth);
            double swing = SnakeMinSwing + (SnakeMaxSwing - SnakeMinSwing) * Dice(seed, column, row, 4);
            double reach = width * 0.5 + swing, start = 2 * Dice(seed, column, row, 6);

            int left = column * ColumnQuads + SideQuads, right = left + RoomAcross;
            double middle = left + reach + Dice(seed, column, row, 5) * (RoomAcross - 2 * reach);
            var spans = new int[2 * length];
            for (int k = 0; k < length; k++)
            {
                double centre = middle + swing * Math.Cos(Math.PI * (k / SnakeSwingRows + start));
                double open = width * Math.Min(1, (Math.Min(k, length - 1 - k) + 1.5) / TipRows);
                int first = (int)Math.Floor(centre - open * 0.5 + 0.5);
                Put(spans, k, first, (int)Math.Floor(centre + open * 0.5 + 0.5), left, right);
            }
            return new Crevasse(column, row, top, spans, 0, 0, CrevasseKind.Snake, 0);
        }

        // Two holes: the stem with the left arm, and the right arm, whose first row meets the stem's last
        private static Crevasse[] Fork(int seed, int column, int row, int from)
        {
            int length = Dice(seed, column, row, 1, ForkMinLength, MaxLength);
            int top = from + Dice(seed, column, row, 2, 0, MaxLength - length);
            int stem = Dice(seed, column, row, 3, StemMin, StemMax);
            int gap = Dice(seed, column, row, 4, ForkMinGap, ForkMaxGap);

            // One arm ends before the other
            int shorter = Dice(seed, column, row, 5, -6, 6);
            int leftRows = length - Math.Max(0, shorter), rightRows = length - Math.Max(0, -shorter) - stem;

            int left = column * ColumnQuads + SideQuads, right = left + RoomAcross;
            const int half = 8;     // the arms, half the ice between them and the sway
            int apex = left + half + Dice(seed, column, row, 6, 0, RoomAcross - 2 * half);

            var stemAndLeft = new int[2 * leftRows];
            var rightArm = new int[2 * rightRows];
            for (int k = 0; k < length; k++)
            {
                // It sways a little on its way down, but holds still where it parts
                int j = k - stem;
                double sway = Wave(seed, column, row, Math.Min(k, stem - 1), BendRows, SaltSway, 0);
                if (j > 8) sway += (Wave(seed, column, row, k, BendRows, SaltSway, 0) - sway) * Math.Min(1, (j - 8) / 6.0);
                int c = apex + (int)Math.Floor(ForkSway * sway + 0.5);
                if (j < 0)
                {
                    int open = k == 0 ? 1 : (k < 3 ? 2 : (k < 5 ? 3 : 4));
                    Put(stemAndLeft, k, c - open / 2, c - open / 2 + open, left, right);
                    continue;
                }

                int ice = Math.Min(gap, 1 + j / 2), toLeft = ice / 2;
                if (k < leftRows)
                {
                    int open = ArmWidth(seed, column, row, k, leftRows, 1);
                    Put(stemAndLeft, k, c - toLeft - open, c - toLeft, left, right);
                }
                if (j < rightRows)
                {
                    int open = ArmWidth(seed, column, row, k, stem + rightRows, 2);
                    Put(rightArm, j, c + ice - toLeft, c + ice - toLeft + open, left, right);
                }
            }
            return new[]
            {
                new Crevasse(column, row, top, stemAndLeft, 0, 0, CrevasseKind.Fork, 0),
                new Crevasse(column, row, top + stem, rightArm, 0, 0, CrevasseKind.Fork, 1)
            };
        }

        // An arm of a fork is two or three quads wide, and one where it ends
        private static int ArmWidth(int seed, int column, int row, int k, int end, int set)
        {
            if (k == end - 1) return 1;
            return k >= end - 4 || Wave(seed, column, row, k, 7, SaltSway, set) < -0.2 ? 2 : 3;
        }

        private static Crevasse[] Ladder(int seed, int column, int row, int from, int rows, int rungs)
        {
            int slack = rows - RungMostRows - (rungs - 1) * RungPitch;
            int top = from + Dice(seed, column, row, 1, 0, slack);
            bool atLeft = Dice(seed, column, row, 2) < 0.5;
            int left = column * ColumnQuads + SideQuads, right = left + RoomAcross;

            var pieces = new Crevasse[rungs];
            for (int i = 0; i < rungs; i++, atLeft = !atLeft)
            {
                int dice = 3 + 4 * i;
                int width = Dice(seed, column, row, dice, RungMinWidth, RungMaxWidth);
                int loose = width < RungMaxWidth ? Dice(seed, column, row, dice + 1, 0, 1) : 0;
                int first = atLeft ? left + loose : right - loose - width, end = first + width;

                // Torn, not cut: its ends run out, or half of it lies a row further down than the other. Straight
                // down the slope it is RungDepth quads or less everywhere
                double shape = Dice(seed, column, row, dice + 2);
                int middle = first + width / 2 + Dice(seed, column, row, dice + 3, -2, 2);
                int[] spans;
                if (shape < 0.15) spans = new[] { first, end - 1, first + 1, end };
                else if (shape < 0.3) spans = new[] { first + 1, end, first, end - 1 };
                else if (shape < 0.65) spans = new[] { first, middle, first, end, middle, end };
                else spans = new[] { middle, end, first, end, first, middle };
                pieces[i] = new Crevasse(column, row, top + i * RungPitch, spans, 0, 0, CrevasseKind.Ladder, i);
            }
            return pieces;
        }

        // Two holes with the bridge between them: a straight edge along it and a round one away from it
        private static Crevasse[] Bowl(int seed, int column, int row, int from, int rows)
        {
            int length = Dice(seed, column, row, 1, BowlMinLength, BowlMaxLength);
            int top = from + Dice(seed, column, row, 2, 0, rows - length);
            int wideLeft = Dice(seed, column, row, 3, BowlMinSide, BowlMaxSide), wideRight = Dice(seed, column, row, 4, BowlMinSide, BowlMaxSide);
            int bridge = column * ColumnQuads + SideQuads + wideLeft
                + Dice(seed, column, row, 5, 0, RoomAcross - wideLeft - wideRight - BridgeWidth);

            int[] leftSide = new int[2 * length], rightSide = new int[2 * length];
            for (int k = 0; k < length; k++)
            {
                double t = (2 * k + 1 - length) / (double)length, round = Math.Sqrt(1 - t * t);
                leftSide[2 * k + 1] = bridge;
                leftSide[2 * k] = bridge - BowlSide(seed, column, row, k, wideLeft * round, wideLeft, 1);
                rightSide[2 * k] = bridge + BridgeWidth;
                rightSide[2 * k + 1] = bridge + BridgeWidth + BowlSide(seed, column, row, k, wideRight * round, wideRight, 2);
            }
            return new[]
            {
                new Crevasse(column, row, top, leftSide, 0, 0, CrevasseKind.Bowl, 0),
                new Crevasse(column, row, top, rightSide, 0, 0, CrevasseKind.Bowl, 1)
            };
        }

        private static int BowlSide(int seed, int column, int row, int k, double open, int most, int set)
        {
            open += 0.6 * Wave(seed, column, row, k, 5, SaltSway, set) - 0.2;
            return Math.Max(1, Math.Min(most, (int)Math.Floor(open + 0.5)));
        }

        // Writes the open quads of a crevasse's row k, kept within [left, right)
        private static void Put(int[] spans, int k, int first, int end, int left, int right)
        {
            end = Math.Max(first + 1, end);
            first = Math.Max(left, Math.Min(right - 1, first));
            end = Math.Max(first + 1, Math.Min(right, end));
            if (k > 0)
            {
                // Never two holes that only touch at a corner: each row shares a quad with the last
                if (first >= spans[2 * k - 1]) first = spans[2 * k - 1] - 1;
                if (end <= spans[2 * k - 2]) end = spans[2 * k - 2] + 1;
            }
            spans[2 * k] = first;
            spans[2 * k + 1] = end;
        }

        #region The snow bridge

        /// <summary>
        /// A bowl's bridge, on the quad grid: the quads [left, left + BridgeWidth) of rows [top, bottom), its apron on the ice
        /// at both ends included. False when these holes are not a bowl's.
        /// </summary>
        public static bool TryGetBridge(Crevasse[] pieces, out int left, out int top, out int bottom)
        {
            left = top = bottom = 0;
            if (pieces == null || pieces.Length != 2 || pieces[0].Kind != CrevasseKind.Bowl) return false;
            left = pieces[0].Right;
            top = pieces[0].Top - BridgeApron;
            bottom = pieces[0].Bottom + BridgeApron;
            return true;
        }

        /// <summary>
        /// True on a bowl's bridge: the one place on the glacier's ice that is snow, drawn as snow and ridden as snow.
        /// IceAmount, which is the same right across the field, does not know of it.
        /// </summary>
        public static bool OnBridge(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || z < StartZ + SchrundInset || !TryGetRow(z, out int row)) return false;
            int qa = (int)Math.Floor(x / Quad), qb = (int)Math.Floor(z / Quad);
            return TryGetBridge(PiecesOf(seed, s, FloorDiv(qa, ColumnQuads), row), out int left, out int top, out int bottom)
                && qa >= left && qa < left + BridgeWidth && qb >= top && qb < bottom;
        }

        /// <summary>How slippery it is to ride at (x, z): IceAmount, but 0 on a bridge and on the way through a snow tunnel.</summary>
        public static double IceUnderfoot(int seed, TerrainFeatureSettings s, double x, double z)
        {
            double ice = IceAmount(seed, s, x, z);
            return ice > 0 && (OnBridge(seed, s, x, z) || SnowTunnelLayout.OnSnow(seed, s, x, z)) ? 0 : ice;
        }

        /// <summary>
        /// Adds the coins that lie in the course rectangle [minX, maxX) x [minZ, maxZ) and lead over the bridges to output:
        /// BridgeCoins of them, down the middle of each.
        /// </summary>
        public static void BridgeCoinsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<TerrainFeatures.TrailCoin> output)
        {
            if (output == null || !Enabled(s) || maxZ < StartZ + SchrundInset) return;

            const double width = ColumnQuads * Quad;
            for (int band = Math.Max(0, BandOf(minZ)); band <= BandOf(maxZ); band++)
            {
                if (!RowsOfBand(band, minZ, maxZ, out int first, out int last)) continue;
                for (int place = first; place <= last; place++)
                {
                    for (int column = (int)Math.Floor(minX / width); column <= (int)Math.Floor(maxX / width); column++)
                    {
                        if (!TryGetBridge(PiecesOf(seed, s, column, RowOf(band, place)), out int left, out int top, out int bottom)) continue;
                        double x = (left + 0.5 * BridgeWidth) * Quad, middle = 0.5 * (top + bottom) * Quad;
                        if (x < minX || x >= maxX) continue;
                        for (int k = 0; k < BridgeCoins; k++)
                        {
                            double z = middle + (k - 0.5 * (BridgeCoins - 1)) * BridgeCoinSpacing;
                            if (z >= minZ && z < maxZ) output.Add(new TerrainFeatures.TrailCoin { X = x, Z = z });
                        }
                    }
                }
            }
        }

        #endregion
    }
}
