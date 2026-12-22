using System;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The long rails' models (RailLineArt): one for each look, within its triangles, as long as the
    /// line and up to it, with nothing in the rider's way, and lighter for phones.
    /// </summary>
    [TestFixture]
    public class RailLineArtTests
    {
        private static readonly RailLineLook[] Looks = (RailLineLook[])Enum.GetValues(typeof(RailLineLook));

        private static ArtModel Build(RailLineLook look, bool light, bool leadIn, double bump, out RailLinePlan plan)
        {
            RailLineSpec spec = RailLineSpec.Along(look, 1200, 1306, z => 40 + 4 * Math.Sin(z / 25));
            spec.OriginX = 0;
            spec.OriginZ = 1280;
            spec.Ground = RailLinePlanTests.Snow(bump, 26);
            spec.Light = light;
            spec.NoLeadIn = !leadIn;
            spec.Variant = 7;
            plan = RailLinePlan.Make(spec);
            return RailLineArt.Build(spec, plan);
        }

        // The riding line at a point in the model's frame, and how far off it across it is
        private static double LineAt(RailLinePlan plan, double z, double x, out double across)
        {
            int i = 0;
            while (i < plan.Count - 2 && z > plan.Z[i + 1] - 1280) i++;
            double t = (z + 1280 - plan.Z[i]) / (plan.Z[i + 1] - plan.Z[i]);
            across = Math.Abs(x - (plan.X[i] + (plan.X[i + 1] - plan.X[i]) * t));
            return plan.HeightOn(i, t);
        }

        [Test]
        public void EveryLook_IsWithinItsTriangles_AndLighterOnAPhone()
        {
            foreach (RailLineLook look in Looks)
            {
                ArtModel full = Build(look, false, true, 0.8, out _), light = Build(look, true, true, 0.8, out _);
                Assert.That(full.TriangleCount, Is.InRange(200, RailLineArt.MaxTriangles), look.ToString());
                Assert.Less(light.TriangleCount, full.TriangleCount, look.ToString());
                Assert.LessOrEqual(full.Parts.Count, 6, look + ": a draw call each");
                Assert.IsTrue(full.Parts.All(p => p.Vertices.All(v => !float.IsNaN(v.X + v.Y + v.Z))), look.ToString());
            }
        }

        [Test]
        public void NothingStands_InTheRidersWay()
        {
            foreach (RailLineLook look in Looks)
            {
                ArtModel model = Build(look, false, true, 0.8, out RailLinePlan plan);
                foreach (ArtPart part in model.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        double line = LineAt(plan, v.Z, v.X, out double across);
                        if (across < 0.8) Assert.LessOrEqual(v.Y, line + 0.06, look + ": " + part.Name + " stands over the line");
                    }
                }
            }
        }

        [Test]
        public void TheModel_ReachesTheLine_AllTheWay()
        {
            foreach (RailLineLook look in Looks)
            {
                ArtModel model = Build(look, false, true, 0.8, out RailLinePlan plan);
                Assert.IsTrue(model.Bounds(out Vec3 min, out Vec3 max));
                Assert.Less(min.Z, plan.Z[0] - 1280 + 0.6, look.ToString());
                Assert.Greater(max.Z, plan.Z[plan.Count - 1] - 1280 - 0.6, look.ToString());

                // Some of it is at the riding height in every stretch
                var high = new bool[plan.Count - 1];
                foreach (Vec3 v in model.Parts.SelectMany(p => p.Vertices))
                {
                    if (Math.Abs(v.Y - LineAt(plan, v.Z, v.X, out double across)) > 0.12 || across > 0.6) continue;
                    for (int i = 0; i < high.Length; i++) high[i] |= v.Z > plan.Z[i] - 1280 - 1 && v.Z < plan.Z[i + 1] - 1280 + 1;
                }
                Assert.IsTrue(high.All(h => h), look + ": the rider would ride on air");
            }
        }

        [Test]
        public void TheLeadIn_IsARampOfSnow_AndIsLeftOutWhenAsked()
        {
            ArtModel with = Build(RailLineLook.Pipe, false, true, 0, out _), without = Build(RailLineLook.Pipe, false, false, 0, out _);
            Assert.IsTrue(with.Parts.Any(p => p.Name == GroundScatter.SnowPart));
            Assert.IsFalse(without.Parts.Any(p => p.Name == GroundScatter.SnowPart));
        }

        [Test]
        public void TheSameSpec_BuildsTheSameModel()
        {
            foreach (RailLineLook look in Looks)
            {
                ArtModel a = Build(look, false, true, 0.8, out _), b = Build(look, false, true, 0.8, out _);
                Assert.AreEqual(a.TriangleCount, b.TriangleCount);
                for (int p = 0; p < a.Parts.Count; p++)
                {
                    Assert.IsTrue(a.Parts[p].Vertices.Zip(b.Parts[p].Vertices, (u, v) => u.X == v.X && u.Y == v.Y && u.Z == v.Z).All(same => same));
                }
            }
        }

        [Test]
        public void ALineWithHeightsOfItsOwn_NeedsNoSnow()
        {
            RailLineSpec spec = RailLineSpec.Straight(RailLineLook.Handrail, 0, 0, 0, 100);
            spec.Tops = new[] { 5.0, 1.0 };
            ArtModel model = RailLineArt.Build(spec, RailLinePlan.Make(spec));
            Assert.Greater(model.TriangleCount, 100);
            Assert.IsTrue(model.Bounds(out _, out Vec3 max));
            Assert.Less(max.Y, 5.1f);
        }
    }
}
