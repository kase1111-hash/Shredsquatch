using System;
using NUnit.Framework;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The chase down the couloir (GullyChase): the Sasquatch steers for the middle of the rider's gully
    /// 20 m ahead of itself, so it follows the bends instead of running through the walls, until it is
    /// within 25 m of the rider; elsewhere it runs straight at them, as ever.
    /// </summary>
    [TestFixture]
    public class GullyChaseTests
    {
        private const int Seed = 42;
        private static double Start => CourseMap.SectionStart(CourseSection.Couloir, 0);

        [Test]
        public void ItSteersForTheGullysMiddle_TwentyMetresAhead()
        {
            double z = Start + 600, riderZ = z + 120, rider = CourseMap.GullyCentreX(Seed, 0, 2, riderZ) + 9;
            Assert.IsTrue(GullyChase.TrySteer(Seed, CourseMap.GullyCentreX(Seed, 0, 2, z), z, rider, riderZ, out double x, out double to));
            Assert.AreEqual(z + 20, to, 1e-9);
            Assert.AreEqual(CourseMap.GullyCentreX(Seed, 0, 2, z + 20), x, 1e-9);
        }

        [Test]
        public void CloseToTheRider_OrOffTheCouloir_ItGoesStraightForThem()
        {
            double z = Start + 600, x = CourseMap.GullyCentreX(Seed, 0, 2, z);
            Assert.IsFalse(GullyChase.TrySteer(Seed, x, z, x + 5, z + 24, out double toX, out double toZ));
            Assert.AreEqual(x + 5, toX);
            Assert.AreEqual(z + 24, toZ);
            Assert.IsFalse(GullyChase.TrySteer(Seed, 0, 5000, 30, 5200, out _, out _), "on the mountain");
            Assert.IsFalse(GullyChase.TrySteer(Seed, 0, Start + CourseMap.CouloirLength - 10, 30, Start + CourseMap.CouloirLength + 100, out _, out _), "coming out of the couloir");
            Assert.IsFalse(GullyChase.TrySteer(Seed, x, z, x, z - 80, out _, out _), "a rider behind it");
        }

        [Test]
        public void ChasingARiderDownTheWholeCouloir_ItNeverMeetsAWall()
        {
            foreach (int seed in new[] { 42, 7, 1234 })
            {
                foreach (double gap in new[] { 150.0, 60.0 })
                {
                    double riderZ = Start - 50;
                    double x = CourseMap.GullyCentreX(seed, 0, 1, Start), z = riderZ - gap;
                    const double dt = 1 / 30.0, pace = 28;
                    while (z < Start + CourseMap.CouloirLength)
                    {
                        // The rider carves across the floor on the way
                        double rider = CourseMap.GullyCentreX(seed, 0, 1, riderZ) + 9 * Math.Sin(riderZ / 23);
                        if (!GullyChase.TrySteer(seed, x, z, rider, riderZ, out double toX, out double toZ))
                        {
                            toX = rider;
                            toZ = riderZ;
                        }
                        double dx = toX - x, dz = toZ - z, length = Math.Sqrt(dx * dx + dz * dz);
                        x += dx / length * pace * dt;
                        z += dz / length * pace * dt;
                        riderZ = Math.Max(riderZ, z + gap);

                        if (CourseMap.SectionAt(z) != CourseSection.Couloir) continue;
                        Assert.IsTrue(CourseMap.TryGetGully(seed, x, z, out CouloirGully g));
                        Assert.IsTrue(g.OnFloor && g.Index == 1, $"seed {seed} gap {gap}: on a wall at ({x:F1}, v {z - Start:F1})");
                    }
                }
            }
        }

        [Test]
        public void ItAppearsOnTheFloorOfTheRidersGully()
        {
            for (double v = 260; v < CourseMap.CouloirLength; v += 17)
            {
                double riderZ = Start + v, z = riderZ - 150;
                double rider = CourseMap.GullyCentreX(Seed, 0, -1, riderZ) - 12;
                double x = GullyChase.SpawnX(Seed, rider, riderZ, z);
                Assert.IsTrue(CourseMap.TryGetGully(Seed, x, z, out CouloirGully g) && g.OnFloor && g.Index == -1, $"v {v}");
            }
            Assert.AreEqual(33.0, GullyChase.SpawnX(Seed, 33, 5000, 4850), "straight up the course elsewhere");
        }

        [Test]
        public void DownACanyon_ItFollowsTheFloor_AndNeverRunsThroughTheRock()
        {
            foreach (int seed in new[] { 1, 2, 5, 7, 42, 777 })
            {
                foreach (BigRide r in CanyonShapeTests.Canyons(seed, 3))
                {
                    CanyonShape.Canyon c = CanyonShape.Of(in r);
                    foreach (double gap in new[] { 90.0, 45, 18 })
                    {
                        foreach (double weave in new[] { 0.0, 4 })
                        {
                            double riderZ = r.Z + 62, x = r.X + 3, z = riderZ - gap;
                            const double dt = 1 / 30.0, pace = 26;
                            for (int step = 0; step < 1200 && z < r.End; step++)
                            {
                                double middle = CanyonShape.MiddleAt(in c, r.V(riderZ));
                                double rider = r.X + CanyonShape.NearestFloor(in c, middle + weave * Math.Sin(riderZ / 17), r.V(riderZ), 1.5);
                                if (!GullyChase.TrySteerCanyon(seed, CanyonShapeTests.On, x, z, rider, riderZ, out double toX, out double toZ))
                                {
                                    toX = rider;
                                    toZ = riderZ;
                                }
                                double dx = toX - x, dz = toZ - z, length = Math.Max(0.01, Math.Sqrt(dx * dx + dz * dz));
                                x += dx / length * pace * dt;
                                z += dz / length * pace * dt;
                                riderZ += pace * dt;
                                double u = r.U(x), v = r.V(z);
                                if (v < 70 || v > CanyonShape.RockIn) continue;
                                Assert.AreEqual(u, CanyonShape.NearestFloor(in c, u, v, 0), 0.01, $"seed {seed}, {gap} m behind: in the rock at {u:F1}, {v:F1}");
                                Assert.IsTrue(CanyonShape.OnFloor(in c, u, v), $"seed {seed}, {gap} m behind: off the floor at {u:F1}, {v:F1}");
                            }
                            Assert.GreaterOrEqual(z, r.End, $"seed {seed}, {gap} m behind: it gets out");
                        }
                    }

                    // On the rim with the rider below: along the rim. It appears on the floor behind a rider who is down there
                    double at = r.Z + 200;
                    Assert.IsTrue(GullyChase.TrySteerCanyon(seed, CanyonShapeTests.On, r.X + 34, at, r.X + CanyonShape.MiddleAt(in c, 230), r.Z + 230, out double rimX, out double rimZ));
                    Assert.AreEqual(r.X + 34, rimX, 1e-9);
                    Assert.Greater(rimZ, at);
                    double riderAt = r.X + CanyonShape.MiddleAt(in c, 330), spawn = GullyChase.SpawnXInCanyon(seed, CanyonShapeTests.On, riderAt, r.Z + 330, r.Z + 250);
                    Assert.IsTrue(CanyonLayout.OnFloor(seed, CanyonShapeTests.On, spawn, r.Z + 250, out _));
                    Assert.AreEqual(500.0, GullyChase.SpawnXInCanyon(seed, CanyonShapeTests.On, 500, 700, 600), "elsewhere straight up from them");
                }
            }
        }
    }
}
