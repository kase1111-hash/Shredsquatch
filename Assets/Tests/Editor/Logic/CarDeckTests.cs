using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What is ridden over a vehicle follows the one that is drawn, and is never too steep to ride over.</summary>
    [TestFixture]
    public class CarDeckTests
    {
        private static readonly bool[] Drifts = { false, true };

        [Test]
        public void EveryDeck_IsTheVehiclesOwnShape()
        {
            for (int shape = 0; shape < CarArt.Shapes; shape++)
            {
                Assert.AreEqual(CarArt.Roof[shape], CarDeck.Top(shape), 0.1f);
                Assert.That(CarDeck.Low(shape), Is.InRange(CarArt.Waist(shape), CarDeck.Top(shape)));
                Assert.AreEqual(CarDeck.Top(shape), CarDeck.HeightAt(shape, CarArt.CabinZ(shape)), 1e-4f, "the roof over the cabin");
                Assert.AreEqual(CarDeck.Low(shape), CarDeck.HeightAt(shape, CarArt.Length[shape] * 0.5f), 0.15f, "the bonnet at its nose");
                Assert.Less(CarDeck.BodyTop(shape), CarDeck.Low(shape) - 0.1f, "the solid body is out of a rider's way");
                Assert.Less(CarDeck.HalfWidth(shape) * 2f, CarArt.Width[shape], "and wider, to be hit from the side");
            }
            Assert.That(CarDeck.Top(CarDeck.Plow), Is.InRange(2.4f, 2.7f), "a plow is hopped at 2.6 m");
        }

        [Test]
        public void EveryOutline_RunsDownhill_AndIsNoSteeperThanItsChamfer()
        {
            for (int shape = 0; shape <= CarDeck.Plow; shape++)
            {
                foreach (bool drift in Drifts)
                {
                    if (drift && shape == CarDeck.Plow) continue;
                    List<float> z = new List<float>(), y = new List<float>();
                    CarDeck.Outline(shape, drift, z, y);
                    Assert.AreEqual(z.Count, y.Count);
                    Assert.GreaterOrEqual(z.Count, 2);
                    for (int i = 0; i < z.Count; i++)
                    {
                        Assert.AreEqual(CarDeck.HeightAt(shape, z[i], drift), y[i], 1e-4f);
                        if (i == 0) continue;
                        Assert.Greater(z[i], z[i - 1], $"shape {shape}: uphill end first");
                        double angle = Math.Atan2(Math.Abs(y[i] - y[i - 1]), z[i] - z[i - 1]) * 180 / Math.PI;
                        Assert.LessOrEqual(angle, CarDeck.MaxChamfer + 0.01, $"shape {shape} at z {z[i]:F2}");
                    }
                    // Straight between its corners, the outline is the height everywhere
                    for (int i = 1; i < z.Count; i++)
                    {
                        float mid = (z[i] + z[i - 1]) * 0.5f;
                        Assert.AreEqual((y[i] + y[i - 1]) * 0.5f, CarDeck.HeightAt(shape, mid, drift), 1e-3f, $"shape {shape} at z {mid:F2}");
                    }
                    if (drift) Assert.AreEqual(CarDeck.Top(shape), y[0], 1e-4f, "a drift ends at the roof, with no boot behind it");
                }
            }
        }
    }
}
