using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The canyons' cut and what is put in it (CanyonShape): never above the slope beside it and level with it all round its strip, a floor that can be
    /// ridden from the lip to the way out, room for a rider everywhere, bridges out of reach overhead, coins on the floor.
    /// </summary>
    [TestFixture]
    public class CanyonShapeTests
    {
        internal static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        /// <summary>The canyons of a seed nearest to the start's line, down the whole mountain.</summary>
        internal static List<BigRide> Canyons(int seed, int most = 4)
        {
            var all = new List<BigRide>();
            BigRideLayout.InRect(seed, On, -1500, 0, 1500, 9000, all);
            return all.Where(r => r.Kind == BigRideKind.Canyon).OrderBy(r => Math.Abs(r.X)).ThenBy(r => r.Z).Take(most).ToList();
        }

        [Test]
        public void TheCut_IsNeverAboveTheSlope_AndLevelWithItAllRoundTheStrip()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                foreach (BigRide r in Canyons(seed))
                {
                    double deepest = 0;
                    for (double v = -4; v <= r.Length + 4; v += 2)
                    {
                        for (double u = -r.HalfWidth; u <= r.HalfWidth; u += 1)
                        {
                            double y = CanyonShape.Offset(in r, u, v);
                            Assert.LessOrEqual(y, 0, $"seed {seed} at {u}, {v}");
                            if (Math.Abs(u) >= r.HalfWidth || v <= 0 || v >= r.Length) Assert.AreEqual(0, y, $"seed {seed}: the edge at {u}, {v}");
                            deepest = Math.Min(deepest, y);
                        }
                    }
                    Assert.That(-deepest, Is.InRange(14.0, 18.0), "14 to 18 m deep");
                }
            }
        }

        [Test]
        public void TheSnow_IsRideableWhereverNoRockStands_AndHardlyEverClimbs()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var scene = new CliffScene(seed);
                foreach (BigRide r in Canyons(seed, 3))
                {
                    CanyonShape.Canyon c = CanyonShape.Of(in r);
                    for (double v = 2; v < r.Length; v += 4)
                    {
                        for (double u = -r.HalfWidth + 2; u < r.HalfWidth; u += 4)
                        {
                            // Behind the rock is what is behind the rock
                            double middle = CanyonShape.MiddleAt(in c, v);
                            int side = u < middle ? -1 : 1;
                            if (CanyonShape.HasRock(v) && side * (u - middle) + 4 > CanyonShape.RockAt(in c, side, v)) continue;
                            double x = r.X + u, z = r.Z + v;
                            double gx = (scene.Snow(x + 1, z) - scene.Snow(x - 1, z)) / 2, gz = (scene.Snow(x, z + 1) - scene.Snow(x, z - 1)) / 2;
                            Assert.Less(Math.Sqrt(gx * gx + gz * gz), 1.45, $"seed {seed} at {u}, {v}: too steep");
                            Assert.Less(gz, 0.12, $"seed {seed} at {u}, {v}: up the hill");
                        }
                    }
                }
            }
        }

        [Test]
        public void ThereIsRoomEverywhere_BetweenTheWalls_PastTheSplitRock_AndUnderTheBridges()
        {
            for (int seed = 1; seed <= 60; seed++)
            {
                foreach (BigRide r in Canyons(seed))
                {
                    CanyonShape.Canyon c = CanyonShape.Of(in r);
                    CanyonShape.Island(in c, out double rockU, out double rockV);
                    int bridges = 0;
                    for (int k = 0; k < CanyonShape.Bridges; k++)
                    {
                        if (!CanyonShape.TryBridge(in c, k, out double at)) continue;
                        bridges++;
                        Assert.Greater(at - CanyonShape.BridgeLong, CanyonShape.BridgeFrom, "no bridge where riders still fly");
                        Assert.Greater(Math.Abs(at - rockV), CanyonShape.IslandLong + CanyonShape.BridgeLong, "nor over the split rock");
                        Assert.Greater(CanyonShape.DeepAt(in c, at) - CanyonShape.BridgeThick, CanyonShape.BridgeClear);
                    }
                    Assert.GreaterOrEqual(bridges, 1, "a bridge or two");

                    for (double v = 60; v < CanyonShape.RockIn; v += 1)
                    {
                        double middle = CanyonShape.MiddleAt(in c, v);
                        double left = middle - CanyonShape.RockAt(in c, -1, v) + CanyonShape.Guide, right = middle + CanyonShape.RockAt(in c, 1, v) - CanyonShape.Guide;
                        Assert.Greater(right - left, 10, $"seed {seed} at {v}");
                        double half = CanyonShape.IslandAt(v - rockV);
                        if (half > 0) Assert.Greater(Math.Min(rockU - half - left, right - rockU - half), CanyonShape.RoomLeast, $"seed {seed}: past the split rock at {v}");
                    }
                    for (double v = CanyonShape.RockFrom; v < CanyonShape.RockTo - 1; v += 1)
                    {
                        foreach (int side in new[] { -1, 1 })
                        {
                            double turn = side * (CanyonShape.MiddleAt(in c, v + 1) - CanyonShape.MiddleAt(in c, v)) + CanyonShape.RockAt(in c, side, v + 1) - CanyonShape.RockAt(in c, side, v);
                            Assert.Less(Math.Abs(turn), 0.66, $"seed {seed}: the wall on side {side} turns too sharply at {v}");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheCoins_LieOnTheFloor_ClearOfTheRockAndTheLogs()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                foreach (BigRide r in Canyons(seed))
                {
                    CanyonShape.Canyon c = CanyonShape.Of(in r);
                    int coins = 0;
                    double last = 0;
                    for (; CanyonShape.TryCoin(in c, coins, out double u, out double v); coins++)
                    {
                        Assert.IsTrue(CanyonShape.OnFloor(in c, u, v) || v > CanyonShape.RockIn, $"seed {seed}: coin {coins} at {u}, {v}");
                        Assert.AreEqual(u, CanyonShape.NearestFloor(in c, u, v, 1), 1e-9, $"seed {seed}: coin {coins} at {u}, {v} is in the rock");
                        Assert.GreaterOrEqual(v, last, "in order");
                        last = v;
                    }
                    Assert.AreEqual(CanyonShape.Coins, coins);

                    var laid = new List<TerrainFeatures.TrailCoin>();
                    CanyonLayout.CoinsInRect(in r, r.X - 40, r.Z, r.X + 40, r.End, laid);
                    Assert.AreEqual(coins, laid.Count);
                }
            }
        }

        [Test]
        public void TheNearestFloor_IsOnTheFloor_AndLeavesTheRimAlone()
        {
            foreach (BigRide r in Canyons(42).Concat(Canyons(5)))
            {
                CanyonShape.Canyon c = CanyonShape.Of(in r);
                CanyonShape.Island(in c, out double rockU, out double rockV);
                for (double v = 64; v < CanyonShape.RockIn; v += 3)
                {
                    double middle = CanyonShape.MiddleAt(in c, v);
                    for (double off = -14; off <= 14; off += 1)
                    {
                        double u = CanyonShape.NearestFloor(in c, middle + off, v, 1);
                        Assert.IsTrue(CanyonShape.OnFloor(in c, u, v), $"{off} from the middle at {v}");
                        Assert.GreaterOrEqual(Math.Abs(u - rockU), CanyonShape.IslandAt(v - rockV), "not in the split rock");
                    }
                    foreach (double rim in new[] { -34.0, 34 }) Assert.AreEqual(rim, CanyonShape.NearestFloor(in c, rim, v, 1));
                }
            }

            foreach (int seed in new[] { 42, 5 })
            {
                foreach (BigRide r in Canyons(seed))
                {
                    CanyonShape.Canyon c = CanyonShape.Of(in r);
                    double x = r.X + CanyonShape.MiddleAt(in c, 130) + 2;
                    Assert.IsTrue(CanyonLayout.OnFloor(seed, On, x, r.Z + 130, out _));
                    Assert.AreEqual(r.X + CanyonShape.MiddleAt(in c, 190) + 2, CanyonLayout.Along(seed, On, x, r.Z + 130, r.Z + 190), 1e-9);
                    Assert.AreEqual(r.X + 34, CanyonLayout.Along(seed, On, r.X + 34, r.Z + 130, r.Z + 190), 1e-9, "up on the rim");
                    Assert.IsFalse(CanyonLayout.OnFloor(seed, On, r.X, r.Z - 100, out _));
                }
            }
        }
    }
}
