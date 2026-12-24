using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Alpine Lodge's solids as box colliders (LodgeBoxes): every deck where the plan has it, every wall
    /// filled, nothing over a roof or across a way through, and no chunk with too many.
    /// </summary>
    [TestFixture]
    public class LodgeBoxesTests
    {
        private const int Seed = 42;

        private static IEnumerable<LodgePlan> BothWaysRound()
        {
            bool left = false, right = false;
            for (int lane = 0; lane < 40 && !(left && right); lane++)
            {
                var plan = new LodgePlan(Seed, 0, lane);
                if (plan.Side > 0 ? right : left) continue;
                if (plan.Side > 0) right = true;
                else left = true;
                yield return plan;
            }
        }

        private static List<LodgeBox> All(LodgePlan plan)
        {
            var boxes = new List<LodgeBox>();
            LodgeBoxes.InRange(plan, -200, 1000, boxes);
            return boxes;
        }

        // The height of a box's top face over (x, v), NaN when the point is not over it
        private static double TopAt(in LodgeBox b, double x, double v)
        {
            double pitch = b.Pitch * Math.PI / 180, yaw = b.Yaw * Math.PI / 180;
            // The box's own axes: along (nose down by pitch, turned by yaw), up and across
            double ux = Math.Sin(yaw) * Math.Sin(pitch), uy = Math.Cos(pitch), uv = Math.Cos(yaw) * Math.Sin(pitch);
            double tx = b.X + ux * b.Height * 0.5, ty = b.Y + uy * b.Height * 0.5, tv = b.V + uv * b.Height * 0.5;
            double dx = x - tx, dv = v - tv;
            double across = dx * Math.Cos(yaw) - dv * Math.Sin(yaw), flat = dx * Math.Sin(yaw) + dv * Math.Cos(yaw);
            if (Math.Abs(across) > b.Width * 0.5 + 1e-6 || Math.Abs(flat) > b.Length * 0.5 * Math.Cos(pitch) + 1e-6) return double.NaN;
            return ty - flat * Math.Tan(pitch);
        }

        [Test]
        public void EveryDeck_IsWhereThePlanHasIt_AndTheWallsUnderItStayOutOfTheWay()
        {
            foreach (LodgePlan plan in BothWaysRound())
            {
                List<LodgeBox> boxes = All(plan);
                int looked = 0;
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (!s.Ride) continue;
                    for (int i = 1; i < 12; i++)
                    {
                        double v = s.V0 + (s.V1 - s.V0) * i / 12.0, x = s.MidX, deck = double.NaN, wall = double.NaN;
                        foreach (LodgeBox b in boxes)
                        {
                            double top = TopAt(b, x, v);
                            if (double.IsNaN(top)) continue;
                            if (b.Role == LodgeBoxRole.Deck) deck = double.IsNaN(deck) ? top : Math.Max(deck, top);
                            else wall = double.IsNaN(wall) ? top : Math.Max(wall, top);
                        }
                        Assert.AreEqual(s.TopAt(v), deck, 0.02, $"{s.Kind} at v {v:F1}");
                        if (!double.IsNaN(wall)) Assert.Less(wall, deck - 0.6, $"the wall under the {s.Kind} at v {v:F1} leaves a clear place to stand");
                        looked++;
                    }
                }
                Assert.Greater(looked, 300);
            }
        }

        [Test]
        public void WhatStandsOnTheFloor_IsSolidFromTheSnowUp()
        {
            foreach (LodgePlan plan in BothWaysRound())
            {
                List<LodgeBox> boxes = All(plan);
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (s.Overhead || s.Ride) continue;
                    double worst = 0;
                    for (int i = 1; i < 10; i++)
                    {
                        double v = s.V0 + (s.V1 - s.V0) * i / 10.0, best = double.NegativeInfinity;
                        foreach (LodgeBox b in boxes)
                        {
                            double top = TopAt(b, s.MidX, v);
                            if (!double.IsNaN(top)) best = Math.Max(best, top);
                        }
                        worst = Math.Max(worst, s.TopAt(v) - best);
                    }
                    Assert.Less(worst, LodgeBoxes.SliceDrop + 0.15, $"{s.Kind} at v {s.V0:F0}");
                }
                foreach (LodgeBox b in boxes)
                {
                    if (b.Kind == LodgeSolidKind.Canopy && !b.Fence) continue;
                    double foot = b.Y - b.Height * 0.5 * Math.Cos(b.Pitch * Math.PI / 180);
                    if (b.Role == LodgeBoxRole.Wall) Assert.Less(foot - 0.01, LodgeFloor.Height(b.V), $"{b.Kind} at v {b.V:F0} hangs over the floor");
                }
            }
        }

        [Test]
        public void TheWayUnderEveryCanopy_IsHighEnough()
        {
            foreach (LodgePlan plan in BothWaysRound())
            {
                foreach (LodgeBox b in All(plan))
                {
                    if (b.Kind != LodgeSolidKind.Canopy || b.Fence) continue;
                    for (int i = -5; i <= 5; i++)
                    {
                        double v = b.V + b.Length * 0.099 * i, under = TopAt(b, b.X, v);
                        if (double.IsNaN(under)) continue;
                        under -= b.Height / Math.Cos(b.Pitch * Math.PI / 180);
                        Assert.Greater(under - LodgeFloor.Height(v), LodgePlan.RoomCeiling - 0.05);
                    }
                }
            }
        }

        [Test]
        public void EveryFence_IsClosedFromEndToEnd()
        {
            foreach (LodgePlan plan in BothWaysRound())
            {
                List<LodgeBox> boxes = All(plan);
                foreach (LodgeFence f in plan.Fences)
                {
                    for (int i = 1; i < 200; i++)
                    {
                        double t = i / 200.0, x = f.Ax + (f.Bx - f.Ax) * t, v = f.Av + (f.Bv - f.Av) * t, best = double.NegativeInfinity;
                        foreach (LodgeBox b in boxes)
                        {
                            double top = b.Fence ? TopAt(b, x, v) : double.NaN;
                            if (!double.IsNaN(top)) best = Math.Max(best, top);
                        }
                        Assert.Greater(best - LodgeFloor.Height(v), f.Height - 0.2, $"the fence from ({f.Ax:F0}, {f.Av:F0}) at v {v:F0}");
                    }
                }
            }
        }

        // A box tilted with the floor has leaning ends: below a bank, where the floor flattens, they lean apart
        [Test]
        public void NoFence_HasAGapBesideTheRider_WhereItsPiecesMeet()
        {
            foreach (LodgePlan plan in BothWaysRound())
            {
                List<LodgeBox> boxes = All(plan);
                foreach (LodgeFence f in plan.Fences)
                {
                    int steps = (int)((f.Bv - f.Av) / 0.05);
                    for (int i = 1; i < steps; i++)
                    {
                        double t = (double)i / steps, x = f.Ax + (f.Bx - f.Ax) * t, v = f.Av + (f.Bv - f.Av) * t;
                        // The last of a run's own leaning end is no joint
                        if (f.Bv - v < 0.8) break;
                        for (double up = 0.2; up < Math.Min(1.8, f.Height - 0.3); up += 0.4)
                        {
                            double y = LodgeFloor.Height(v) + up;
                            Assert.IsTrue(boxes.Exists(b => b.Fence && Holds(b, x, y, v)), $"a gap in the fence at x {x:F1}, v {v:F2}, {up:F1} m up");
                        }
                    }
                }
            }
        }

        private static bool Holds(in LodgeBox b, double x, double y, double v)
        {
            double pitch = b.Pitch * Math.PI / 180, yaw = b.Yaw * Math.PI / 180, dx = x - b.X, dy = y - b.Y, dv = v - b.V;
            double across = dx * Math.Cos(yaw) - dv * Math.Sin(yaw), flat = dx * Math.Sin(yaw) + dv * Math.Cos(yaw);
            double along = flat * Math.Cos(pitch) - dy * Math.Sin(pitch), over = flat * Math.Sin(pitch) + dy * Math.Cos(pitch);
            return Math.Abs(across) <= b.Width * 0.5 + 1e-6 && Math.Abs(along) <= b.Length * 0.5 + 1e-6 && Math.Abs(over) <= b.Height * 0.5 + 1e-6;
        }

        [Test]
        public void AChunk_HasAtMost250Colliders_AndEveryPieceOnce()
        {
            int worst = 0, worstLines = 0, worstDecks = 0;
            var part = new List<LodgeBox>();
            for (int cycle = 0; cycle < 16; cycle++)
            {
                for (int lane = 0; lane < 3; lane++)
                {
                    var plan = new LodgePlan(Seed, cycle, lane);
                    int all = All(plan).Count, sum = 0;
                    for (double z = Math.Floor((plan.StartZ - 128) / 256) * 256 + 128 - 256; z < plan.StartZ + 900; z += 256)
                    {
                        double v0 = z - plan.StartZ, v1 = v0 + 256;
                        part.Clear();
                        LodgeBoxes.InRange(plan, v0, v1, part);
                        sum += part.Count;
                        int lines = 0, decks = 0;
                        foreach (LodgeLine line in plan.Lines)
                        {
                            double v = (line.V0 + line.V1) * 0.5;
                            if (v < v0 || v >= v1) continue;
                            lines++;
                            decks += line.V.Length - 1;
                        }
                        worst = Math.Max(worst, part.Count);
                        worstDecks = Math.Max(worstDecks, decks);
                        worstLines = Math.Max(worstLines, lines);
                    }
                    Assert.AreEqual(all, sum, "each piece belongs to one chunk");
                }
            }
            TestContext.WriteLine($"most colliders a chunk {worst}, most grind lines {worstLines}, of {worstDecks} pieces");
            Assert.LessOrEqual(worst, 240, "with room for a kicker's trigger and the mat's");
            // Closed until a rider rides on to one (GrindLineGate), so no part of the count above
            Assert.LessOrEqual(worstLines, 56);
        }

        [Test]
        public void ACrestChunk_HasAtMost250Trunks()
        {
            var settings = new TerrainFeatureSettings();
            var trees = new List<LodgeLayout.CrestTree>();
            int worst = 0;
            for (int cz = CourseRows.First(CourseSection.Lodge) - 2; cz <= CourseRows.Last(CourseSection.Lodge) + 2; cz++)
            {
                trees.Clear();
                LodgeLayout.CrestTrees(Seed, settings, 128, cz * 256 - 128, 384, cz * 256 + 128, trees);
                int solid = 0;
                foreach (LodgeLayout.CrestTree t in trees) if (t.Solid) solid++;
                worst = Math.Max(worst, solid);
            }
            Assert.Greater(worst, 60);
            Assert.LessOrEqual(worst, 250);
        }
    }
}
