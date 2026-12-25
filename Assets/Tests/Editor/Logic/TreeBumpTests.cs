using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    [TestFixture]
    public class TreeBumpTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void ABump_CostsSpeed_ButNeverStopsTheRider()
        {
            Assert.AreEqual(29f, TreeBump.SpeedAfter(49f), 1e-3f);
            Assert.AreEqual(TreeBump.KeepKmh, TreeBump.SpeedAfter(30f), 1e-3f);
            Assert.AreEqual(8f, TreeBump.SpeedAfter(8f), 1e-3f, "a crawl stays a crawl");
            Assert.AreEqual(0f, TreeBump.SpeedAfter(0f), 1e-3f);
        }

        [Test]
        public void PointingAlongOrAway_IsLeftAlone()
        {
            Assert.AreEqual(0f, TreeBump.Turn(0f, 0f, 1f, Dt), "riding away from it");
            Assert.AreEqual(0f, TreeBump.Turn(0f, 1f, 0.01f, Dt), "past its side");
            Assert.AreEqual(0f, TreeBump.Turn(0f, 0f, 0f, Dt), "no direction");
            Assert.AreEqual(0f, TreeBump.Turn(0f, 0f, -1f, 0f), "no time");
        }

        [Test]
        public void TheNose_SwingsToTheSideItLeansTo()
        {
            Assert.Greater(TreeBump.Turn(5f, 0f, -1f, Dt), 0f);
            Assert.Less(TreeBump.Turn(-5f, 0f, -1f, Dt), 0f);
            Assert.Greater(TreeBump.Turn(0f, 0.3f, -1f, Dt), 0f, "off to its +x side");
            Assert.Less(TreeBump.Turn(0f, -0.3f, -1f, Dt), 0f, "off to its -x side");
            Assert.AreNotEqual(0f, TreeBump.Turn(0f, 0f, -1f, Dt), "dead centre still picks a side");
            Assert.LessOrEqual(Math.Abs(TreeBump.Turn(0f, 0f, -1f, Dt)), TreeBump.SwingRate * Dt + 1e-3f);
        }

        [Test]
        public void HeldAgainstAnySide_TheNoseFindsAWayAlongIt()
        {
            // A side that runs nearly down the slope and leans a little uphill held a board pointing at it for
            // ever: the way it leant to led back up, further round than the nose may swing
            for (float side = -180f; side < 180f; side += 2f)
            {
                float nx = (float)Math.Sin(side * Math.PI / 180.0), nz = (float)Math.Cos(side * Math.PI / 180.0);
                for (float heading = -TreeBump.MaxHeading; heading <= TreeBump.MaxHeading; heading += 4f)
                {
                    float h = heading;
                    for (float t = 0f; t < 1f; t += Dt) h += TreeBump.Turn(h, nx, nz, Dt);
                    double yaw = h * Math.PI / 180.0, fx = Math.Sin(yaw), fz = Math.Cos(yaw);
                    double into = Math.Min(0.0, fx * nx + fz * nz), x = fx - into * nx, z = fz - into * nz;
                    Assert.Greater(Math.Sqrt(x * x + z * z), 0.45, $"from {heading} against a side facing {side}");
                    Assert.LessOrEqual(Math.Abs(h), TreeBump.MaxHeading + 1e-3f);
                }
            }
        }

        [Test]
        public void HeadOnFromAnyLine_TheRiderIsPastWithinASecondAndAHalf()
        {
            // A trunk and the rider as circles 1 m apart at their centres; the rider slides round it at 14 km/h
            const float touch = 1f;
            for (float heading = -70f; heading <= 70f; heading += 10f)
            {
                for (float off = -0.9f; off <= 0.9f; off += 0.1f)
                {
                    float x = off, z = -(float)Math.Sqrt(touch * touch - off * off), h = heading;
                    float t = 0f, step = TreeBump.KeepKmh / 3.6f * Dt;
                    while (z < 0f && t < 5f && x * x + z * z < 1.5f * 1.5f)
                    {
                        double yaw = h * Math.PI / 180.0;
                        x += (float)Math.Sin(yaw) * step;
                        z += (float)Math.Cos(yaw) * step;
                        float d = (float)Math.Sqrt(x * x + z * z);
                        if (d < touch)
                        {
                            x *= touch / d;
                            z *= touch / d;
                            h += TreeBump.Turn(h, x, z, Dt);
                        }
                        t += Dt;
                    }
                    Assert.Less(t, 1.5f, $"heading {heading}, {off:0.0} m off its middle");
                    Assert.LessOrEqual(Math.Abs(h), TreeBump.MaxHeading + 1e-3f);
                }
            }
        }
    }
}
