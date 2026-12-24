using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Alpine Lodge's art (LodgeHallArt): within its budgets for every lodge and wherever the chunks cut
    /// it, whole numbers only, standing where the plan has it, and its words all in letters there are.
    /// </summary>
    [TestFixture]
    public class LodgeHallArtTests
    {
        private const int Seed = 42;

        private static LodgeHallArt.ChunkBuild Build(LodgePlan plan, double v0, bool light)
        {
            var build = new LodgeHallArt.ChunkBuild(plan, null, plan.CentreX, plan.StartZ + v0 + 128, 0, null, light);
            while (!build.Done) build.Step();
            return build;
        }

        private static IEnumerable<double> Cuts(LodgePlan plan)
        {
            for (double z = Math.Floor((plan.StartZ - 128) / 256) * 256 + 128; z < plan.StartZ + 720; z += 256) yield return z - plan.StartZ;
        }

        private static int Parts(ArtModel model)
        {
            int parts = 0;
            foreach (ArtPart part in model.Parts) if (part.Vertices.Count > 0) parts++;
            return parts;
        }

        [Test]
        public void EveryChunkOfEveryLodge_KeepsToItsTrianglesAndDraws([Values(false, true)] bool light)
        {
            int budget = light ? LodgeHallArt.LightMaxTriangles : LodgeHallArt.MaxTriangles;
            // A kicker's lime band is one more draw (LodgeBuilder)
            int draws = (light ? LodgeHallArt.LightMaxParts : LodgeHallArt.MaxParts) - 1;
            int worst = 0, worstParts = 0, worstLodge = 0, worstPart = 0, leftOut = 0;
            for (int cycle = 0; cycle < 12; cycle++)
            {
                for (int lane = 0; lane < 2; lane++)
                {
                    var plan = new LodgePlan(Seed, cycle, lane);
                    int lodge = 0;
                    foreach (double v0 in Cuts(plan))
                    {
                        LodgeHallArt.ChunkBuild build = Build(plan, v0, light);
                        int count = build.Model.TriangleCount;
                        lodge += count;
                        worst = Math.Max(worst, count);
                        worstParts = Math.Max(worstParts, Parts(build.Model));
                        leftOut = Math.Max(leftOut, build.LeftOut);
                        foreach (ArtPart part in build.Model.Parts) worstPart = Math.Max(worstPart, part.TriangleCount);
                    }
                    worstLodge = Math.Max(worstLodge, lodge);
                }
            }
            TestContext.WriteLine($"light {light}: most triangles a chunk {worst}, a lodge {worstLodge}, a part {worstPart}; most parts {worstParts}; most left out {leftOut}");
            Assert.LessOrEqual(worst, budget);
            Assert.LessOrEqual(worstParts, draws);
            Assert.LessOrEqual(worstLodge, 90000);
            Assert.Less(worstPart, 21845, "a part's vertices fit 16-bit indices");
        }

        // An extra left out for want of triangles must be something a rider only looks at
        [Test]
        public void WhateverStopsABoard_IsAlwaysDrawn([Values(false, true)] bool light)
        {
            int looked = 0;
            for (int cycle = 0; cycle < 12; cycle++)
            {
                var plan = new LodgePlan(Seed, cycle, 0);
                foreach (double v0 in Cuts(plan))
                {
                    LodgeHallArt.ChunkBuild build = Build(plan, v0, light);
                    foreach (LodgeSolid s in plan.Solids)
                    {
                        if (s.Kind != LodgeSolidKind.Post && s.Kind != LodgeSolidKind.Trunk && s.Kind != LodgeSolidKind.FirePit) continue;
                        if (s.MidV < v0 || s.MidV >= v0 + 256) continue;
                        bool drawn = false;
                        foreach (ArtPart part in build.Model.Parts)
                        {
                            foreach (Vec3 p in part.Vertices)
                            {
                                double dx = p.X - s.MidX, dv = p.Z + v0 + 128 - s.MidV, up = p.Y - LodgeFloor.Height(s.MidV);
                                if (dx * dx + dv * dv > 4 || up < 0.3 || up > 4) continue;
                                drawn = true;
                                break;
                            }
                            if (drawn) break;
                        }
                        Assert.IsTrue(drawn, $"nothing to see of the {s.Kind} at x {s.MidX:F1}, v {s.MidV:F1} (cycle {cycle})");
                        looked++;
                    }
                }
            }
            Assert.Greater(looked, 1000);
        }

        [Test]
        public void TheCrest_KeepsToTheBudgetToo([Values(false, true)] bool light)
        {
            var trees = new List<LodgeLayout.CrestTree>();
            int worst = 0;
            for (int cz = CourseRows.First(CourseSection.Lodge) - 2; cz <= CourseRows.Last(CourseSection.Lodge) + 2; cz++)
            {
                trees.Clear();
                LodgeLayout.CrestTrees(Seed, new TerrainFeatureSettings(), 128, cz * 256 - 128, 384, cz * 256 + 128, trees);
                if (trees.Count == 0) continue;
                var build = new LodgeHallArt.ChunkBuild(null, trees, 256, cz * 256, 0, (x, z) => 0f, light);
                while (!build.Done) build.Step();
                worst = Math.Max(worst, build.Model.TriangleCount);
                Assert.LessOrEqual(Parts(build.Model), 3);
            }
            TestContext.WriteLine($"light {light}: a crest chunk {worst}");
            Assert.Greater(worst, 1000);
            Assert.LessOrEqual(worst, light ? 7000 : 12000);
        }

        [Test]
        public void NothingIsNotANumber_AndNothingStandsFarFromTheBuilding()
        {
            var plan = new LodgePlan(Seed, 0, 1);
            foreach (double v0 in Cuts(plan))
            {
                ArtModel model = Build(plan, v0, false).Model;
                foreach (ArtPart part in model.Parts)
                {
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                    foreach (Vec3 p in part.Vertices)
                    {
                        Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z) || float.IsInfinity(p.X + p.Y + p.Z), part.Name);
                        double v = p.Z + v0 + 128;
                        Assert.Less(Math.Abs(p.X), 90, part.Name);
                        Assert.That(v, Is.InRange(-1.0, 720.0), part.Name);
                        Assert.That(p.Y - LodgeFloor.Height(v), Is.InRange(-6.0, 30.0), part.Name);
                    }
                    Assert.LessOrEqual(Math.Max(part.Emission.R, Math.Max(part.Emission.G, part.Emission.B)), 1f);
                }
            }
        }

        // The deck art lies on the deck: whatever snow is drawn over a roof line's middle is its own top
        [Test]
        public void TheRoofsToRide_AreDrawnWhereTheyAre()
        {
            var plan = new LodgePlan(Seed, 0, 0);
            foreach (double v0 in Cuts(plan))
            {
                ArtModel model = Build(plan, v0, false).Model;
                foreach (LodgeSolid s in plan.Solids)
                {
                    if (s.Kind != LodgeSolidKind.RoofLine || s.MidV < v0 || s.MidV >= v0 + 256) continue;
                    double x = s.X0 + (s.X1 - s.X0) * 0.25, drawn = HighestAt(model, GroundScatter.SnowPart, x, s.MidV - v0 - 128);
                    Assert.AreEqual(s.TopAt(s.MidV), drawn, 0.05, $"the roof at v {s.V0:F0}");
                }
            }
        }

        private static double HighestAt(ArtModel model, string name, double x, double z)
        {
            double best = double.NegativeInfinity;
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name != name) continue;
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                    double det = (b.Z - c.Z) * (double)(a.X - c.X) + (c.X - b.X) * (double)(a.Z - c.Z);
                    if (Math.Abs(det) < 1e-9) continue;
                    double wa = ((b.Z - c.Z) * (x - c.X) + (c.X - b.X) * (z - c.Z)) / det, wb = ((c.Z - a.Z) * (x - c.X) + (a.X - c.X) * (z - c.Z)) / det;
                    if (wa < -1e-6 || wb < -1e-6 || wa + wb > 1 + 1e-6) continue;
                    best = Math.Max(best, wa * a.Y + wb * b.Y + (1 - wa - wb) * c.Y);
                }
            }
            return best;
        }

        [Test]
        public void EveryWord_CanBeWritten_AndNoneTellsWhatACoffeeIsFor()
        {
            var words = new List<string> { LodgeHallArt.LodgeWords, LodgeHallArt.CoffeeWord, LodgeHallArt.ExitWords, "SHOPS", "FRONT DESK", "ROOF" };
            words.AddRange(LodgeHallArt.MenuLines);
            words.AddRange(LodgePlan.Names);
            foreach (string word in words)
            {
                Assert.IsTrue(PropArt.CanWrite(word), word);
                foreach (string hint in new[] { "WIN", "FINISH", "BEAT", "CREDIT", "THE END", "ENDING", "SECRET", "100 KM", "100KM", "GOAL", "FINAL", "LAST" })
                {
                    StringAssert.DoesNotContain(hint, word);
                }
            }
            CollectionAssert.AllItemsAreUnique(LodgePlan.Names);
        }

        [Test]
        public void TheLodgesName_FitsTheBoardOverTheDoors()
        {
            Assert.AreEqual(CourseMap.Title(CourseSection.Lodge), LodgeHallArt.LodgeWords, "the signs up the hill and the lodge itself agree");
            float width = PropArt.TextWidth(LodgeHallArt.LodgeWords, LodgeHallArt.LodgeWordsCell);
            Assert.LessOrEqual(width, 2 * LodgeHallArt.LodgeWordsHalf - 1.5, "with room at both ends");
        }

        // The bar's sign reads at 60 m: letters 1.8 m tall, facing up the hill, over the rooms in front of it
        [Test]
        public void TheCoffeeSign_IsTallEnoughToReadFromSixtyMetres()
        {
            double letters = LodgeHallArt.CoffeeCell * 5;
            Assert.GreaterOrEqual(Math.Atan2(letters, 60) * 180 / Math.PI, 1.5, "a degree and a half high at 60 m");
        }

        [Test]
        public void ALodge_IsNeverDrawnFromInsideTheNext()
        {
            double apart = CourseMap.LodgeLanePitch - 2 * LodgeLayout.Footprint;
            Assert.Less(LodgeHallArt.ShowDistance, apart);
            Assert.Less(LodgeHallArt.LightShowDistance, apart);
        }
    }
}
