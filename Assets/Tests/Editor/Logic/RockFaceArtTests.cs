using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The rock faces of the cliffs (RockFaceArt): upright, broken, never the same twice, and within their budget.</summary>
    [TestFixture]
    public class RockFaceArtTests
    {
        private static ArtPart Part(ArtModel model, string name) => model.Parts.FirstOrDefault(p => p.Name == name);

        // A straight wall of the given height across a plain slope
        private static RockFaceSpec Wall(int seed, StepOutline.Facing facing, double height, int from, int to, bool light, float block, float band)
        {
            double Snow(double x, double z)
            {
                double across = facing == StepOutline.Facing.DownSlope ? z : facing == StepOutline.Facing.East ? x : -x;
                double step = across <= 0 ? height : across >= 4 ? 0 : height * (1 - across / 4);
                return step - 0.25 * z;
            }

            var spec = new RockFaceSpec { Seed = seed, BlockWidth = block, BandHeight = band, Light = light };
            StepOutline.Build(spec, facing, -16 - 2, 16 + 2, from, to, 1, k => new StepOutline.Column { Lip = 0, Crest = 1.5f }, Snow);
            spec.Ground = (x, z) => (float)Snow(x, z);
            return spec;
        }

        // As CliffScene.Front, far back where there is nothing
        private static double Out(List<Vec3> triangles, double x, double y)
        {
            double z = CliffScene.Front(triangles, x, y);
            return double.IsNaN(z) ? -100 : z;
        }

        private static List<string> Triangles(IEnumerable<Vec3> points)
        {
            var list = new List<string>();
            var three = new List<string>();
            foreach (Vec3 v in points)
            {
                three.Add(FormattableString.Invariant($"{v.X:F4} {v.Y:F4} {v.Z:F4}"));
                if (three.Count < 3) continue;
                list.Add(string.Join("|", three));
                three.Clear();
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        [Test]
        public void SameSeed_SameFace_OtherSeed_OtherFace()
        {
            List<string> Rock(int seed) => Triangles(Part(RockFaceArt.Build("f", Wall(seed, StepOutline.Facing.DownSlope, 12, -8, 8, false, 2, 3)).Model, RockFaceArt.RockPart).Vertices);
            CollectionAssert.AreEqual(Rock(5), Rock(5));
            CollectionAssert.AreNotEqual(Rock(5), Rock(6));
        }

        [Test]
        public void TwoChunksShares_MakeTheWholeWall([Values] StepOutline.Facing facing, [Values(2f, 6f)] float block)
        {
            RockFaceArt.Built whole = RockFaceArt.Build("f", Wall(9, facing, 16, -16, 16, false, block, 3.2f));
            RockFaceArt.Built first = RockFaceArt.Build("f", Wall(9, facing, 16, -16, 0, false, block, 3.2f));
            RockFaceArt.Built second = RockFaceArt.Build("f", Wall(9, facing, 16, 0, 16, false, block, 3.2f));

            CollectionAssert.AreEqual(Triangles(whole.Cap), Triangles(first.Cap.Concat(second.Cap)), "cap");
            CollectionAssert.AreEqual(Triangles(whole.Solid), Triangles(first.Solid.Concat(second.Solid)), "solid");
            foreach (ArtPart part in whole.Model.Parts)
            {
                var shares = Part(first.Model, part.Name).Vertices.Concat(Part(second.Model, part.Name).Vertices);
                CollectionAssert.AreEqual(Triangles(part.Vertices), Triangles(shares), part.Name);
            }
        }

        [Test]
        public void Face_IsUpright_AndNothingStandsPastTheEdge()
        {
            int looked = 0, over = 0;
            foreach (double height in new[] { 5.0, 7.0, 10.0, 13.0 })
            {
                CliffScene scene = CliffScene.WithDrop(height, out DropFeature d);
                RockFaceArt.Built built = scene.Face(in d, false, out double ox, out double oz);
                var rock = Part(built.Model, RockFaceArt.RockPart).Vertices.Concat(Part(built.Model, RockFaceArt.DarkPart).Vertices).ToList();

                List<Vec3> snow = Part(built.Model, GroundScatter.SnowPart).Vertices;
                for (double x = d.LipX - d.Core; x <= d.LipX + d.Core; x += 0.7)
                {
                    double edge = double.NaN;
                    for (double z = d.LipZ + 3; z < d.LipZ + 7; z += 0.02)
                    {
                        if (!double.IsNaN(CliffScene.Top(built.Cap, x - ox, z - oz))) edge = z;
                    }
                    double top = CliffScene.Top(built.Cap, x - ox, edge - 0.1 - oz), foot = scene.Snow(x, edge);
                    Assert.Greater(top - foot, 0.7 * height, "the whole drop is one edge");

                    // From just under the cap's snow to the rubble at the foot. above: the furthest out
                    // that anything stands over the height looked at
                    double above = Math.Max(Out(rock, x - ox, top - 1.15), Out(snow, x - ox, top - 0.3)) + oz;
                    for (double y = top - 1.2; y > foot + 0.6; y -= 0.07)
                    {
                        double front = CliffScene.Front(rock, x - ox, y) + oz;
                        string at = $"{height} m at x {x - d.LipX:F1}, {top - y:F1} m down: {front - edge:F2}";
                        if (double.IsNaN(front))
                        {
                            // The cap's snow hangs over the low places in the rock's top
                            Assert.Less(top - y, RockFaceArt.CapThickness + RockFaceArt.MoreCap + 0.3, at + ": a hole in the rock");
                            Assert.IsFalse(double.IsNaN(CliffScene.Front(snow, x - ox, y)), at + ": a hole under the cap");
                            continue;
                        }
                        looked++;
                        if (front < above - RockFaceArt.MostOverhang - 0.02) over++;
                        above = Math.Max(above, front);
                        if (top - y < RockFaceArt.LipClear) Assert.LessOrEqual(front, edge + 0.03, at);
                    }
                }
            }

            // The cracks lean a little, so the corner of a block can stand over the block beside the one
            // below it in a strip a hand wide; nowhere else does anything hang out further than it may
            Assert.Greater(looked, 5000);
            Assert.Less(over, looked * 0.02, "overhangs");
            TestContext.WriteLine($"overhang: {over} of {looked}");
        }

        [Test]
        public void Face_IsLayeredAndBroken_NotAFlatWall()
        {
            // How far out the rock stands, over a fine grid of a plain wall: ledges and buttresses of a
            // metre and more, blocks beside blocks at other depths, and no stretch that comes round again
            RockFaceArt.Built built = RockFaceArt.Build("f", Wall(3, StepOutline.Facing.DownSlope, 14, -16, 16, false, 2, 3.1f));
            List<Vec3> rock = Part(built.Model, RockFaceArt.RockPart).Vertices.Concat(Part(built.Model, RockFaceArt.DarkPart).Vertices).ToList();
            const int columns = 120, rows = 20;
            var depth = new double[columns, rows];
            double least = double.MaxValue, most = double.MinValue;
            int steps = 0;
            for (int i = 0; i < columns; i++)
            {
                for (int j = 0; j < rows; j++)
                {
                    depth[i, j] = CliffScene.Front(rock, -60 + i, 1.5 + j * 0.5);
                    Assert.IsFalse(double.IsNaN(depth[i, j]), $"a hole at ({i}, {j})");
                    least = Math.Min(least, depth[i, j]);
                    most = Math.Max(most, depth[i, j]);
                    if (i > 0 && Math.Abs(depth[i, j] - depth[i - 1, j]) > 0.15) steps++;
                }
            }
            Assert.Greater(most - least, 1.2, "relief");
            Assert.Greater(steps, columns * rows / 8, "blocks at different depths");

            for (int shift = 4; shift <= 60; shift++)
            {
                double off = 0;
                int n = 0;
                for (int i = 0; i + shift < columns; i++)
                {
                    for (int j = 0; j < rows; j++, n++) off += Math.Abs(depth[i, j] - depth[i + shift, j]);
                }
                Assert.Greater(off / n, 0.1, "the face repeats every " + shift + " m");
            }
        }

        [Test]
        public void Lip_IsUnevenInPlanAndInHeight()
        {
            // Along every cliff's lip the top of rock and snow rises and falls, and the edge moves in and
            // out: by a cell of the grid or more on nearly all of them
            var scene = new CliffScene(42);
            int cliffs = 0, stepped = 0;
            foreach (DropFeature drop in scene.Drops().Where(f => f.IsCliff))
            {
                cliffs++;
                Uneven(scene, drop, out double height, out double plan);
                Assert.Greater(height, 1.0, "in height");
                Assert.Greater(plan, 0.8, "in plan");
                if (plan > 3.5) stepped++;
            }
            Assert.Greater(cliffs, 5);
            Assert.GreaterOrEqual(stepped, cliffs * 9 / 10, "notches and buttresses");
        }

        private static void Uneven(CliffScene scene, DropFeature d, out double height, out double plan)
        {
            RockFaceArt.Built built = scene.Face(in d, false, out double ox, out double oz);
            var all = built.Model.Parts.SelectMany(p => p.Vertices).ToList();
            double least = double.MaxValue, most = double.MinValue, back = double.MaxValue, front = double.MinValue;
            double wide = d.Core + d.Shoulder * 0.6;
            for (double x = d.LipX - wide; x < d.LipX + wide; x += 1.5)
            {
                double high = double.NaN, edge = double.NaN;
                for (double z = d.LipZ - 9; z < d.LipZ + 10; z += 0.25)
                {
                    if (double.IsNaN(CliffScene.Top(built.Cap, x - ox, z - oz))) continue;
                    double rise = CliffScene.Top(all, x - ox, z - oz) - scene.Snow(x, CliffStep.LipRow(scene.Seed, in d, x));
                    if (double.IsNaN(high) || rise > high) high = rise;
                    edge = z;
                }
                least = Math.Min(least, high);
                most = Math.Max(most, high);
                back = Math.Min(back, edge);
                front = Math.Max(front, edge);
            }
            height = most - least;
            plan = front - back;
        }

        [Test]
        public void Lane_HasNoRockAboveTheEdge_AndOnlyLowRubbleBelow()
        {
            foreach (double height in new[] { 5.0, 7.0, 10.0, 13.0 })
            {
                CliffScene scene = CliffScene.WithDrop(height, out DropFeature d);
                RockFaceArt.Built built = scene.Face(in d, false, out double ox, out double oz);
                foreach (ArtPart part in built.Model.Parts)
                {
                    if (part.Name == GroundScatter.SnowPart) continue;
                    foreach (Vec3 v in part.Vertices)
                    {
                        if (Math.Abs(ox + v.X - d.LipX) > d.Core) continue;
                        double top = CliffScene.Top(built.Cap, v.X, Math.Min(v.Z, CliffStep.Cell + 0.3));
                        if (!double.IsNaN(top)) Assert.LessOrEqual(v.Y, top + 0.01, "rock through the cap in the lane");
                        if (v.Z > CliffStep.Cell + StepOutline.Proud + 3.7)       // past the foot of the face itself
                        {
                            Assert.LessOrEqual(v.Y - scene.Snow(ox + v.X, oz + v.Z), RockFaceArt.ClearRubble + 0.05, "rubble where riders land");
                        }
                    }
                }
            }
        }

        [Test]
        public void Faces_StayInTheChunksBudget([Values(false, true)] bool light)
        {
            // Every chunk's own faces, as TerrainGenerator shares them out
            var totals = new List<int>();
            int most = 0, mostSolid = 0;
            foreach (int seed in new[] { 1, 42, 2026 })
            {
                var scene = new CliffScene(seed);
                foreach (var chunk in scene.Drops().GroupBy(d => ((int)Math.Floor(d.LipX / 256 + 0.5), (int)Math.Floor(d.LipZ / 256 + 0.5))))
                {
                    int sum = 0, faces = chunk.Count();
                    foreach (DropFeature drop in chunk)
                    {
                        DropFeature d = drop;
                        RockFaceArt.Built built = scene.Face(in d, light, out _, out _, faces);
                        Assert.LessOrEqual(built.Model.Parts.Count, 3, "draws");
                        foreach (ArtPart part in built.Model.Parts) Assert.Less(part.Vertices.Count / 3, 21845);
                        foreach (Vec3 v in built.Model.Parts.SelectMany(p => p.Vertices).Concat(built.Solid).Concat(built.Cap))
                        {
                            Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z) || float.IsInfinity(v.X + v.Y + v.Z));
                        }
                        sum += built.Model.TriangleCount;
                        mostSolid = Math.Max(mostSolid, built.Solid.Count / 3);
                    }
                    totals.Add(sum);
                    most = Math.Max(most, sum);
                }
            }
            TestContext.WriteLine($"light {light}: most {most}, average {totals.Average():F0} triangles over {totals.Count} chunks with a face; solid {mostSolid}");
            Assert.LessOrEqual(most, light ? 3000 : 6000);
            Assert.LessOrEqual(mostSolid, 3500, "triangles to collide with");
        }

        [Test]
        public void NothingToBuild_IsAnEmptyModel()
        {
            Assert.AreEqual(0, RockFaceArt.Build("f", null).Model.TriangleCount);
            Assert.AreEqual(0, RockFaceArt.Build("f", new RockFaceSpec()).Model.TriangleCount);
        }
    }
}
