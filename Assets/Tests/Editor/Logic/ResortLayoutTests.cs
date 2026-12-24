using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The mountain resort: the same however it is asked for; H-shaped apartment houses with a clear way through; wide
    /// pavements with at most one folding sign abreast and room beside it; hot springs with open snow beside them; nobody
    /// and no coin in a lane or a wall; and a way round every wall for who runs through it.
    /// </summary>
    [TestFixture]
    public class ResortLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 777, 12345, -9001 };
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private const double Reach = 400;

        private static double Top(int cycle = 0) => ResortLayout.Start(cycle);
        private static double End(int cycle = 0) => Top(cycle) + CourseMap.ResortLength;

        private static List<ResortItem> Items(int seed, int cycle = 0)
        {
            var items = new List<ResortItem>();
            ResortLayout.ItemsInRect(seed, -Reach, Top(cycle), Reach, End(cycle), items);
            return items;
        }

        private static List<ResortSolid> Solids(int seed, int cycle = 0)
        {
            var solids = new List<ResortSolid>();
            ResortLayout.SolidsInRect(seed, -Reach, Top(cycle), Reach, End(cycle), solids);
            return solids;
        }

        private static List<ResortSign> Signs(int seed, int cycle = 0)
        {
            var signs = new List<ResortSign>();
            ResortLayout.SignsInRect(seed, -Reach, Top(cycle), Reach, End(cycle), signs);
            return signs;
        }

        private static double D(double x) => Math.Abs(x - ResortLayout.StreetX(ResortLayout.StreetOf(x)));

        [Test]
        public void EveryKindIsThere_InEverySeed()
        {
            foreach (int seed in Seeds)
            {
                List<ResortItem> items = Items(seed);
                foreach (ResortItemKind kind in Enum.GetValues(typeof(ResortItemKind))) Assert.That(items.Any(i => i.Kind == kind), kind + " in seed " + seed);
                Assert.AreEqual(ResortLayout.Looks, items.Where(i => i.Kind == ResortItemKind.Apartments).Select(i => i.Look).Distinct().Count());
                Assert.That(items.All(i => i.MinZ >= Top() + ResortLayout.StreetFrom && i.MaxZ <= Top() + ResortLayout.StreetTo), "inside the built-up stretch");
            }
        }

        [Test]
        public void TheChunksTogether_HoldWhatOneAskHolds()
        {
            foreach (int seed in new[] { 42, 777 })
            {
                foreach (int cycle in new[] { 0, 2 })
                {
                    List<ResortItem> whole = Items(seed, cycle), parts = new List<ResortItem>();
                    List<ResortSign> signs = Signs(seed, cycle), some = new List<ResortSign>();
                    List<PersonSpot> people = new List<PersonSpot>(), few = new List<PersonSpot>();
                    ResortLayout.PeopleInRect(seed, -Reach, Top(cycle), Reach, End(cycle), false, people);
                    for (double x = -Reach; x < Reach; x += 100)
                    {
                        for (double z = Top(cycle); z < End(cycle); z += 96)
                        {
                            ResortLayout.ItemsInRect(seed, x, z, x + 100, z + 96, parts);
                            ResortLayout.SignsInRect(seed, x, z, x + 100, z + 96, some);
                            ResortLayout.PeopleInRect(seed, x, z, x + 100, z + 96, false, few);
                        }
                    }
                    CollectionAssert.AreEquivalent(whole, parts);
                    CollectionAssert.AreEquivalent(signs, some);
                    CollectionAssert.AreEquivalent(people, few);
                    Assert.AreEqual(signs.Count, signs.Select(s => s.Key).Distinct().Count(), "a key of its own for every sign");
                    Assert.AreEqual(people.Count, people.Select(p => p.Key).Distinct().Count(), "and for everybody");
                }
            }
        }

        [Test]
        public void TheBreezeways_AreOpenAllTheWay()
        {
            Assert.GreaterOrEqual(ResortLayout.PassHalf * 2, 9);
            Assert.GreaterOrEqual(ResortLayout.PassHeight, 7);
            foreach (int seed in Seeds)
            {
                List<ResortSolid> solids = Solids(seed);
                foreach (ResortItem o in Items(seed).Where(i => i.Kind == ResortItemKind.Apartments))
                {
                    // Nothing solid from 10 m above the house to 10 m below it, wall to wall but for a hand's breadth
                    double half = ResortLayout.PassHalf - 0.1;
                    Assert.IsFalse(solids.Any(s => s.X1 > o.X - half && s.X0 < o.X + half && s.Z1 > o.MinZ - 10 && s.Z0 < o.MaxZ + 10), $"seed {seed}: {o.X}, {o.Z}");
                }
            }
        }

        [Test]
        public void FromTopToBottom_TheRoadsPavementsBreezewaysAndCourts_AreWaysThrough()
        {
            foreach (int seed in Seeds)
            {
                List<ResortSolid> solids = Solids(seed);
                List<ResortItem> pools = Items(seed).Where(i => i.Kind == ResortItemKind.Pool).ToList();
                for (int k = -2; k <= 2; k++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double cx = ResortLayout.StreetX(k);
                        // The street and the pavement up to its far edge, but for the posts at the kerb
                        Assert.IsFalse(solids.Any(s => s.X1 > cx + side * 11.5 - 3 && s.X0 < cx + side * 11.5 + 3), "the pavement");
                        double line = cx + side * ResortLayout.CourtD;
                        Assert.IsFalse(solids.Any(s => s.X1 > line - 4.5 && s.X0 < line + 4.5), "the breezeways' line is one straight way down");
                    }
                }
                // Beside every spring there are four metres of dry, open snow
                foreach (ResortItem pool in pools)
                {
                    double middle = ResortLayout.StreetX(pool.Street) + ResortLayout.SpringD, free = middle - Math.Sign(pool.X - middle) * 4;
                    Assert.IsFalse(HotSpringLayout.Inside(pool, free, pool.Z, HotSpringLayout.Rim + 2));
                    Assert.IsFalse(solids.Any(s => s.X1 > free - 2 && s.X0 < free + 2 && s.Z1 > pool.MinZ && s.Z0 < pool.MaxZ), $"seed {seed}: {pool.X}, {pool.Z}");
                    foreach (ResortItem other in pools)
                    {
                        if (other.Equals(pool)) continue;
                        Assert.That(Math.Abs(other.X - pool.X) > HotSpringLayout.Width + 4 || Math.Abs(other.Z - pool.Z) > HotSpringLayout.Length + 8, "two springs in a row");
                    }
                }
            }
        }

        [Test]
        public void NoTwoSignsStandAbreast_AndFourMetresAreFreeBesideEach()
        {
            // The pavement runs from the kerb to the fronts
            const double wide = ResortLayout.HouseD - ResortLayout.KerbD;
            Assert.GreaterOrEqual(wide, 8);
            foreach (int seed in Seeds)
            {
                List<ResortSign> signs = Signs(seed);
                Assert.Greater(signs.Count, 200);
                Assert.Greater(signs.Select(s => s.Message % 24).Distinct().Count(), 15, "not the same joke over and over");
                foreach (ResortSign sign in signs)
                {
                    double d = D(sign.X);
                    Assert.That(d, Is.InRange(ResortLayout.SignNearFrom, ResortLayout.SignFarTo));
                    Assert.GreaterOrEqual(Math.Max(d - ResortLayout.SignHalf - ResortLayout.KerbD, ResortLayout.HouseD - d - ResortLayout.SignHalf), 4, $"seed {seed}: {d}");
                    Assert.IsFalse(signs.Any(o => o.Key != sign.Key && Math.Abs(o.X - sign.X) < 9 && Math.Abs(o.Z - sign.Z) < ResortLayout.SignApart - 0.01), "never two abreast");
                    ResortLayout.TryGetPlace(sign.Z, out _, out double v);
                    Assert.IsFalse(ResortLayout.InCrossing(v), "none on a road across");
                }
            }
        }

        [Test]
        public void ThePavements_HoldNothingToDodgeButTheSigns()
        {
            foreach (int seed in Seeds)
            {
                foreach (ResortItem o in Items(seed))
                {
                    if (o.Kind == ResortItemKind.Street || o.Kind == ResortItemKind.Gate || o.Kind == ResortItemKind.Signal) continue;
                    Assert.That(D(o.X) - o.Width * 0.5, Is.GreaterThanOrEqualTo(ResortLayout.HouseD - 1e-6), o.Kind + " on a pavement");
                }
            }
        }

        [Test]
        public void Nobody_StandsInALaneAWallOrASign_AndTheBathersSitInTheWater()
        {
            foreach (int seed in Seeds)
            {
                List<ResortSolid> solids = Solids(seed);
                var all = new List<PersonSpot>();
                ResortLayout.PeopleInRect(seed, -Reach, Top(), Reach, End(), false, all);
                var light = new List<PersonSpot>();
                ResortLayout.PeopleInRect(seed, -Reach, Top(), Reach, End(), true, light);
                Assert.That(light.All(p => all.Contains(p)), "the same people, fewer of them");
                Assert.That(light.Count, Is.InRange(all.Count * 0.35, all.Count * 0.65));
                Assert.Greater(all.Count(p => p.Activity == PersonActivity.Soak), 60);

                foreach (PersonSpot p in all)
                {
                    string who = $"seed {seed}: {p.Activity} at {p.X:0.0}, {p.Z:0.0}";
                    foreach (double at in new[] { 0.0, 0.5, 1.0 })
                    {
                        double x = p.Activity == PersonActivity.Walk ? p.X + (p.WalkToX - p.X) * at : p.X, z = p.Activity == PersonActivity.Walk ? p.Z + (p.WalkToZ - p.Z) * at : p.Z;
                        Assert.Greater(D(x), ResortLayout.LaneOuter + 0.8, who);
                        Assert.IsFalse(solids.Any(s => s.Contains(x, z, 0.3)), who);
                    }
                    if (p.Activity == PersonActivity.Walk)
                    {
                        Assert.IsFalse(Signs(seed).Any(s => Math.Abs(s.X - p.X) < 0.45 + ResortLayout.SignHalf && s.Z > p.Z && s.Z < p.WalkToZ), who + " walks through a sign");
                    }
                    Assert.AreEqual(p.Activity == PersonActivity.Soak, HotSpringLayout.At(seed, p.X, p.Z, out ResortItem spring), who);
                    Assert.IsTrue(p.Resort);
                    if (p.Activity != PersonActivity.Soak) continue;
                    Assert.AreEqual(PersonLines.Bathers, PersonLines.SpeakerOf(p));
                    Assert.Greater(Math.Abs(p.X - spring.X), 2.9, "the middle of the water is the rider's");
                }
            }
        }

        [Test]
        public void TheCoins_AreInNoLaneWallSignOrSpring()
        {
            foreach (int seed in Seeds)
            {
                List<ResortSolid> solids = Solids(seed);
                var coins = new List<TerrainFeatures.TrailCoin>();
                ResortLayout.CoinsInRect(seed, -Reach, Top(), Reach, End(), coins);
                Assert.Greater(coins.Count, 100);
                foreach (TerrainFeatures.TrailCoin c in coins)
                {
                    string where = $"seed {seed}: {c.X:0.0}, {c.Z:0.0}";
                    Assert.Greater(D(c.X), ResortLayout.LaneOuter + 1, where);
                    Assert.IsFalse(solids.Any(s => s.Contains(c.X, c.Z, 0.8)), where);
                    Assert.IsFalse(HotSpringLayout.Near(seed, c.X, c.Z, 0.5), where);
                    Assert.IsFalse(ResortLayout.NearSign(seed, c.X, c.Z, 0.9, 1), where);
                }
            }
        }

        [Test]
        public void BoulderAndRider_AreKeptOffWhatIsSolid()
        {
            foreach (int seed in Seeds)
            {
                foreach (ResortSolid s in Solids(seed))
                {
                    double x = (s.X0 + s.X1) * 0.5, z = (s.Z0 + s.Z1) * 0.5;
                    Assert.IsTrue(ResortLayout.BlocksStone(seed, Settings, x, z, 0));
                    Assert.IsTrue(ResortLayout.BlocksRider(seed, Settings, x, z));
                    Assert.IsTrue(ResortLayout.Blocks(seed, Settings, x, z));
                    Assert.IsTrue(ResortLayout.BlocksStone(seed, Settings, s.X1 + 0.9, z, 1), "a boulder has a girth");
                }
                foreach (ResortItem o in Items(seed).Where(i => i.Kind == ResortItemKind.Apartments))
                {
                    Assert.IsFalse(ResortLayout.BlocksStone(seed, Settings, o.X, o.Z, 2), "one rolls through the breezeway");
                    Assert.IsTrue(ResortLayout.BlocksRider(seed, Settings, o.X, o.Z), "but nobody is stood up under the house");
                }
                foreach (ResortSign s in Signs(seed)) Assert.IsTrue(ResortLayout.BlocksRider(seed, Settings, s.X, s.Z - 4), "nor right above a sign");
            }
        }

        [Test]
        public void WhoRunsForTheRider_GetsRoundEveryWall()
        {
            var random = new Random(5);
            foreach (int seed in Seeds)
            {
                List<ResortSolid> solids = Solids(seed);
                int runs = 0;
                while (runs < 60)
                {
                    double x = random.NextDouble() * 500 - 250, z = Top() + 30 + random.NextDouble() * 560;
                    double toX = x + random.NextDouble() * 120 - 60, toZ = z + 20 + random.NextDouble() * 60;
                    if (solids.Any(s => s.Contains(x, z, 1.5) || s.Contains(toX, toZ, 2.6))) continue;
                    runs++;
                    string who = $"seed {seed}: {x:0.0}, {z:0.0} to {toX:0.0}, {toZ:0.0}";
                    double goneFor = 0;
                    for (; goneFor < 400; goneFor += 0.5)
                    {
                        ResortLayout.TryWayRound(seed, Settings, x, z, toX, toZ, out double wx, out double wz);
                        double dx = wx - x, dz = wz - z, far = Math.Sqrt(dx * dx + dz * dz);
                        if (Math.Abs(toX - x) + Math.Abs(toZ - z) < 1) break;
                        Assert.Greater(far, 1e-3, who);
                        double step = Math.Min(0.5, far);
                        x += dx / far * step;
                        z += dz / far * step;
                        Assert.IsFalse(solids.Any(s => s.Contains(x, z, 0.4)), who + $" is in a wall at {x:0.0}, {z:0.0}");
                    }
                    Assert.Less(goneFor, 400, who + $" never gets there: {x:0.0}, {z:0.0}");
                }
            }
        }

        [Test]
        public void TheSpringsWater_IsLevelStepByStep_AndNeverDeepOnAFourteenPercentSlope()
        {
            Assert.AreEqual(HotSpringLayout.Length, HotSpringLayout.Steps * HotSpringLayout.StepLength, 1e-9);
            Assert.Less(HotSpringLayout.WaterLift + HotSpringLayout.StepLength * CourseMap.Grade(Top() + 300), 0.8, "hip deep at most");
            ResortItem pool = Items(42).First(i => i.Kind == ResortItemKind.Pool);
            Assert.AreEqual(0, HotSpringLayout.StepAt(pool, pool.MinZ + 0.1));
            Assert.AreEqual(HotSpringLayout.Steps - 1, HotSpringLayout.StepAt(pool, pool.MaxZ - 0.1));
            Assert.IsTrue(HotSpringLayout.Inside(pool, pool.X, pool.Z, 0));
            Assert.IsFalse(HotSpringLayout.Inside(pool, pool.X + HotSpringLayout.Width * 0.5 - 0.2, pool.MinZ + 0.2, 0), "its corners are cut");
            Assert.IsTrue(HotSpringLayout.At(42, pool.X, pool.Z, out ResortItem found));
            Assert.AreEqual(pool, found);
        }
    }
}
