using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The shape of the cliff section (CliffTerraces): four jagged lips across the whole mountain with nothing between a
    /// wall and a slope, gentle landings, ways down close enough together, and rock on every wall.
    /// </summary>
    [TestFixture]
    public class CliffTerracesTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 2026, -5 };
        private const int Side = 160;       // columns either side of x = 0
        private const double Cell = CliffTerraces.Cell;

        // The snow over the section's start, plane and all, at a vertex
        private static double Y(int seed, int cycle, int column, double v) => CliffTerraces.Height(seed, cycle, column * Cell, v) - CliffTerraces.Fall(v);

        [Test]
        public void Snow_IsASlopeOrAWall_NeverARoundedHill_AndNeverFlat()
        {
            int rows = (int)(CourseMap.CliffsLength / Cell);
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (int c = -Side; c < Side; c++)
                    {
                        int level = 0;
                        for (int j = 0; j < rows; j++)
                        {
                            double here = Y(seed, cycle, c, j * Cell);
                            double down = here - Y(seed, cycle, c, (j + 1) * Cell), across = Math.Abs(here - Y(seed, cycle, c + 1, j * Cell));
                            string at = "seed " + seed + " cycle " + cycle + " column " + c + " v " + j * Cell;
                            Assert.IsTrue(down <= CliffTerraces.MaxStep || down >= CliffTerraces.MinWall, at + " falls " + down);
                            Assert.IsTrue(across <= CliffTerraces.MaxStep || across >= CliffTerraces.MinWall, at + " steps across " + across);
                            Assert.Greater(down, 0.04 * Cell, at + ": the way down never runs level or uphill");
                            level = down < CliffTerraces.MaxStep && down > 0.63 * Cell ? level + 1 : 0;
                            Assert.AreEqual(0, level, at + ": snow is never steeper than 0.63, it is " + down / Cell);
                        }
                    }
                }
            }
        }

        [Test]
        public void Section_LeavesAndMeetsTheSlope_WithoutAStep()
        {
            foreach (int seed in Seeds)
            {
                for (int c = -Side; c < Side; c += 7)
                {
                    Assert.AreEqual(0, CliffTerraces.Height(seed, 0, c * Cell, 0), 1e-9);
                    Assert.AreEqual(0, CliffTerraces.Height(seed, 0, c * Cell, CourseMap.CliffsLength), 1e-9);
                    Assert.Less(Math.Abs(CliffTerraces.Height(seed, 0, c * Cell, 4)), 0.1);
                    Assert.Less(Math.Abs(CliffTerraces.Height(seed, 0, c * Cell, CourseMap.CliffsLength - 4)), 0.1);
                }
            }
        }

        [Test]
        public void Lips_StandFifteenToTwentyFiveMetresOverAFootAtOneLevel_AndNeverLeaveTheirRow()
        {
            int over = 0, all = 0;
            foreach (int seed in Seeds)
            {
                for (int row = 0; row < CliffTerraces.Rows; row++)
                {
                    int moved = 0;
                    for (int c = -Side; c < Side; c++)
                    {
                        CliffTerraces.LipColumn at = CliffTerraces.Column(seed, 0, row, c), next = CliffTerraces.Column(seed, 0, row, c + 1);
                        Assert.That(at.Height, Is.InRange(CliffTerraces.LowestLip - 1e-9, CliffTerraces.HighestLip));
                        Assert.LessOrEqual(Math.Abs(at.Edge - CliffTerraces.RowV(row)), CliffTerraces.MaxShift * Cell);
                        Assert.LessOrEqual(Math.Abs(at.Edge - next.Edge), CliffTerraces.MaxJog * Cell);
                        Assert.AreEqual(0, Math.IEEERemainder(at.Lip, Cell), 1e-9, "a lip is a row of the snow's grid");

                        // The foot lies ten metres under the plane whatever the lip does
                        Assert.AreEqual(-CliffTerraces.FootBelow, CliffTerraces.Height(seed, 0, c * Cell, at.Edge + Cell), 1e-9);
                        if (at.Edge != next.Edge) moved++;
                        if (at.Height > 20) over++;
                        all++;
                    }
                    Assert.Greater(moved, Side / 4, "the edge is jagged in plan, seed " + seed + " row " + row);
                }
            }
            Assert.Less((double)over / all, 0.4, "mostly 15 to 20 m");
            Assert.Greater(over, 0);
        }

        [Test]
        public void Lips_AreNotOneWallRepeated()
        {
            foreach (int seed in Seeds)
            {
                var shapes = new Dictionary<string, int>();
                int spans = 0;
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (int row = 0; row < CliffTerraces.Rows; row++)
                    {
                        for (int from = -Side; from + 16 <= Side; from += 16)
                        {
                            var shape = new System.Text.StringBuilder();
                            for (int c = from; c < from + 16; c++) shape.Append((CliffTerraces.Column(seed, cycle, row, c).Edge - CliffTerraces.RowV(row)) / Cell).Append(',');
                            shapes.TryGetValue(shape.ToString(), out int times);
                            shapes[shape.ToString()] = times + 1;
                            spans++;
                        }
                    }
                }
                Assert.Greater(shapes.Count, spans * 0.85, "64 m of edge seldom comes twice, seed " + seed);
                foreach (int times in shapes.Values) Assert.LessOrEqual(times, 6, "seed " + seed);
            }
        }

        [Test]
        public void Ways_AreCloseTogether_TakeTurns_AndDoNotLineUpFromLipToLip()
        {
            foreach (int seed in Seeds)
            {
                for (int row = 0; row < CliffTerraces.Rows; row++)
                {
                    for (int i = -12; i < 12; i++)
                    {
                        CliffWay way = CliffTerraces.Way(seed, 0, row, i), next = CliffTerraces.Way(seed, 0, row, i + 1);
                        Assert.That(next.X - way.X, Is.InRange(44.0, CliffTerraces.WayMost));
                        Assert.AreNotEqual(way.Kind, next.Kind, "a jump and a channel by turns");
                        Assert.AreEqual(i, CliffTerraces.WayBefore(seed, 0, row, way.X));

                        double width = (way.Last - way.First) * Cell;
                        if (way.Kind == CliffWayKind.Jump)
                        {
                            Assert.AreEqual(CliffTerraces.LaneAtLip, width, 1e-9);
                            for (int c = way.First; c <= way.Last; c++) Assert.AreEqual(way.Lip, CliffTerraces.Column(seed, 0, row, c).Lip, "a jump lane's lip is straight");
                            Assert.Greater(CliffTerraces.Column(seed, 0, row, way.First - 1).Lip, way.Lip, "and a notch: the rock beside it stands further out");
                            Assert.Greater(CliffTerraces.Column(seed, 0, row, way.Last + 1).Lip, way.Lip);
                        }
                        else
                        {
                            Assert.That(width, Is.InRange(16.0, 24.0));
                            Assert.That(way.Step, Is.InRange(CliffTerraces.ChannelDropMin, CliffTerraces.ChannelDropMax));
                            double foot = way.Edge + Cell;
                            double floor = (Y(seed, 0, way.First + 2, way.Lip + Cell) - Y(seed, 0, way.First + 2, foot)) / (way.Edge - way.Lip);
                            Assert.That(floor, Is.InRange(row == 0 ? 0.44 : 0.5, 0.63), "the floor of a channel " + seed + " " + row + " " + i);
                        }

                        if (row == 0) continue;
                        double nearest = double.MaxValue;
                        int above = CliffTerraces.WayBefore(seed, 0, row - 1, way.X);
                        for (int k = above; k <= above + 1; k++) nearest = Math.Min(nearest, Math.Abs(CliffTerraces.Way(seed, 0, row - 1, k).X - way.X));
                        Assert.Greater(nearest, 15, "each landing asks for a new line");
                    }
                }
            }
        }

        [Test]
        public void BoardIsThrownOffEveryEdge()
        {
            foreach (int seed in Seeds)
            {
                for (int row = 0; row < CliffTerraces.Rows; row++)
                {
                    for (int c = -Side; c < Side; c++)
                    {
                        CliffTerraces.LipColumn at = CliffTerraces.Column(seed, 0, row, c);
                        double step = Y(seed, 0, c, at.Lip) - Y(seed, 0, c, at.Lip + Cell);
                        Assert.That(step - at.Step, Is.InRange(-1e-6, at.Channel ? 2.5 : 1e-6), "in a channel the slope's own fall comes on top");
                        Assert.IsTrue(CrestPop.TooSteep((float)(1 / Math.Sqrt(1 + step * step / (Cell * Cell)))), "nothing sticks to a wall of " + step);
                    }
                }
            }
        }

        [Test]
        public void EachLip_IsBuiltByOneRowOfChunks_AndNoChunkBuildsTwo()
        {
            for (int cycle = 0; cycle < 12; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Cliffs, cycle);
                var built = new List<int>();
                for (int z = (int)(start / 256) - 2; z < (start + CourseMap.CliffsLength) / 256 + 2; z++)
                {
                    if (!CliffTerraces.TryGetFaceRow(z, 256, out int found, out int row)) continue;
                    Assert.AreEqual(cycle, found);
                    built.Add(row);
                    double lip = start + CliffTerraces.RowV(row);
                    Assert.Less(lip, (z + 0.5) * 256 + 1, "a lip is never built by a chunk above it");
                    Assert.Greater(lip, (z - 0.5) * 256 - 49, "nor by one far below");
                }
                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, built);
            }
            Assert.IsFalse(CliffTerraces.TryGetFaceRow(0, 256, out _, out _));
            Assert.IsFalse(CliffTerraces.TryGetFaceRow(-3, 256, out _, out _));
        }

        // A chunk's face, over the snow as drawn without the base noise
        private static RockFaceArt.Built Face(CliffScene scene, int cycle, int row, int chunkX, bool light, out double originX, out double originZ, out RockFaceSpec spec)
        {
            double ox = chunkX * 256.0, oz = Math.Round((CourseMap.SectionStart(CourseSection.Cliffs, cycle) + CliffTerraces.RowV(row)) / 256) * 256;
            spec = CliffTerraces.Face(scene.Seed, cycle, row, chunkX * 64 - 32, chunkX * 64 + 32, ox, oz, scene.Snow, light);
            spec.Ground = (x, z) => (float)scene.Snow(ox + x, oz + z);
            originX = ox;
            originZ = oz;
            return RockFaceArt.Build("face", spec);
        }

        [Test]
        public void Rock_StaysInTheChunksBudget([Values(false, true)] bool light)
        {
            int most = 0;
            double sum = 0, count = 0;
            foreach (int seed in new[] { 1, 42, 2026 })
            {
                var scene = new CliffScene(seed);
                for (int row = 0; row < CliffTerraces.Rows; row++)
                {
                    for (int x = -2; x <= 2; x++)
                    {
                        RockFaceArt.Built built = Face(scene, 0, row, x, light, out _, out _, out _);
                        most = Math.Max(most, built.Model.TriangleCount);
                        sum += built.Model.TriangleCount;
                        count++;
                        Assert.LessOrEqual(built.Model.Parts.Count, 3);
                    }
                }
            }
            TestContext.WriteLine("light " + light + ": most " + most + ", average " + (sum / count).ToString("F0"));
            Assert.LessOrEqual(most, light ? 3000 : 6000);
            Assert.LessOrEqual(sum / count, light ? 2500 : 5200);
        }

        [Test]
        public void EveryLip_HasACapToRideToItsEdge_AndClearSnowInTheLanes()
        {
            var scene = new CliffScene(42);
            for (int row = 0; row < CliffTerraces.Rows; row++)
            {
                RockFaceArt.Built built = Face(scene, 0, row, 0, false, out double ox, out double oz, out _);
                double start = CourseMap.SectionStart(CourseSection.Cliffs, 0);
                for (int c = -30; c < 30; c++)
                {
                    CliffTerraces.LipColumn at = CliffTerraces.Column(42, 0, row, c);
                    if (at.Lip != CliffTerraces.Column(42, 0, row, c - 1).Lip || at.Lip != CliffTerraces.Column(42, 0, row, c + 1).Lip) continue;
                    double z = start + at.Lip, x = c * Cell;
                    double cap = CliffScene.Top(built.Cap, x - ox, z + 3.5 - oz);
                    Assert.IsFalse(double.IsNaN(cap), "no cap at column " + c + " of row " + row);
                    double carriedOn = scene.Snow(x, z) - (scene.Snow(x, z - 4) - scene.Snow(x, z)) * 3.5 / 4;
                    Assert.AreEqual(carriedOn, cap, 0.9, "the cap carries the approach on over the wall: column " + c + " row " + row + " part " + at.Part + at.Way.Kind);
                    if (at.Part <= 0) continue;

                    // In a way down nothing stands over the snow at the edge
                    double rock = CliffScene.Top(built.Solid, x - ox, z + 2 - oz);
                    Assert.IsTrue(double.IsNaN(rock) || rock < scene.Snow(x, z) + 0.3, "rock in the way at column " + c + " of row " + row);
                }
            }
        }

        [Test]
        public void Channels_HaveRockDownBothSides()
        {
            var scene = new CliffScene(42);
            double start = CourseMap.SectionStart(CourseSection.Cliffs, 0);
            int looked = 0;
            for (int row = 0; row < CliffTerraces.Rows; row++)
            {
                RockFaceArt.Built built = Face(scene, 0, row, 0, false, out double ox, out double oz, out _);
                for (int i = -4; i <= 4; i += 2)
                {
                    CliffWay way = CliffTerraces.Way(42, 0, row, i);
                    if (Math.Abs(way.X) > 96) continue;
                    foreach (int side in new[] { -1, 1 })
                    {
                        // Halfway down, a ray from the floor's middle to the side at breast height
                        double z = start + 0.5 * (way.Lip + way.Edge) + 1;
                        double y = scene.Snow(way.X, z) + 2;
                        double hit = Across(built.Solid, way.X - ox, y, z - oz, side);
                        looked++;
                        Assert.That(hit, Is.InRange(5.0, 18.0), "row " + row + " way " + i + " side " + side);
                    }
                }
            }
            Assert.Greater(looked, 4);
        }

        // How far along x a level ray goes before it meets a triangle; infinity where it meets none
        private static double Across(List<Vec3> triangles, double x, double y, double z, int side)
        {
            double best = double.PositiveInfinity;
            for (int i = 0; i + 2 < triangles.Count; i += 3)
            {
                Vec3 a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                double area = (b.Z - a.Z) * (double)(c.Y - a.Y) - (c.Z - a.Z) * (double)(b.Y - a.Y);
                if (Math.Abs(area) < 1e-9) continue;
                double u = ((z - a.Z) * (c.Y - a.Y) - (c.Z - a.Z) * (y - a.Y)) / area;
                double v = ((b.Z - a.Z) * (y - a.Y) - (z - a.Z) * (b.Y - a.Y)) / area;
                if (u < 0 || v < 0 || u + v > 1) continue;
                double away = (a.X + u * (b.X - a.X) + v * (c.X - a.X) - x) * side;
                if (away > 0 && away < best) best = away;
            }
            return best;
        }
    }
}
