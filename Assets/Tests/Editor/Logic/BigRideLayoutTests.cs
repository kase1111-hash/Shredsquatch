using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The planner of the canyons and the mine shafts: every mountain has its first two where a rider meets them, no two
    /// meet each other or anything else that stands on the mountain, and the ground round them is quiet.
    /// </summary>
    [TestFixture]
    public class BigRideLayoutTests
    {
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();
        private static readonly TerrainFeatureSettings Off = new TerrainFeatureSettings { BigRides = false };
        private static readonly int[] Seeds = { 1, 7, 42, 777, 2026, 31337 };

        private static List<BigRide> All(int seed, double half = 1500)
        {
            var list = new List<BigRide>();
            BigRideLayout.InRect(seed, On, -half, 0, half, 9000, list);
            return list;
        }

        [Test]
        public void EveryMountain_HasACanyonAndAShaft_EarlyOn_NearTheStart()
        {
            int under = 0, near = 0;
            const int seeds = 300;
            for (int seed = 0; seed < seeds; seed++)
            {
                List<int> lanes = Enumerable.Range(-40, 81).Where(lane => BigRideLayout.IsStartLane(seed, On, lane)).ToList();
                bool free = !TerrainFeatures.TryGetChute(seed, On, 0, out _, out _);
                CollectionAssert.AreEqual(free ? new[] { 0 } : new[] { -1, 1 }, lanes.Select(Math.Sign), "the start's own, or one to either side of its chute");
                if (free) under++;
                if (lanes.Min(Math.Abs) <= 1) near++;

                foreach (int lane in lanes)
                {
                    Assert.IsFalse(TerrainFeatures.TryGetChute(seed, On, lane, out _, out _), "no chute runs there");
                    for (int k = 0; k < Math.Abs(lane); k++) Assert.IsTrue(TerrainFeatures.TryGetChute(seed, On, k * Math.Sign(lane), out _, out _), "and no free lane is nearer");

                    var down = new List<BigRide>();
                    for (int slot = BigRideLayout.FirstSlot; slot <= BigRideLayout.LastSlot; slot++)
                    {
                        if (BigRideLayout.TryGet(seed, On, lane, slot, out BigRide r)) down.Add(r);
                    }
                    BigRide canyon = down.First(r => r.Kind == BigRideKind.Canyon), shaft = down.First(r => r.Kind == BigRideKind.MineShaft);
                    Assert.That(canyon.Z, Is.InRange(1300.0, 3200.0), $"seed {seed}");
                    Assert.Less(shaft.Z, 4800, $"seed {seed}");
                    Assert.Greater(shaft.Z, canyon.End, $"seed {seed}: one after the other");
                }
            }
            Assert.That(under / (double)seeds, Is.InRange(0.35, 0.55), "under the start itself wherever it has no chute");
            Assert.Greater(near / (double)seeds, 0.75, "and hardly ever further off than the next lane");
        }

        [Test]
        public void EachStaysInItsCell_OnTheGrid_AboveTheTown()
        {
            int canyons = 0, shafts = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                foreach (BigRide r in All(seed))
                {
                    string what = $"seed {seed}: {r.Kind} at ({r.X}, {r.Z})";
                    Assert.AreEqual(r.Lane, TerrainFeatures.LaneOf(r.X), what);
                    Assert.AreEqual(r.Slot, BigRideLayout.SlotOf(r.Z), what);
                    Assert.AreEqual(0.0, r.X % 4, what);
                    Assert.AreEqual(0.0, r.Z % 4, what);
                    Assert.GreaterOrEqual(r.Z - BigRideLayout.RoomAbove, r.Slot * BigRideLayout.Row, what);
                    Assert.LessOrEqual(r.End + BigRideLayout.RoomBelow, (r.Slot + 1) * BigRideLayout.Row, what);
                    Assert.Less(r.End, 8200, what);
                    Assert.AreEqual(1, Math.Abs(r.Side), what);
                    bool canyon = r.Kind == BigRideKind.Canyon;
                    Assert.AreEqual(canyon ? 560.0 : 330.0, r.Length, what);
                    if (canyon) canyons++;
                    else shafts++;
                    Assert.IsFalse(TerrainFeatures.TryGetChute(seed, On, r.Lane, out _, out _), what);
                }
            }
            Assert.That(canyons / 60.0, Is.InRange(3.0, 14.0), "in the three kilometres round the start");
            Assert.That(shafts / 60.0, Is.InRange(3.0, 14.0));
        }

        [Test]
        public void NothingElse_StandsOnAStrip()
        {
            foreach (int seed in Seeds)
            {
                foreach (BigRide r in All(seed, 900))
                {
                    for (double v = -20; v <= r.Length + 36; v += 14)
                    {
                        for (double u = -r.HalfWidth; u <= r.HalfWidth; u += r.HalfWidth / 4)
                        {
                            double x = r.X + u, z = r.Z + v;
                            string what = $"seed {seed}: {r.Kind} at ({r.X}, {r.Z}), {u} across and {v} down";
                            Assert.IsTrue(BigRideLayout.IsReserved(seed, On, x, z) && TerrainFeatures.IsReserved(seed, On, x, z) && TerrainFeatures.BlocksPark(seed, On, x, z), what);
                            Assert.IsFalse(StructureLayout.IsReserved(seed, On, x, z), "a cabin or a lodge: " + what);
                            Assert.IsFalse(LiftLayout.BlocksPark(seed, On, x, z), "a lift's station or kicker: " + what);
                            Assert.IsFalse(SlalomLayout.IsReserved(seed, On, x, z), "a slalom: " + what);
                            Assert.IsFalse(RailLineLayout.IsReserved(seed, On, x, z), "a long rail: " + what);
                            Assert.IsFalse(CragLayout.IsReserved(seed, On, x, z), "a crag: " + what);
                            Assert.IsFalse(AFrameLayout.IsReserved(seed, On, x, z), "an A-frame: " + what);
                            Assert.IsFalse(SnowBeltLayout.IsReserved(seed, On, x, z), "a snow belt: " + what);
                        }
                    }
                }
            }
        }

        [Test]
        public void NoDrop_SendsARider_OntoAStrip()
        {
            int left = 0, drops = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                List<BigRide> rides = All(seed);
                for (int j = 0; j < 70; j++)
                {
                    for (int i = -4; i <= 4; i++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, On, i, j, out DropFeature d))
                        {
                            if (TerrainFeatures.TryGetDrop(seed, Off, i, j, out _)) left++;
                            continue;
                        }
                        drops++;
                        foreach (BigRide r in rides)
                        {
                            // Everywhere a launch reaches: 45 degrees to either side of the lip's ends
                            for (double u = -d.RunUp - d.Table; u <= d.Landing + d.Runout; u += 4)
                            {
                                double z = d.LipZ + u, half = d.Core + d.Shoulder + Math.Max(0, u);
                                if (z < r.Z || z > r.End) continue;
                                Assert.Greater(Math.Abs(r.X - d.LipX), r.HalfWidth + half, $"seed {seed}: the drop at ({d.LipX:F0}, {d.LipZ:F0}) over the {r.Kind} at ({r.X}, {r.Z})");
                            }
                        }
                    }
                }
            }
            Assert.Greater(left, 0, "some had to go");
            Assert.Less(left, 0.25 * (left + drops), "but no more than a quarter: the strips lie where the drops do, clear of the chutes");
        }

        [Test]
        public void TheGround_IsQuiet_OnAStrip_AndComesBackByDegrees()
        {
            foreach (int seed in Seeds)
            {
                foreach (BigRide r in All(seed, 900))
                {
                    for (double v = 0; v < r.Length; v += 10)
                    {
                        for (double u = -r.HalfWidth; u < r.HalfWidth; u += 6)
                        {
                            Assert.AreEqual(0.0, BigRideLayout.GroundKeep(seed, On, r.X + u, r.Z + v));
                            Assert.AreEqual(BigRideLayout.HeightAt(seed, On, r.X + u, r.Z + v), TerrainFeatures.HeightOffset(seed, On, r.X + u, r.Z + v), 1e-9,
                                $"seed {seed}: something else in the snow {u} across and {v} down the {r.Kind} at ({r.X}, {r.Z})");
                        }
                    }
                    for (double u = 0; u < 143; u += 0.5)
                    {
                        double here = BigRideLayout.GroundKeep(seed, On, r.X + u, r.Z + 100), next = BigRideLayout.GroundKeep(seed, On, r.X + u + 0.5, r.Z + 100);
                        Assert.That(next - here, Is.InRange(0.0, 0.02), $"across {u}");
                    }
                    Assert.AreEqual(1.0, BigRideLayout.GroundKeep(seed, On, r.X + r.HalfWidth + BigRideLayout.FadeBeside, r.Z + 100));
                    Assert.AreEqual(1.0, BigRideLayout.GroundKeep(seed, On, r.X, r.End + BigRideLayout.FadeAlong));
                }
            }
        }

        [Test]
        public void AShaft_IsSolid_AndACanyonOpenGround()
        {
            BigRide shaft = All(42).First(r => r.Kind == BigRideKind.MineShaft), canyon = All(42).First(r => r.Kind == BigRideKind.Canyon);
            double inside = shaft.Z + 230, half = MineMountain.HalfAt(230);     // where the mountain over it is at its widest
            Assert.AreEqual(BigRideLayout.ShaftHalf, half);
            Assert.IsTrue(BigRideLayout.BlocksStone(42, On, shaft.X, inside, 0));
            Assert.IsTrue(BigRideLayout.BlocksStone(42, On, shaft.X + half + 2, inside, 3));
            Assert.IsFalse(BigRideLayout.BlocksStone(42, On, shaft.X + half + 4, inside, 3));
            Assert.IsFalse(BigRideLayout.BlocksStone(42, On, shaft.X + half - 4, shaft.Z + 80, 3), "open snow beside its upper end, which is narrow");
            Assert.IsFalse(BigRideLayout.BlocksStone(42, On, shaft.X, shaft.Z + 10, 1), "its approach is snow");
            Assert.IsFalse(BigRideLayout.BlocksStone(42, On, canyon.X, canyon.Z + 200, 3), "boulders roll through a canyon");
            Assert.IsTrue(BigRideLayout.Blocks(42, On, canyon.X, canyon.Z + 200, 0) && BigRideLayout.Blocks(42, On, shaft.X, inside, 0));

            foreach (double off in new[] { -40.0, -20, -8, -3, 0, 3, 8, 20, 40 })
            {
                double open = BigRideLayout.NearestOpenX(42, On, shaft.X + off, inside);
                Assert.IsFalse(BigRideLayout.BlocksStone(42, On, open, inside, BigRideLayout.ShaftRoom), $"beside it, from {off}");
                Assert.Less(Math.Abs(open - shaft.X), BigRideLayout.ShaftStripHalf);
            }
            double floor = BigRideLayout.NearestOpenX(42, On, canyon.X + 5, canyon.Z + 200);
            Assert.IsTrue(CanyonLayout.OnFloor(42, On, floor, canyon.Z + 200, out _), "on a canyon's floor");
            Assert.AreEqual(floor, BigRideLayout.NearestOpenX(42, On, floor, canyon.Z + 200), "which is as good a place as any");
            Assert.AreEqual(canyon.X + 34, BigRideLayout.NearestOpenX(42, On, canyon.X + 34, canyon.Z + 200), "and so is its rim");
            Assert.AreEqual(12.0, BigRideLayout.NearestOpenX(42, On, 12, 500));
        }

        [Test]
        public void WhoRunsForSomebody_GoesRoundAShaft_OrInAtItsMouth()
        {
            foreach (int seed in Seeds)
            {
                foreach (BigRide r in All(seed).Where(r => r.Kind == BigRideKind.MineShaft))
                {
                    double top = r.Z + BigRideLayout.ShaftFrom, bottom = r.Z + BigRideLayout.ShaftTo;
                    foreach (double from in new[] { -60.0, -20, -5, 0, 5, 20, 60 })
                    {
                        foreach (double to in new[] { -60.0, -20, 0, 20, 60 })
                        {
                            // From above it to somebody below it, a stride at a time
                            double x = r.X + from, z = top - 60;
                            for (int step = 0; step < 900 && z < bottom + 40; step++)
                            {
                                BigRideLayout.TryWayRound(seed, On, x, z, r.X + to, bottom + 60, false, out double toX, out double toZ);
                                double dx = toX - x, dz = toZ - z, d = Math.Sqrt(dx * dx + dz * dz);
                                x += dx / Math.Max(1, d);
                                z += dz / Math.Max(1, d);
                                Assert.IsFalse(BigRideLayout.BlocksStone(seed, On, x, z, 0.5), $"seed {seed}: through the shaft at {x - r.X:F1}, {z - top:F1}, from {from} to {to}");
                            }
                            Assert.GreaterOrEqual(z, bottom + 40, "and gets there");
                        }
                    }

                    // Somebody inside it: in at the mouth from above, and along beside it from further down
                    Assert.IsTrue(BigRideLayout.TryWayRound(seed, On, r.X + 30, top - 30, r.X, top + 50, false, out double mouthX, out double mouthZ));
                    Assert.AreEqual(r.X, mouthX);
                    Assert.AreEqual(top, mouthZ);
                    Assert.IsTrue(BigRideLayout.TryWayRound(seed, On, r.X + 30, top + 20, r.X, top + 50, false, out mouthX, out _));
                    Assert.Greater(mouthX, r.X + MineMountain.HalfAt(74), "level with them, clear of the rock there");
                }

                foreach (BigRide r in All(seed).Where(r => r.Kind == BigRideKind.Canyon))
                {
                    Assert.IsFalse(BigRideLayout.TryWayRound(seed, On, r.X, r.Z - 30, r.X, r.Z + 200, false, out _, out _), "down the canyon after them");
                    Assert.IsTrue(BigRideLayout.TryWayRound(seed, On, r.X + 5, r.Z - 30, r.X + 5, r.Z + 40, true, out double x, out _), "round it by a line of one's own");
                    Assert.Greater(x, r.X + r.HalfWidth);
                }
            }
            Assert.IsFalse(BigRideLayout.TryWayRound(42, Off, 0, 1000, 0, 5000, true, out double sameX, out double sameZ));
            Assert.AreEqual(0, sameX);
            Assert.AreEqual(5000, sameZ);
        }

        [Test]
        public void TheChunks_FindEachStrip_AndLayEachCoinOnce()
        {
            foreach (int seed in Seeds)
            {
                List<BigRide> all = All(seed, 1024);
                var met = new HashSet<int>();
                var whole = new List<TerrainFeatures.TrailCoin>();
                BigRideLayout.CoinsInRect(seed, On, -1024, 0, 1024, 9216, whole);
                int coins = 0;
                for (double z = 0; z < 9216; z += 256)
                {
                    for (double x = -1024; x < 1024; x += 256)
                    {
                        var part = new List<BigRide>();
                        BigRideLayout.InRect(seed, On, x, z, x + 256, z + 256, part);
                        foreach (BigRide r in part) met.Add(r.Lane * 100 + r.Slot);
                        var laid = new List<TerrainFeatures.TrailCoin>();
                        BigRideLayout.CoinsInRect(seed, On, x, z, x + 256, z + 256, laid);
                        coins += laid.Count;
                    }
                }
                CollectionAssert.AreEquivalent(all.Select(r => r.Lane * 100 + r.Slot), met);
                Assert.AreEqual(whole.Count, coins);
                Assert.Greater(coins, 0);
            }
        }

        [Test]
        public void SwitchedOff_NothingIsLeftOfThem()
        {
            var list = new List<BigRide>();
            var coins = new List<TerrainFeatures.TrailCoin>();
            foreach (TerrainFeatureSettings s in new[] { Off, new TerrainFeatureSettings { Enabled = false }, null })
            {
                BigRideLayout.InRect(42, s, -2000, 0, 2000, 9000, list);
                BigRideLayout.CoinsInRect(42, s, -2000, 0, 2000, 9000, coins);
                foreach (BigRide r in All(42))
                {
                    double x = r.X, z = r.Z + 100;
                    Assert.IsFalse(BigRideLayout.TryGet(42, s, r.Lane, r.Slot, out _) || BigRideLayout.Takes(42, s, x, z, 10) || BigRideLayout.Blocks(42, s, x, z, 1));
                    Assert.AreEqual(1.0, BigRideLayout.GroundKeep(42, s, x, z));
                    Assert.AreEqual(0.0, BigRideLayout.HeightAt(42, s, x, z));
                }
            }
            Assert.AreEqual(0, list.Count + coins.Count);
            Assert.IsFalse(BigRideLayout.TryGet(42, On, 0, 0, out _), "nor on the bunny hill");
            Assert.IsFalse(BigRideLayout.TryGet(42, On, 0, 9, out _), "nor in the high country");
        }

        [Test]
        public void ACell_IsTheSame_OnAnyThread_InAnyOrder()
        {
            const int points = 6000;
            double Ask(int k)
            {
                int seed = Seeds[k % Seeds.Length];
                return BigRideLayout.TryGet(seed, On, k * 7 % 61 - 30, k % 10, out BigRide r) ? r.X * 3 + r.Z + r.Id % 97 : -1;
            }
            var alone = new double[points];
            for (int k = 0; k < points; k++) alone[k] = Ask(k);
            var together = new double[points];
            Parallel.For(0, points, k => together[points - 1 - k] = Ask(points - 1 - k));
            CollectionAssert.AreEqual(alone, together);
        }
    }
}
