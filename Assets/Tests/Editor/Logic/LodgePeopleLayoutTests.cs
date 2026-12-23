using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The lodge's guests: every place in the table can be used in a lodge and in its mirror image, on open
    /// floor, off every line to grind, coin and the mat at the counter; there is a queue for the bar, somebody at
    /// each fire and at the desk, and two in the tub.
    /// </summary>
    [TestFixture]
    public class LodgePeopleLayoutTests
    {
        private static List<PersonSpot> People(LodgePlan plan)
        {
            var spots = new List<PersonSpot>();
            Assert.AreEqual(LodgePeopleLayout.Spots(plan, spots), spots.Count);
            return spots;
        }

        private static IEnumerable<LodgePlan> Plans()
        {
            for (int seed = 1; seed <= 16; seed++) yield return new LodgePlan(seed * 97, seed % 3, seed % 5 - 2);
        }

        [Test]
        public void EveryPlaceIsUsed_InBothHands()
        {
            var used = new Dictionary<int, HashSet<int>> { { -1, new HashSet<int>() }, { 1, new HashSet<int>() } };
            for (int seed = 0; seed < 120; seed++)
            {
                var plan = new LodgePlan(seed, 0, 0);
                foreach (PersonSpot spot in People(plan)) used[plan.Side].Add(spot.Key);
            }
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < LodgePeopleLayout.PlaceCount; i++) Assert.IsTrue(used[side].Contains(i), $"place {i} is never used when the plan's side is {side}");
                Assert.AreEqual(LodgePeopleLayout.PlaceCount + PersonLooks.Bathers, used[side].Count);
            }
        }

        [Test]
        public void NobodyStandsInTheWay()
        {
            foreach (LodgePlan plan in Plans())
            {
                foreach (PersonSpot spot in People(plan))
                {
                    if (spot.Activity == PersonActivity.Soak) continue;
                    bool walks = spot.Activity == PersonActivity.Walk;
                    double length = walks ? Math.Abs(spot.WalkToX - spot.X) + Math.Abs(spot.WalkToZ - spot.Z) : 0;
                    for (double s = 0; s <= length; s += 1)
                    {
                        double t = length > 0 ? s / length : 0;
                        double x = spot.X + (walks ? (spot.WalkToX - spot.X) * t : 0) - plan.CentreX, v = spot.Z + (walks ? (spot.WalkToZ - spot.Z) * t : 0) - plan.StartZ;
                        string who = $"{spot.Activity} at {x * plan.Side:0.0}, {v:0.0}";
                        // As far as they may hop, too
                        for (double hop = -spot.RoomLeft; hop <= spot.RoomRight + 1e-6; hop += Math.Max(0.1, (spot.RoomLeft + spot.RoomRight) / 4))
                        {
                            Assert.IsFalse(plan.FloorBlocked(x + hop, v, 0.44), who + " in something, hop " + hop);
                            foreach (LodgeLine line in plan.Lines)
                            {
                                Assert.GreaterOrEqual(LodgePeopleLayout.LineDistance(line, x + hop, v), LodgePeopleLayout.LineClear - 1e-5, who + " on a line, " + line.Name);
                            }
                            foreach (LodgeCoin coin in plan.Coins)
                            {
                                if (coin.OnRoof) continue;
                                double dx = coin.X - x - hop, dv = coin.V - v;
                                Assert.GreaterOrEqual(Math.Sqrt(dx * dx + dv * dv), LodgePeopleLayout.CoinClear - 1e-5, who + " over a coin");
                            }
                            double inner = (x + hop) * plan.Side;
                            Assert.IsFalse(inner > LodgePlan.MatInner - 0.5 && inner < LodgePlan.MatOuter + 0.5 && v > LodgePlan.MatV0 - 1 && v < LodgePlan.MatV1 + 1, who + " on the mat");
                            Assert.IsFalse(inner > LodgePlan.BikeMatOuter - 0.5 && inner < LodgePlan.BikeMatInner + 0.5
                                && v > LodgePlan.BikeMatV0 - 1 && v < LodgePlan.BikeMatV1 + 1, who + " on the bike shop's mat");
                        }
                    }
                    Assert.That(plan.Fences.All(f => LodgePlan.FenceDistance(f, spot.X - plan.CentreX, spot.Z - plan.StartZ) > 0.45));
                }
            }
        }

        [Test]
        public void TheQueue_TheFires_TheDeskAndTheTub_HaveTheirPeople()
        {
            foreach (LodgePlan plan in Plans())
            {
                List<PersonSpot> people = People(plan);
                Assert.That(people.Count, Is.InRange(30, LodgePeopleLayout.PlaceCount + 2));
                Assert.AreEqual(people.Count, people.Select(p => p.Key).Distinct().Count());

                List<PersonSpot> queue = people.Where(p => p.Activity == PersonActivity.Queue).ToList();
                Assert.That(queue.Count, Is.GreaterThanOrEqualTo(1));
                foreach (PersonSpot spot in queue)
                {
                    Assert.Greater((spot.X - plan.CentreX) * plan.Side, 7, "on the counter's side");
                    Assert.Less(spot.Z - plan.StartZ, LodgePlan.MatV0, "above the mat, not on it");
                    Assert.Greater(Math.Cos(spot.Yaw), 0.95, "toward the counter");
                }

                foreach (LodgeSolid fire in plan.Solids.Where(s => s.Kind == LodgeSolidKind.FirePit))
                {
                    Assert.That(people.Any(p => p.Activity == PersonActivity.Fire && Near(plan, p, fire.MidX, fire.MidV, 4.5)), "nobody at the fire");
                }
                foreach (PersonSpot spot in people.Where(p => p.Activity == PersonActivity.Fire))
                {
                    LodgeSolid at = plan.Solids.Where(s => s.Kind == LodgeSolidKind.FirePit || s.Kind == LodgeSolidKind.Chimney)
                        .OrderBy(s => Math.Abs(s.MidX + plan.CentreX - spot.X) + Math.Abs(s.MidV + plan.StartZ - spot.Z)).First();
                    double dx = at.MidX + plan.CentreX - spot.X, dz = at.MidV + plan.StartZ - spot.Z;
                    Assert.Greater((Math.Sin(spot.Yaw) * dx + Math.Cos(spot.Yaw) * dz) / Math.Sqrt(dx * dx + dz * dz), 0.8, "hands to the fire");
                }

                Assert.AreEqual(1, people.Count(p => p.Look == PersonLooks.Concierge));
                LodgeProp tub = plan.Props.Single(p => p.Kind == LodgePropKind.HotTub);
                List<PersonSpot> soaking = people.Where(p => p.Activity == PersonActivity.Soak).ToList();
                Assert.AreEqual(PersonLooks.Bathers, soaking.Count);
                Assert.That(soaking.All(p => Near(plan, p, tub.X, tub.V, 1.05)), "in the water");
                Assert.That(people.Any(p => p.Look == PersonLooks.Robe), "and one thinking about it");
            }
        }

        private static bool Near(LodgePlan plan, in PersonSpot spot, double x, double v, double far)
        {
            double dx = spot.X - plan.CentreX - x, dv = spot.Z - plan.StartZ - v;
            return dx * dx + dv * dv < far * far;
        }

        [Test]
        public void TheMirroredLodge_HasTheMirroredPeople()
        {
            LodgePlan right = null, left = null;
            for (int seed = 0; right == null || left == null; seed++)
            {
                var plan = new LodgePlan(seed, 0, 0);
                if (plan.Side > 0) right = right ?? plan;
                else left = left ?? plan;
            }
            Dictionary<int, PersonSpot> other = People(left).ToDictionary(p => p.Key);
            int both = 0;
            foreach (PersonSpot spot in People(right))
            {
                if (spot.Activity == PersonActivity.Soak || !other.TryGetValue(spot.Key, out PersonSpot twin)) continue;
                both++;
                Assert.AreEqual(spot.X - right.CentreX, -(twin.X - left.CentreX), 1e-9);
                Assert.AreEqual(spot.Z, twin.Z, 1e-9);
                Assert.AreEqual(Math.Sin(spot.Yaw), -Math.Sin(twin.Yaw), 1e-5);
                Assert.AreEqual(Math.Cos(spot.Yaw), Math.Cos(twin.Yaw), 1e-5);
            }
            Assert.Greater(both, 25);
        }
    }
}
