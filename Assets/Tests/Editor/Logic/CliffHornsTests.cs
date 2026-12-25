using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The horns of rock along a cliff's lip leave a way over the edge from everywhere: none stands on a side
    /// wall, there is snow to ride through between any two, and a rider who creeps up to the edge anywhere
    /// along it and never steers goes over it.
    /// </summary>
    [TestFixture]
    public class CliffHornsTests
    {
        private static RockFaceArt.Built Face(CliffScene scene, int cycle, int row, int chunkX, bool light, out double ox, out double oz)
        {
            double x0 = chunkX * 256.0, z0 = Math.Round((CourseMap.SectionStart(CourseSection.Cliffs, cycle) + CliffTerraces.RowV(row)) / 256) * 256;
            RockFaceSpec spec = CliffTerraces.Face(scene.Seed, cycle, row, chunkX * 64 - 32, chunkX * 64 + 32, x0, z0, scene.Snow, light);
            spec.Ground = (x, z) => (float)scene.Snow(x0 + x, z0 + z);
            ox = x0;
            oz = z0;
            return RockFaceArt.Build("face", spec);
        }

        [Test]
        public void ASlowRider_GoesOverTheEdge_WhereverTheyReachIt([Values(false, true)] bool light)
        {
            int starts = 0, held = 0, stuck = 0;
            string where = "";
            foreach (int seed in new[] { 1, 7, 42, 999 })
            {
                var scene = new CliffScene(seed);
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (int row = 0; row < CliffTerraces.Rows; row++)
                    {
                        for (int chunk = -1; chunk <= 1; chunk++)
                        {
                            RockFaceArt.Built built = Face(scene, cycle, row, chunk, light, out double ox, out double oz);
                            var rider = new CliffRider(built.Solid, built.Cap, (x, z) => scene.Snow(ox + x, oz + z));
                            double from = CourseMap.SectionStart(CourseSection.Cliffs, cycle) + CliffTerraces.RowV(row) - 20 - oz, past = from + 40;
                            for (double x = -124; x <= 124; x += 3.1)
                            {
                                starts++;
                                if (rider.GoesOver(x, from, 0, 25, past, t => 0)) continue;
                                held++;
                                where += FormattableString.Invariant($" seed {seed} cycle {cycle} row {row} ({ox + rider.X:F1}, v {oz + rider.Z - CourseMap.SectionStart(CourseSection.Cliffs, cycle):F1})");

                                // From there, does steering help?
                                double hx = rider.X, hz = rider.Z;
                                bool free = rider.GoesOver(hx, hz, 0, 14, past, t => 1) || rider.GoesOver(hx, hz, 0, 14, past, t => -1)
                                    || rider.GoesOver(hx, hz, 0, 14, past, t => t % 4 < 2 ? 1 : -1);
                                if (!free) stuck++;
                            }
                        }
                    }
                }
            }
            TestContext.WriteLine($"light {light}: {starts} starts, {held} held with nothing pressed, {stuck} whatever they steer");
            // About one start in ten thousand comes to rest on the shoulder of a horn (it depends on the relief there): steering lets that one go
            Assert.LessOrEqual(held, 1, where);
            Assert.AreEqual(0, stuck, where);
        }

        [Test]
        public void ASlowRider_GoesOverAMountainsCliffToo([Values(false, true)] bool light)
        {
            int starts = 0;
            string where = "";
            foreach (int seed in new[] { 1, 42, 2026 })
            {
                var scene = new CliffScene(seed);
                foreach (DropFeature d in scene.Drops())
                {
                    if (!d.IsCliff) continue;
                    RockFaceArt.Built built = scene.Face(in d, light, out double ox, out double oz);
                    var rider = new CliffRider(built.Solid, built.Cap, (x, z) => scene.Snow(ox + x, oz + z));
                    CliffStep.Columns(in d, out int first, out int last);
                    double from = d.LipZ - oz - 24;
                    for (double x = first * CliffStep.Cell + 6; x <= last * CliffStep.Cell - 6; x += 2.7)
                    {
                        starts++;
                        if (rider.GoesOver(x - ox, from, 0, 25, from + 48, t => 0)) continue;
                        where += FormattableString.Invariant($" seed {seed} ({ox + rider.X:F1}, {oz + rider.Z:F1}, lip {d.LipZ:F0})");
                    }
                }
            }
            TestContext.WriteLine($"light {light}: {starts} starts");
            Assert.Greater(starts, 200);
            Assert.AreEqual("", where);
        }

        [Test]
        public void BetweenTwoHorns_ThereIsRoomToRide()
        {
            const float rider = 1.16f;      // the controller, its skin on
            Assert.GreaterOrEqual(RockFaceArt.HornPitch - RockFaceArt.HornReach, rider + 0.5f);
        }
    }
}
