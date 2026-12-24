using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Hollypine's plan (TownLayout): the streets down the fall line, their mirrored strips, the
    /// shops, terraces, ledges, parked cars, benches and lamps beside them, the plaza, the coins,
    /// the open ground a rider may be put down on and the gondola's station lot. All of it is a
    /// pure function of the seed and the position, owned by exactly one chunk.
    /// </summary>
    [TestFixture]
    public class TownLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Chunk = 256;
        private const double Town0 = 9000;

        private static List<TownItem> Items(int seed, double minX, double minZ, double maxX, double maxZ)
        {
            var items = new List<TownItem>();
            TownLayout.ItemsInRect(seed, minX, minZ, maxX, maxZ, items);
            return items;
        }

        // The rect of chunk (cx, cz), as the terrain lays them out: centred on cx * 256
        private static List<TownItem> ChunkItems(int seed, int cx, int cz)
        {
            double minX = (cx - 0.5) * Chunk, minZ = (cz - 0.5) * Chunk;
            return Items(seed, minX, minZ, minX + Chunk, minZ + Chunk);
        }

        private static double D(int seed, in TownItem item)
        {
            return Math.Abs(item.X - TownLayout.StreetCentreX(seed, item.Cycle, item.Street));
        }

        [Test]
        public void Salts_StayInTheTownBlock()
        {
            var salts = typeof(TownLayout).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(int) && f.Name.StartsWith("Salt", StringComparison.Ordinal))
                .Select(f => (int)f.GetRawConstantValue()).ToList();
            Assert.AreEqual(10, salts.Count);
            Assert.AreEqual(salts.Count, salts.Distinct().Count(), "every town salt is its own");
            foreach (int salt in salts) Assert.That(salt, Is.InRange(180, 189), "the town's salts are 180-189");

            // Nothing else in the game rolls the town's dice. The town's other types (TownTraffic's cars,
            // named Town*) take theirs from the rest of the block, 190-199, each its own.
            var townSalts = new HashSet<int>(salts);
            foreach (Type type in typeof(TownLayout).Assembly.GetTypes())
            {
                if (type == typeof(TownLayout)) continue;
                bool town = type.Name.StartsWith("Town", StringComparison.Ordinal);
                foreach (FieldInfo f in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                {
                    if (!f.IsLiteral || f.FieldType != typeof(int) || !f.Name.StartsWith("Salt", StringComparison.Ordinal)) continue;
                    int value = (int)f.GetRawConstantValue();
                    string name = type.FullName + "." + f.Name + " = " + value;
                    if (town)
                    {
                        Assert.That(value, Is.InRange(190, 199), name + " is outside the town's block");
                        Assert.IsTrue(townSalts.Add(value), name + " is another town salt's");
                        continue;
                    }
                    Assert.That(value < 180 || value > 199, name + " is in the town's block");
                }
            }
        }

        [Test]
        public void Strips_AreMirrored_AndTileTheTown()
        {
            var random = new Random(7);
            foreach (int seed in Seeds)
            {
                for (int i = 0; i < 10000; i++)
                {
                    double z = Town0 + random.NextDouble() * TownLayout.RoadEnd;
                    int street = random.Next(-5, 6);
                    double cx = TownLayout.StreetCentreX(seed, 0, street);
                    double d = random.NextDouble() * 47.9;
                    TownStrip plus = TownLayout.StripAt(seed, cx + d, z, out int k1, out int s1);
                    TownStrip minus = TownLayout.StripAt(seed, cx - d - 1e-6, z, out int k2, out int s2);
                    Assert.AreEqual(plus, minus, "mirrored at d " + d + ", z " + z);
                    Assert.AreEqual(street, k1);
                    Assert.AreEqual(street, k2);
                    Assert.AreEqual(1, s1);
                    Assert.AreEqual(-1, s2);
                    Assert.AreNotEqual(TownStrip.Outside, plus);
                    if (d < TownLayout.LaneOuter) Assert.AreEqual(TownStrip.Lane, plus);
                }

                // Lanes run to RoadEnd only, and nothing is a town outside its span
                double c0 = TownLayout.StreetCentreX(seed, 0, 0);
                Assert.AreEqual(TownStrip.Lane, TownLayout.StripAt(seed, c0, Town0 + TownLayout.RoadEnd - 0.01, out _, out _));
                Assert.AreEqual(TownStrip.Outside, TownLayout.StripAt(seed, c0, Town0 + TownLayout.RoadEnd, out _, out _));
                Assert.AreEqual(TownStrip.Outside, TownLayout.StripAt(seed, c0, Town0 - 0.01, out _, out _));
                Assert.AreEqual(TownStrip.Outside, TownLayout.StripAt(seed, c0, 4000, out _, out _));
                Assert.AreEqual(TownStrip.Outside, TownLayout.StripAt(seed, c0, Town0 + 3000, out _, out _), "the couloir is no town");
                Assert.AreEqual(TownStrip.Lane, TownLayout.StripAt(seed, TownLayout.StreetCentreX(seed, 1, 0), TownLayout.TownStart(1) + 10, out _, out _));
            }
        }

        [Test]
        public void Phase_IsPerCycle_AndStreetsAre96mApart()
        {
            foreach (int seed in Seeds)
            {
                var phases = new HashSet<double>();
                for (int c = 0; c < 6; c++)
                {
                    double p = TownLayout.Phase(seed, c);
                    Assert.That(p, Is.InRange(0.0, TownLayout.StreetSpacing));
                    phases.Add(p);
                    for (int k = -3; k <= 3; k++)
                    {
                        Assert.AreEqual(96.0, TownLayout.StreetCentreX(seed, c, k + 1) - TownLayout.StreetCentreX(seed, c, k), 1e-9);
                        double cx = TownLayout.StreetCentreX(seed, c, k);
                        Assert.AreEqual(k, TownLayout.NearestStreet(seed, c, cx + 47.9));
                        Assert.AreEqual(k, TownLayout.NearestStreet(seed, c, cx - 47.9));
                        Assert.AreEqual(cx + 1.75, TownLayout.LaneCentreX(seed, c, k, 1), 1e-9);
                        Assert.AreEqual(cx - 1.75, TownLayout.LaneCentreX(seed, c, k, -1), 1e-9);
                    }
                }
                Assert.Greater(phases.Count, 3, "each cycle's town is laid out afresh");
            }
        }

        [Test]
        public void Blocks_FollowTheTable()
        {
            Assert.AreEqual(-1, TownLayout.BlockOf(100, out _, out _), "the gate");
            Assert.AreEqual(-1, TownLayout.BlockOf(176, out _, out _), "the first cross street");
            Assert.AreEqual(0, TownLayout.BlockOf(177, out double s, out double e));
            Assert.AreEqual(177, s);
            Assert.AreEqual(318, e);
            Assert.AreEqual(2, TownLayout.BlockOf(600, out s, out e));
            Assert.AreEqual(513, s);
            Assert.AreEqual(4, TownLayout.BlockOf(900, out _, out _));
            Assert.AreEqual(5, TownLayout.BlockOf(1050, out s, out e));
            Assert.AreEqual(1017, s);
            Assert.AreEqual(1100, e);
            Assert.AreEqual(-1, TownLayout.BlockOf(1100, out _, out _), "the tail");
            // Where the traffic's crossings are, 168 m apart for the green wave down the hill
            for (int i = 0; i < TownLayout.Crossings; i++)
            {
                double top = TownLayout.CrossingV(i);
                Assert.AreEqual(150 + 168 * i, top);
                Assert.AreEqual(-1, TownLayout.BlockOf(top + 0.1, out _, out _));
                Assert.AreEqual(i, TownLayout.BlockOf(top + TownLayout.CrossWidth, out s, out _));
                Assert.AreEqual(top + TownLayout.CrossWidth, s);
            }
        }

        [Test]
        public void Crossings_AreClearRoads_WithFourSignalsEach()
        {
            foreach (int seed in Seeds)
            {
                foreach (int k in new[] { -1, 0, 1 })
                {
                    double cx = TownLayout.StreetCentreX(seed, 0, k);
                    List<TownItem> items = Items(seed, cx - 47.9, Town0, cx + 47.9, Town0 + 1200);
                    for (int i = 0; i < TownLayout.Crossings; i++)
                    {
                        double top = Town0 + TownLayout.CrossingV(i);
                        List<TownItem> signals = items.Where(t => t.Kind == TownItemKind.Signal && t.Z > top && t.Z < top + 27).ToList();
                        CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, signals.Select(t => t.Variant));
                        foreach (TownItem t in signals)
                        {
                            StreetSignalHead head = StreetPlans.Town.Head(seed, 0, k, i, t.Variant);
                            Assert.AreEqual(head.PostX, t.X, 1e-9);
                            Assert.AreEqual(head.Z, t.Z, 1e-9);
                            Assert.AreEqual(head.Side, t.Side);
                            Assert.IsFalse(TownLayout.IsOpenGround(seed, t.X, t.Z), "a post is in the way");
                            Assert.IsFalse(TownLayout.InTrafficLane(seed, t.X, t.Z, 0.5));
                        }

                        // From the line above the road to the walk below it, nothing else but what hangs over the street
                        foreach (TownItem t in items.Where(t => t.Kind != TownItemKind.Signal))
                        {
                            bool on = t.Z + t.Length / 2 > top + TownLayout.CrossRoadFrom - 1 && t.Z - t.Length / 2 < top + TownLayout.CrosswalkTo;
                            Assert.IsFalse(on, t.Kind + " on the road across at " + (t.Z - top));
                        }

                        double road = top + (TownLayout.CrossRoadFrom + TownLayout.CrossRoadTo) / 2;
                        Assert.IsTrue(TownLayout.InCrossRoad(road, 0));
                        Assert.IsTrue(TownLayout.InCrossRoad(top + TownLayout.CrossRoadFrom - 0.5, 1));
                        Assert.IsFalse(TownLayout.InCrossRoad(top + TownLayout.CrossRoadFrom - 0.5, 0));
                        Assert.IsFalse(TownLayout.InCrossRoad(top + TownLayout.CrosswalkTo, 0.5));
                        Assert.IsTrue(TownLayout.Blocks(seed, new TerrainFeatureSettings(), cx + 30, road), "no pickup on it");
                        Assert.IsFalse(TownLayout.InCrossRoad(Town0 - 50, 1));
                    }
                }
            }
        }

        [Test]
        public void Items_AreDeterministic_AndOwnedOnce()
        {
            foreach (int seed in Seeds)
            {
                // A 3 x 3 block of chunks over the town, chunk by chunk and all at once
                var byChunk = new List<TownItem>();
                for (int cz = 35; cz <= 37; cz++)
                {
                    for (int cx = -1; cx <= 1; cx++) byChunk.AddRange(ChunkItems(seed, cx, cz));
                }
                List<TownItem> whole = Items(seed, -1.5 * Chunk, 34.5 * Chunk, 1.5 * Chunk, 37.5 * Chunk);
                Assert.Greater(whole.Count, 500);
                Assert.AreEqual(whole.Count, byChunk.Count, "every item is planned by exactly one chunk");

                Func<TownItem, string> key = t => t.Kind + "@" + t.X.ToString("F4") + "," + t.Z.ToString("F4");
                CollectionAssert.AreEquivalent(whole.Select(key).ToList(), byChunk.Select(key).ToList());
                Assert.AreEqual(whole.Count, whole.Select(key).Distinct().Count(), "no item twice");

                // And the same again
                List<TownItem> again = Items(seed, -1.5 * Chunk, 34.5 * Chunk, 1.5 * Chunk, 37.5 * Chunk);
                CollectionAssert.AreEqual(whole.Select(key).ToList(), again.Select(key).ToList());
            }

            // Nothing outside a town
            Assert.AreEqual(0, Items(42, -500, 0, 500, 8990).Count);
            Assert.AreEqual(0, Items(42, -500, 10160, 500, 15270).Count);
        }

        [Test]
        public void Shops_TileEachBlockSide()
        {
            foreach (int seed in Seeds)
            {
                List<TownItem> items = Items(seed, -400, Town0, 400, Town0 + 1200);
                // Away from the rect's edges, where a shop's terrace may fall outside it
                var shops = items.Where(i => i.Kind == TownItemKind.Shop && Math.Abs(i.X) < 340).ToList();
                Assert.Greater(shops.Count, 100);

                foreach (var group in shops.GroupBy(i => (i.Street, i.Side, TownLayout.BlockOf(i.Z - Town0, out _, out _))))
                {
                    int block = group.Key.Item3;
                    Assert.That(block, Is.InRange(0, TownLayout.FullBlocks));
                    Assert.AreNotEqual(TownLayout.PlazaBlock, block, "no shops in the plaza");
                    TownLayout.BlockOf(group.First().Z - Town0, out double b0, out double b1);

                    var row = group.OrderBy(i => i.Z).ToList();
                    double at = Town0 + b0 + 1;
                    foreach (TownItem shop in row)
                    {
                        Assert.AreEqual(at, shop.Z - shop.Length * 0.5, 1e-6, "contiguous frontages");
                        Assert.That(shop.Length, Is.InRange(TownLayout.MinFrontage - 1e-9, TownLayout.MaxFrontage + TownLayout.MinFrontage));
                        at = shop.Z + shop.Length * 0.5;

                        // Each shop has exactly one terrace and one ledge, frontage - 2 long, flush with its uphill end
                        var terraces = items.Where(i => i.Kind == TownItemKind.Terrace && Math.Abs(i.Z - shop.Z) < 1e-6 && i.Street == shop.Street && i.Side == shop.Side).ToList();
                        var ledges = items.Where(i => i.Kind == TownItemKind.Ledge && i.Street == shop.Street && i.Side == shop.Side
                            && Math.Abs(i.Z - i.Length * 0.5 - (shop.Z - shop.Length * 0.5)) < 1e-6).ToList();
                        Assert.AreEqual(1, terraces.Count);
                        Assert.AreEqual(1, ledges.Count);
                        Assert.AreEqual(shop.Length - TownLayout.LedgeGap, ledges[0].Length, 1e-6);
                        Assert.AreEqual(TownLayout.LedgeD, D(seed, ledges[0]), 1e-6);
                    }
                    Assert.AreEqual(Town0 + b1 - 1, at, 1e-6, "the row fills its block side");
                }

                // None at the gate or below the last block
                Assert.IsFalse(shops.Any(s => s.Z - Town0 < TownLayout.FirstBlock || s.Z - Town0 > TownLayout.LastBlockEnd));
            }
        }

        [Test]
        public void Cars_SitInTheParkingStrip_NoseDownhill()
        {
            int cars = 0, slotsSeen = 0;
            foreach (int seed in Seeds)
            {
                List<TownItem> items = Items(seed, -400, Town0, 400, Town0 + 1200);
                var parked = items.Where(i => i.Kind == TownItemKind.ParkedCar || i.Kind == TownItemKind.ParkedVan).ToList();
                cars += parked.Count;

                foreach (TownItem car in parked)
                {
                    double d = D(seed, car);
                    Assert.AreEqual(TownLayout.ParkingCentre, d, 1e-6);
                    Assert.GreaterOrEqual(d - car.Width * 0.5, 3.55);
                    Assert.LessOrEqual(d + car.Width * 0.5, 6.95);
                    Assert.GreaterOrEqual(d - TownLayout.DriftWidth * 0.5, 3.55 - 1e-9, "the drift stays off the lane");
                    Assert.LessOrEqual(d + TownLayout.DriftWidth * 0.5, 6.95 + 1e-9);
                    Assert.Less(car.Length, car.Width * 3, "long along the street: nose downhill");
                    Assert.AreEqual(TownStrip.Parking, TownLayout.StripAt(seed, car.X, car.Z, out _, out _));
                    Assert.That(car.Variant, Is.InRange(0, TownLayout.Paints - 1));
                }

                // Slots never overlap, and a ramp car has an empty slot (room for its drift) uphill
                foreach (var row in parked.GroupBy(i => (i.Street, i.Side)))
                {
                    var ordered = row.OrderBy(i => i.Z).ToList();
                    for (int i = 1; i < ordered.Count; i++)
                    {
                        double gap = ordered[i].Z - ordered[i - 1].Z;
                        Assert.GreaterOrEqual(gap, TownLayout.CarSlot - 1e-6);
                        if (ordered[i].Ramp) Assert.Greater(ordered[i].Z - ordered[i].Length * 0.5 - TownLayout.DriftLength, ordered[i - 1].Z + ordered[i - 1].Length * 0.5, "a drift never runs into the car above");
                        if (gap < TownLayout.CarSlot * 1.5) Assert.IsFalse(ordered[i].Ramp, "no drift behind a car in the next slot up");
                    }
                }

                // Count the slots for the share
                for (int k = -3; k <= 3; k++)
                {
                    for (int b = 0; b <= TownLayout.FullBlocks; b++)
                    {
                        double b0 = TownLayout.FirstBlock + b * TownLayout.BlockPitch;
                        double b1 = b < TownLayout.FullBlocks ? b0 + TownLayout.BlockLength : TownLayout.LastBlockEnd;
                        slotsSeen += 2 * (int)Math.Floor((b1 - b0 - 2 * TownLayout.BlockInset) / TownLayout.CarSlot);
                    }
                }
            }

            // x in [-400, 400) holds about 8.3 streets a seed; count per street over the 7 middle ones
            double share = cars / (slotsSeen * 8.33 / 7.0);
            Assert.That(share, Is.InRange(0.2, 0.3), "about a quarter of the slots are taken");
        }

        [Test]
        public void BenchRows_AreGrindLines()
        {
            foreach (int seed in Seeds)
            {
                List<TownItem> items = Items(seed, -400, Town0, 400, Town0 + 1200);
                var benches = items.Where(i => i.Kind == TownItemKind.BenchRow && i.Side != 0).ToList();
                var lamps = items.Where(i => i.Kind == TownItemKind.Lamp).ToList();
                Assert.Greater(benches.Count, 50);

                foreach (TownItem row in benches)
                {
                    Assert.AreEqual(TownLayout.BenchRowLength, row.Length, 1e-9);
                    Assert.AreEqual(12.0, row.Length, 1e-9);
                    Assert.AreEqual(TownLayout.FurnitureD, D(seed, row), 1e-6);
                    int block = TownLayout.BlockOf(row.Z - Town0, out double b0, out double b1);
                    Assert.GreaterOrEqual(block, 0);
                    Assert.GreaterOrEqual(row.Z - row.Length * 0.5, Town0 + b0);
                    Assert.LessOrEqual(row.Z + row.Length * 0.5, Town0 + b1);
                    Assert.IsFalse(lamps.Any(l => l.Street == row.Street && l.Side == row.Side && Math.Abs(l.Z - row.Z) < row.Length * 0.5 + 0.5), "no lamp on the deck line");
                }
            }
        }

        [Test]
        public void Plaza_IsBlockTwo()
        {
            foreach (int seed in Seeds)
            {
                List<TownItem> items = Items(seed, -400, Town0, 400, Town0 + 1200);
                var trees = items.Where(i => i.Kind == TownItemKind.PlazaTree).ToList();
                Assert.Greater(trees.Count, 5);
                foreach (TownItem tree in trees)
                {
                    TownLayout.BlockOf(tree.Z - Town0, out double b0, out double b1);
                    Assert.AreEqual(TownLayout.PlazaBlock, TownLayout.BlockOf(tree.Z - Town0, out _, out _));
                    Assert.AreEqual(Town0 + (b0 + b1) * 0.5, tree.Z, 1e-6, "at the block's middle");
                    Assert.AreEqual(48.0, tree.X - TownLayout.StreetCentreX(seed, 0, tree.Street), 1e-6, "in the back lane's centre");
                    Assert.AreEqual(1, trees.Count(t => Math.Abs(t.X - tree.X) < 1), "one tree per back lane");

                    // Nothing solid within 8 m
                    foreach (TownItem other in items)
                    {
                        if (other.Kind == TownItemKind.PlazaTree) continue;
                        bool solid = other.Kind == TownItemKind.Shop || other.Kind == TownItemKind.ParkedCar || other.Kind == TownItemKind.ParkedVan
                            || other.Kind == TownItemKind.Bandstand || other.Kind == TownItemKind.Terrace;
                        if (!solid) continue;
                        double dx = other.X - tree.X, dz = other.Z - tree.Z;
                        Assert.Greater(Math.Sqrt(dx * dx + dz * dz), 8.0, other.Kind + " by the tree");
                    }
                }
            }
        }

        [Test]
        public void Reserved_CoversTheTown_AndNothingElse()
        {
            var on = new TerrainFeatureSettings();
            var off = new TerrainFeatureSettings { Sections = false };
            var disabled = new TerrainFeatureSettings { Enabled = false };
            foreach (int seed in Seeds)
            {
                for (int c = 0; c < 3; c++)
                {
                    double start = TownLayout.TownStart(c);
                    foreach (double x in new[] { -300.0, 0, 41.5, 250 })
                    {
                        for (double v = 0; v < TownLayout.RoadEnd; v += 7.3) Assert.IsTrue(TownLayout.IsReserved(seed, on, x, start + v));
                        Assert.IsFalse(TownLayout.IsReserved(seed, on, x, start - 1));
                        Assert.IsFalse(TownLayout.IsReserved(seed, on, x, start + TownLayout.RoadEnd));
                        Assert.IsFalse(TownLayout.IsReserved(seed, off, x, start + 500));
                        Assert.IsFalse(TownLayout.IsReserved(seed, disabled, x, start + 500));
                        Assert.IsFalse(TownLayout.IsReserved(seed, null, x, start + 500));
                        Assert.IsFalse(TownLayout.Blocks(seed, off, x, start + 500));
                    }
                }
                Assert.IsFalse(TownLayout.IsReserved(seed, on, 0, 5000));

                // TerrainFeatures keeps everything else off the town
                Assert.IsTrue(TerrainFeatures.IsReserved(seed, on, 10, Town0 + 400));
            }
        }

        [Test]
        public void SafeX_IsOpenGround_AndNeverALane()
        {
            var random = new Random(11);
            foreach (int seed in Seeds)
            {
                for (int i = 0; i < 20000; i++)
                {
                    double x = random.NextDouble() * 1200 - 600;
                    double z = Town0 + random.NextDouble() * TownLayout.RoadEnd;
                    double safe = TownLayout.NearestSafeX(seed, x, z);
                    Assert.IsTrue(TownLayout.IsOpenGround(seed, safe, z), "x " + x + " z " + z + " -> " + safe);
                    Assert.AreNotEqual(TownStrip.Lane, TownLayout.StripAt(seed, safe, z, out _, out _));
                    Assert.IsFalse(TownLayout.InTrafficLane(seed, safe, z, 0));
                    Assert.LessOrEqual(Math.Abs(safe - x), 48.0 + 1e-9);
                    if (TownLayout.IsOpenGround(seed, x, z)) Assert.AreEqual(x, safe, "open ground stays where it is");
                }

                // Outside a town everything is open and nothing moves
                Assert.IsTrue(TownLayout.IsOpenGround(seed, 3, 5000));
                Assert.AreEqual(3.0, TownLayout.NearestSafeX(seed, 3, 5000));
            }
        }

        [Test]
        public void EveryStreetCell_HasSafeGroundWithin8m()
        {
            // A crash in the street gets the rider up on the kerb, the sidewalk or an empty slot,
            // never through a shop front to a back lane
            foreach (int seed in Seeds)
            {
                for (int k = -2; k <= 2; k++)
                {
                    double cx = TownLayout.StreetCentreX(seed, 0, k);
                    for (double v = 0; v < TownLayout.RoadEnd; v += 0.5)
                    {
                        for (double d = -11.1; d <= 11.1; d += 0.3)
                        {
                            double x = cx + d, z = Town0 + v;
                            TownStrip strip = TownLayout.StripAt(seed, x, z, out _, out _);
                            if (strip != TownStrip.Lane && strip != TownStrip.Parking && strip != TownStrip.Kerb && strip != TownStrip.Sidewalk) continue;
                            double safe = TownLayout.NearestSafeX(seed, x, z);
                            Assert.LessOrEqual(Math.Abs(safe - x), 8.0, strip + " at v " + v + ", d " + d);
                        }
                    }
                }
            }
        }

        [Test]
        public void OpenGround_KeepsOffSolids()
        {
            foreach (int seed in Seeds)
            {
                List<TownItem> items = Items(seed, -300, Town0, 300, Town0 + 1200);
                foreach (TownItem item in items)
                {
                    bool solid = item.Kind == TownItemKind.Shop || item.Kind == TownItemKind.Terrace || item.Kind == TownItemKind.ParkedCar
                        || item.Kind == TownItemKind.ParkedVan || item.Kind == TownItemKind.PlazaTree || item.Kind == TownItemKind.Bandstand
                        || item.Kind == TownItemKind.RoofRamp;
                    if (!solid) continue;
                    Assert.IsFalse(TownLayout.IsOpenGround(seed, item.X, item.Z), item.Kind + " is not open ground");
                    Assert.IsTrue(TownLayout.Blocks(seed, new TerrainFeatureSettings(), item.X, item.Z), item.Kind + " blocks pickups");
                }
                foreach (TownItem bench in items.Where(i => i.Kind == TownItemKind.BenchRow && i.Side != 0))
                {
                    Assert.IsFalse(TownLayout.IsOpenGround(seed, bench.X, bench.Z), "a bench row is furniture");
                }
            }
        }

        [Test]
        public void StationLot_IsClear()
        {
            foreach (int seed in Seeds)
            {
                for (int c = 0; c < 3; c++)
                {
                    double near = 37.0 + 50 * c;
                    Assert.IsTrue(TownLayout.TryGetStationLot(seed, c, near, out double lx, out double lz, out double hx, out double hz));
                    Assert.AreEqual(TownLayout.LotHalfX, hx);
                    Assert.AreEqual(40.0, hz);
                    Assert.AreEqual(TownLayout.TownStart(c) + 70, lz, 1e-9);
                    Assert.LessOrEqual(Math.Abs(lx - near), 48.0);
                    Assert.AreEqual(TownStrip.Gate, TownLayout.StripAt(seed, lx, lz, out _, out _));

                    List<TownItem> items = Items(seed, lx - 200, lz - 200, lx + 200, lz + 200);
                    Assert.IsFalse(items.Any(i => Math.Abs(i.X - lx) < hx + i.Width * 0.5 && Math.Abs(i.Z - lz) < hz + i.Length * 0.5), "the lot is kept clear");
                    for (double x = lx - hx; x <= lx + hx; x += 2)
                    {
                        for (double z = lz - hz; z <= lz + hz; z += 4) Assert.IsTrue(TownLayout.IsOpenGround(seed, x, z));
                    }
                }
                Assert.IsFalse(TownLayout.TryGetStationLot(seed, -1, 0, out _, out _, out _, out _));
            }
        }

        [Test]
        public void Packed_IsOneOnLanesAndSidewalks_ZeroInBackLanes()
        {
            var s = new TerrainFeatureSettings();
            foreach (int seed in Seeds)
            {
                double cx = TownLayout.StreetCentreX(seed, 0, 0);
                double z = Town0 + 250;    // block 0
                Assert.AreEqual(1.0, TownLayout.Packed(seed, cx + 1, z));
                Assert.AreEqual(1.0, TownLayout.Packed(seed, cx - 5, z));
                Assert.AreEqual(1.0, TownLayout.Packed(seed, cx + 9, z));
                Assert.AreEqual(0.0, TownLayout.Packed(seed, cx + 48, z));
                Assert.AreEqual(0.0, TownLayout.Packed(seed, cx + 20, z));
                Assert.AreEqual(1.0, TownLayout.Packed(seed, cx + 30, Town0 + 160), "the cross street");
                Assert.AreEqual(0.6, TownLayout.Packed(seed, cx + 30, Town0 + 600), "the plaza");
                Assert.AreEqual(0.6, TownLayout.Packed(seed, cx + 30, Town0 + 50), "the gate");
                Assert.AreEqual(0.0, TownLayout.Packed(seed, cx + 1, 5000));

                // The ground tint packs the snow there too
                Assert.AreEqual(1.0, GroundTint.Groomed(seed, s, cx + 1, z), 1e-9);
                Assert.AreEqual(1.0, GroundTint.Groomed(seed, s, cx + 9, z), 1e-9);
            }
        }

        [Test]
        public void Coins_StayOffSolidsAndLanes()
        {
            foreach (int seed in Seeds)
            {
                var coins = new List<TownCoin>();
                TownLayout.CoinsInRect(seed, -400, Town0, 400, Town0 + 1200, coins);
                Assert.Greater(coins.Count, 50);
                Assert.IsTrue(coins.Any(c => c.Lift > 0), "some over the benches");
                Assert.IsTrue(coins.Any(c => c.Lift == 0), "some down the back lanes");
                foreach (TownCoin coin in coins)
                {
                    TownStrip strip = TownLayout.StripAt(seed, coin.X, coin.Z, out _, out _);
                    Assert.That(strip, Is.Not.EqualTo(TownStrip.Lane).And.Not.EqualTo(TownStrip.Shop).And.Not.EqualTo(TownStrip.Terrace)
                        .And.Not.EqualTo(TownStrip.Wall).And.Not.EqualTo(TownStrip.Parking).And.Not.EqualTo(TownStrip.Outside));
                    if (coin.Lift == 0) Assert.IsTrue(TownLayout.IsOpenGround(seed, coin.X, coin.Z));
                }

                // Owned once, chunk by chunk
                var byChunk = new List<TownCoin>();
                for (int cz = 35; cz <= 39; cz++)
                {
                    for (int cx = -2; cx <= 1; cx++)
                    {
                        double minX = (cx - 0.5) * Chunk, minZ = (cz - 0.5) * Chunk;
                        TownLayout.CoinsInRect(seed, minX, minZ, minX + Chunk, minZ + Chunk, byChunk);
                    }
                }
                var whole = new List<TownCoin>();
                TownLayout.CoinsInRect(seed, -2.5 * Chunk, 34.5 * Chunk, 1.5 * Chunk, 39.5 * Chunk, whole);
                Assert.AreEqual(whole.Count, byChunk.Count);
            }
        }

        /// <summary>The colliders a chunk's town is built with (TownBuilder): shops, terraces, ledge and bench lines, cars (body, roof), arch posts, boards, tree trunk, bandstand, a box for each part of what stands in an alley and a zone for each kicker there.</summary>
        public static int Colliders(List<TownItem> items)
        {
            int count = 0;
            foreach (TownItem i in items)
            {
                switch (i.Kind)
                {
                    case TownItemKind.Shop:
                    case TownItemKind.Terrace:
                    case TownItemKind.Ledge:
                    case TownItemKind.BenchRow:
                    case TownItemKind.WelcomeBoard:
                    case TownItemKind.PlazaTree:
                    case TownItemKind.Bandstand:
                        count++;
                        break;
                    case TownItemKind.ParkedCar:
                    case TownItemKind.ParkedVan:
                        count += 2;
                        break;
                    case TownItemKind.Arch:
                        count += 2;
                        break;
                    default:
                        count += TownArt.AlleyParts(i) + (TownAlley.IsAlley(i.Kind) && i.Ramp ? 1 : 0);
                        break;
                }
            }
            return count;
        }

        [Test]
        public void PerChunk_StaysInsideItsCounts()
        {
            int worstShops = 0, worstCars = 0, worstBenches = 0, worstColliders = 0;
            foreach (int seed in Seeds)
            {
                for (int cz = 36; cz <= 39; cz++)
                {
                    for (int cx = -4; cx <= 4; cx++)
                    {
                        List<TownItem> items = ChunkItems(seed, cx, cz);
                        worstShops = Math.Max(worstShops, items.Count(i => i.Kind == TownItemKind.Shop));
                        worstCars = Math.Max(worstCars, items.Count(i => i.Kind == TownItemKind.ParkedCar || i.Kind == TownItemKind.ParkedVan));
                        worstBenches = Math.Max(worstBenches, items.Count(i => i.Kind == TownItemKind.BenchRow));
                        worstColliders = Math.Max(worstColliders, Colliders(items));
                    }
                }
            }
            // The last row (39) is the fullest: two ends of blocks and no plaza
            Assert.LessOrEqual(worstShops, 84);
            string worst = $"cars {worstCars} benches {worstBenches} colliders {worstColliders}";
            Assert.LessOrEqual(worstCars, 75, worst);
            Assert.LessOrEqual(worstBenches, 55, worst);
            Assert.LessOrEqual(worstColliders, 560, worst);
            Assert.Greater(worstShops, 30, "a full town chunk is a town");
        }
    }
}
