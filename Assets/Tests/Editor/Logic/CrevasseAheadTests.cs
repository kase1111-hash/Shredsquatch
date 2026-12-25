using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The crevasse warning: CREVASSE for one dead ahead within 25 m (with the quicker way round),
    /// an alarm on the side of one close beside the line, nothing for one behind or far away.
    /// </summary>
    [TestFixture]
    public class CrevasseAheadTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        /// <summary>Crevasses well inside the glacier, for riding at.</summary>
        private static List<Crevasse> SomeCrevasses(int seed, TerrainFeatureSettings s)
        {
            var list = new List<Crevasse>();
            GlacierLayout.CrevassesInRect(seed, s, -400, GlacierLayout.StartZ, 400, GlacierLayout.StartZ + 2600, list);
            Assert.Greater(list.Count, 3, $"seed {seed}: too few crevasses to test with");
            return list;
        }

        /// <summary>The middle of the crevasse's open span across row qb, world x.</summary>
        private static double SpanMiddle(Crevasse c, int qb)
        {
            Assert.IsTrue(c.TryGetSpan(qb, out int first, out int end));
            return (first + end) * 0.5 * GlacierLayout.Quad;
        }

        /// <summary>The first row whose edge on this side (-1 left, 1 right) is the crevasse's furthest out.</summary>
        private static int RowOfEdge(Crevasse c, int side)
        {
            for (int qb = c.Top; qb < c.Bottom; qb++)
            {
                Assert.IsTrue(c.TryGetSpan(qb, out int first, out int end));
                if (side < 0 ? first == c.Left : end == c.Right) return qb;
            }
            throw new AssertionException("no row reaches the crevasse's own edge");
        }

        private static bool Same(Crevasse a, Crevasse b) => a.Column == b.Column && a.Row == b.Row && a.Piece == b.Piece;

        /// <summary>A fork's right arm begins under its stem: a rider comes to that first.</summary>
        private static bool UnderAnother(Crevasse c) => c.Kind == CrevasseKind.Fork && c.Piece == 1;

        [Test]
        public void DeadAhead_WarnsWithDistance()
        {
            var s = DefaultSettings();
            var scratch = new List<Crevasse>();
            foreach (int seed in Seeds)
            {
                foreach (Crevasse c in SomeCrevasses(seed, s))
                {
                    if (UnderAnother(c)) continue;
                    double x = SpanMiddle(c, c.Top);
                    double z = c.MinZ - 10;

                    CrevasseWarning w = CrevasseAhead.Scan(seed, s, x, z, 0, 1, scratch);
                    Assert.IsTrue(w.OnLine, $"seed {seed}: a crevasse 10 m ahead was missed");
                    Assert.IsTrue(w.Found);
                    Assert.IsTrue(Same(c, w.Crevasse), "warned about another crevasse");
                    Assert.AreEqual(10, w.Distance, 1.01, "how far ahead it starts");

                    // The point it creaks from is on its edge nearest the rider
                    Assert.AreEqual(c.MinZ, w.NearestZ, 1e-9);
                    Assert.AreEqual(x, w.NearestX, 1e-9);
                }
            }
        }

        [Test]
        public void OutOfRange_OrBehind_NoWarningAboutIt()
        {
            var s = DefaultSettings();
            var scratch = new List<Crevasse>();
            foreach (int seed in Seeds)
            {
                foreach (Crevasse c in SomeCrevasses(seed, s))
                {
                    double x = SpanMiddle(c, c.Top);

                    // Further than the range above it
                    CrevasseWarning far = CrevasseAhead.Scan(seed, s, x, c.MinZ - CrevasseAhead.Range - 3, 0, 1, scratch);
                    Assert.IsFalse(far.Found && Same(c, far.Crevasse), $"seed {seed}: warned from beyond the range");

                    // Past its bottom end: it is behind, and the next one in its column is 32 m on at least (but a
                    // fork's shorter arm ends beside the other)
                    if (c.Kind == CrevasseKind.Fork) continue;
                    CrevasseWarning behind = CrevasseAhead.Scan(seed, s, SpanMiddle(c, c.Bottom - 1), c.MaxZ + 5, 0, 1, scratch);
                    Assert.IsFalse(behind.Found, $"seed {seed}: warned about a crevasse behind");
                }
            }
        }

        [Test]
        public void Alongside_AnAlarmOnThatSide()
        {
            var s = DefaultSettings();
            var scratch = new List<Crevasse>();
            foreach (int seed in Seeds)
            {
                foreach (Crevasse c in SomeCrevasses(seed, s))
                {
                    // The sides that have another hole of the cell beside them are BesideTwo's
                    if (c.Kind == CrevasseKind.Fork || c.Kind == CrevasseKind.Bowl) continue;

                    // A snake swings out again within range: straight down beside its bend another may lie
                    if (c.Kind == CrevasseKind.Snake) continue;

                    // Riding down beside its widest bend, on the line of its marker wands
                    double z = RowOfEdge(c, 1) * GlacierLayout.Quad + 2;
                    CrevasseWarning right = CrevasseAhead.Scan(seed, s, c.MaxX + 3, z, 0, 1, scratch);
                    Assert.IsFalse(right.OnLine, $"seed {seed}: riding beside it is not riding into it");
                    Assert.IsTrue(right.Left, "the crevasse is on the left");
                    Assert.IsFalse(right.Right);
                    Assert.IsTrue(Same(c, right.Crevasse));

                    double leftZ = RowOfEdge(c, -1) * GlacierLayout.Quad + 2;
                    CrevasseWarning left = CrevasseAhead.Scan(seed, s, c.MinX - 3, leftZ, 0, 1, scratch);
                    Assert.IsFalse(left.OnLine);
                    Assert.IsTrue(left.Right, "the crevasse is on the right");
                    Assert.IsFalse(left.Left);

                    // Well clear of it: nothing
                    CrevasseWarning clear = CrevasseAhead.Scan(seed, s, c.MaxX + 11, z, 0, 1, scratch);
                    Assert.IsFalse(clear.Found && Same(c, clear.Crevasse), "warned from well clear of it");
                }
            }
        }

        [Test]
        public void OnLine_MatchesTheLayout()
        {
            // Wherever a rider is and whichever way they go, "on the line" means an open quad lies
            // on the line within range, as GlacierLayout itself says
            var s = DefaultSettings();
            var scratch = new List<Crevasse>();
            var random = new Random(11);
            int hits = 0;
            foreach (int seed in Seeds)
            {
                for (int k = 0; k < 1500; k++)
                {
                    double x = random.NextDouble() * 600 - 300;
                    double z = GlacierLayout.StartZ + random.NextDouble() * 2600;
                    double heading = (random.NextDouble() * 160 - 80) * Math.PI / 180;
                    double dirX = Math.Sin(heading), dirZ = Math.Cos(heading);

                    bool expected = false;
                    for (int i = 0; i <= 25 && !expected; i++)
                    {
                        for (double o = -CrevasseAhead.LineHalfWidth; o <= CrevasseAhead.LineHalfWidth + 1e-9; o += CrevasseAhead.LineHalfWidth)
                        {
                            if (GlacierLayout.IsCrevasse(seed, s, x + dirX * i + dirZ * o, z + dirZ * i - dirX * o))
                            {
                                expected = true;
                                break;
                            }
                        }
                    }

                    CrevasseWarning w = CrevasseAhead.Scan(seed, s, x, z, dirX, dirZ, scratch);
                    Assert.AreEqual(expected, w.OnLine, $"seed {seed} at ({x},{z}) heading {heading}");
                    if (expected) hits++;
                }
            }
            Assert.Greater(hits, 20, "too few riders met a crevasse to say much");
        }

        [Test]
        public void EveryHoleOfACell_CreaksOnItsOwn()
        {
            var s = new TerrainFeatureSettings();
            foreach (int seed in new[] { 1, 42, 2026 })
            {
                var ids = new Dictionary<long, Crevasse>();
                foreach (Crevasse c in SomeCrevasses(seed, s))
                {
                    long id = new CrevasseWarning { Crevasse = c }.Id;
                    Assert.IsFalse(ids.ContainsKey(id) && !Same(ids[id], c), "two holes with one number");
                    ids[id] = c;
                }
                Assert.Greater(ids.Count, 10);
            }
        }

        [Test]
        public void Fast_ItWarnsFurtherAhead_ByOverASecond()
        {
            Assert.AreEqual(CrevasseAhead.Range, CrevasseAhead.RangeAt(0));
            Assert.AreEqual(CrevasseAhead.Range, CrevasseAhead.RangeAt(15));
            Assert.AreEqual(CrevasseAhead.MostRange, CrevasseAhead.RangeAt(80));
            Assert.GreaterOrEqual(CrevasseAhead.RangeAt(100 / 3.6), 100 / 3.6 * 1.2);
            Assert.GreaterOrEqual(CrevasseAhead.RangeAt(130 / 3.6), 130 / 3.6 * 1.2);

            // At 100 km/h every first hole of a cell is called out a second and more before it, whatever it is
            var s = new TerrainFeatureSettings();
            var scratch = new List<Crevasse>();
            double range = CrevasseAhead.RangeAt(100 / 3.6);
            int kinds = 0;
            foreach (int seed in new[] { 1, 42, 2026 })
            {
                foreach (Crevasse c in SomeCrevasses(seed, s))
                {
                    if (c.Piece > 0 && c.Kind != CrevasseKind.Bowl) continue;     // the ones below may have the last one's rungs above them
                    kinds |= 1 << (int)c.Kind;
                    double x = SpanMiddle(c, c.Top);
                    CrevasseWarning far = CrevasseAhead.Scan(seed, s, x, c.MinZ - range + 1, 0, 1, scratch, range);
                    Assert.IsTrue(far.OnLine, $"{c.Kind} at ({c.MinX}, {c.MinZ})");
                    Assert.IsTrue(Same(far.Crevasse, c));
                    Assert.IsFalse(CrevasseAhead.Scan(seed, s, x, c.MinZ - range + 1, 0, 1, scratch).OnLine, "an easy pace has time yet");
                }
            }
            Assert.AreEqual(31, kinds, "every kind");
        }

        [Test]
        public void WayOut_IsTheNearerSide()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach (Crevasse c in SomeCrevasses(seed, s))
                {
                    int row = (c.Top + c.Bottom) / 2;
                    double middle = SpanMiddle(c, row);
                    double z = row * GlacierLayout.Quad - 12;

                    Assert.IsTrue(CrevasseAhead.WayOutLeft(c, middle - 1.5, z, 0, 1, 12), "left of the middle: go left");
                    Assert.IsFalse(CrevasseAhead.WayOutLeft(c, middle + 1.5, z, 0, 1, 12), "right of the middle: go right");
                }
            }
        }

        [Test]
        public void Ids_AreOnePerCrevasse()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                var ids = new HashSet<long>();
                foreach (Crevasse c in SomeCrevasses(seed, s))
                {
                    var w = new CrevasseWarning { Crevasse = c };
                    Assert.IsTrue(ids.Add(w.Id), "two crevasses share an id");
                    Assert.AreEqual(w.Id, new CrevasseWarning { Crevasse = c, OnLine = true }.Id);
                }
            }
        }

        [Test]
        public void NoGlacier_NoWarnings()
        {
            var scratch = new List<Crevasse>();
            var off = new TerrainFeatureSettings { Glacier = false };
            var on = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach (Crevasse c in SomeCrevasses(seed, on))
                {
                    double x = SpanMiddle(c, (c.Top + c.Bottom) / 2);
                    Assert.IsFalse(CrevasseAhead.Scan(seed, off, x, c.MinZ - 10, 0, 1, scratch).Found);
                }

                // Above the glacier there is nothing to warn about
                for (double z = 0; z < GlacierLayout.StartZ; z += 97)
                {
                    Assert.IsFalse(CrevasseAhead.Scan(seed, on, 13, z, 0, 1, scratch).Found);
                }
            }
        }

        [Test]
        public void NoDirection_LooksDownhill()
        {
            var s = DefaultSettings();
            var scratch = new List<Crevasse>();
            foreach (int seed in Seeds)
            {
                Crevasse c = SomeCrevasses(seed, s)[0];
                double x = SpanMiddle(c, c.Top);
                Assert.IsTrue(CrevasseAhead.Scan(seed, s, x, c.MinZ - 8, 0, 0, scratch).OnLine);
            }
        }
    }
}
