using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the snow gauntlet's forts stand (YukigassenLayout): on whole ice, by turns left and right, clear of the lane, the same for a
    /// seed and different for another; and everybody has a wall between them and the hill.
    /// </summary>
    [TestFixture]
    public class YukigassenLayoutTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 99, 1234, 777 };

        [Test]
        public void EveryFort_StandsOnWholeIce_ClearOfTheLane()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    for (int lane = -2; lane <= 2; lane++)
                    {
                        var layout = new YukigassenLayout(seed, cycle, lane);
                        float middle = IceRiverLayout.CentreX(seed, cycle, lane, IceRiverLayout.GauntletFrom);
                        Assert.AreEqual(middle, IceRiverLayout.CentreX(seed, cycle, lane, IceRiverLayout.GauntletTo), "the river runs straight there");
                        for (int f = 0; f < YukigassenLayout.Forts; f++)
                        {
                            YukigassenFort fort = layout.Fort[f];
                            Assert.That(fort.W, Is.InRange(20f, YukigassenLayout.Length - 15f));
                            Assert.AreEqual(Math.Sign(fort.U), fort.Side);
                            Assert.That(fort.Shape, Is.InRange(0, YukigassenLayout.Shapes - 1));
                            if (f > 0)
                            {
                                Assert.AreEqual(-layout.Fort[f - 1].Side, fort.Side, "left and right by turns");
                                Assert.Greater(fort.W - layout.Fort[f - 1].W, 10f);
                            }
                            foreach (float x in new[] { -2.2f, 0f, 2.2f })
                            {
                                foreach (float z in new[] { -0.8f, 0f, 2f })
                                {
                                    YukigassenLayout.InFort(fort, x, z, out float u, out float w);
                                    Assert.Greater(Math.Abs(u), YukigassenLayout.LaneHalf, "the lane is clear");
                                    Assert.IsTrue(IceRiverLayout.OnSheet(seed, cycle, lane, u, IceRiverLayout.GauntletFrom + w), "whole ice under it");
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void Everybody_HasAWallBetweenThemAndTheHill()
        {
            var layout = new YukigassenLayout(42, 0, 0);
            var ranks = new bool[YukigassenLayout.Spots];
            for (int i = 0; i < YukigassenLayout.Spots; i++)
            {
                YukigassenSpot spot = layout.Spot[i];
                YukigassenFort fort = layout.Fort[spot.Fort];
                Assert.AreEqual(fort.Side, spot.Side);
                Assert.Greater(spot.W, fort.W, "behind it, as one comes down");
                Assert.That(Math.Sqrt((spot.U - fort.U) * (spot.U - fort.U) + (spot.W - fort.W) * (spot.W - fort.W)), Is.InRange(0.8, 1.6));
                // Their wall looks up the hill and at the lane
                YukigassenLayout.InFort(fort, 0f, -1f, out float u, out float w);
                Assert.Less(w, fort.W);
                Assert.Less(Math.Abs(u), Math.Abs(fort.U));
                Assert.IsFalse(ranks[spot.Rank], "a rank each");
                ranks[spot.Rank] = true;
            }
        }

        [Test]
        public void ThoseWhoPlay_AreSpreadDownBothSides()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                foreach (bool light in new[] { false, true })
                {
                    var layout = new YukigassenLayout(42, 0, 0);
                    int players = YukigassenLevel.For(difficulty).Players(light), left = 0, right = 0;
                    var halves = new int[2];
                    for (int i = 0; i < YukigassenLayout.Spots; i++)
                    {
                        if (layout.Spot[i].Rank >= players) continue;
                        if (layout.Spot[i].Side < 0) left++;
                        else right++;
                        halves[layout.Spot[i].W < YukigassenLayout.Length * 0.5f ? 0 : 1]++;
                    }
                    Assert.AreEqual(players, left + right);
                    Assert.That(Math.Abs(left - right), Is.LessThanOrEqualTo(3), difficulty + " " + light);
                    Assert.That(Math.Abs(halves[0] - halves[1]), Is.LessThanOrEqualTo(3), difficulty + " " + light);
                }
            }
        }

        [Test]
        public void TheSameSeed_TheSameForts()
        {
            YukigassenLayout a = new YukigassenLayout(42, 0, 1), b = new YukigassenLayout(42, 0, 1), c = new YukigassenLayout(43, 0, 1), d = new YukigassenLayout(42, 1, 1);
            Assert.AreEqual(a.Fort, b.Fort);
            Assert.AreEqual(a.Spot, b.Spot);
            Assert.AreNotEqual(a.Fort, c.Fort);
            Assert.AreNotEqual(a.Fort, d.Fort);
            Assert.AreEqual(YukigassenPay.River(0, 1), a.River);
        }

        [Test]
        public void TheNextGauntlet_IsFoundOnTheRiver_AndNowhereElse()
        {
            var on = new TerrainFeatureSettings();
            double start = IceRiverLayout.Start(0) + IceRiverLayout.GauntletFrom;
            float x = IceRiverLayout.CentreX(42, 0, 0, IceRiverLayout.GauntletFrom);
            Assert.IsTrue(YukigassenLayout.TryNear(42, on, x + 3f, start - 100, 400f, 200f, out RiverPlace place, out float w));
            Assert.AreEqual(-100f, w, 0.01f);
            Assert.AreEqual(3f, place.U + place.CentreX - x, 0.01f);
            Assert.IsFalse(YukigassenLayout.TryNear(42, on, x, start - 500, 400f, 200f, out _, out _));
            Assert.IsFalse(YukigassenLayout.TryNear(42, on, x, start + YukigassenLayout.Length + 300, 400f, 200f, out _, out _));
            Assert.IsFalse(YukigassenLayout.TryNear(42, on, x, 3000, 400f, 200f, out _, out _));
        }
    }
}
