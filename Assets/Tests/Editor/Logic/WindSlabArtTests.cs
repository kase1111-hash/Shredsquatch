using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The snow slab below the mountain over a mine (WindSlabArt): clear of the rock, standing out of the snow by a hand, with a real crack in it, and ridden where it is drawn.</summary>
    [TestFixture]
    public class WindSlabArtTests
    {
        private static ArtModel Model(MineShaft shaft, bool light)
        {
            var model = new ArtModel { Name = "slab" };
            model.Parts.Add(new ArtPart { Name = MineMountainArt.DarkPart });
            WindSlabArt.Add(model, shaft, in shaft.Ride, light);
            return model;
        }

        private static ArtPart Part(ArtModel model, string name) => model.Parts.Single(p => p.Name == name);

        private static double Over(MineShaft shaft, Vec3 p) => p.Y - shaft.Snow(p.X, p.Z);

        private static bool Has(List<Vec3> t, double x, double z) => !double.IsInfinity(MineMountainTests.Lowest(t, x, z, double.NegativeInfinity));

        [Test]
        public void ItLiesOnTheStrip_ClearOfTheRock_AndStandsOutOfTheSnow()
        {
            foreach (MineShaft shaft in MineMountainTests.Shafts())
            {
                foreach (bool light in new[] { false, true })
                {
                    List<Vec3> t = Part(Model(shaft, light), WindSlabArt.Part).Vertices;
                    foreach (Vec3 p in t)
                    {
                        Assert.That(p.X * shaft.Ride.Side, Is.InRange(WindSlabArt.U - WindSlabArt.HalfWide, WindSlabArt.U + WindSlabArt.HalfWide), "on the ride's side of it");
                        Assert.That((double)p.Z, Is.InRange(WindSlabArt.V - WindSlabArt.HalfLong, WindSlabArt.V + WindSlabArt.HalfLong));
                        Assert.IsFalse(MineMountain.Of(in shaft.Ride).Covers(shaft.Ride.X + p.X, shaft.Ride.Z + p.Z, 0.5), $"in the rock at {p.X}, {p.Z}");
                        Assert.That(Over(shaft, p), Is.InRange(-0.11, WindSlabArt.Proud + 0.01));
                    }

                    // Its rim is under the snow all the way round and the middle of it proud, and nowhere does the snow come through
                    double u0 = t.Min(p => p.X), u1 = t.Max(p => p.X), v0 = t.Min(p => p.Z), v1 = t.Max(p => p.Z);
                    foreach (Vec3 p in t.Where(p => p.X == u0 || p.X == u1 || p.Z == v0 || p.Z == v1)) Assert.Less(Over(shaft, p), -0.05, "an edge to catch on");
                    if (light) continue;
                    for (double u = -9; u <= 9; u += 1.5)
                    {
                        for (double v = 310; v <= WindSlabArt.V + 12; v += 1.5)
                        {
                            double x = shaft.Ride.Side * WindSlabArt.U + u, top = MineMountainTests.Lowest(t, x, v, double.NegativeInfinity);
                            Assert.That(top - shaft.Snow(x, v), Is.InRange(0.05, 0.45), $"at {u}, {v}");
                        }
                    }
                }
            }
            Assert.Less(WindSlabArt.U + WindSlabArt.HalfWide, BigRideLayout.ShaftStripHalf);
            Assert.Less(WindSlabArt.V + WindSlabArt.HalfLong, BigRideLayout.ShaftLength);
        }

        [Test]
        public void TheCrack_GoesRightThroughIt_AndNothingLiesOverIt()
        {
            foreach (MineShaft shaft in MineMountainTests.Shafts())
            {
                foreach (bool light in new[] { false, true })
                {
                    ArtModel model = Model(shaft, light);
                    List<Vec3> snow = Part(model, WindSlabArt.Part).Vertices, dark = Part(model, MineMountainArt.DarkPart).Vertices;
                    Assert.Greater(dark.Count, 0);
                    foreach (Vec3 p in dark)
                    {
                        Assert.That((double)p.Z, Is.InRange(WindSlabArt.V - WindSlabArt.HalfLong * 0.6, WindSlabArt.V), "in the upper part of it");
                        Assert.Greater(Over(shaft, p), 0.04, "its floor is over the snow, or that would be seen in it");
                    }

                    // Open to the sky in a line across the middle of it, wide enough to see
                    int gaps = 0;
                    for (double u = -9; u <= 9; u += 1)
                    {
                        double x = shaft.Ride.Side * WindSlabArt.U + u, wide = 0;
                        for (double v = 302; v < 312; v += 0.02)
                        {
                            if (Has(snow, x, v)) continue;
                            wide += 0.02;
                            Assert.IsTrue(Has(dark, x, v), $"a hole down to the snow at {u}, {v}");
                        }
                        if (wide > 0.2) gaps++;
                        Assert.Less(wide, 1.3, "narrower than a board is long");
                    }
                    Assert.GreaterOrEqual(gaps, 17);
                }
            }
        }

        [Test]
        public void ItIsRiddenWhereItIsDrawn_AndOverTheCrack()
        {
            foreach (MineShaft shaft in MineMountainTests.Shafts())
            {
                var cap = new List<Vec3>();
                WindSlabArt.AddSurface(shaft, in shaft.Ride, cap);
                Assert.AreEqual(0, cap.Count % 3);
                List<Vec3> snow = Part(Model(shaft, false), WindSlabArt.Part).Vertices;
                for (int i = 0; i < cap.Count; i += 3) Assert.Greater(Vec3.Cross(cap[i + 1] - cap[i], cap[i + 2] - cap[i]).Normalized().Y, 0.8f, "a face to ride on");
                for (double u = -10.3; u <= 10.3; u += 0.9)
                {
                    for (double v = 299.1; v <= 324; v += 0.7)
                    {
                        double x = shaft.Ride.Side * WindSlabArt.U + u, ridden = MineMountainTests.Lowest(cap, x, v, double.NegativeInfinity), seen = MineMountainTests.Lowest(snow, x, v, double.NegativeInfinity);
                        Assert.IsFalse(double.IsInfinity(ridden), $"a hole at {u}, {v}");
                        if (!double.IsInfinity(seen)) Assert.AreEqual(seen, ridden, 1e-3, $"at {u}, {v}");
                    }
                }
            }
        }

        [Test]
        public void ItIsWithinItsTriangles_AndFacesUp_OnEitherSide()
        {
            CollectionAssert.AreEquivalent(new[] { -1, 1 }, MineMountainTests.Shafts().Select(s => s.Ride.Side).Distinct());
            foreach (MineShaft shaft in MineMountainTests.Shafts())
            {
                foreach (bool light in new[] { false, true })
                {
                    ArtModel model = Model(shaft, light);
                    Assert.That(model.TriangleCount, Is.InRange(60, light ? WindSlabArt.MostLight : WindSlabArt.Most));
                    ArtPart snow = Part(model, WindSlabArt.Part);
                    Assert.AreEqual(snow.Vertices.Count, snow.Normals.Count);
                    for (int i = 0; i < snow.Vertices.Count; i += 3)
                    {
                        Assert.Greater(Vec3.Cross(snow.Vertices[i + 1] - snow.Vertices[i], snow.Vertices[i + 2] - snow.Vertices[i]).Y, 0f);
                        Assert.Greater(snow.Normals[i].Y, 0.7f);
                    }
                }
            }
        }
    }
}
