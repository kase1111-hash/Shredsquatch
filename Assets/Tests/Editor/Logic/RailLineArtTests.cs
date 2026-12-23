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

        private static RailLineSpec Long(RailLineLook look, bool light, bool gate = true)
        {
            RailLineSpec spec = RailLineSpec.Straight(look, 40, 1200, 50, 1455);
            spec.OriginX = 0;
            spec.OriginZ = 1280;
            spec.Ground = RailLinePlanTests.Snow(0.8, 26);
            spec.Light = light;
            LongRailSupers.Dress(ref spec, 7);
            spec.Gate = gate;
            return spec;
        }

        private static readonly RailLineLook[] LongLooks =
        {
            RailLineLook.Pipe, RailLineLook.SteelCable, RailLineLook.IceFin, RailLineLook.SnowFence, RailLineLook.RopeLine
        };

        [Test]
        public void A250MetreLine_IsDrawnInTwoHalves_ThatMeet()
        {
            foreach (RailLineLook look in LongLooks)
            {
                foreach (bool light in new[] { false, true })
                {
                    RailLineSpec spec = Long(look, light);
                    RailLinePlan plan = RailLinePlan.Make(spec);
                    Assert.AreEqual(2, RailLineArt.Parts(plan));
                    ArtModel upper = RailLineArt.Build(spec, plan, 0, 2), lower = RailLineArt.Build(spec, plan, 1, 2);
                    Assert.LessOrEqual(Math.Max(upper.TriangleCount, lower.TriangleCount), RailLineArt.MaxTriangles, look.ToString());
                    Assert.LessOrEqual(upper.TriangleCount + lower.TriangleCount, 7000, look.ToString());
                    Assert.LessOrEqual(upper.Parts.Count + lower.Parts.Count, 16, look + ": a draw call each");

                    Assert.IsTrue(upper.Bounds(out Vec3 _, out Vec3 end));
                    Assert.IsTrue(lower.Bounds(out Vec3 start, out Vec3 far));
                    Assert.Greater(end.Z, start.Z - 0.4f, look + ": no hole between them");
                    Assert.Less(end.Z - start.Z, 4f, look + ": and nothing drawn twice");
                    Assert.Greater(far.Z, 1455 - 1280 - 0.6, look.ToString());
                    foreach (Vec3 v in lower.Parts.SelectMany(p => p.Vertices))
                    {
                        double line = LineAt(plan, v.Z, v.X, out double across);
                        if (across < 0.8) Assert.LessOrEqual(v.Y, line + 0.06, look + ": stands over the line");
                    }
                }
            }
            Assert.IsNotNull(Build(RailLineLook.Pipe, false, true, 0, out RailLinePlan usual));
            Assert.AreEqual(1, RailLineArt.Parts(usual));
        }

        [Test]
        public void ItsSign_StandsOverTheRamp_WellOverARidersHead()
        {
            Assert.IsTrue(PropArt.CanWrite(RailGateArt.Words));
            foreach (bool light in new[] { false, true })
            {
                RailLineSpec spec = Long(RailLineLook.Pipe, light);
                RailLinePlan plan = RailLinePlan.Make(spec);
                ArtModel with = RailLineArt.Build(spec, plan, 0, 2), without = RailLineArt.Build(Long(RailLineLook.Pipe, light, false), plan, 0, 2);
                Assert.That(with.TriangleCount - without.TriangleCount, Is.InRange(100, 500), "a small thing to draw");

                bool letters = false;
                foreach (ArtPart part in with.Parts.Where(p => p.Name.StartsWith("RailGate", StringComparison.Ordinal)))
                {
                    letters |= part.Name == "RailGateWhite" && part.TriangleCount > 12;
                    foreach (Vec3 v in part.Vertices)
                    {
                        LineAt(plan, Math.Max(v.Z, 1200 - 1280 + 0.01), v.X, out double across);
                        double over = v.Y - spec.Ground(v.X, v.Z + 1280);
                        if (across < 1.9) Assert.Greater(over, RailGateArt.Headroom, part.Name + " is in the rider's way");
                    }
                }
                Assert.IsTrue(letters, "it says what it is");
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
