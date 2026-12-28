using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The bergschrund (CrevasseKind.Schrund): one long crack a column right across the head of every ice field, its upper side higher than its
    /// lower one, with ice to ride round it, and nothing about it that any part of the glacier overlooks.
    /// </summary>
    [TestFixture]
    public class SchrundTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 99, 1234 };
        private const double Q = GlacierLayout.Quad;
        private const int Bands = 2;
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        private static Crevasse Head(int seed, int band, int column)
        {
            Crevasse[] cell = GlacierLayout.PiecesOf(seed, S, column, GlacierLayout.SchrundRow + band);
            Assert.AreEqual(1, cell.Length, "one hole a column");
            return cell[0];
        }

        private static double Ground(int seed, double x, double z) => TerrainFeatures.HeightOffset(seed, S, x, z) - CourseMap.Drop(z);

        [Test]
        public void EveryColumnOfEveryField_HasOne_OnWholeIce()
        {
            foreach (int seed in Seeds)
            {
                for (int band = 0; band < Bands; band++)
                {
                    var found = new List<Crevasse>();
                    double start = GlacierLayout.FieldStart(band);
                    GlacierLayout.CrevassesInRect(seed, S, -1200, start, 1200, start + GlacierLayout.CrevasseInset, found);
                    Assert.That(found.Count, Is.InRange(24, 27), "a column every 96 m");
                    foreach (Crevasse c in found)
                    {
                        Assert.AreEqual(CrevasseKind.Schrund, c.Kind);
                        Assert.AreEqual(band, GlacierLayout.BandOfRow(c.Row));
                        Assert.AreEqual(start + GlacierLayout.SchrundInset, c.MinZ, 1e-9);
                        Assert.AreEqual(GlacierLayout.RungDepth, c.Bottom - c.Top);
                        Assert.That(c.MaxX - c.MinX, Is.InRange(44, 52));
                        for (double z = c.MinZ; z <= c.MaxZ; z += 4) Assert.AreEqual(1.0, GlacierLayout.IceAmount(seed, S, c.MinX, z), 1e-9, "whole ice at its edge, so that it is dark blue and not a hole in snow");
                    }
                }
            }
        }

        [Test]
        public void ThereIsAlwaysAWayRound_AndRoomBeforeTheNextHole()
        {
            foreach (int seed in Seeds)
            {
                for (int band = 0; band < Bands; band++)
                {
                    for (int column = -9; column < 9; column++)
                    {
                        Crevasse c = Head(seed, band, column), next = Head(seed, band, column + 1);
                        Assert.GreaterOrEqual(next.MinX - c.MaxX, 24, $"seed {seed}, column {column}: ice between two of them");
                        foreach (Crevasse below in GlacierLayout.PiecesOf(seed, S, column, band * GlacierLayout.RowsPerField)) Assert.GreaterOrEqual(below.MinZ - c.MaxZ, 40);
                    }
                }
            }
        }

        [Test]
        public void TheMiddleOfTheMountain_IsAWayPast()
        {
            // Whoever rides straight down from the start meets the ice where it is whole
            foreach (int seed in Seeds)
            {
                for (double z = GlacierLayout.StartZ; z < GlacierLayout.StartZ + 120; z++) Assert.IsFalse(GlacierLayout.NearCrevasse(seed, S, 0, z, 11.9), $"seed {seed} at z {z}");
            }
        }

        [Test]
        public void TheSlope_ComesUpToItsEdge_AndNeverClimbs()
        {
            foreach (int seed in Seeds)
            {
                for (int band = 0; band < Bands; band++)
                {
                    double start = GlacierLayout.FieldStart(band), least = 1;
                    for (double x = -800; x < 800; x += 7)
                    {
                        for (double z = start; z < start + 112; z += 4)
                        {
                            double fall = (Ground(seed, x, z) - Ground(seed, x, z + 4)) / 4;
                            least = Math.Min(least, fall);
                            if (fall < 0.10) Assert.Fail($"seed {seed}: falls by only {fall:F3} a metre at ({x}, {z})");
                        }
                    }
                    TestContext.WriteLine($"seed {seed}, field {band}: falls by {least:F3} a metre at least");
                }
            }
        }

        [Test]
        public void ItsUpperSide_IsTheHigher_TheSameAllTheWayAcross_AndNothingElseIs()
        {
            double edge = GlacierLayout.FieldStart(0) + GlacierLayout.SchrundInset;
            Assert.AreEqual(GlacierLayout.SchrundLip, GlacierLayout.SchrundRise(edge), 1e-9);
            Assert.AreEqual(0, GlacierLayout.SchrundRise(edge - GlacierLayout.SchrundEase));
            Assert.AreEqual(0, GlacierLayout.SchrundRise(edge + GlacierLayout.RungDepth * Q));
            Assert.AreEqual(0, GlacierLayout.SchrundRise(0));
            Assert.AreEqual(0, GlacierLayout.SchrundRise(GlacierLayout.StartZ - 500));
            double most = 1.5 * GlacierLayout.SchrundLip / (GlacierLayout.RungDepth * Q);
            for (double z = edge - 100; z < edge + 40; z += 0.25)
            {
                double here = GlacierLayout.SchrundRise(z);
                Assert.That(here, Is.InRange(0, GlacierLayout.SchrundLip + 1e-9));
                Assert.LessOrEqual(Math.Abs(GlacierLayout.SchrundRise(z + 0.25) - here), 0.25 * most + 1e-6, "no step at " + z);
                foreach (double x in new[] { -400.0, -30.0, 0.0, 77.0 }) Assert.AreEqual(here, z < edge + 24 ? GlacierLayout.LipRise(42, S, x, z) : here, 1e-9, "the ground has it");
            }
            var off = new TerrainFeatureSettings { Glacier = false };
            Assert.AreEqual(0, GlacierLayout.LipRise(42, off, 0, edge));
        }

        [Test]
        public void EverythingThatAsksForHoles_KnowsOfIt()
        {
            // The grid's first row begins further down the ice: whoever still looks from there on would miss this one
            foreach (int seed in Seeds)
            {
                Crevasse c = Head(seed, 0, 0);
                double x = 0.5 * (c.MinX + c.MaxX), z = c.MinZ + 2;
                Assert.IsTrue(GlacierLayout.IsCrevasse(seed, S, x, z));
                Assert.IsTrue(GlacierLayout.IsCrevasseQuad(seed, S, (int)Math.Floor(x / Q), c.Top));
                Assert.IsTrue(GlacierLayout.NearCrevasse(seed, S, x, c.MinZ - 3, 4));
                Assert.IsFalse(GlacierLayout.NearCrevasse(seed, S, x, c.MinZ - 5, 4));
                Assert.IsTrue(GlacierLayout.CrevassesNear(seed, S, c.MinZ - 5, 6));
                Assert.IsFalse(GlacierLayout.OnBridge(seed, S, x, z));
                Assert.Less(GlacierLayout.RollerRoom(S, z), 0.9, "no whole rollers over it");
                Assert.IsTrue(TerrainFeatures.IsReserved(seed, S, x, z), "nothing is scattered over it");

                var found = new List<Crevasse>();
                Assert.AreEqual(1, GlacierLayout.CrevassesInRect(seed, S, x - 1, z - 1, x + 1, z + 1, found));
                Assert.AreEqual(CrevasseKind.Schrund, found[0].Kind);
                found.Clear();
                Assert.IsTrue(CrevasseAhead.Scan(seed, S, x, c.MinZ - 20, 0, 1, found).Found, "warned of in time");

                // The two lips are 1.6 m apart: nobody skims across from either
                Assert.IsFalse(CrevasseCarry.Carries(seed, S, x, z, 0, 140 / 3.6));
                Assert.IsFalse(CrevasseCarry.Carries(seed, S, x, z, 0, -140 / 3.6));

                InItsCell(seed, c);
            }
        }

        // Its place in its cell, whichever way it is asked for
        private static void InItsCell(int seed, Crevasse c)
        {
            Assert.AreEqual(GlacierLayout.FieldStart(0) + GlacierLayout.SchrundInset, GlacierLayout.RowTop(c.Row), 1e-9);
            for (int band = 0; band < 3; band++) Assert.AreEqual(band, GlacierLayout.BandOfRow(GlacierLayout.SchrundRow + band));
            Assert.AreEqual(CrevasseKind.Schrund, GlacierLayout.PiecesOf(seed, S, 4, GlacierLayout.SchrundRow + 1)[0].Kind);
        }

        [Test]
        public void ItCannotBeMissed_FromThirtyFourMetresAbove()
        {
            foreach (int seed in Seeds)
            {
                for (int column = -5; column < 5; column++)
                {
                    Crevasse c = Head(seed, 0, column);
                    double x = 0.5 * (c.MinX + c.MaxX), z = c.MinZ - 3, from = z - 34;
                    double eyes = Ground(seed, x, from) + 1.6, tip = Ground(seed, x, z) + 1.2;
                    for (double d = 2; d < 34; d += 2) Assert.Less(Ground(seed, x, from + d) + 0.15, eyes + (tip - eyes) * d / 34, $"seed {seed}, column {column}: hidden by the ground {d} m on");
                }
            }
        }

        [Test]
        public void NoJumpGap_IsMeantToBeJumpedThere()
        {
            foreach (int seed in Seeds)
            {
                var gaps = new List<JumpGap>();
                double start = GlacierLayout.FieldStart(0);
                JumpGapLayout.GapsInRect(seed, S, -900, start - 40, 900, start + GlacierLayout.CrevasseInset, gaps);
                foreach (JumpGap gap in gaps) Assert.Greater(gap.Z + gap.Length, start + GlacierLayout.CrevasseInset, gap.Name);
            }
        }
    }
}
