using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What hangs and stands in the ice river's tunnel: rows of falling icicles that keep off holes, landings and logs, icicles out of
    /// reach overhead, and clear ice that always leaves a way past.
    /// </summary>
    [TestFixture]
    public class IcicleLayoutTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 777, 2026 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        private static IEnumerable<(int seed, int cycle, int lane)> Rivers()
        {
            foreach (int seed in Seeds)
                for (int cycle = 0; cycle < 2; cycle++)
                    for (int lane = -1; lane <= 1; lane++) yield return (seed, cycle, lane);
        }

        [Test]
        public void EveryTunnel_HasItsShowers_AndRowsBetweenThem()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                IcicleRow[] rows = IcicleLayout.Rows(seed, cycle, lane);
                Assert.That(rows.Length, Is.InRange(16, 40));
                Assert.AreSame(rows, IcicleLayout.Rows(seed, cycle, lane), "worked out once");
                var count = new int[IcicleLayout.Showers + 1];
                for (int i = 0; i < rows.Length; i++)
                {
                    count[rows[i].Shower]++;
                    Assert.That(rows[i].V, Is.InRange(IcicleLayout.RowsFrom, IcicleLayout.RowsTo));
                    if (i == 0) continue;
                    float apart = rows[i].V - rows[i - 1].V;
                    if (rows[i].Step > 0) Assert.AreEqual(IcicleLayout.ShowerStep, apart, 0.01f);
                    else Assert.GreaterOrEqual(apart, IcicleLayout.RowsApart - 0.01f, $"{seed}/{lane} at {rows[i].V:F0}");
                }
                int showers = 0;
                for (int k = 1; k <= IcicleLayout.Showers; k++) if (count[k] >= 3) showers++;
                Assert.GreaterOrEqual(showers, 2, "two or three showers");
                Assert.GreaterOrEqual(count[0], 6);
            }
        }

        [Test]
        public void NoRow_IsUnderAHole_WhereARiderLands_OrAlongALog()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                foreach (IcicleRow row in IcicleLayout.Rows(seed, cycle, lane))
                {
                    for (int i = 0; i < IceRiverLayout.Holes(seed, cycle, lane); i++)
                    {
                        RiverHole h = IceRiverLayout.Hole(seed, cycle, lane, i);
                        Assert.IsFalse(row.V > h.V - h.HalfLong && row.V < h.V + h.HalfLong + 40f - 0.01f, "under a hole or on its landing");
                    }
                    for (int i = 0; i < IceRiverLayout.Logs(seed, cycle, lane); i++)
                    {
                        RiverLog log = IceRiverLayout.Log(seed, cycle, lane, i);
                        Assert.IsFalse(row.V > log.FootV && row.V < log.TipV, "along a log");
                    }
                }
            }
        }

        [Test]
        public void WhatHangs_HangsFromTheIce_AndOutOfReach()
        {
            var all = new List<IcicleHang>();
            var few = new List<IcicleHang>();
            var pieces = new List<IcicleHang>();
            foreach (var (seed, cycle, lane) in Rivers())
            {
                all.Clear();
                few.Clear();
                pieces.Clear();
                IcicleLayout.Hanging(seed, cycle, lane, 0f, 2304f, false, all);
                IcicleLayout.Hanging(seed, cycle, lane, 0f, 2304f, true, few);
                for (float v = 0f; v < 2304f; v += 64f) IcicleLayout.Hanging(seed, cycle, lane, v, v + 64f, false, pieces);
                Assert.Greater(all.Count, 5000, "lots of them");
                Assert.Less(all.Count, 9500);
                Assert.Less(few.Count, all.Count / 2);
                Assert.AreEqual(all.Count, pieces.Count, "the same, piece by piece");
                foreach (IcicleHang h in all)
                {
                    Assert.IsTrue(IceRiverLayout.OnSheet(seed, cycle, lane, h.U, h.V), $"off the ice at {h.U:F1}, {h.V:F1}");
                    float tip = IcicleLayout.RoomAt(h.V) - h.Length;
                    Assert.Greater(tip, Math.Abs(h.U) < 14f ? 5.9f : 3.4f, $"low over the bed at {h.U:F1}, {h.V:F1}");

                    // Nor in the face of anybody on a log, up or down
                    double x = IceRiverLayout.CentreX(seed, cycle, lane, h.V) + h.U;
                    for (int i = 0; i < IceRiverLayout.Logs(seed, cycle, lane); i++)
                    {
                        RiverLog log = IceRiverLayout.Log(seed, cycle, lane, i);
                        if (h.V >= log.FootV && h.V <= log.TipV) Assert.Greater(Math.Abs(x - log.X), 2.3, $"over a log up at {h.V:F1}");
                    }
                    for (int i = 0; i < IceRiverLayout.Slides(seed, cycle, lane); i++)
                    {
                        RiverSlide slide = IceRiverLayout.Slide(seed, cycle, lane, i);
                        if (h.V >= slide.TopV && h.V <= slide.FootV) Assert.Greater(Math.Abs(x - slide.X), 2.3, $"over a log down at {h.V:F1}");
                    }
                }
            }
        }

        [Test]
        public void TheClearIce_LeavesAWay_AndIsScatteredAllOverTheBed()
        {
            foreach (var (seed, cycle, lane) in Rivers())
            {
                ClearIce[] all = ClearIceLayout.All(seed, cycle, lane);
                Assert.That(all.Length, Is.InRange(90, 210));
                var kinds = new HashSet<ClearIceKind>();
                foreach (ClearIce c in all) kinds.Add(c.Kind);
                Assert.GreaterOrEqual(kinds.Count, 5);

                float last = float.NaN;
                for (float v = IceRiverLayout.SheetFrom; v < IceRiverLayout.SheetTo; v += 0.5f)
                {
                    // Six metres and more, straight on, at every place of the tunnel
                    float way = ClearIceLayout.Way(seed, cycle, lane, v);
                    double x = IceRiverLayout.CentreX(seed, cycle, lane, v) + way, z = IceRiverLayout.Start(cycle) + v;
                    for (float off = -3f; off <= 3f; off += 1.5f)
                    {
                        Assert.IsFalse(ClearIceLayout.Blocks(seed, On, x + off, z, 0f), $"{seed}/{cycle}/{lane}: the way is blocked at {v:F0}");
                    }
                    if (!float.IsNaN(last)) Assert.Less(Math.Abs(way - last), 0.5f * 0.25f, "no sharper than a carve");
                    last = way;
                }

                // And whoever only rides straight on has something to dodge
                int met = 0;
                for (float u = -18f; u <= 18f; u += 6f)
                {
                    foreach (ClearIce c in all) if (c.Covers(u, c.V, 0.4f)) met++;
                }
                Assert.Greater(met / 7f, 5f, "in the way of a straight line");
            }
        }

        [Test]
        public void TheClearIce_KeepsOffLandings_Logs_Coins_AndFallingIcicles()
        {
            var coins = new List<TerrainFeatures.TrailCoin>();
            foreach (var (seed, cycle, lane) in Rivers())
            {
                double start = IceRiverLayout.Start(cycle), middle = lane * IceRiverLayout.LanePitch;
                coins.Clear();
                IceRiverLayout.CoinsInRect(seed, middle - 100, start, middle + 100, start + 2304, coins);
                foreach (TerrainFeatures.TrailCoin coin in coins) Assert.IsFalse(ClearIceLayout.Blocks(seed, On, coin.X, coin.Z, 1f), "a coin in the ice");

                foreach (ClearIce c in ClearIceLayout.All(seed, cycle, lane))
                {
                    Assert.LessOrEqual(Math.Abs(c.U) + c.HalfWide, IceRiverLayout.BedHalf, "in the wall");
                    for (int i = 0; i < IceRiverLayout.Holes(seed, cycle, lane); i++)
                    {
                        RiverHole h = IceRiverLayout.Hole(seed, cycle, lane, i);
                        if (c.V + c.HalfLong < h.V - h.HalfLong || c.V - c.HalfLong > h.V + h.HalfLong + 40f) continue;
                        double hole = IceRiverLayout.CentreX(seed, cycle, lane, h.V) + h.U;
                        Assert.Greater(Math.Abs(c.X - hole) - c.HalfWide, h.HalfWide + 3, "where a rider comes down");
                    }
                    for (int i = 0; i < IceRiverLayout.Logs(seed, cycle, lane); i++)
                    {
                        RiverLog log = IceRiverLayout.Log(seed, cycle, lane, i);
                        if (c.V + c.HalfLong < log.FootV - 20f || c.V - c.HalfLong > log.TipV) continue;
                        Assert.Greater(Math.Abs(c.X - log.X) - c.HalfWide, 3, "in the way on to a log");
                    }
                    for (int i = 0; i < IceRiverLayout.Slides(seed, cycle, lane); i++)
                    {
                        RiverSlide slide = IceRiverLayout.Slide(seed, cycle, lane, i);
                        if (c.V + c.HalfLong < slide.TopV || c.V - c.HalfLong > slide.FootV + 30f) continue;
                        Assert.Greater(Math.Abs(c.X - slide.X) - c.HalfWide, 3, "in the way off a log down");
                    }
                    foreach (IcicleRow row in IcicleLayout.Rows(seed, cycle, lane))
                    {
                        if (Math.Abs(row.V - c.V) < 8f) Assert.Greater(Math.Abs(c.U) - c.HalfWide, 14f, "where icicles come down");
                    }
                }
            }
        }

        [Test]
        public void NobodyIsStoodUp_InTheClearIce()
        {
            double start = IceRiverLayout.Start(0);
            foreach (ClearIce c in ClearIceLayout.All(42, 0, 0))
            {
                double z = c.Z, x = c.Kind == ClearIceKind.Arch ? c.X + ClearIceLayout.ArchOpen + 1 : c.X;
                Assert.IsTrue(IceRiverLayout.BlocksRider(42, On, x, z), c.Kind + " at " + c.V);
                double open = IceRiverLayout.NearestOpenX(42, x, z);
                Assert.IsFalse(IceRiverLayout.BlocksRider(42, On, open, z), c.Kind + " at " + c.V + ": still in it");
                Assert.Less(Math.Abs(open - x), 16);
                if (c.Kind == ClearIceKind.Arch) Assert.IsFalse(IceRiverLayout.BlocksRider(42, On, c.X, z), "through an arch");
            }
            Assert.IsFalse(ClearIceLayout.Blocks(42, On, 0, start - 100, 1f));
            Assert.IsFalse(ClearIceLayout.Blocks(42, null, 0, start + 800, 1f));
        }

        [Test]
        public void TheRectangles_ShareOutEveryFormation_Once()
        {
            var some = new List<ClearIce>();
            double start = IceRiverLayout.Start(0);
            for (int k = 0; k < 10; k++) ClearIceLayout.InRect(42, On, -128, start + k * 256, 128, start + (k + 1) * 256, some);
            Assert.AreEqual(ClearIceLayout.All(42, 0, 0).Length, some.Count);
        }

        // ---- Art ----

        private static double Bed(double x, double z) => -CourseMap.Drop(z) + IceRiverLayout.BedOffset(42, 0, x, z - IceRiverLayout.Start(0));

        [Test]
        public void EveryFormation_StaysInItsRoom_FitsItsBudget_AndHasASolid()
        {
            foreach (ClearIce c in ClearIceLayout.All(42, 0, 0))
            {
                ClearIce ice = c;
                double y = Bed(c.X, c.Z);
                ArtPart glass = ClearIceArt.NewGlass(), pale = IcicleArt.NewPale(), deep = IcicleArt.NewDeep();
                var solid = new List<Vec3>();
                ClearIceArt.Add(in ice, c.X, c.Z, (a, b) => Bed(a, b) - y, glass, pale, deep, solid, false);
                Assert.LessOrEqual(glass.TriangleCount + pale.TriangleCount + deep.TriangleCount, ClearIceArt.MaxTriangles, c.Kind.ToString());
                Assert.That(solid.Count / 3, Is.InRange(10, ClearIceArt.MaxSolid), c.Kind.ToString());
                Assert.Greater(pale.TriangleCount, 10, c.Kind + ": edges and frost to see it by");
                Assert.Greater(deep.TriangleCount, 3, c.Kind + ": a heart");

                float top = 0f;
                foreach (Vec3 p in glass.Vertices)
                {
                    Assert.LessOrEqual(Math.Abs(p.X), c.HalfWide + 0.001f, c.Kind + " wide");
                    Assert.LessOrEqual(Math.Abs(p.Z), c.HalfLong + 0.001f, c.Kind + " long");
                    if (c.Kind == ClearIceKind.Arch && p.Y < 3f) Assert.Greater(Math.Abs(p.X), ClearIceLayout.ArchOpen - 0.3f, "into the gate");
                    Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z));
                    top = Math.Max(top, p.Y);
                }
                Assert.That(top, Is.InRange(0.6f * c.Height, c.Height + 0.6f), c.Kind + " high");
                if (c.Kind == ClearIceKind.Column) Assert.Less(top, IcicleLayout.RoomAt(c.V) + 0.9f, "through the ice");

                ArtPart plain = ClearIceArt.NewGlass(), rim = IcicleArt.NewPale(), none = IcicleArt.NewDeep();
                ClearIceArt.Add(in ice, c.X, c.Z, (a, b) => Bed(a, b) - y, plain, rim, none, null, true);
                Assert.AreEqual(0, none.TriangleCount, "light: nothing inside");
                Assert.AreEqual(glass.TriangleCount, plain.TriangleCount, "light: the same shape, for the same solid");
            }
        }

        [Test]
        public void TheGlass_IsDrawnFromTheFarEnd()
        {
            ArtPart glass = ClearIceArt.NewGlass();
            foreach (ClearIce c in ClearIceLayout.All(42, 0, 0))
            {
                ClearIce ice = c;
                if (c.V > 700f) break;
                ClearIceArt.Add(in ice, 0, IceRiverLayout.Start(0) + 500, (a, b) => 0, glass, null, null, null, false);
            }
            int before = glass.TriangleCount;
            ClearIceArt.Finish(glass);
            Assert.AreEqual(before, glass.TriangleCount);
            for (int i = 3; i < glass.Vertices.Count; i += 3)
            {
                float last = glass.Vertices[i - 3].Z + glass.Vertices[i - 2].Z + glass.Vertices[i - 1].Z, here = glass.Vertices[i].Z + glass.Vertices[i + 1].Z + glass.Vertices[i + 2].Z;
                Assert.GreaterOrEqual(last, here - 1e-3f);
                Vec3 facing = Vec3.Cross(glass.Vertices[i + 1] - glass.Vertices[i], glass.Vertices[i + 2] - glass.Vertices[i]).Normalized();
                Assert.Greater(Vec3.Dot(facing, glass.Normals[i]), 0.99f, "its normal went with it");
            }
        }

        [TestCase(false, 11500)]
        [TestCase(true, 4200)]
        public void AChunksShare_FitsTheBudget(bool light, int most)
        {
            for (int k = 0; k < 7; k++)
            {
                float from = 192f + k * 256f;
                ArtPart pale = IcicleArt.NewPale(), deep = IcicleArt.NewDeep();
                double z = IceRiverLayout.Start(0) + from + 128;
                IcicleArt.AddTunnel(pale, deep, 42, 0, 0, from, from + 256f, 0, z, Bed, light);
                Assert.LessOrEqual(pale.TriangleCount + deep.TriangleCount, most, $"from {from}");
                foreach (Vec3 p in pale.Vertices) Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z));

                // It hangs, all of it: the falls down to the bed are the walls' own, and any here would be hidden behind those
                foreach (ArtPart part in new[] { pale, deep })
                {
                    foreach (Vec3 p in part.Vertices)
                    {
                        double bed = Bed(IceRiverLayout.CentreX(42, 0, 0, (float)(z + p.Z - IceRiverLayout.Start(0))), z + p.Z);
                        Assert.Greater(p.Y - bed, 3.0, $"on the bed at {p.X:F1}, {p.Z:F1}");
                    }
                }
            }
        }

        [Test]
        public void AFallingIcicle_IsAMetreLong_PointsDown_AndIsNoTwoAlike()
        {
            var shapes = new HashSet<float>();
            for (int v = 0; v < IcicleArt.Variants; v++)
            {
                ArtModel model = IcicleArt.Falling(v);
                Assert.LessOrEqual(model.TriangleCount, IcicleArt.FallingTriangles);
                Assert.IsTrue(model.Bounds(out Vec3 min, out Vec3 max));
                Assert.AreEqual(-1f, min.Y, 0.01f);
                Assert.AreEqual(0f, max.Y, 0.05f);
                Assert.Less(max.X, 0.2f);
                shapes.Add(max.X);
            }
            Assert.AreEqual(IcicleArt.Variants, shapes.Count);

            ArtModel mark = IcicleArt.Mark();
            foreach (Vec3 n in mark.Parts[0].Normals) Assert.Greater(n.Y, 0.99f);
        }
    }
}
