using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Rolling over a gap in the ice (CrevasseCarry): fast, a board skims over a ladder's rung straight down the slope; at an
    /// easy pace, or along it, it does not; and nobody skims over a long crevasse or onto a raised lip.
    /// </summary>
    [TestFixture]
    public class CrevasseCarryTests
    {
        private const double Fast = 100 / 3.6, Easy = 60 / 3.6;
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        private static List<Crevasse> Crevasses(int seed)
        {
            var list = new List<Crevasse>();
            GlacierLayout.CrevassesInRect(seed, S, -900, GlacierLayout.FieldStart(0), 900, GlacierLayout.FieldEnd(seed, 0), list);
            return list;
        }

        [Test]
        public void ARung_IsCrossedFast_StraightDown_AndNotSlowly()
        {
            int crossings = 0;
            foreach (int seed in Seeds)
            {
                foreach (Crevasse c in Crevasses(seed))
                {
                    if (c.Kind != CrevasseKind.Ladder) continue;
                    for (int qa = c.Left; qa < c.Right; qa++)
                    {
                        // From one lip of it to the other at this quad's middle
                        double x = (qa + 0.5) * GlacierLayout.Quad;
                        for (double z = c.MinZ + 0.1; z < c.MaxZ; z += 0.5)
                        {
                            if (!GlacierLayout.IsCrevasse(seed, S, x, z)) continue;
                            crossings++;
                            Assert.IsTrue(CrevasseCarry.Carries(seed, S, x, z, 0, Fast), $"seed {seed}: over ({x}, {z}) at 100 km/h");
                            int deep = 0;
                            for (int qb = c.Top; qb < c.Bottom; qb++) if (c.ContainsQuad(qa, qb)) deep++;
                            if (deep == GlacierLayout.RungDepth)
                                Assert.IsFalse(CrevasseCarry.Carries(seed, S, x, z, 0, Easy), $"seed {seed}: over ({x}, {z}) at 60 km/h");
                        }
                    }
                }
            }
            Assert.Greater(crossings, 1000);
        }

        [Test]
        public void TheAnswer_IsTheSame_AllTheWayAcross()
        {
            // Carried off the lip and dropped half way over would be the worst of both. Lines at a slant, every kind
            var random = new Random(5);
            int lines = 0;
            foreach (int seed in Seeds)
            {
                foreach (Crevasse c in Crevasses(seed))
                {
                    for (int n = 0; n < 6; n++)
                    {
                        double z = c.MinZ + random.NextDouble() * (c.MaxZ - c.MinZ), x = c.MinX + random.NextDouble() * (c.MaxX - c.MinX);
                        if (!GlacierLayout.IsCrevasse(seed, S, x, z)) continue;
                        double way = (random.NextDouble() - 0.5) * 1.8, dirX = Math.Sin(way), dirZ = Math.Cos(way);
                        double ahead = Across(seed, x, z, dirX, dirZ), across = ahead + Across(seed, x, z, -dirX, -dirZ);

                        // A step's worth either side of the limit may go either way, and so may a line that clips a corner of the ice
                        if (Math.Abs(across - Fast * CrevasseCarry.CarryTime) < 0.3) continue;
                        if (Clips(seed, x, z, dirX, dirZ) || Clips(seed, x, z, -dirX, -dirZ)) continue;
                        lines++;
                        for (double d = 0; d < ahead - 0.03; d += 0.4)
                        {
                            bool carried = CrevasseCarry.Carries(seed, S, x + dirX * d, z + dirZ * d, dirX * Fast, dirZ * Fast);

                            // Up to a raised lip nobody skims, and the one above the crack at the ice's head is raised all along
                            if (c.Kind != CrevasseKind.Slot && c.Kind != CrevasseKind.Schrund || across > Fast * CrevasseCarry.CarryTime)
                                Assert.AreEqual(across < Fast * CrevasseCarry.CarryTime, carried, $"seed {seed}: {c.Kind}, {across:F1} m across, {d:F1} m on");
                        }
                    }
                }
            }
            Assert.Greater(lines, 200);
        }

        // True when there is a hole again within half a metre of this one's end
        private static bool Clips(int seed, double x, double z, double dirX, double dirZ)
        {
            double end = Across(seed, x, z, dirX, dirZ);
            for (double d = end + 0.02; d < end + 0.5; d += 0.02)
            {
                if (GlacierLayout.IsCrevasse(seed, S, x + dirX * d, z + dirZ * d)) return true;
            }
            return false;
        }

        private static double Across(int seed, double x, double z, double dirX, double dirZ)
        {
            double d = 0;
            while (d < 300 && GlacierLayout.IsCrevasse(seed, S, x + dirX * d, z + dirZ * d)) d += 0.02;
            return d;
        }

        [Test]
        public void NobodySkims_DownALongOne_OntoARaisedLip_OrOverTheIce()
        {
            int raised = 0, heads = 0;
            foreach (int seed in Seeds)
            {
                foreach (Crevasse c in Crevasses(seed))
                {
                    int row = (c.Top + c.Bottom) / 2;
                    c.TryGetSpan(row, out int first, out int end);
                    double x = (first + end) * 0.5 * GlacierLayout.Quad, z = (row + 0.5) * GlacierLayout.Quad;
                    if (c.Kind != CrevasseKind.Ladder)
                    {
                        Assert.IsFalse(CrevasseCarry.Carries(seed, S, x, z, 0, Fast), $"seed {seed}: {c.Kind} at ({x}, {z}), down it");
                    }
                    if (c.LipRise > 0 && GlacierLayout.LipRise(seed, S, c.HighSide > 0 ? end * GlacierLayout.Quad + 0.1 : first * GlacierLayout.Quad - 0.1, z) > 0.5)
                    {
                        raised++;
                        Assert.IsFalse(CrevasseCarry.Carries(seed, S, x, z, c.HighSide * 200, 0), "up a bank, however fast");
                    }
                    if (c.Kind == CrevasseKind.Schrund)
                    {
                        // No longer than a rung, but its upper lip stands higher than the ice below
                        heads++;
                        Assert.Less(c.MaxZ - c.MinZ, Fast * CrevasseCarry.CarryTime);
                    }
                    Assert.IsFalse(CrevasseCarry.Carries(seed, S, x, c.MinZ - 2, 0, Fast), "nothing to skim over on the ice");
                    Assert.IsFalse(CrevasseCarry.Carries(seed, S, x, z, 0, 0));
                }
            }
            Assert.Greater(raised, 5);
            Assert.Greater(heads, 5);
        }
    }
}
