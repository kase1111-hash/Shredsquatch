using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Hollypine's back alleys (TownAlley): every block of shops is dressed, each with its own mix; a lane
    /// 13 m wide stays open down the middle; nothing stands in anything else, in the cross streets, the
    /// plaza or the gate; there is room to stand round every fire and to ride at every kicker; and what
    /// the rest of the game asks (open ground, safe lines, coins, the barrels' places) knows what is there.
    /// Its look (TownArt.Alley) stays inside the ground each thing is planned on, at the height that is ridden.
    /// </summary>
    [TestFixture]
    public class TownAlleyTests
    {
        private static readonly int[] Seeds = { 42, 7, 90210 };
        private static readonly int[] ShopBlocks = { 0, 1, 3, 4, 5 };

        private struct Alley
        {
            public int Seed, Cycle, Street, Block;
            public double X, Z0, Z1;
            public List<TownItem> Items;

            public override string ToString() => $"seed {Seed} cycle {Cycle} alley {Street} block {Block}";
        }

        // The blocks of alleys -2 to 2 with all that is in them
        private static IEnumerable<Alley> Alleys()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (int k = -2; k <= 2; k++)
                    {
                        foreach (int b in ShopBlocks)
                        {
                            double b0 = TownLayout.FirstBlock + b * TownLayout.BlockPitch;
                            double b1 = b < TownLayout.FullBlocks ? b0 + TownLayout.BlockLength : TownLayout.LastBlockEnd;
                            var a = new Alley
                            {
                                Seed = seed, Cycle = cycle, Street = k, Block = b, X = TownAlley.CentreX(seed, cycle, k),
                                Z0 = TownLayout.TownStart(cycle) + b0, Z1 = TownLayout.TownStart(cycle) + b1, Items = new List<TownItem>()
                            };
                            TownAlley.ItemsInRect(seed, a.X - TownAlley.WallU, a.Z0, a.X + TownAlley.WallU, a.Z1, a.Items);
                            yield return a;
                        }
                    }
                }
            }
        }

        private static string Say(in Alley a, in TownItem i) => $"{a}: {i.Kind} at u {i.X - a.X:F1} v {i.Z - a.Z0:F1}";

        [Test]
        public void TheMiddle_IsAlwaysOpen_13mWide()
        {
            Assert.AreEqual(6.5, TownAlley.ClearHalf);
            foreach (Alley a in Alleys())
            {
                foreach (TownItem i in a.Items)
                {
                    if (i.Kind == TownItemKind.AlleyLights) continue;
                    TownAlley.Footprint(i, out double x0, out double x1, out double z0, out double z1);
                    double near = Math.Min(Math.Abs(x0 - a.X), Math.Abs(x1 - a.X)), far = Math.Max(Math.Abs(x0 - a.X), Math.Abs(x1 - a.X));
                    Assert.Greater((x0 - a.X) * (x1 - a.X), 0, Say(a, i) + " is on one side");
                    Assert.GreaterOrEqual(near, TownAlley.MiddleFrom, Say(a, i));
                    Assert.LessOrEqual(far, TownAlley.StripTo + 1e-9, Say(a, i) + " is clear of the wall");
                    Assert.GreaterOrEqual(z0, a.Z0 + TownAlley.EndClear, Say(a, i) + " is clear of the cross street uphill");
                    Assert.LessOrEqual(z1, a.Z1 - TownAlley.EndClear, Say(a, i) + " is clear of the cross street downhill");
                }
            }
            Assert.Greater(TownAlley.MiddleFrom, TownAlley.ClearHalf + 1);
            Assert.Greater(TownAlley.LightsHeight - TownAlley.LightsSag, 5f, "a rider goes under the lights");
        }

        [Test]
        public void NothingStandsInAnythingElse()
        {
            var lamps = new List<TownItem>();
            foreach (Alley a in Alleys())
            {
                lamps.Clear();
                TownLayout.ItemsInRect(a.Seed, a.X - TownAlley.WallU, a.Z0, a.X + TownAlley.WallU, a.Z1, lamps);
                List<TownItem> all = a.Items.Where(i => i.Kind != TownItemKind.AlleyLights)
                    .Concat(lamps.Where(i => i.Kind == TownItemKind.BackLamp)).ToList();
                for (int i = 0; i < all.Count; i++)
                {
                    TownAlley.Footprint(all[i], out double ax0, out double ax1, out double az0, out double az1);
                    for (int j = i + 1; j < all.Count; j++)
                    {
                        TownAlley.Footprint(all[j], out double bx0, out double bx1, out double bz0, out double bz1);
                        bool apart = ax1 <= bx0 || bx1 <= ax0 || az1 <= bz0 || bz1 <= az0;
                        Assert.IsTrue(apart, Say(a, all[i]) + " and " + Say(a, all[j]));
                    }
                }
            }
        }

        [Test]
        public void ThereIsRoom_RoundEveryFire_AndInFrontOfEveryKicker()
        {
            int fires = 0, kickers = 0;
            foreach (Alley a in Alleys())
            {
                foreach (TownItem i in a.Items)
                {
                    if (i.Kind == TownItemKind.Barrel)
                    {
                        fires++;
                        foreach (TownItem o in a.Items)
                        {
                            if (o.Kind == TownItemKind.AlleyLights || (o.Kind == i.Kind && o.X == i.X && o.Z == i.Z)) continue;
                            TownAlley.Footprint(o, out double x0, out double x1, out double z0, out double z1);
                            double dx = Math.Max(0, Math.Max(x0 - i.X, i.X - x1)), dz = Math.Max(0, Math.Max(z0 - i.Z, i.Z - z1));
                            Assert.GreaterOrEqual(Math.Sqrt(dx * dx + dz * dz), TownAlley.BarrelRoom, Say(a, i) + " has room but for " + Say(a, o));
                        }
                    }
                    if (!i.Ramp) continue;

                    kickers++;
                    TownAlley.Footprint(i, out double kx0, out double kx1, out double entry, out double end);
                    foreach (TownItem o in a.Items)
                    {
                        if (o.Kind == TownItemKind.AlleyLights || (o.X == i.X && o.Z == i.Z)) continue;
                        TownAlley.Footprint(o, out double x0, out double x1, out double z0, out double z1);
                        if (x1 <= kx0 || x0 >= kx1) continue;
                        Assert.IsTrue(z1 < entry - 6 || z0 > end + 6, Say(a, i) + ": six metres to ride at it and to come down, but for " + Say(a, o));
                    }
                }
            }
            Assert.Greater(fires, 400);
            Assert.Greater(kickers, 200);
        }

        [Test]
        public void EveryBlock_IsDressed_InItsOwnWay()
        {
            var kinds = new Dictionary<TownItemKind, int>();
            int lit = 0, blocks = 0;
            foreach (Alley a in Alleys())
            {
                blocks++;
                bool half = a.Block == TownLayout.FullBlocks;
                List<TownItem> standing = a.Items.Where(i => i.Kind != TownItemKind.AlleyLights).ToList();
                Assert.GreaterOrEqual(standing.Count, half ? 14 : 28, a + " is dressed");
                Assert.LessOrEqual(standing.Count, half ? 45 : 65, a.ToString());
                foreach (int side in new[] { -1, 1 })
                {
                    Assert.IsTrue(standing.Any(i => i.Side == side && i.Kind == TownItemKind.Barrel), a + ": a fire along each wall");
                    Assert.IsTrue(standing.Any(i => i.Side == side && i.Kind == TownItemKind.Dumpster), a + ": a dumpster along each wall");
                    Assert.IsTrue(standing.All(i => i.Side == Math.Sign(i.X - a.X)), a + ": Side says which wall");

                    // Never a long bare stretch of wall
                    var along = standing.Where(i => i.Side == side).Select(i => i.Z).Concat(new[] { a.Z0, a.Z1 }).OrderBy(z => z).ToList();
                    for (int i = 1; i < along.Count; i++) Assert.Less(along[i] - along[i - 1], 52, a + ": a bare stretch");
                }
                Assert.GreaterOrEqual(standing.Select(i => i.Kind).Distinct().Count(), half ? 4 : 5, a + ": more than a few kinds");
                foreach (TownItem i in a.Items) kinds[i.Kind] = kinds.TryGetValue(i.Kind, out int n) ? n + 1 : 1;
                if (a.Items.Any(i => i.Kind == TownItemKind.AlleyLights)) lit++;

                if (a.Block > 0)
                {
                    Assert.AreNotEqual(TownAlley.ThemeOf(a.Seed, a.Cycle, a.Street, a.Block - 1), TownAlley.ThemeOf(a.Seed, a.Cycle, a.Street, a.Block), a + ": not the one before again");
                }
            }
            for (TownItemKind kind = TownItemKind.Dumpster; kind <= TownItemKind.AlleyLights; kind++) Assert.IsTrue(kinds.ContainsKey(kind), kind + " is somewhere");
            Assert.That(kinds[TownItemKind.ParkedPlow], Is.InRange(blocks / 5, blocks / 2), "a plow now and then");
            Assert.Greater(lit, blocks * 9 / 10, "nearly every block has its lights");
        }

        [Test]
        public void TheTown_PlansIt_OnceAndTheSameEveryTime()
        {
            foreach (int seed in Seeds)
            {
                double start = TownLayout.TownStart(0), end = start + TownLayout.RoadEnd;
                var town = new List<TownItem>();
                TownLayout.ItemsInRect(seed, -200, start, 200, end, town);
                List<TownItem> planned = town.Where(i => TownAlley.IsAlley(i.Kind)).ToList();
                Assert.Greater(planned.Count, 400);

                // On its own, whole and in pieces, it is the same
                var alone = new List<TownItem>();
                TownAlley.ItemsInRect(seed, -200, start, 200, end, alone);
                var pieces = new List<TownItem>();
                for (double x = -200; x < 200; x += 100)
                {
                    for (double z = start; z < end; z += (end - start) / 7) TownAlley.ItemsInRect(seed, x, z, x + 100, Math.Min(end, z + (end - start) / 7), pieces);
                }
                foreach (List<TownItem> other in new[] { alone, pieces })
                {
                    CollectionAssert.AreEquivalent(planned.Select(Key), other.Select(Key));
                }
                Assert.AreEqual(planned.Count, planned.Select(Key).Distinct().Count(), "nothing twice");

                // Nothing in the gate, the plaza or the tail
                foreach (TownItem i in planned)
                {
                    int block = TownLayout.BlockOf(i.Z - start, out _, out _);
                    Assert.IsTrue(block >= 0 && block != TownLayout.PlazaBlock, i.Kind + " at v " + (i.Z - start));
                }
            }
        }

        private static string Key(TownItem i) => $"{i.Kind} {i.X:F4} {i.Z:F4} {i.Side} {i.Variant} {i.Ramp}";

        [Test]
        public void BarrelsInRect_GivesTheFires_AndNothingElse()
        {
            foreach (int seed in Seeds)
            {
                double start = TownLayout.TownStart(0);
                var town = new List<TownItem>();
                TownLayout.ItemsInRect(seed, -150, start + 100, 170, start + 700, town);

                var kept = new TownItem { Kind = TownItemKind.Snowman, X = 1 };
                var barrels = new List<TownItem> { kept };
                TownAlley.BarrelsInRect(seed, -150, start + 100, 170, start + 700, barrels);
                Assert.AreEqual(TownItemKind.Snowman, barrels[0].Kind, "appended to what was there");
                CollectionAssert.AreEqual(town.Where(i => i.Kind == TownItemKind.Barrel).Select(Key).OrderBy(k => k), barrels.Skip(1).Select(Key).OrderBy(k => k));
                Assert.Greater(barrels.Count, 20);
            }
            var none = new List<TownItem>();
            TownAlley.BarrelsInRect(42, -200, 0, 200, 8900, none);
            Assert.AreEqual(0, none.Count, "no town, no fires");
            Assert.DoesNotThrow(() => TownAlley.BarrelsInRect(42, -200, 9000, 200, 9500, null));
        }

        [Test]
        public void Blocks_AndOpenGround_KnowEverythingThatStandsThere()
        {
            var random = new Random(5);
            int inside = 0, open = 0;
            foreach (Alley a in Alleys())
            {
                for (int n = 0; n < 150; n++)
                {
                    double x = a.X + (random.NextDouble() - 0.5) * 2 * TownAlley.WallU, z = a.Z0 + random.NextDouble() * (a.Z1 - a.Z0);
                    foreach (double margin in new[] { 0.0, TownLayout.AlleyClear, 2.0 })
                    {
                        bool expected = false;
                        foreach (TownItem i in a.Items)
                        {
                            if (i.Kind == TownItemKind.AlleyLights) continue;
                            TownAlley.Footprint(i, out double x0, out double x1, out double z0, out double z1);
                            expected |= x > x0 - margin && x < x1 + margin && z > z0 - margin && z < z1 + margin;
                        }
                        Assert.AreEqual(expected, TownAlley.Blocks(a.Seed, x, z, margin), $"{a} at u {x - a.X:F2} v {z - a.Z0:F2} margin {margin}");
                        if (margin != TownLayout.AlleyClear) continue;

                        if (TownLayout.StripAt(a.Seed, x, z, out _, out _) != TownStrip.BackLane) continue;
                        Assert.AreEqual(!expected, TownLayout.IsOpenGround(a.Seed, x, z), a.ToString());
                        if (expected) inside++;
                        else open++;
                    }

                    double safe = TownLayout.NearestSafeX(a.Seed, x, z);
                    Assert.IsTrue(TownLayout.IsOpenGround(a.Seed, safe, z), $"{a}: put down at u {safe - a.X:F2} v {z - a.Z0:F2}");
                    Assert.Less(Math.Abs(safe - x), 10.5, "from anywhere in an alley, the open middle is near");
                }
            }
            Assert.Greater(inside, 1000);
            Assert.Greater(open, 5000);
        }

        [Test]
        public void TheCoins_RunDownTheOpenMiddle()
        {
            var coins = new List<TownCoin>();
            foreach (Alley a in Alleys())
            {
                coins.Clear();
                TownLayout.CoinsInRect(a.Seed, a.X - TownAlley.WallU, a.Z0, a.X + TownAlley.WallU, a.Z1, coins);
                foreach (TownCoin c in coins) Assert.IsFalse(TownAlley.Blocks(a.Seed, c.X, c.Z, 2.0), $"{a}: a coin at u {c.X - a.X:F1}");
            }
        }

        #region Its look

        private static float Slope(double x, double z) => (float)(-(z - 9200) * 0.2);

        [Test]
        public void EachThing_IsDrawnWhereItStands_AsHighAsItIsRidden()
        {
            foreach (Alley a in Alleys().Take(25))
            {
                foreach (TownItem i in a.Items)
                {
                    foreach (bool light in new[] { false, true })
                    {
                        TownArt.BuildChunk(a.Seed, new List<TownItem> { i }, a.X, a.Z0, (x, z) => 0f, light, out ArtModel solids, out ArtModel flat, out _, 40);
                        // The road across above the alley is in the same patch of snow
                        solids.Parts.RemoveAll(p => p.Name == "Ruts");
                        flat.Parts.RemoveAll(p => p.Name == "Ruts");
                        int triangles = solids.TriangleCount + flat.TriangleCount;
                        string what = Say(a, i) + (light ? " (Light)" : "");
                        Assert.Greater(triangles, 0, what);
                        Assert.LessOrEqual(triangles, light ? 72 : 130, what + " is cheap");
                        if (i.Kind == TownItemKind.AlleyLights) continue;

                        List<Vec3> points = solids.Parts.Concat(flat.Parts).SelectMany(p => p.Vertices).ToList();
                        TownAlley.Footprint(i, out double x0, out double x1, out double z0, out double z1);
                        Assert.GreaterOrEqual(points.Min(p => p.X), x0 - a.X - 0.15, what);
                        Assert.LessOrEqual(points.Max(p => p.X), x1 - a.X + 0.15, what);
                        Assert.GreaterOrEqual(points.Min(p => p.Z), z0 - a.Z0 - 0.15, what);
                        Assert.LessOrEqual(points.Max(p => p.Z), z1 - a.Z0 + 0.15, what);

                        // A board lands on what is seen
                        float ridden = float.MinValue;
                        for (int part = 0; part < TownArt.AlleyParts(i); part++)
                        {
                            TownArt.AlleyPart p = TownArt.AlleyPartOf(i, part);
                            Assert.Greater(p.X1 - p.X0, 0.25f, what);
                            Assert.Greater(p.Z1 - p.Z0, 0.25f, what);
                            Assert.Greater(Math.Min(p.Rear, p.Front), 0.3f, what + ": there is a body under what is ridden");
                            if (p.Ridden) ridden = Math.Max(ridden, Math.Max(p.Rear, p.Front));
                        }
                        if (ridden > 0 && !i.Ramp && i.Kind != TownItemKind.Barrel) Assert.AreEqual(ridden, points.Max(p => p.Y), 0.12f, what);
                    }
                }
            }
        }

        [Test]
        public void Kickers_RiseGentlyToTheirLip_JustOverTheLid()
        {
            int lids = 0, planks = 0;
            foreach (Alley a in Alleys().Take(50))
            {
                foreach (TownItem i in a.Items.Where(i => i.Ramp))
                {
                    TownArt.DriftShape d = TownArt.AlleyKicker(i, a.X, a.Z0, Slope);
                    Assert.That(d.DeckAngle, Is.InRange(2f, 16f), Say(a, i) + ": up, seen from level, on the falling snow");
                    Assert.Greater(d.LipLeft.Y, d.EntryLeft.Y);
                    Assert.AreEqual(Slope(i.X, d.EntryLeft.Z + a.Z0), d.EntryLeft.Y, 0.05f, "it begins on the snow");
                    if (i.Kind == TownItemKind.PlankRamp)
                    {
                        planks++;
                        continue;
                    }

                    // The lid's uphill edge, seated as it is
                    lids++;
                    TownArt.AlleySeat(i, Slope, out float y, out float pitch);
                    TownArt.AlleyPart lid = TownArt.AlleyPartOf(i, 0);
                    double turn = pitch * Math.PI / 180.0;
                    double edge = y + lid.Rear * Math.Cos(turn) - lid.Z0 * Math.Sin(turn);
                    Assert.That(d.LipLeft.Y - edge, Is.InRange(0.0, 0.15), Say(a, i) + ": no step up onto the lid");
                    Assert.IsTrue(lid.Springy);
                    Assert.Greater(lid.Rear, lid.Front, "the lid slopes down the hill");
                }
            }
            Assert.Greater(lids, 20);
            Assert.Greater(planks, 10);
        }

        [Test]
        public void ShopsBacks_HaveADoorAndLitWindows()
        {
            var town = new List<TownItem>();
            double start = TownLayout.TownStart(0);
            TownLayout.ItemsInRect(42, 0, start + 168, 96, start + 330, town);
            int painted = 0;
            foreach (TownItem shop in town.Where(i => i.Kind == TownItemKind.Shop))
            {
                TownArt.BuildChunk(42, new List<TownItem> { shop }, 0, start, (x, z) => 0f, false, out ArtModel solids, out _, out _);
                float back = (float)(shop.X + shop.Side * shop.Width * 0.5);
                int On(string part) => solids.Parts.Where(p => p.Name == part).Sum(p =>
                    Enumerable.Range(0, p.Vertices.Count / 3).Count(t => (p.Vertices[3 * t].X - back) * shop.Side > 0.1f && p.Normals[3 * t].X * shop.Side > 0.9f
                        && p.Vertices[3 * t].Y < TownArt.ShopEaves - 0.2f && p.Vertices[3 * t + 1].Y < TownArt.ShopEaves - 0.2f));
                Assert.AreEqual(2, On("Timber"), "a door");
                Assert.GreaterOrEqual(On("Windows"), 4, "lit windows");
                if (solids.Parts.Sum(p => On(p.Name)) > On("Timber") + On("Windows")) painted++;
            }
            Assert.That(painted, Is.InRange(5, 20), "a shape painted on some of them");
        }

        #endregion
    }
}
