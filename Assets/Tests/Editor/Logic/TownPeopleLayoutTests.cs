using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The people of Hollypine: the same ones whoever asks, never in a lane, on a ledge's line, over a coin or in
    /// anything solid, all the way along a stroll; every kind of place is used; and an alley's fires bring people
    /// as soon as somebody says where they are.
    /// </summary>
    [TestFixture]
    public class TownPeopleLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 777, 12345, -9001 };

        private AlleyFireSource _fires;

        [SetUp]
        public void SetUp()
        {
            _fires = TownPeopleLayout.AlleyFires;
            TownPeopleLayout.AlleyFires = null;
        }

        [TearDown]
        public void TearDown()
        {
            TownPeopleLayout.AlleyFires = _fires;
        }

        private static List<PersonSpot> Spots(int seed, double x0, double z0, double x1, double z1)
        {
            var spots = new List<PersonSpot>();
            Assert.AreEqual(TownPeopleLayout.SpotsInRect(seed, x0, z0, x1, z1, spots), spots.Count);
            return spots;
        }

        private static List<PersonSpot> Street(int seed, int cycle, int street, out double centre)
        {
            double start = TownLayout.TownStart(cycle);
            centre = TownLayout.StreetCentreX(seed, cycle, street);
            return Spots(seed, centre - 48, start, centre + 48, start + TownLayout.RoadEnd);
        }

        [Test]
        public void EveryKindOfPlace_IsUsed_AndLooksVary()
        {
            foreach (int seed in Seeds)
            {
                List<PersonSpot> spots = Street(seed, 0, 1, out _);
                Assert.That(spots.Count, Is.InRange(70, 140), "seed " + seed);
                foreach (PersonActivity activity in new[] { PersonActivity.Walk, PersonActivity.Cross, PersonActivity.Sit, PersonActivity.Chat, PersonActivity.Keeper, PersonActivity.Stand })
                {
                    Assert.That(spots.Any(s => s.Activity == activity), $"seed {seed}: nobody at {activity}");
                }
                Assert.That(spots.Select(s => s.Look).Distinct().Count(), Is.GreaterThan(12), "seed " + seed);
                Assert.That(spots.Any(s => s.Cast == PersonCast.Kid) && spots.Any(s => s.Cast == PersonCast.Shopkeeper) && spots.Any(s => s.Cast == PersonCast.Town));
                Assert.That(spots.All(s => s.Cast != PersonCast.Lodge));
                Assert.AreEqual(spots.Count, spots.Select(s => s.Key).Distinct().Count(), "everybody has their own number");
                Assert.That(spots.Any(s => s.Activity == PersonActivity.Fire), Is.False, "no fires anybody knows of");
            }
        }

        [Test]
        public void WhoeverAsks_AndHoweverMuch_GetsTheSamePeople()
        {
            double start = TownLayout.TownStart(1), x0 = -60, x1 = 160;
            List<PersonSpot> whole = Spots(42, x0, start, x1, start + 1200);
            var parts = new List<PersonSpot>();
            for (double z = start; z < start + 1200; z += 100)
            {
                for (double x = x0; x < x1; x += 55) TownPeopleLayout.SpotsInRect(42, x, z, x + 55, z + 100, parts);
            }
            Assert.AreEqual(whole.Count, parts.Count);
            foreach (PersonSpot spot in whole)
            {
                PersonSpot same = parts.Single(p => p.Key == spot.Key);
                Assert.AreEqual(spot, same);
            }

            Assert.AreEqual(0, Spots(42, -100, 0, 100, CourseMap.HighCountryZ - 1).Count, "no town, nobody");
            Assert.AreEqual(0, Spots(42, -100, start + TownLayout.RoadEnd + 60, 100, start + TownLayout.RoadEnd + 300).Count);
        }

        [Test]
        public void NobodyIsInTheWay_AnywhereAlongTheirWay()
        {
            var items = new List<TownItem>();
            var coins = new List<TownCoin>();
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    List<PersonSpot> spots = Street(seed, cycle, 0, out double centre);
                    double start = TownLayout.TownStart(cycle);
                    items.Clear();
                    coins.Clear();
                    TownLayout.ItemsInRect(seed, centre - 100, start - 10, centre + 100, start + 1200, items);
                    TownLayout.CoinsInRect(seed, centre - 100, start - 10, centre + 100, start + 1200, coins);
                    foreach (PersonSpot spot in spots)
                    {
                        bool walks = spot.Activity == PersonActivity.Walk || spot.Activity == PersonActivity.Cross;
                        double length = walks ? Math.Abs(spot.WalkToX - spot.X) + Math.Abs(spot.WalkToZ - spot.Z) : 0;
                        for (double s = 0; s <= length; s += 0.5)
                        {
                            double t = length > 0 ? s / length : 0;
                            Check(seed, spot, spot.X + (spot.WalkToX - spot.X) * (walks ? t : 0), spot.Z + (spot.WalkToZ - spot.Z) * (walks ? t : 0), items, coins);
                        }
                        // And nobody hops into anything but empty air, snow or somebody else's sidewalk
                        Assert.GreaterOrEqual(spot.RoomLeft, 0f);
                        Assert.LessOrEqual(spot.RoomRight, PersonRules.HopMost + 1f);
                    }
                }
            }
        }

        private static void Check(int seed, in PersonSpot spot, double x, double z, List<TownItem> items, List<TownCoin> coins)
        {
            string who = $"seed {seed}: {spot.Activity} at {x:0.0}, {z:0.0}";
            if (spot.Activity != PersonActivity.Cross) Assert.IsFalse(TownLayout.InTrafficLane(seed, x, z, 1), who + " in the road");
            foreach (TownCoin coin in coins)
            {
                Assert.GreaterOrEqual(Math.Sqrt((coin.X - x) * (coin.X - x) + (coin.Z - z) * (coin.Z - z)), 1.4, who + " over a coin");
            }

            bool onTerrace = false;
            foreach (TownItem item in items)
            {
                // Their own seat and their own terrace; the snowmen and the tables are shapes to ride through
                if (item.Kind == TownItemKind.Terrace)
                {
                    onTerrace |= Inside(item, x, z, 0);
                    continue;
                }
                if (item.Kind == TownItemKind.Snowman || item.Kind == TownItemKind.GardenSet || item.Kind == TownItemKind.Arch) continue;
                if (item.Kind == TownItemKind.BenchRow && spot.Activity == PersonActivity.Sit) continue;
                double margin = item.Kind == TownItemKind.Ledge ? 1.0 : 0.3;
                Assert.IsFalse(Inside(item, x, z, margin), $"{who} in a {item.Kind}");
            }
            Assert.AreEqual(spot.Raised, onTerrace, who + ": on a terrace");
            if (!spot.Raised && spot.Activity != PersonActivity.Sit && spot.Activity != PersonActivity.Cross) Assert.IsTrue(TownLayout.IsOpenGround(seed, x, z), who + " not on open snow");
        }

        private static bool Inside(in TownItem item, double x, double z, double margin)
        {
            return Math.Abs(x - item.X) < item.Width * 0.5 + margin && Math.Abs(z - item.Z) < item.Length * 0.5 + margin;
        }

        [Test]
        public void Sitters_AreOnTheirBench_FacingTheStreet()
        {
            var items = new List<TownItem>();
            foreach (int seed in Seeds)
            {
                List<PersonSpot> spots = Street(seed, 0, 0, out double centre);
                items.Clear();
                double start = TownLayout.TownStart(0);
                TownLayout.ItemsInRect(seed, centre - 60, start, centre + 60, start + 1200, items);
                foreach (PersonSpot spot in spots.Where(s => s.Activity == PersonActivity.Sit))
                {
                    TownItem row = items.Single(i => i.Kind == TownItemKind.BenchRow && Inside(i, spot.X, spot.Z, 0));
                    // On one bench of the row, not over the gap between two
                    double along = (spot.Z - (row.Z - row.Length * 0.5)) % (TownLayout.BenchLength + TownLayout.BenchGap);
                    Assert.That(along, Is.InRange(0.4, TownLayout.BenchLength - 0.4));
                    Assert.AreEqual((float)TownLayout.BenchHeight, spot.SeatHeight);
                    int way = Math.Sin(spot.Yaw) > 0 ? 1 : -1;
                    Assert.AreEqual(1.0, Math.Abs(Math.Sin(spot.Yaw)), 1e-3);
                    if (row.Side != 0) Assert.AreEqual(-row.Side, way, "their back to the wall");
                    Assert.Greater(way > 0 ? spot.RoomLeft : spot.RoomRight, 1.5f, "over the back is the way out");
                }
            }
        }

        [Test]
        public void AlleyFires_BringPeople_WhoFaceThem_AndKeepOffTheCoins()
        {
            // Made-up fires down the back alley, clear of whatever stands along its walls; the middle one is hard by the line of coins
            TownPeopleLayout.AlleyFires = (seed, minX, minZ, maxX, maxZ, output) =>
            {
                double centre = TownLayout.StreetCentreX(seed, 0, 0), start = TownLayout.TownStart(0);
                for (int b = 0; b < TownLayout.FullBlocks; b++)
                {
                    foreach (double d in new[] { 43.5, 46.0, 52.5 })
                    {
                        var fire = new TownItem { X = centre + d, Z = start + TownLayout.FirstBlock + b * TownLayout.BlockPitch + (d - 40) * 6 + 5 };
                        if (fire.X >= minX && fire.X < maxX && fire.Z >= minZ && fire.Z < maxZ) output.Add(fire);
                    }
                }
            };

            foreach (int seed in Seeds)
            {
                double centre = TownLayout.StreetCentreX(seed, 0, 0), start = TownLayout.TownStart(0);
                var fires = new List<TownItem>();
                TownPeopleLayout.AlleyFires(seed, centre, start, centre + 90, start + 1200, fires);
                List<PersonSpot> warm = Spots(seed, centre, start, centre + 90, start + 1200).Where(s => s.Activity == PersonActivity.Fire).ToList();
                var coins = new List<TownCoin>();
                TownLayout.CoinsInRect(seed, centre, start, centre + 90, start + 1200, coins);
                Assert.That(warm.Count, Is.InRange(fires.Count * 2 - 4, fires.Count * 3));
                foreach (PersonSpot spot in warm)
                {
                    TownItem fire = fires.OrderBy(f => (f.X - spot.X) * (f.X - spot.X) + (f.Z - spot.Z) * (f.Z - spot.Z)).First();
                    double dx = fire.X - spot.X, dz = fire.Z - spot.Z, far = Math.Sqrt(dx * dx + dz * dz);
                    Assert.AreEqual(TownPeopleLayout.FireRing, far, 1e-6);
                    Assert.AreEqual(1.0, (Math.Sin(spot.Yaw) * dx + Math.Cos(spot.Yaw) * dz) / far, 1e-3, "facing it");
                    Assert.IsTrue(TownLayout.IsOpenGround(seed, spot.X, spot.Z));
                    Assert.That(coins.All(c => Math.Sqrt((c.X - spot.X) * (c.X - spot.X) + (c.Z - spot.Z) * (c.Z - spot.Z)) >= TownPeopleLayout.CoinClear - 1e-9));
                    // Nobody hops through the flames
                    if (spot.RoomLeft > 0f && dx < -0.5) Assert.Fail("a hop through the fire");
                    if (spot.RoomRight > 0f && dx > 0.5) Assert.Fail("a hop through the fire");
                }
            }
        }
    }
}
