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
        public void Crevasses_AreLongNarrowCracks_OnFullIce()
        {
            var s = DefaultSettings();
            foreach (int seed in Seeds)
            {
                List<Crevasse> list = CrevassesIn(seed, s, -1500, 1500, CourseMap.CycleLength + 3000);
                Assert.Greater(list.Count, 150, $"seed {seed}: the glacier needs crevasses to dodge");

                foreach (Crevasse c in list)
                {
                    Assert.IsTrue(c.Width == 2 || c.Width == 3, "width " + c.Width);
                    double length = c.MaxZ - c.MinZ;
                    Assert.GreaterOrEqual(length, 104.0);
                    Assert.LessOrEqual(length, 128.0);

                    int band = GlacierLayout.BandOf(c.MinZ);
                    Assert.AreEqual(band, GlacierLayout.BandOf(c.MaxZ - 0.01), "one crevasse, one field");
                    Assert.GreaterOrEqual(c.MinZ, GlacierLayout.FieldStart(band) + GlacierLayout.CrevasseInset);
                    Assert.LessOrEqual(c.MaxZ, GlacierLayout.FieldEnd(seed, band) - GlacierLayout.CrevasseInset);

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
            // 24 m of ice between neighbours across the slope, and 32 m bridges down it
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
                    for (int qb = c.Top - 1; qb <= c.Bottom; qb++)
                    {
                        int open = 0;
                        for (int qa = c.Left - 1; qa <= c.Left + c.Width; qa++)
                        {
                            bool inside = c.ContainsQuad(qa, qb);
                            if (inside) open++;
                            Assert.AreEqual(inside, GlacierLayout.IsCrevasseQuad(seed, s, qa, qb), $"quad ({qa}, {qb})");
                            Assert.AreEqual(inside, GlacierLayout.IsCrevasse(seed, s, qa * 4 + 2, qb * 4 + 2), $"point in quad ({qa}, {qb})");
                        }

                        // Closed above and below, narrower at the tips, full width in between
                        if (qb < c.Top || qb >= c.Bottom) Assert.AreEqual(0, open);
                        else if (qb < c.Top + 2 || qb >= c.Bottom - 2) Assert.AreEqual(Math.Max(1, c.Width - 1), open);
                        else Assert.AreEqual(c.Width, open);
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
                double midZ = (c.MinZ + c.MaxZ) * 0.5;
                Assert.IsTrue(GlacierLayout.NearCrevasse(42, s, c.MinX + 1, midZ, margin));
                Assert.IsTrue(GlacierLayout.NearCrevasse(42, s, c.MinX - margin + 0.5, midZ, margin));
                Assert.IsTrue(GlacierLayout.NearCrevasse(42, s, c.MaxX + margin - 0.5, midZ, margin));
                Assert.IsFalse(GlacierLayout.NearCrevasse(42, s, c.MinX - margin - 0.5, midZ, margin));
                Assert.IsFalse(GlacierLayout.NearCrevasse(42, s, c.MaxX + margin + 0.5, midZ, margin));

                // Nothing is scattered at a crevasse's edge
                Assert.IsTrue(TerrainFeatures.IsReserved(42, s, c.MinX - 2, midZ));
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
