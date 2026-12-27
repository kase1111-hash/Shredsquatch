using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The kinds of crevasse: that each keeps its shape and its cell's room, that they all turn up and fill the ice, and
    /// above all that a rider always has a way: straight down between the columns, and out of every place they can come to.
    /// </summary>
    [TestFixture]
    public class GlacierKindsTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 777, 2026 };
        private const double Q = GlacierLayout.Quad;
        private const int Bands = 2;

        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        /// <summary>The cells of some fields' grid that are open: the holes of each. The crack along a field's head is SchrundTests'.</summary>
        private static IEnumerable<Crevasse[]> Cells(int seed)
        {
            for (int band = 0; band < Bands; band++)
            {
                for (int place = 0; place <= GlacierLayout.RowsPerField; place++)
                {
                    int row = place < GlacierLayout.RowsPerField ? band * GlacierLayout.RowsPerField + place : GlacierLayout.FootRow + band;
                    for (int column = -12; column < 12; column++)
                    {
                        Crevasse[] cell = GlacierLayout.PiecesOf(seed, S, column, row);
                        if (cell.Length > 0) yield return cell;
                    }
                }
            }
        }

        private static string Where(int seed, Crevasse c) => $"seed {seed}: {c.Kind} {c.Piece} of cell ({c.Column}, {c.Row}) at ({c.MinX}, {c.MinZ})";

        private static void Span(Crevasse c, int row, out int first, out int end) => Assert.IsTrue(c.TryGetSpan(row, out first, out end));

        [Test]
        public void EveryKind_KeepsToTheRoomOfItsCell()
        {
            foreach (int seed in Seeds)
            {
                foreach (Crevasse[] cell in Cells(seed))
                {
                    int band = GlacierLayout.BandOfRow(cell[0].Row);
                    int left = cell[0].Column * GlacierLayout.ColumnQuads + GlacierLayout.SideQuads;
                    int right = (cell[0].Column + 1) * GlacierLayout.ColumnQuads - GlacierLayout.SideQuads;
                    int top = (int)Math.Round(GlacierLayout.RowTop(cell[0].Row) / Q) + GlacierLayout.EndQuads;
                    Assert.LessOrEqual(cell.Length, GlacierLayout.MostPieces);
                    foreach (Crevasse c in cell)
                    {
                        string where = Where(seed, c);
                        Assert.GreaterOrEqual(c.Left, left, where);
                        Assert.LessOrEqual(c.Right, right, where);
                        Assert.GreaterOrEqual(c.Top, top, where);
                        Assert.LessOrEqual(c.Bottom, top + GlacierLayout.MaxLength, where);
                        Assert.GreaterOrEqual(c.MinZ, GlacierLayout.FieldStart(band) + GlacierLayout.CrevasseInset, where);
                        Assert.LessOrEqual(c.MaxZ, GlacierLayout.FieldEnd(seed, band) - GlacierLayout.FootInset, where);
                        for (int row = c.Top + 1; row < c.Bottom; row++)
                        {
                            Span(c, row - 1, out int a0, out int a1);
                            Span(c, row, out int b0, out int b1);
                            Assert.IsTrue(b0 < a1 && b1 > a0, where + ": a row shares a quad with the next");
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryKind_TurnsUp_AndTheIceIsFuller()
        {
            var counts = new int[5];
            int cells = 0, foot = 0, footOpen = 0;
            foreach (int seed in Seeds)
            {
                foreach (Crevasse[] cell in Cells(seed))
                {
                    counts[(int)cell[0].Kind]++;
                    if (cell[0].Row >= GlacierLayout.FootRow) footOpen++;
                }
                cells += 24 * Bands * (GlacierLayout.RowsPerField + 1);
                foot += 24 * Bands;
            }

            for (int kind = 0; kind < counts.Length; kind++)
                Assert.GreaterOrEqual(counts[kind] / (double)cells, 0.06, (CrevasseKind)kind + " is seldom seen");
            int open = 0;
            foreach (int n in counts) open += n;
            Assert.GreaterOrEqual(open / (double)cells, 0.75, "the ice is less bare than the seven cells in ten of a grid of slots");
            Assert.GreaterOrEqual(footOpen / (double)foot, 0.5, "the foot of the field is not empty");
        }

        [Test]
        public void ASnake_SwingsFromSideToSide_AQuadARowAtMost()
        {
            int seen = 0;
            foreach (int seed in Seeds)
            {
                foreach (Crevasse[] cell in Cells(seed))
                {
                    Crevasse c = cell[0];
                    if (c.Kind != CrevasseKind.Snake) continue;
                    seen++;
                    string where = Where(seed, c);
                    Assert.AreEqual(1, cell.Length, where);
                    Assert.GreaterOrEqual(c.Bottom - c.Top, GlacierLayout.SnakeMinLength, where);
                    Assert.LessOrEqual(c.Width, GlacierLayout.SnakeMaxWidth + 1, where);

                    // Its width is that of a slot's middle size, and it is far wider overall than it is anywhere
                    Assert.GreaterOrEqual(c.Right - c.Left, c.Width + 6, where + ": it hardly swings");
                    for (int row = c.Top + 1; row < c.Bottom; row++)
                    {
                        Span(c, row - 1, out int a0, out int a1);
                        Span(c, row, out int b0, out int b1);
                        Assert.LessOrEqual(Math.Abs(b0 - a0), 2, where);
                        Assert.LessOrEqual(Math.Abs(b1 - a1), 2, where);
                    }
                }
            }
            Assert.Greater(seen, 20);
        }

        [Test]
        public void AFork_PartsDownTheSlope_AndNeverClosesAgain()
        {
            int seen = 0;
            foreach (int seed in Seeds)
            {
                foreach (Crevasse[] cell in Cells(seed))
                {
                    if (cell[0].Kind != CrevasseKind.Fork) continue;
                    seen++;
                    Assert.AreEqual(2, cell.Length);
                    Crevasse stem = cell[0], arm = cell[1];
                    string where = Where(seed, stem);
                    Assert.That(arm.Top - stem.Top, Is.InRange(GlacierLayout.StemMin, GlacierLayout.StemMax), where);

                    // The arm begins right under the stem, so there is no way in between them from above
                    Span(stem, arm.Top - 1, out int s0, out int s1);
                    Span(arm, arm.Top, out int a0, out int a1);
                    Assert.IsTrue(a0 < s1 && a1 > s0, where + ": a gap in its throat");

                    int ice = 0;
                    for (int row = arm.Top; row < Math.Min(stem.Bottom, arm.Bottom); row++)
                    {
                        Span(stem, row, out _, out int left);
                        Span(arm, row, out int right, out _);
                        Assert.GreaterOrEqual(right - left, 1, where + ": the arms never touch");
                        Assert.GreaterOrEqual(right - left, ice - 1, where + ": the way out between them closes again");
                        ice = Math.Max(ice, right - left);
                    }
                    Assert.GreaterOrEqual(ice, GlacierLayout.ForkMinGap - 1, where);
                }
            }
            Assert.Greater(seen, 20);
        }

        [Test]
        public void ALadder_CrossesTheSlopeByTurns_InRungsAHopDeep()
        {
            int seen = 0;
            foreach (int seed in Seeds)
            {
                foreach (Crevasse[] cell in Cells(seed))
                {
                    if (cell[0].Kind != CrevasseKind.Ladder) continue;
                    seen++;
                    int left = cell[0].Column * GlacierLayout.ColumnQuads + GlacierLayout.SideQuads;
                    int right = left + GlacierLayout.ColumnQuads - 2 * GlacierLayout.SideQuads;
                    int swung = 0;
                    for (int k = 0; k < cell.Length; k++)
                    {
                        Crevasse c = cell[k];
                        string where = Where(seed, c);
                        Assert.That(c.Right - c.Left, Is.InRange(GlacierLayout.RungMinWidth, GlacierLayout.RungMaxWidth), where);
                        Assert.LessOrEqual(c.Bottom - c.Top, GlacierLayout.RungMostRows, where);
                        for (int qa = c.Left; qa < c.Right; qa++)
                        {
                            int deep = 0;
                            for (int qb = c.Top; qb < c.Bottom; qb++) if (c.ContainsQuad(qa, qb)) deep++;
                            Assert.That(deep, Is.InRange(1, GlacierLayout.RungDepth), where + ": straight down the slope it is one hop");
                        }

                        // A way beside it within the cell, 16 m or more (and a column's 24 m past that)
                        Assert.GreaterOrEqual(Math.Max(c.Left - left, right - c.Right), 4, where);
                        if (k == 0) continue;
                        int across = c.Left + c.Right - cell[k - 1].Left - cell[k - 1].Right;
                        Assert.GreaterOrEqual(Math.Abs(across), 8, where + ": it lies to the other side of the last one");
                        Assert.AreNotEqual(Math.Sign(across), swung, where + ": by turns");
                        swung = Math.Sign(across);
                        Assert.GreaterOrEqual(c.MinZ - cell[k - 1].MaxZ, 32.0, where + ": room to turn, 1.15 s at 100 km/h");
                    }
                }
            }
            Assert.Greater(seen, 40);
        }

        [Test]
        public void ABowl_HasABridgeTwelveMetresWide_StraightDownTheMiddle()
        {
            int seen = 0;
            foreach (int seed in Seeds)
            {
                foreach (Crevasse[] cell in Cells(seed))
                {
                    bool bridge = GlacierLayout.TryGetBridge(cell, out int left, out int top, out int bottom);
                    Assert.AreEqual(cell[0].Kind == CrevasseKind.Bowl, bridge);
                    if (!bridge) continue;
                    seen++;
                    string where = Where(seed, cell[0]);
                    Assert.AreEqual(cell[0].Top - GlacierLayout.BridgeApron, top, where);
                    Assert.AreEqual(cell[0].Bottom + GlacierLayout.BridgeApron, bottom, where);
                    Assert.That(cell[0].Bottom - cell[0].Top, Is.InRange(GlacierLayout.BowlMinLength, GlacierLayout.BowlMaxLength), where);
                    for (int row = cell[0].Top; row < cell[0].Bottom; row++)
                    {
                        Span(cell[0], row, out _, out int end);
                        Span(cell[1], row, out int first, out _);
                        Assert.AreEqual(left, end, where);
                        Assert.AreEqual(left + GlacierLayout.BridgeWidth, first, where + ": the bridge is never narrower");
                    }

                    // It is snow from end to end, and the ice beside its apron is ice
                    for (double z = top * Q + 0.5; z < bottom * Q; z += 2)
                    {
                        for (double x = left * Q + 0.5; x < (left + GlacierLayout.BridgeWidth) * Q; x += 2)
                        {
                            Assert.IsTrue(GlacierLayout.OnBridge(seed, S, x, z), where);
                            Assert.AreEqual(0.0, GlacierLayout.IceUnderfoot(seed, S, x, z), where);
                            Assert.IsFalse(GlacierLayout.IsCrevasse(seed, S, x, z), where);
                        }
                        Assert.IsFalse(GlacierLayout.OnBridge(seed, S, left * Q - 0.5, z), where);
                        Assert.IsFalse(GlacierLayout.OnBridge(seed, S, (left + GlacierLayout.BridgeWidth) * Q + 0.5, z), where);
                    }
                    double middle = (left + 1.5) * Q;
                    Assert.IsFalse(GlacierLayout.OnBridge(seed, S, middle, top * Q - 0.5), where);
                    Assert.Greater(GlacierLayout.IceUnderfoot(seed, S, middle, top * Q - 0.5), 0.9, where + ": ice above it");
                    Assert.IsFalse(GlacierLayout.OnBridge(seed, S, middle, bottom * Q + 0.5), where);
                }
            }
            Assert.Greater(seen, 20);
        }

        [Test]
        public void TheBridgesCoins_LeadStraightOverIt_AndAreLaidOnce()
        {
            foreach (int seed in Seeds)
            {
                // The same coins whether asked for in one go or chunk by chunk
                const double size = 256;
                double from = GlacierLayout.FieldStart(0), to = from + 1300;
                var all = new List<TerrainFeatures.TrailCoin>();
                GlacierLayout.BridgeCoinsInRect(seed, S, -4 * size, from, 4 * size, to, all);
                var parts = new List<TerrainFeatures.TrailCoin>();
                for (int i = -4; i < 4; i++)
                {
                    for (double z = from; z < to; z += 130) GlacierLayout.BridgeCoinsInRect(seed, S, i * size, z, (i + 1) * size, z + 130, parts);
                }
                Assert.Greater(all.Count, GlacierLayout.BridgeCoins - 1);
                Assert.AreEqual(all.Count, parts.Count);

                foreach (TerrainFeatures.TrailCoin coin in all)
                {
                    Assert.IsTrue(GlacierLayout.OnBridge(seed, S, coin.X, coin.Z), $"seed {seed}: the coin at ({coin.X}, {coin.Z})");
                    Assert.IsFalse(GlacierLayout.NearCrevasse(seed, S, coin.X, coin.Z, 5.9), "down the middle");
                }
            }
        }

        [Test]
        public void BetweenTheColumns_ThereIsAlwaysAWayStraightDown()
        {
            foreach (int seed in Seeds)
            {
                for (int column = -8; column <= 8; column++)
                {
                    double line = column * GlacierLayout.ColumnQuads * Q;
                    for (double z = GlacierLayout.FieldStart(0); z < GlacierLayout.FieldEnd(seed, 0) + 20; z += 2)
                        Assert.IsFalse(GlacierLayout.NearCrevasse(seed, S, line, z, 11.99), $"seed {seed} at ({line}, {z}): 24 m of ice between two columns");
                }
            }
        }

        [Test]
        public void FromEverywhereOnTheIce_AWayEightMetresWideLeadsOut()
        {
            // Rides an 8 m square of ice (two quads) over the field from its head, straight down or a quad to
            // either side and down, which at a quad a row is no more than a turn of 45 degrees. Every place it can
            // come to must have a way on to the foot: there is no pocket to ride into
            foreach (int seed in Seeds)
            {
                const int half = 5 * GlacierLayout.ColumnQuads;
                int top = (int)Math.Floor(GlacierLayout.FieldStart(0) / Q), bottom = (int)Math.Ceiling(GlacierLayout.FieldEnd(seed, 0) / Q);
                int rows = bottom - top, width = 2 * half;
                var clear = new bool[rows, width];
                for (int k = 0; k < rows; k++)
                {
                    for (int i = 0; i < width; i++)
                    {
                        clear[k, i] = true;
                        for (int n = 0; n < 4; n++)
                            clear[k, i] &= !GlacierLayout.IsCrevasseQuad(seed, S, i - half + (n & 1), top + k + (n >> 1));
                    }
                }

                var leads = new bool[rows, width];
                for (int k = rows - 1; k >= 0; k--)
                {
                    for (int i = 0; i < width; i++)
                    {
                        for (int turn = -1; turn <= 1 && clear[k, i] && !leads[k, i]; turn++)
                        {
                            int to = i + turn;
                            leads[k, i] = k == rows - 1 || (to >= 0 && to < width && clear[k + 1, to] && leads[k + 1, to]);
                        }
                    }
                }

                // Where nothing leads on, there must have been a way out higher up: a rung or the head of a hole may end a line, for
                // at most this many rows above it
                for (int i = 2 * GlacierLayout.ColumnQuads; i < width - 2 * GlacierLayout.ColumnQuads; i++)
                {
                    int dead = 0;
                    for (int k = 0; k < rows; k++)
                    {
                        dead = clear[k, i] && !leads[k, i] ? dead + 1 : 0;
                        Assert.LessOrEqual(dead, 9, $"seed {seed}: no way on from ({(i - half) * Q}, {(top + k) * Q})");
                    }
                }
            }
        }

        [Test]
        public void EveryHole_IsOpenToSee_FromThirtyFourMetresAbove()
        {
            // A second and more at 100 km/h: the ground between a rider and the first row of a hole in front of them never
            // rises over the line from their eyes to the wands that stand above it. Rollers are what could hide one
            foreach (int seed in Seeds)
            {
                foreach (Crevasse[] cell in Cells(seed))
                {
                    Crevasse c = cell[0];
                    if (GlacierLayout.BandOfRow(c.Row) > 0 || Math.Abs(c.MinX) > 500) continue;
                    foreach (Crevasse hole in cell)
                    {
                        if (hole.Kind == CrevasseKind.Fork && hole.Piece == 1) continue;     // under its stem
                        Span(hole, hole.Top, out int first, out int end);
                        double x = (first + end) * 0.5 * Q, z = hole.MinZ - 3, from = z - 34;
                        double eyes = Ground(seed, x, from) + 1.6, tip = Ground(seed, x, z) + 1.2;
                        for (double d = 2; d < 34; d += 2)
                        {
                            Assert.Less(Ground(seed, x, from + d) + NoiseSwell, eyes + (tip - eyes) * d / 34, $"{Where(seed, hole)}: hidden by the ground {d} m on");
                        }
                    }
                }
            }
        }

        // The base noise, which the tests cannot see, leans the ground by 0.015 at most (ReliefTests): over 17 m either way that is this much
        private const double NoiseSwell = 0.26;

        // The ice as it lies but for that noise: the slope, its rollers and other shapes and the raised lips
        private static double Ground(int seed, double x, double z)
        {
            return -CourseMap.Drop(z) + TerrainFeatures.HeightOffset(seed, S, x, z);
        }
    }
}
