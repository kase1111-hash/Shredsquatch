using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The fall into the dark between a crevasse's walls (CrevasseRoom), stepped as CrevasseWatcher steps it: into every
    /// hole of every kind, from every side and at any speed, the rider stays over the hole all the way down.
    /// </summary>
    [TestFixture]
    public class CrevasseRoomTests
    {
        private const double FallFor = 1.3;     // CrevasseWatcher.SquashTime: the bottom comes by then at the latest
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        [Test]
        public void AFall_StaysBetweenTheWalls_InEveryKind()
        {
            var near = new List<Crevasse>();
            var random = new Random(11);
            int kinds = 0;
            foreach (int seed in Seeds)
            {
                var all = new List<Crevasse>();
                GlacierLayout.CrevassesInRect(seed, S, -600, GlacierLayout.FieldStart(0), 600, GlacierLayout.FieldEnd(seed, 0), all);
                foreach (Crevasse c in all)
                {
                    kinds |= 1 << (int)c.Kind;
                    for (int n = 0; n < 24; n++)
                    {
                        // Over it, or up to 3 m in under its edge (CrevasseWatcher.UnderRimMargin), at up to 140 km/h any way
                        double x = c.MinX - 3 + random.NextDouble() * (c.MaxX - c.MinX + 6), z = c.MinZ - 3 + random.NextDouble() * (c.MaxZ - c.MinZ + 6);
                        if (c.Distance(x, z) >= 3) continue;
                        double speed = random.NextDouble() * 39, way = random.NextDouble() * 2 * Math.PI;
                        Fall(seed, near, x, z, speed * Math.Sin(way), speed * Math.Cos(way), c.Kind + " " + c.Piece + " of seed " + seed);
                    }
                }
            }
            Assert.AreEqual(31, kinds, "every kind");
        }

        private static void Fall(int seed, List<Crevasse> near, double x, double z, double velX, double velZ, string what)
        {
            near.Clear();
            GlacierLayout.CrevassesInRect(seed, S, x - 4, z - 4, x + 4, z + 4, near);
            Assert.IsTrue(CrevasseRoom.Find(near, x, z, out Crevasse slot), what);
            string from = $"{what}, from ({x:F1}, {z:F1}) at ({velX:F1}, {velZ:F1}) m/s";
            double inX = x, inZ = z;
            CrevasseRoom.Enter(in slot, ref x, ref z, ref velX, ref velZ);
            Assert.LessOrEqual(Math.Sqrt((x - inX) * (x - inX) + (z - inZ) * (z - inZ)), 6.0, from + ": back over the hole without a leap");

            const double dt = 1.0 / 60;
            for (double t = 0; t < FallFor; t += dt)
            {
                Assert.IsTrue(GlacierLayout.IsCrevasse(seed, S, x, z), $"{from}: in the wall at ({x:F2}, {z:F2}) after {t:F2} s");
                CrevasseRoom.Steer(in slot, x, z, dt, ref velX, ref velZ, out double driftX, out double driftZ);
                x += driftX * dt;
                z += driftZ * dt;
            }
        }
    }
}
