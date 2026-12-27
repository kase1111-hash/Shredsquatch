using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The glacier is pure math over world XZ, like the other terrain features: where the ice is,
    /// where the crevasses open, and the room it always leaves to ride between them.
    /// </summary>
    [TestFixture]
    public class GlacierLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };

        private static TerrainFeatureSettings DefaultSettings() => new TerrainFeatureSettings();

        private static List<Crevasse> CrevassesIn(int seed, TerrainFeatureSettings s, double minX, double maxX, double length)
        {
            var list = new List<Crevasse>();
            GlacierLayout.CrevassesInRect(seed, s, minX, GlacierLayout.FieldStart(0), maxX, GlacierLayout.FieldStart(0) + length, list);
            return list;
        }

        [Test]
        public void NoIce_AboveTheGlacier()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (double z = -500; z < GlacierLayout.StartZ; z += 13)
                {
                    Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, s, 0, z), $"seed {seed} z {z}");
                    Assert.IsFalse(GlacierLayout.IceAt(seed, s, 0, z));
                    Assert.IsFalse(GlacierLayout.IsCrevasse(seed, s, 100, z));
                }
            }
        }

        [Test]
        public void EveryBand_IsAnIceFieldThenSnow()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int band = 0; band < 8; band++)
                {
                    double start = GlacierLayout.FieldStart(band);
                    double end = GlacierLayout.FieldEnd(seed, band);
                    Assert.GreaterOrEqual(end - start, GlacierLayout.MinIce);
                    Assert.LessOrEqual(end - start, GlacierLayout.MaxIce);

                    Assert.AreEqual(1.0, GlacierLayout.IceAmount(seed, s, 0, start + GlacierLayout.Edge + 1), 1e-9);
                    Assert.AreEqual(1.0, GlacierLayout.IceAmount(seed, s, 0, (start + end) * 0.5), 1e-9);
                    Assert.AreEqual(1.0, GlacierLayout.IceAmount(seed, s, 0, end - GlacierLayout.Edge - 1), 1e-9);
                    Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, s, 0, end + 1));
                    Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, s, 0, GlacierLayout.FieldStart(band + 1) - 1));

                    Assert.IsTrue(GlacierLayout.TryGetField(seed, s, start + 10, out double fs, out double fe));
                    Assert.AreEqual(start, fs);
                    Assert.AreEqual(end, fe);

                    // Between fields, the field asked about is the next one down
                    Assert.IsTrue(GlacierLayout.TryGetField(seed, s, end + 1, out fs, out _));
                    Assert.AreEqual(GlacierLayout.FieldStart(band + 1), fs);
                }
            }
        }

        [Test]
        public void IceAmount_ChangesSmoothly()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (double z = GlacierLayout.StartZ - 100; z < GlacierLayout.StartZ + CourseMap.CycleLength + 3000; z += 1)
                {
                    // A creek's ice begins at its bank, cell by cell
                    if (GlacierLayout.IceVariesAcross(s, z + 0.5) || GlacierLayout.IceVariesAcross(s, z - 0.5)) continue;
                    double step = Math.Abs(GlacierLayout.IceAmount(seed, s, 0, z + 0.5) - GlacierLayout.IceAmount(seed, s, 0, z - 0.5));
                    Assert.Less(step, 0.05, $"seed {seed} z {z}");
                }
            }
        }

        [Test]
        public void Crevasses_AreLongAndWide_OnFullIce()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                List<Crevasse> list = CrevassesIn(seed, s, -1500, 1500, CourseMap.CycleLength + 3000);
                Assert.Greater(list.Count, 130, $"seed {seed}: the glacier needs crevasses to dodge");

                foreach (Crevasse c in list)
                {
                    // The other kinds' own measures are GlacierKindsTests'
                    double length = c.MaxZ - c.MinZ;
                    Assert.LessOrEqual(length, 208.0);
                    if (c.Kind == CrevasseKind.Slot)
                    {
                        Assert.GreaterOrEqual(c.Width, GlacierLayout.MinWidth - 1, "at least 8 m at its widest: an edge may be pinched all the way");
                        Assert.LessOrEqual(c.Width, GlacierLayout.MaxWidth);
                        Assert.GreaterOrEqual(length, 152.0);
                    }

                    int band = GlacierLayout.BandOf(c.MinZ);
                    Assert.AreEqual(band, GlacierLayout.BandOf(c.MaxZ - 0.01), "one crevasse, one field");
                    Assert.GreaterOrEqual(c.MinZ, GlacierLayout.FieldStart(band) + (c.Kind == CrevasseKind.Schrund ? GlacierLayout.SchrundInset : GlacierLayout.CrevasseInset), "above the crack at its head a field is whole");
                    Assert.LessOrEqual(c.MaxZ, GlacierLayout.FieldEnd(seed, band) - GlacierLayout.FootInset);

                    for (double z = c.MinZ; z <= c.MaxZ; z += 4)
                    {
                        Assert.AreEqual(1.0, GlacierLayout.IceAmount(seed, s, 0, z), 1e-9, $"ice at z {z}");
                    }
                }
            }
        }

        [Test]
        public void BetweenCrevasses_ThereIsAlwaysRoomToRide()
        {
            // 24 m of ice between neighbours across the slope, and 32 m down it; the holes of one
            // cell are GlacierKindsTests' business
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                List<Crevasse> list = CrevassesIn(seed, s, -800, 800, 6000);
                for (int i = 0; i < list.Count; i++)
                {
                    for (int j = i + 1; j < list.Count; j++)
                    {
                        Crevasse a = list[i];
                        Crevasse b = list[j];
                        if (a.Column == b.Column && a.Row == b.Row) continue;
                        // The outermost quads of the whole length: between two rows there is only ever more
                        double gapX = Math.Max(b.MinX - a.MaxX, a.MinX - b.MaxX);
                        double gapZ = Math.Max(b.MinZ - a.MaxZ, a.MinZ - b.MaxZ);
                        Assert.IsTrue(gapX >= 24 - 1e-9 || gapZ >= 32 - 1e-9,
                            $"seed {seed}: crevasses at ({a.MinX}, {a.MinZ}) and ({b.MinX}, {b.MinZ}) leave {gapX} m across, {gapZ} m down");
                    }
                }
            }
        }

        [Test]
        public void IsCrevasse_MatchesTheCrevasseShapes()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                foreach (Crevasse c in CrevassesIn(seed, s, -600, 600, 3000))
                {
                    Crevasse[] cell = GlacierLayout.PiecesOf(seed, s, c.Column, c.Row);
                    Assert.LessOrEqual(cell.Length, GlacierLayout.MostPieces);
                    for (int k = 0; k < cell.Length; k++)
                    {
                        Assert.AreEqual(k, cell[k].Piece);
                        Assert.AreEqual(c.Kind, cell[k].Kind);
                    }
                    bool cracks = c.Kind == CrevasseKind.Slot || c.Kind == CrevasseKind.Snake;
                    int before = 0, after = 0;
                    for (int qb = c.Top - 1; qb <= c.Bottom; qb++)
                    {
                        int open = 0;
                        for (int qa = c.Left - 1; qa <= c.Right; qa++)
                        {
                            bool inside = c.ContainsQuad(qa, qb);
                            if (inside) open++;
                            inside = Array.Exists(cell, h => h.ContainsQuad(qa, qb));     // its or another hole's of the cell
                            Assert.AreEqual(inside, GlacierLayout.IsCrevasseQuad(seed, s, qa, qb), $"quad ({qa}, {qb})");
                            Assert.AreEqual(inside, GlacierLayout.IsCrevasse(seed, s, qa * 4 + 2, qb * 4 + 2), $"point in quad ({qa}, {qb})");
                        }

                        // Closed above and below, a crack at the tips, never wider than it says
                        bool any = c.TryGetSpan(qb, out int first, out int end);
                        Assert.AreEqual(qb >= c.Top && qb < c.Bottom, any);
                        Assert.AreEqual(any ? end - first : 0, open);
                        if (cracks && (qb == c.Top || qb == c.Bottom - 1)) Assert.LessOrEqual(open, 2, "it closes like a crack");
                        Assert.LessOrEqual(open, c.Width);
                        if (!any) continue;

                        // Each row shares a quad with the last, so no two only meet at a corner
                        if (qb > c.Top) Assert.Greater(Math.Min(end, after) - Math.Max(first, before), 0, $"row {qb}");
                        before = first;
                        after = end;
                    }
                }
            }
        }

        [Test]
        public void Crevasses_FillEveryField_AndNoTwoAreAlike()
        {
            // Critique 17: at least 24 to every 1024 m of slope in a field, the crack at its head, four rows 240 m apart, and
            // the short holes at its foot
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (int band = 0; band < 4; band++)
                {
                    var list = new List<Crevasse>();
                    double start = GlacierLayout.FieldStart(band);
                    GlacierLayout.CrevassesInRect(seed, s, -4096, start, 4096, start + GlacierLayout.BandLength, list);
                    Assert.GreaterOrEqual(list.Count, 24 * 8, $"seed {seed} band {band}");

                    int wide = 0, raised = 0, wandering = 0, left = 0, slots = 0;
                    var rows = new HashSet<int>();
                    foreach (Crevasse c in list)
                    {
                        rows.Add(c.Row);
                        Assert.AreEqual(band, GlacierLayout.BandOfRow(c.Row));
                        Assert.GreaterOrEqual(c.MinZ, GlacierLayout.RowTop(c.Row) + (c.Kind == CrevasseKind.Schrund ? 0 : 16));
                        Assert.LessOrEqual(c.MaxZ, GlacierLayout.RowTop(c.Row) + 240 - 16);
                        if (c.Kind != CrevasseKind.Slot)
                        {
                            Assert.AreEqual(0, c.LipRise, "only a slot has a raised lip");
                            continue;
                        }
                        slots++;
                        if (c.Width >= 4) wide++;
                        if (c.Right - c.Left >= c.Width + 2) wandering++;
                        if (c.LipRise <= 0)
                        {
                            Assert.AreEqual(0, c.HighSide);
                            continue;
                        }
                        raised++;
                        if (c.HighSide < 0) left++;
                        Assert.That(c.LipRise, Is.InRange(1.5, 4.0));
                        Assert.AreEqual(1, Math.Abs(c.HighSide));
                    }
                    Assert.AreEqual(GlacierLayout.RowsPerField + 2, rows.Count, $"seed {seed} band {band}: rows used");
                    Assert.Greater(wide, slots * 0.45, "many are 16 m across or more");
                    Assert.Greater(wandering, slots * 0.5, "most bend by two quads or more");
                    Assert.That(raised / (double)slots, Is.InRange(0.25, 0.55), "four in ten have a raised lip");
                    Assert.That(left / (double)raised, Is.InRange(0.25, 0.75), "on either side");
                }
            }
        }

        [Test]
        public void ARaisedLip_StandsAllAlongOneSide_AndEasesBackIntoTheIce()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                int checkedRaised = 0;
                foreach (Crevasse c in CrevassesIn(seed, s, -900, 900, 1440))
                {
                    int middle = (c.Top + c.Bottom) / 2;
                    if (c.LipRise <= 0)
                    {
                        for (double x = c.MinX - 40; x <= c.MaxX + 40; x += 3.7) Assert.AreEqual(0, c.LipRiseAt(x, middle * 4 + 1));
                        continue;
                    }
                    checkedRaised++;
                    for (int qb = c.Top; qb <= c.Bottom; qb++)
                    {
                        // Corners of the rim, as the ground's grid has them: the whole rise on one side, none on the other
                        double z = qb * 4.0;
                        bool above = c.TryGetSpan(qb - 1, out int f0, out int e0), below = c.TryGetSpan(qb, out int f1, out int e1);
                        if (!above) { f0 = f1; e0 = e1; }
                        if (!below) { f1 = f0; e1 = e0; }
                        foreach (int f in new[] { f0, f1 })
                        {
                            double low = c.LipRiseAt((c.HighSide > 0 ? f : (f == f0 ? e0 : e1)) * 4.0, z);
                            Assert.AreEqual(0, low, 1e-12, "the low lip stays level with the ice");
                        }
                        if (z < c.MinZ + 60 || z > c.MaxZ - 60) continue;
                        foreach (int rim in c.HighSide > 0 ? new[] { e0, e1 } : new[] { f0, f1 })
                        {
                            Assert.That(c.LipRiseAt(rim * 4.0, z), Is.InRange(0.85 * c.LipRise, c.LipRise + 1e-9), $"seed {seed} row {qb}: the high lip");
                        }
                    }

                    // Nothing left of it 32 m past the shelf, nor beyond either end
                    double far = c.HighSide > 0 ? c.MaxX + 36.01 : c.MinX - 36.01;
                    double edge = c.HighSide > 0 ? c.MaxX : c.MinX;
                    for (double z = c.MinZ; z <= c.MaxZ; z += 5) Assert.AreEqual(0, c.LipRiseAt(far, z));
                    Assert.AreEqual(0, c.LipRiseAt(edge, c.MinZ));
                    Assert.AreEqual(0, c.LipRiseAt(edge, c.MaxZ));

                    // The terrain has it: the feature height with the glacier less the one without
                    double hx = edge + c.HighSide * 1.0, hz = (c.MinZ + c.MaxZ) * 0.5;
                    Assert.GreaterOrEqual(GlacierLayout.LipRise(seed, s, hx, hz), c.LipRiseAt(hx, hz) - 1e-12);
                }
                Assert.Greater(checkedRaised, 3, $"seed {seed}");
            }
        }

        [Test]
        public void TheIceRoundACrevasse_NeverSteps_AndAlwaysRunsDownhill()
        {
            // Metre by metre over the snow (never over a hole): no step where a lip's rise, a column or a
            // row ends, and with the mountain's own fall it always goes down the slope by 0.04 or more
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                for (double x = -300; x < 300; x += 3)
                {
                    for (double z = GlacierLayout.FieldStart(0); z < GlacierLayout.FieldStart(0) + 1150; z += 3)
                    {
                        double h = GlacierLayout.LipRise(seed, s, x, z);
                        Assert.GreaterOrEqual(h, 0);
                        bool open = GlacierLayout.NearCrevasse(seed, s, x, z, 1.1);
                        double down = GlacierLayout.LipRise(seed, s, x, z + 1) - h;
                        double across = GlacierLayout.LipRise(seed, s, x + 1, z) - h;
                        if (open) continue;
                        if (Math.Abs(across) > 0.21) Assert.Fail($"seed {seed}: {across} across at ({x}, {z})");
                        if (down - CourseMap.Grade(z) > -0.04) Assert.Fail($"seed {seed}: a rise of {down} a metre at ({x}, {z})");
                    }
                }
            }
        }

        [Test]
        public void NearCrevasse_KeepsAMarginRoundEachOne()
        {
            var s = DefaultSettings();
            double margin = GlacierLayout.KeepOut;
            foreach (Crevasse c in CrevassesIn(42, s, -600, 600, 3000))
            {
                bool alone = c.Kind != CrevasseKind.Fork && c.Kind != CrevasseKind.Bowl;     // no other hole of its cell beside it

                // The hole wanders, so the margin is kept from the edge beside the point, row by row
                for (int qb = c.Top; qb < c.Bottom; qb += 5)
                {
                    double z = qb * 4 + 2;
                    Assert.IsTrue(c.TryGetSpan(qb, out int first, out int end));
                    double left = first * 4, right = end * 4;
                    Assert.IsTrue(GlacierLayout.NearCrevasse(42, s, left + 1, z, margin));
                    Assert.IsTrue(GlacierLayout.NearCrevasse(42, s, left - margin + 0.5, z, margin));
                    Assert.IsTrue(GlacierLayout.NearCrevasse(42, s, right + margin - 0.5, z, margin));

                    // Nothing is scattered at a crevasse's edge
                    Assert.IsTrue(TerrainFeatures.IsReserved(42, s, left - 2, z));
                    if (!alone) continue;

                    // Clear of every row within the margin's reach
                    double outLeft = c.EdgeX(-1, z, margin) - margin, outRight = c.EdgeX(1, z, margin) + margin;
                    Assert.IsFalse(GlacierLayout.NearCrevasse(42, s, outLeft - 0.5, z, margin));
                    Assert.IsFalse(GlacierLayout.NearCrevasse(42, s, outRight + 0.5, z, margin));
                }

                // The distance is the one to its nearest open quad
                for (double x = c.MinX - 12; x < c.MaxX + 12; x += 3.1)
                {
                    for (double z = c.MinZ - 12; z < c.MaxZ + 12; z += 9.3)
                    {
                        double best = double.MaxValue;
                        for (int qb = c.Top; qb < c.Bottom; qb++)
                        {
                            c.TryGetSpan(qb, out int first, out int end);
                            double dx = Math.Max(0, Math.Max(first * 4 - x, x - end * 4)), dz = Math.Max(0, Math.Max(qb * 4 - z, z - (qb + 1) * 4));
                            best = Math.Min(best, Math.Sqrt(dx * dx + dz * dz));
                        }
                        Assert.AreEqual(best, c.Distance(x, z), 1e-9);
                        Assert.LessOrEqual(c.BoxDistance(x, z), best + 1e-9);
                    }
                }
            }
        }

        [Test]
        public void AboveTheGlacier_NoDropsParkLinesOrRuns_AndTheChutesFillIn()
        {
            var s = DefaultSettings();
            double margin = GlacierLayout.StartZ - GlacierLayout.FeatureMargin;
            foreach (int seed in Seeds)
            {
                for (int j = 0; j < 45; j++)
                {
                    for (int i = -12; i <= 12; i++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d)) continue;
                        Assert.Less(d.LipZ + d.Landing + TerrainFeatures.DropRunout, margin, $"drop in cell ({i}, {j})");
                    }
                }

                for (double z = margin + 1; z < GlacierLayout.StartZ + 3000; z += 23)
                {
                    for (double x = -900; x < 900; x += 37)
                    {
                        Assert.IsTrue(TerrainFeatures.BlocksPark(seed, s, x, z), $"park allowed at ({x}, {z})");
                    }
                }

                for (int lane = -6; lane <= 6; lane++)
                {
                    for (double z = GlacierLayout.StartZ - 100; z < GlacierLayout.StartZ + 3000; z += 11)
                    {
                        Assert.AreEqual(0.0, TerrainFeatures.ChutePresence(seed, s, lane, z), $"chute in lane {lane} at z {z}");
                    }
                }

                for (int track = -6; track <= 6; track++)
                {
                    for (int segment = 0; segment < 40; segment++)
                    {
                        if ((segment + 1) * RunLayout.SegmentLength <= margin) continue;
                        Assert.AreEqual(RunKind.None, RunLayout.KindOf(seed, s, track, segment), $"run on track {track} segment {segment}");
                    }
                }
            }
        }

        [Test]
        public void TheGlacier_SwitchesOff()
        {
            var off = DefaultSettings();
            off.Glacier = false;
            var none = DefaultSettings();
            none.Enabled = false;

            foreach (TerrainFeatureSettings s in new[] { off, none, null })
            {
                for (double z = GlacierLayout.StartZ - 500; z < GlacierLayout.StartZ + 5000; z += 7)
                {
                    Assert.AreEqual(0.0, GlacierLayout.IceAmount(42, s, 0, z));
                    Assert.AreEqual(1.0, GlacierLayout.ChuteFade(s, z));
                    Assert.IsFalse(GlacierLayout.BlocksFeatures(s, z));
                    Assert.IsFalse(GlacierLayout.IsCrevasse(42, s, 50, z));
                    Assert.IsFalse(GlacierLayout.NearCrevasse(42, s, 50, z, 10));
                }

                Assert.AreEqual(0, CrevassesIn(42, s, -1000, 1000, 5000).Count);
                Assert.IsFalse(GlacierLayout.TryGetField(42, s, GlacierLayout.StartZ + 10, out _, out _));
            }
        }

        [Test]
        public void Bands_FollowTheCourseCycle()
        {
            // One ice field at the head of every course cycle (its glacier section), and none in the
            // couloir, the tree line or the moguls
            var s = DefaultSettings();
            for (double z = 8000; z <= 40000; z += 10)
            {
                if (GlacierLayout.BandOf(z) != CourseMap.CycleOf(z)) Assert.Fail($"the band at z {z}");
            }
            Assert.AreEqual(CourseMap.GlacierLength, GlacierLayout.BandLength);
            for (int band = 0; band <= 6; band++)
            {
                Assert.AreEqual(CourseMap.CycleStart(band) + CourseMap.GlacierOffset, GlacierLayout.FieldStart(band), $"band {band}");
                Assert.AreEqual(CourseMap.SectionStart(CourseSection.Glacier, band), GlacierLayout.FieldStart(band), $"band {band}");
            }

            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle <= 3; cycle++)
                {
                    Assert.LessOrEqual(GlacierLayout.FieldEnd(seed, cycle), CourseMap.SectionStart(CourseSection.Boulders, cycle) - 100,
                        $"seed {seed}: cycle {cycle}'s ice ends well before its boulder field");

                    foreach (CourseSection section in new[]
                    {
                        CourseSection.Town, CourseSection.Couloir, CourseSection.TreeLine, CourseSection.Cliffs, CourseSection.TrickPark,
                        CourseSection.Lodge, CourseSection.Moguls
                    })
                    {
                        for (double z = CourseMap.SectionStart(section, cycle); z < CourseMap.SectionEnd(section, cycle); z += 7)
                        {
                            if (GlacierLayout.IceAmount(seed, s, 0, z) != 0) Assert.Fail($"seed {seed}: ice in the {section} at z {z}");
                        }
                    }
                }
            }
        }

        [Test]
        public void CrevasseRows_OnlyNearTheFields()
        {
            // CrevassesNear (CrevasseWatcher's every-frame check) says yes wherever a crevasse lies
            // within reach down or up the slope, and no in the sections past the glacier
            const double reach = 35;
            var s = DefaultSettings();
            var found = new List<Crevasse>();
            int near = 0;
            foreach (int seed in Seeds)
            {
                found.Clear();
                GlacierLayout.CrevassesInRect(seed, s, -600, GlacierLayout.StartZ - 100, 600, 30000 + reach, found);
                Assert.Greater(found.Count, 50, $"seed {seed}: the strip has crevasses");

                for (double z = 0; z <= 30000; z += 5)
                {
                    bool said = GlacierLayout.CrevassesNear(seed, s, z, reach);
                    if (said) near++;

                    double from = z - reach, to = z + reach;
                    if (!said && found.Exists(c => c.MaxZ >= from && c.MinZ <= to))
                    {
                        Assert.Fail($"seed {seed}: a crevasse within {reach} m of z {z} went unseen");
                    }

                    CourseSection section = CourseMap.SectionAt(z);
                    bool between = section != CourseSection.Mountain && section != CourseSection.Town && section != CourseSection.Glacier;
                    if (between && z < CourseMap.SectionEnd(section, CourseMap.CycleOf(z)) - reach && said)
                    {
                        Assert.Fail($"seed {seed}: crevasses near z {z}, in the {section}");
                    }
                }
            }
            Assert.Greater(near, 300, "the ice fields are watched");

            // Nothing to watch for with the glacier off
            var off = DefaultSettings();
            off.Glacier = false;
            foreach (TerrainFeatureSettings none in new[] { off, null })
            {
                for (double z = GlacierLayout.StartZ; z < GlacierLayout.StartZ + 2000; z += 50)
                {
                    Assert.IsFalse(GlacierLayout.CrevassesNear(42, none, z, reach));
                }
            }
        }
    }
}
