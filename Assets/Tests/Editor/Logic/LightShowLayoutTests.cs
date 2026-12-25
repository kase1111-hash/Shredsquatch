using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What stands where in the light show: every lane has the whole of it, its drive is free from end to end, what is solid
    /// stands well off it, and coins, people and the Sasquatch all find their way.
    /// </summary>
    [TestFixture]
    public class LightShowLayoutTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 2026 };
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private static double Top(int cycle) => CourseMap.SectionStart(CourseSection.LightShow, cycle);

        private static IEnumerable<(int seed, int cycle, int lane)> Shows()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    for (int lane = -1; lane <= 1; lane++) yield return (seed, cycle, lane);
                }
            }
        }

        private static List<LightShowItem> Items(int seed, int cycle, int lane, bool light = false)
        {
            var items = new List<LightShowItem>();
            double x = LightShowLayout.LaneX(lane), half = LightShowLayout.LanePitch / 2;
            LightShowLayout.ItemsInRect(seed, x - half, Top(cycle), x + half, Top(cycle) + CourseMap.LightShowLength, light, items);
            return items;
        }

        private static List<LightShowSolid> Solids(int seed, int cycle, int lane, bool light = false)
        {
            var solids = new List<LightShowSolid>();
            double x = LightShowLayout.LaneX(lane), half = LightShowLayout.LanePitch / 2;
            LightShowLayout.SolidsInRect(seed, x - half, Top(cycle), x + half, Top(cycle) + CourseMap.LightShowLength, light, solids);
            return solids;
        }

        [Test]
        public void EveryLane_HasTheWholeShow()
        {
            foreach (var (seed, cycle, lane) in Shows())
            {
                List<LightShowItem> items = Items(seed, cycle, lane), few = Items(seed, cycle, lane, true);
                foreach (LightShowKind kind in (LightShowKind[])Enum.GetValues(typeof(LightShowKind)))
                {
                    // Every one of them, on a phone too, but for what is there only to fill
                    string who = $"seed {seed} cycle {cycle} lane {lane}: {kind}";
                    Assert.IsTrue(items.Any(i => i.Kind == kind), who);
                    bool filler = kind == LightShowKind.Icicles || kind == LightShowKind.Snowflake || kind == LightShowKind.CaneFence || kind <= LightShowKind.Mug && kind >= LightShowKind.Reindeer;
                    if (!filler) Assert.IsTrue(few.Any(i => i.Kind == kind), who + " when light");
                }
                foreach (LightShowKind one in new[] { LightShowKind.Gate, LightShowKind.SnowflakeArch, LightShowKind.PoleArch, LightShowKind.LastArch, LightShowKind.Workshop, LightShowKind.GiantTree, LightShowKind.StripedPole, LightShowKind.Sleigh, LightShowKind.Stable, LightShowKind.Mailbox, LightShowKind.BigWheel, LightShowKind.SnowGlobe })
                {
                    Assert.AreEqual(1, items.Count(i => i.Kind == one), one.ToString());
                }
                Assert.GreaterOrEqual(few.Count(i => i.Kind >= LightShowKind.Reindeer && i.Kind <= LightShowKind.Mug), 7);
                Assert.Less(few.Count, items.Count * 3 / 4);
                Assert.IsFalse(few.Any(i => i.Extra));
                Assert.IsTrue(items.All(i => i.Reach < LightShowLayout.MostReach), "what is further away than that is not looked at");

                // The same every time it is asked for
                CollectionAssert.AreEqual(items, Items(seed, cycle, lane));
            }
        }

        // The first of what fills the sides: everything from here on in the list of kinds
        private const LightShowKind FirstEdge = LightShowKind.LitFigure;

        [Test]
        public void TheSides_AreNeverBare()
        {
            foreach (var (seed, cycle, lane) in Shows())
            {
                foreach (bool light in new[] { false, true })
                {
                    double top = Top(cycle), middle = LightShowLayout.LaneX(lane), longest = 0, at = 0;
                    List<LightShowItem> items = Items(seed, cycle, lane, light).Where(i => i.Kind > LightShowKind.LastArch && i.Kind != LightShowKind.EdgeBulb).ToList();
                    string who = $"seed {seed} cycle {cycle} lane {lane} light {light}";
                    foreach (int side in new[] { -1, 1 })
                    {
                        // How far one rides down the drive with nothing within 40 m of it on that side
                        double bare = 0;
                        for (double v = 50; v < LightShowLayout.LastV - 10; v += 1)
                        {
                            double x = LightShowLayout.DriveX(seed, middle, top + v);
                            bool some = items.Any(i => Math.Abs(i.Z - top - v) < i.Reach + 1 && (i.X - x) * side > 0 && (i.X - x) * side < 40);
                            bare = some ? 0 : bare + 1;
                            if (bare <= longest) continue;
                            longest = bare;
                            at = side * v;
                        }
                    }
                    Assert.Less(longest, light ? 60 : 25, $"{who}: m of bare side in one piece, up to {at:0}");
                }
            }
        }

        [Test]
        public void WhatFillsTheSides_KeepsOffTheDrive_ThePeople_AndTheViewOfTheWorkshop()
        {
            var people = new List<PersonSpot>();
            foreach (var (seed, cycle, lane) in Shows())
            {
                double top = Top(cycle), middle = LightShowLayout.LaneX(lane);
                people.Clear();
                LightShowLayout.PeopleInRect(seed, middle - 128, top, middle + 128, top + CourseMap.LightShowLength, false, people);
                List<LightShowItem> items = Items(seed, cycle, lane);
                LightShowItem workshop = items.Single(i => i.Kind == LightShowKind.Workshop);
                foreach (LightShowItem item in items.Where(i => i.Kind >= FirstEdge))
                {
                    string who = $"seed {seed} cycle {cycle} lane {lane}: {item.Kind} at {item.Z - top:0}";
                    LightShowItem.Footprint(item.Kind, out float wide, out float deep, out float high);
                    var ground = new LightShowSolid { X = item.X, Z = item.Z, Yaw = item.Yaw, HalfWide = wide * item.Size, HalfLong = deep * item.Size };
                    for (double z = Math.Max(top, item.Z - 24); z <= Math.Min(item.Z + 24, top + CourseMap.LightShowLength - 1); z += 0.5)
                    {
                        Assert.Greater(ground.Distance(LightShowLayout.DriveX(seed, middle, z), z), LightShowLayout.EdgeClear - 0.2, who + ": the drive's bulbs stand free");
                    }
                    foreach (PersonSpot p in people) Assert.Greater(ground.Distance(p.X, p.Z), 1.1, who + ": somebody stands in it");

                    // Rows of high things break off before the workshop's front
                    bool row = item.Kind == LightShowKind.LightString || item.Kind == LightShowKind.StarPoles || item.Kind == LightShowKind.GlowTree || item.Kind == LightShowKind.LitFigure;
                    double before = workshop.Z - item.Z, off = (item.X - LightShowLayout.DriveX(seed, middle, item.Z)) * Math.Sign(workshop.X - LightShowLayout.DriveX(seed, middle, workshop.Z));
                    if (row && off > 0 && off < 38) Assert.IsFalse(before > 0 && before < 60, who + ": it hides the workshop");
                }
            }
        }

        [Test]
        public void Lanes_AreNotAlike()
        {
            string Order(int seed, int lane) => string.Join(",", Items(seed, 0, lane).Where(i => i.Kind >= LightShowKind.Reindeer && i.Kind <= LightShowKind.Mug).OrderBy(i => i.Z).Select(i => i.Kind));
            var orders = new HashSet<string>();
            foreach (int seed in Seeds) for (int lane = -2; lane <= 2; lane++) orders.Add(Order(seed, lane));
            Assert.Greater(orders.Count, 17);
        }

        [Test]
        public void TheDrive_IsFree_AllTheWayDown()
        {
            foreach (var (seed, cycle, lane) in Shows())
            {
                List<LightShowItem> items = Items(seed, cycle, lane);
                List<LightShowSolid> solids = Solids(seed, cycle, lane);
                double top = Top(cycle), middle = LightShowLayout.LaneX(lane), before = double.NaN;
                for (double v = 0; v < CourseMap.LightShowLength; v += 1)
                {
                    double u = LightShowLayout.DriveU(seed, cycle, lane, v), x = middle + u, z = top + v;
                    string who = $"seed {seed} cycle {cycle} lane {lane} at {v}";
                    Assert.LessOrEqual(Math.Abs(u), LightShowLayout.DriveSway, who);
                    if (v > 0) Assert.LessOrEqual(Math.Abs(u - before), 0.27, who + ": it bends gently");
                    before = u;
                    Assert.AreEqual(x, LightShowLayout.DriveX(seed, middle, z), 1e-9);
                    foreach (LightShowSolid solid in solids)
                    {
                        if (Math.Abs(solid.Z - z) < 40) Assert.Greater(solid.Distance(x, z), LightShowLayout.DriveHalf + 1.2, who + ": something solid too near the drive");
                    }
                    for (double off = -LightShowLayout.DriveHalf + 1.5; off < LightShowLayout.DriveHalf; off += 2)
                    {
                        Assert.IsFalse(LightShowLayout.Blocks(seed, Settings, x + off, z), who);
                        Assert.IsFalse(LightShowLayout.BlocksRider(seed, Settings, x + off, z), who);
                        if (v < LightShowLayout.LastV) Assert.IsTrue(LightShowLayout.IsReserved(seed, Settings, x + off, z), who + ": a tree of the woods could stand there");
                    }
                }

                // Neither on it nor over it but the arches
                foreach (LightShowItem item in items)
                {
                    if (item.Kind <= LightShowKind.LastArch) continue;
                    LightShowItem.Footprint(item.Kind, out float wide, out float deep, out _);
                    var ground = new LightShowSolid { X = item.X, Z = item.Z, Yaw = item.Yaw, HalfWide = wide * item.Size, HalfLong = deep * item.Size };
                    for (double z = item.Z - 24; z <= item.Z + 24; z += 0.5)
                    {
                        if (z < top || z >= top + CourseMap.LightShowLength) continue;
                        Assert.Greater(ground.Distance(LightShowLayout.DriveX(seed, middle, z), z), LightShowLayout.DriveHalf - 0.1, $"{item.Kind} at {item.Z - top:0}");
                    }
                }
            }
        }

        [Test]
        public void NothingStands_InAnythingElse_OrBeyondItsLane()
        {
            foreach (var (seed, cycle, lane) in Shows())
            {
                double top = Top(cycle), middle = LightShowLayout.LaneX(lane);
                List<LightShowItem> big = Items(seed, cycle, lane).Where(i => i.Kind > LightShowKind.LastArch && i.Kind != LightShowKind.EdgeBulb).ToList();
                foreach (LightShowItem item in big)
                {
                    string who = $"seed {seed} cycle {cycle} lane {lane}: {item.Kind} at {item.Z - top:0}";
                    Assert.Less(Math.Abs(item.X - middle) + 1, LightShowLayout.LanePitch / 2, who);
                    Assert.That(item.Z - top - item.Reach, Is.GreaterThan(0), who);
                    Assert.Less(item.Z - top + item.Reach, LightShowLayout.LastV, who + ": the signs' room");
                    foreach (LightShowItem other in big)
                    {
                        if (other.Equals(item) || Math.Abs(other.Z - item.Z) > 40) continue;
                        // The lengths of a fence join, and gifts belong under the tree
                        if (item.Kind == LightShowKind.CaneFence && other.Kind == LightShowKind.CaneFence) continue;
                        if (item.Kind == LightShowKind.GiantTree && other.Kind == LightShowKind.GiftPile || item.Kind == LightShowKind.GiftPile && other.Kind == LightShowKind.GiantTree) continue;
                        Assert.IsFalse(Overlap(item, other), $"{who} is in the {other.Kind} at {other.Z - top:0}");
                    }
                }
            }
        }

        // Two rectangles on the ground, by the axes of both
        private static bool Overlap(in LightShowItem a, in LightShowItem b)
        {
            LightShowItem.Footprint(a.Kind, out float aw, out float ad, out _);
            LightShowItem.Footprint(b.Kind, out float bw, out float bd, out _);
            foreach (double yaw in new[] { a.Yaw, a.Yaw + Math.PI / 2, b.Yaw, b.Yaw + Math.PI / 2 })
            {
                double nx = Math.Cos(yaw), nz = -Math.Sin(yaw);
                double Along(double itemYaw, double wide, double deep) => wide * Math.Abs(Math.Cos(itemYaw) * nx - Math.Sin(itemYaw) * nz) + deep * Math.Abs(Math.Sin(itemYaw) * nx + Math.Cos(itemYaw) * nz);
                if (Math.Abs((a.X - b.X) * nx + (a.Z - b.Z) * nz) >= Along(a.Yaw, aw * a.Size, ad * a.Size) + Along(b.Yaw, bw * b.Size, bd * b.Size)) return false;
            }
            return true;
        }

        [Test]
        public void SolidsAreFew_AndAHedgeIsNotOne()
        {
            foreach (var (seed, cycle, lane) in Shows())
            {
                List<LightShowItem> items = Items(seed, cycle, lane);
                List<LightShowSolid> solids = Solids(seed, cycle, lane), few = Solids(seed, cycle, lane, true);
                int Trunks(List<LightShowItem> of) => of.Count(i => i.Kind == LightShowKind.WoundTree || i.Kind == LightShowKind.GlowTree);
                Assert.AreEqual(10 + Trunks(items), solids.Count, "two booths, the stable, the workshop and its machine, the pole, the sleigh and its team, the giant tree, the big wheel's stand, and the trunks");
                Assert.AreEqual(10 + Trunks(Items(seed, cycle, lane, true)), few.Count, "a trunk goes with its tree");
                foreach (LightShowItem hedge in items.Where(i => i.Bursts))
                {
                    foreach (LightShowSolid solid in solids) Assert.Greater(solid.Distance(hedge.X, hedge.Z), 1.5, $"something hard in the {hedge.Kind}");
                    Assert.IsTrue(LightShowLayout.BlocksRider(seed, Settings, hedge.X, hedge.Z), "nobody is stood up in one all the same");
                }
                foreach (LightShowSolid solid in solids) Assert.IsTrue(LightShowLayout.Blocks(seed, Settings, solid.X, solid.Z));
            }
            Assert.AreEqual(0, LightShowDistance(new LightShowSolid { HalfWide = 2, HalfLong = 3, Yaw = Math.PI / 2 }, 2.9, 1.9), 1e-9, "turned a quarter, its length lies along x");
            Assert.AreEqual(1, LightShowDistance(new LightShowSolid { HalfWide = 2, HalfLong = 3 }, 3, 0), 1e-9);
            Assert.AreEqual(4, LightShowDistance(new LightShowSolid { HalfWide = 1, Round = true }, 3, 4), 1e-9);
        }

        private static double LightShowDistance(LightShowSolid solid, double x, double z) => solid.Distance(x, z);

        [Test]
        public void TheCoins_LeadDownTheDrive()
        {
            var coins = new List<TerrainFeatures.TrailCoin>();
            foreach (var (seed, cycle, lane) in Shows())
            {
                coins.Clear();
                double x = LightShowLayout.LaneX(lane), top = Top(cycle);
                LightShowLayout.CoinsInRect(seed, x - 128, top, x + 128, top + CourseMap.LightShowLength, coins);
                Assert.That(coins.Count, Is.InRange(60, 90));
                foreach (TerrainFeatures.TrailCoin coin in coins)
                {
                    Assert.Less(Math.Abs(coin.X - LightShowLayout.DriveX(seed, x, coin.Z)), 4.2);
                    Assert.Less(coin.Z - top, LightShowLayout.LastV);
                    Assert.IsFalse(LightShowLayout.Blocks(seed, Settings, coin.X, coin.Z));
                }
                Assert.Greater(coins.Max(c => c.Z) - coins.Min(c => c.Z), 850, "all the way");
            }
        }

        [Test]
        public void ThePeople_AreWhereTheyBelong()
        {
            var people = new List<PersonSpot>();
            var few = new List<PersonSpot>();
            var keys = new HashSet<int>();
            foreach (var (seed, cycle, lane) in Shows())
            {
                people.Clear();
                few.Clear();
                double x = LightShowLayout.LaneX(lane), top = Top(cycle);
                LightShowLayout.PeopleInRect(seed, x - 128, top, x + 128, top + CourseMap.LightShowLength, false, people);
                LightShowLayout.PeopleInRect(seed, x - 128, top, x + 128, top + CourseMap.LightShowLength, true, few);
                string who = $"seed {seed} cycle {cycle} lane {lane}";
                Assert.That(people.Count, Is.InRange(18, 40), who);
                Assert.Less(few.Count, people.Count, who);
                Assert.GreaterOrEqual(people.Count(p => PersonLooks.Get(p.Look).Shape == PersonShape.Elf), 8, who);
                foreach (PersonSpot p in people)
                {
                    Assert.IsTrue(p.Show, who);
                    Assert.IsTrue(keys.Add(p.Key), "two with one key");
                    double off = Math.Abs(p.X - LightShowLayout.DriveX(seed, x, p.Z));
                    Assert.Greater(off, LightShowLayout.DriveHalf + 1.5, $"{who}: somebody on the drive at {p.Z - top:0}");
                    if (p.Lift < 1f) Assert.IsFalse(Solids(seed, cycle, lane).Any(s => s.Distance(p.X, p.Z) < 0.3), $"{who}: in a wall at {p.Z - top:0}");
                }

                // Santa is out with his team (SleighLayout). An elf stands on the old sleigh's seat and looks up the hill
                Assert.IsFalse(people.Any(p => p.Look == PersonLooks.Santa), $"{who}: two Santas in one show");
                PersonSpot elf = people.Single(p => p.Lift == LightShowLayout.SleighSeat);
                Assert.IsTrue(few.Any(p => p.Key == elf.Key), who);
                LightShowItem sleigh = Items(seed, cycle, lane).Single(i => i.Kind == LightShowKind.Sleigh);
                Assert.Less(Math.Sqrt((elf.X - sleigh.X) * (elf.X - sleigh.X) + (elf.Z - sleigh.Z) * (elf.Z - sleigh.Z)), 1.5);
                Assert.IsFalse(elf.Raised, "the sleigh is no deck to look for: nobody would ever come");
                Assert.Less(Math.Cos(elf.Yaw), -0.5, "sees who comes");
                Assert.AreEqual(PersonActivity.Keeper, elf.Activity, "waves");
                Assert.AreEqual(PersonLines.Elves, PersonLines.SpeakerOf(elf));
            }
        }

        [Test]
        public void TheWayRound_LeadsPastAHouse_AndTheWayThroughAHedgeIsFree()
        {
            foreach (var (seed, cycle, lane) in Shows())
            {
                foreach (LightShowSolid solid in Solids(seed, cycle, lane))
                {
                    // Straight at it from up the hill: past it on one side, and from there on straight
                    double fromZ = solid.Z - 20;
                    if (fromZ < Top(cycle)) continue;
                    if (!LightShowLayout.TryWayRound(seed, Settings, solid.X + 0.1, fromZ, solid.X + 0.1, solid.Z + 25, out double x, out double z)) Assert.Fail("it runs into the wall");
                    Assert.Less(z, solid.Z + solid.Reach + 30);
                    foreach (LightShowSolid other in Solids(seed, cycle, lane))
                    {
                        if (other.Equals(solid)) Assert.Greater(other.Distance(x, z), 1.4, "the place it runs for first is beside it");
                    }
                }
            }
            Assert.IsFalse(LightShowLayout.TryWayRound(42, new TerrainFeatureSettings { Sections = false }, 0, Top(0) + 40, 0, Top(0) + 60, out _, out _));
        }

        [Test]
        public void ThePackedSnow_IsTheDrive()
        {
            foreach (var (seed, cycle, lane) in Shows())
            {
                double x = LightShowLayout.LaneX(lane), top = Top(cycle);
                Assert.AreEqual(1, LightShowLayout.Packed(seed, LightShowLayout.DriveX(seed, x, top + 500), top + 500), 1e-9);
                Assert.AreEqual(0, LightShowLayout.Packed(seed, LightShowLayout.DriveX(seed, x, top + 500) + 12, top + 500), 1e-9);
                Assert.AreEqual(0, LightShowLayout.Packed(seed, x, top + 5), 1e-9, "it begins below the glacier's edge");
                Assert.AreEqual(0, LightShowLayout.Packed(seed, x, top + CourseMap.LightShowLength - 1), 1e-9);
            }
            Assert.AreEqual(0, LightShowLayout.Packed(1, 0, Top(0) - 1));
        }
    }
}
