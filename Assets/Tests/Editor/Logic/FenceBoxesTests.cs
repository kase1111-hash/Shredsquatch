using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where fences and rails are solid (FenceBoxes, FenceRuns): under every span and nowhere else, low
    /// enough to hop, with the low end of a rail open to ride onto and a high rail open underneath.
    /// </summary>
    [TestFixture]
    public class FenceBoxesTests
    {
        private static readonly RailLineLook[] Looks = (RailLineLook[])Enum.GetValues(typeof(RailLineLook));

        private static List<FenceBox> Fence(Func<float, float> snow, float length, float height, float step = 4f)
        {
            var runs = new FenceRuns();
            for (float z = 0f; z + step <= length + 0.001f; z += step)
            {
                runs.Add(new Vec3(0f, snow(z), z), new Vec3(0f, snow(z + step), z + step), height);
            }
            var boxes = new List<FenceBox>();
            runs.Boxes(FenceBoxes.ThinHalf, boxes);
            return boxes;
        }

        // The highest box top at z, or NaN where no box stands
        private static float TopAt(List<FenceBox> boxes, float z)
        {
            float top = float.NaN;
            foreach (FenceBox box in boxes)
            {
                float share = 0.5f + (z - box.Centre.Z - box.Up.Z * box.Half.Y) / (2f * box.Half.Z * box.Forward.Z);
                if (share < -0.001f || share > 1.001f) continue;
                float y = box.TopAt(share);
                if (!(top >= y)) top = y;
            }
            return top;
        }

        private static float Bumpy(float z) => -0.23f * z + 0.35f * (float)Math.Sin(z / 5f);

        [Test]
        public void AFence_IsSolidUnderEverySpan_AndItsTopIsHopped()
        {
            foreach (Func<float, float> snow in new Func<float, float>[] { z => -0.23f * z, z => -0.6f * z, Bumpy })
            {
                List<FenceBox> boxes = Fence(snow, 80f, 1.1f);
                Assert.That(boxes.Count, Is.InRange(9, 20));
                for (float z = 0.5f; z < 79.5f; z += 0.5f)
                {
                    float over = TopAt(boxes, z) - snow(z);
                    Assert.That(over, Is.InRange(FenceBoxes.LeastTop - 0.12f, 0.95f), "top over the snow at " + z);
                    Assert.Greater(1.25f - over, 0.3f, "a tap hop goes over with room to spare");
                }
                foreach (FenceBox box in boxes) Assert.LessOrEqual(box.Half.Z * 2f, FenceBoxes.LongestBox + 0.001f);
            }
        }

        [Test]
        public void AGap_StaysOpen()
        {
            var runs = new FenceRuns();
            runs.Add(new Vec3(0f, 0f, 0f), new Vec3(0f, 0f, 4f), 1.1f);
            runs.Add(new Vec3(0f, 0f, 12f), new Vec3(0f, 0f, 16f), 1.1f);
            Assert.AreEqual(2, runs.Count);
            var boxes = new List<FenceBox>();
            runs.Boxes(FenceBoxes.ThinHalf, boxes);
            Assert.AreEqual(2, boxes.Count);
            Assert.IsFalse(FenceWalk.Touches(boxes, 0f, 0f, 8f), "a rider goes through the middle of the gap");
            Assert.IsTrue(FenceWalk.Touches(boxes, 0.4f, 0f, 2f));
            Assert.IsFalse(FenceWalk.Touches(boxes, 0.65f, 0f, 2f), "and past beside it");
        }

        [Test]
        public void ATapHop_CrossesAFence_AtAnyAngleWorthTheName()
        {
            List<FenceBox> boxes = Fence(z => -0.23f * z, 80f, 1.1f);
            foreach (float kmh in new[] { 25f, 45f, 70f, 110f })
            {
                foreach (float angle in new[] { 25f, 45f, 90f })
                {
                    float v = kmh / 3.6f, vx = v * (float)Math.Sin(angle * Math.PI / 180), vz = v * (float)Math.Cos(angle * Math.PI / 180);
                    if (vx < 2.9f) continue;   // too slow across to be over it in one hop

                    // Hop so that the top of the hop is over the fence
                    float t0 = FenceWalk.TapRise / FenceWalk.Gravity;
                    for (float t = 0f; t < 2f * t0; t += 1f / 120f)
                    {
                        float x = vx * (t - t0), z = 40f + vz * (t - t0);
                        float feet = -0.23f * (40f - vz * t0) + FenceWalk.TapRise * t - 0.5f * FenceWalk.Gravity * t * t;
                        feet = Math.Max(feet, -0.23f * z);
                        Assert.IsFalse(FenceWalk.Touches(boxes, x, feet, z), $"{kmh} km/h at {angle} degrees, x {x:F2}");
                    }
                }
            }
        }

        private static IEnumerable<(RailLineSpec spec, RailLinePlan plan, string what)> RailLines()
        {
            foreach (RailLineLook look in Looks)
            {
                foreach ((double bump, double apart) in new[] { (0.0, 16.0), (0.6, 14.0), (2.5, 60.0) })
                {
                    RailLineSpec spec = RailLineSpec.Straight(look, 3, 100, 7, 196);
                    spec.Ground = RailLinePlanTests.Snow(bump, apart);
                    yield return (spec, RailLinePlan.Make(spec), look + " on bumps of " + bump);
                }
            }
        }

        // A long rail's solid side, sampled as the builder does
        private static List<FenceBox> Sides(in RailLineSpec spec, RailLinePlan plan)
        {
            var line = new List<Vec3>();
            var snow = new List<float>();
            for (int i = 0; i + 1 < plan.Count; i++)
            {
                for (int k = i == 0 ? 0 : 1; k <= 4; k++)
                {
                    double t = k / 4.0, x = plan.X[i] + (plan.X[i + 1] - plan.X[i]) * t, z = plan.Z[i] + (plan.Z[i + 1] - plan.Z[i]) * t;
                    line.Add(new Vec3((float)x, (float)plan.HeightOn(i, t), (float)z));
                    snow.Add((float)spec.Ground(x, z));
                }
            }
            var boxes = new List<FenceBox>();
            FenceBoxes.Plan(line, snow, RailLineLooks.BodyHalf(spec.Look), true, boxes);
            return boxes;
        }

        [Test]
        public void ARailsRamp_OpensItsDeck_BeforeTheRiderMeetsItsSide()
        {
            foreach ((RailLineSpec spec, RailLinePlan plan, string what) in RailLines())
            {
                if (RailLineLooks.BodyHalf(spec.Look) <= 0f) continue;
                List<FenceBox> boxes = Sides(spec, plan);
                Assert.Greater(boxes.Count, 5, what);
                double dx = plan.X[1] - plan.X[0], dz = plan.Z[1] - plan.Z[0];
                foreach (float lateral in new[] { -0.85f, 0f, 0.85f })
                {
                    float open = 0f;
                    bool met = false;
                    for (float along = -1f; along < 8f && !met; along += 0.05f)
                    {
                        double t = along / 8.0, x = plan.X[0] + dx * t + lateral, z = plan.Z[0] + dz * t;
                        float feet = (float)spec.Ground(x, z);
                        float line = (float)plan.HeightOn(0, Math.Max(0, t));
                        if (GrindLineRules.Open(along, 32f, lateral, feet - line, true, 0f, false, false, false)) open += 0.05f;
                        met = FenceWalk.Touches(boxes, (float)x, feet + 0.02f, (float)z);
                        if (met) Assert.Greater(open, lateral == 0f ? 0.7f : 0.45f, what + ": metres of open deck before the side at " + along);
                    }
                }
            }
        }

        [Test]
        public void AHighRail_IsRiddenUnder_ALowOneIsSolid()
        {
            float[] snow = { 0f, 0f, 0f };
            var boxes = new List<FenceBox>();
            FenceBoxes.Plan(new[] { new Vec3(0f, 2.4f, 0f), new Vec3(0f, 2.4f, 8f), new Vec3(0f, 2.4f, 16f) }, snow, 0.1f, true, boxes);
            Assert.IsEmpty(boxes, "over a standing rider's head");

            FenceBoxes.Plan(new[] { new Vec3(0f, 0.3f, 0f), new Vec3(0f, 0.3f, 8f), new Vec3(0f, 0.3f, 16f) }, snow, 0.1f, true, boxes);
            Assert.IsEmpty(boxes, "low enough to ride onto");

            // From the snow up to 4 m over it in 16 m: solid from 0.5 m to 2.25 m only
            FenceBoxes.Plan(new[] { new Vec3(0f, 0f, 0f), new Vec3(0f, 2f, 8f), new Vec3(0f, 4f, 16f) }, snow, 0.1f, true, boxes);
            Assert.IsFalse(FenceWalk.Touches(boxes, 0f, 0f, 1.2f), "ridden onto");
            Assert.IsTrue(FenceWalk.Touches(boxes, 0f, 0f, 5f), "solid");
            Assert.IsFalse(FenceWalk.Touches(boxes, 0f, 0f, 10.4f), "ridden under");
        }

        [Test]
        public void ARidersOwnFeet_OnTheLine_AreClearOfItsSide()
        {
            foreach ((RailLineSpec spec, RailLinePlan plan, string what) in RailLines())
            {
                List<FenceBox> boxes = Sides(spec, plan);
                for (int i = 0; i + 1 < plan.Count; i++)
                {
                    for (int k = 0; k < 8; k++)
                    {
                        double t = k / 8.0;
                        float x = (float)(plan.X[i] + (plan.X[i + 1] - plan.X[i]) * t), z = (float)(plan.Z[i] + (plan.Z[i + 1] - plan.Z[i]) * t);
                        Assert.IsFalse(FenceWalk.Touches(boxes, x, (float)plan.HeightOn(i, t) + 0.02f, z), what + " at " + z);
                    }
                }
            }
        }

        [Test]
        public void Nonsense_MakesNoBoxes()
        {
            var boxes = new List<FenceBox>();
            FenceBoxes.Plan(null, null, 0.1f, true, boxes);
            FenceBoxes.Plan(new[] { new Vec3(0f, 1f, 0f) }, new[] { 0f }, 0.1f, true, boxes);
            FenceBoxes.Plan(new[] { new Vec3(0f, 1f, 0f), new Vec3(0f, 1f, 0f) }, new[] { 0f, 0f }, 0.1f, true, boxes);
            Assert.IsEmpty(boxes);
        }

        [Test]
        public void TheSidesStayAway_WhileTheRailIsUsed_AndUntilTheRiderIsClear()
        {
            Assert.IsTrue(GrindLineRules.SidesAway(false, true, 99f, 5f, 30f, 0f, 0.1f, 0f), "in use");
            Assert.IsTrue(GrindLineRules.SidesAway(false, false, 0.2f, 5f, 30f, 2f, 0.1f, -1f), "just off it");
            Assert.IsTrue(GrindLineRules.SidesAway(true, false, 5f, 5f, 30f, 0.5f, 0.1f, -1f), "still where the box would close on them");
            Assert.IsFalse(GrindLineRules.SidesAway(true, false, 5f, 5f, 30f, 0.8f, 0.1f, -1f), "clear to the side");
            Assert.IsFalse(GrindLineRules.SidesAway(true, false, 5f, 31f, 30f, 0f, 0.1f, -1f), "past its end");
            Assert.IsFalse(GrindLineRules.SidesAway(true, false, 5f, 5f, 30f, 0f, 0.1f, 0.3f), "over it");
            Assert.IsFalse(GrindLineRules.SidesAway(false, false, 5f, 5f, 30f, 0f, 0.1f, -1f), "never sent away");
        }

        [Test]
        public void SlippingOff_IsClearOfTheSide_ByTheTimeItIsBack()
        {
            // The slip's push dies away over PushSeconds, and the nose is turned SlipTurn degrees off the rail
            foreach (float kmh in new[] { 30f, 60f, 110f })
            {
                float x = 0f, turn = (float)Math.Sin(GrindFallRules.SlipTurn * Math.PI / 180) * kmh * GrindFallRules.SlipSpeed / 3.6f;
                for (float t = 0f; t < 1.2f; t += 1f / 60f)
                {
                    x += (turn + GrindFallRules.SlipPush * Player.BounceFenceRules.PushLeft(t)) / 60f;
                }
                Assert.Greater(x, 0.35f + GrindLineRules.SidesClear, kmh + " km/h: beside even the widest rail a second later");
            }
        }

        [Test]
        public void AWholeRail_IsRiddenFromNearItsStartToItsEnd()
        {
            Assert.IsTrue(GrindLineRules.WholeRail(98f, 100f, 0.95f));
            Assert.IsFalse(GrindLineRules.WholeRail(70f, 100f, 0.95f), "got on half way");
            Assert.IsFalse(GrindLineRules.WholeRail(98f, 100f, 0.5f), "came off early");
            Assert.IsFalse(GrindLineRules.WholeRail(30f, 30f, 1f), "a short one");
            Assert.AreEqual(1000, GrindLineRules.WholeRailBonus(100f));
            Assert.AreEqual(2500, GrindLineRules.WholeRailBonus(250f));
            Assert.AreEqual(0, GrindLineRules.WholeRailBonus(24f));
        }
    }
}
