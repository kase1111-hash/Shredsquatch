using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The couloir's steel cables (CouloirRails): one down every gully in each 700 m of it, 80 to 120 m
    /// long, round the bends with the gully, off its middle and clear of its walls; each belongs to the one
    /// rectangle its top end is in, and there are none with the sections or the features switched off.
    /// </summary>
    [TestFixture]
    public class CouloirRailsTests
    {
        private static List<RailLineSpec> Lines(int seed, double minX, double minZ, double maxX, double maxZ, TerrainFeatureSettings s = null)
        {
            var found = new List<RailLineSpec>();
            CourseMap.CouloirRailLines(seed, s ?? new TerrainFeatureSettings(), minX, minZ, maxX, maxZ, found);
            return found;
        }

        [Test]
        public void EveryGully_HasOneCableInEverySevenHundredMetres()
        {
            foreach (int seed in new[] { 42, 7, 1234 })
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
                    var count = new Dictionary<int, int[]>();
                    foreach (RailLineSpec line in Lines(seed, -1400, start, 1400, start + CourseMap.CouloirLength))
                    {
                        Assert.AreEqual(RailLineLook.SteelCable, line.Look);
                        // Between two snow tunnels that open into the gully there may be no room for more
                        Assert.That(line.PlanLength, Is.InRange(CouloirRails.ShortRun, 120.0));
                        int gully = -1;
                        for (int i = 0; i < line.X.Length; i++)
                        {
                            Assert.IsTrue(CourseMap.TryGetGully(seed, line.X[i], line.Z[i], out CouloirGully g) && g.OnFloor, "on the floor");
                            if (i == 0) gully = g.Index;
                            Assert.AreEqual(gully, g.Index);
                            Assert.AreEqual(CouloirRails.Offset, Math.Abs(line.X[i] - g.CentreX), 1e-6, "beside the middle, round every bend");
                            Assert.Greater(Math.Min(line.X[i] - g.FloorLeftX, g.FloorRightX - line.X[i]), 5, "clear of the banks");
                        }

                        if (Math.Abs(gully) > 7) continue;     // at the edge of what was asked for
                        if (!count.TryGetValue(gully, out int[] rows)) count[gully] = rows = new int[2];
                        rows[(int)((line.Z[0] - start) / CouloirRails.RowLength)]++;
                    }
                    Assert.Greater(count.Count, 12);
                    foreach (int[] rows in count.Values) CollectionAssert.AreEqual(new[] { 1, 1 }, rows);
                }
            }
        }

        [Test]
        public void ACable_CanBeRidden_RoundEveryBend()
        {
            foreach (int seed in new[] { 42, 7, 1234 })
            {
                double start = CourseMap.SectionStart(CourseSection.Couloir, 0);
                foreach (RailLineSpec line in Lines(seed, -700, start, 700, start + CourseMap.CouloirLength))
                {
                    RailLineSpec spec = line;
                    spec.Ground = (x, z) => -CourseMap.Drop(z) + CourseMap.CouloirWall(seed, x, z);
                    RailLinePlan plan = RailLinePlan.Make(spec);
                    Assert.IsNotNull(plan);
                    Assert.That(plan.Length, Is.InRange(RailLinePlan.MinLength, RailLinePlan.MaxUsual));
                    for (int i = 1; i < plan.Count - 1; i++) Assert.LessOrEqual(plan.KinkAt(i), RailLinePlan.MaxKink, $"seed {seed} knot {i}");
                }
            }
        }

        [Test]
        public void ALine_BelongsToTheRectangleItsTopIsIn()
        {
            double start = CourseMap.SectionStart(CourseSection.Couloir, 0);
            int whole = Lines(42, -512, start - 200, 512, start + 1500).Count, parts = 0;
            for (double x = -512; x < 512; x += 128)
            {
                for (double z = start - 200; z < start + 1500; z += 100) parts += Lines(42, x, z, x + 128, Math.Min(z + 100, start + 1500)).Count;
            }
            Assert.Greater(whole, 8);
            Assert.AreEqual(whole, parts);
        }

        [Test]
        public void SwitchedOff_ThereAreNone()
        {
            double start = CourseMap.SectionStart(CourseSection.Couloir, 0);
            Assert.AreEqual(0, Lines(42, -500, start, 500, start + 1400, new TerrainFeatureSettings { Enabled = false }).Count);
            Assert.AreEqual(0, Lines(42, -500, start, 500, start + 1400, new TerrainFeatureSettings { Sections = false }).Count);
            var none = new List<RailLineSpec>();
            CourseMap.CouloirRailLines(42, null, -500, start, 500, start + 1400, none);
            Assert.AreEqual(0, none.Count);
            Assert.AreEqual(0, Lines(42, -500, 0, 500, 9000).Count, "nor outside the couloir");
        }
    }
}
