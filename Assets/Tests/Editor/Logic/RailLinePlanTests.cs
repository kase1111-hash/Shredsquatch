using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A long rail's knots (RailLinePlan) and what each look stands for (RailLineLooks): 80 to 120 m,
    /// a knot every 8 m or so, never a kink over 12 degrees, clear of the snow all the way, a ramp
    /// onto its uphill end, and heights of the layout's own where it gives them.
    /// </summary>
    [TestFixture]
    public class RailLinePlanTests
    {
        private static readonly RailLineLook[] Looks = (RailLineLook[])Enum.GetValues(typeof(RailLineLook));

        /// <summary>A slope of 0.23 with bumps this high and this far apart, drawn flat between grid points 4 m apart as the game's snow is.</summary>
        public static Func<double, double, double> Snow(double bump, double apart)
        {
            double At(double x, double z) => -0.23 * z + bump * Math.Sin(x * 2 * Math.PI / apart + 0.7) * Math.Sin(z * 2 * Math.PI / apart);
            return (x, z) =>
            {
                double c = Math.Floor(x / 4), r = Math.Floor(z / 4);
                double u = x / 4 - c, v = z / 4 - r;
                double h00 = At(c * 4, r * 4), h10 = At(c * 4 + 4, r * 4), h01 = At(c * 4, r * 4 + 4), h11 = At(c * 4 + 4, r * 4 + 4);
                return TerrainSurface.PlanarHeight((float)h00, (float)h10, (float)h01, (float)h11, (float)u, (float)v);
            };
        }

        private static IEnumerable<RailLineSpec> Lines()
        {
            var grounds = new[] { Snow(0, 16), Snow(0.6, 14), Snow(2.5, 60) };
            foreach (RailLineLook look in Looks)
            {
                for (int g = 0; g < grounds.Length; g++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        RailLineSpec straight = RailLineSpec.Straight(look, 5 * i, 100 + 17 * i, 5 * i - 6, 100 + 17 * i + 86 + 7 * i);
                        straight.Ground = grounds[g];
                        yield return straight;

                        int phase = i;
                        RailLineSpec winding = RailLineSpec.Along(look, 200 + 9 * i, 294 + 9 * i, z => 6 * Math.Sin(z / 22 + phase));
                        winding.Ground = grounds[g];
                        yield return winding;
                    }
                }
            }
        }

        [Test]
        public void Lines_AreEightyToATwentyMetres_WithAKnotEveryEight()
        {
            foreach (RailLineSpec spec in Lines())
            {
                RailLinePlan plan = RailLinePlan.Make(spec);
                Assert.IsNotNull(plan);
                Assert.That(plan.Length, Is.InRange(RailLinePlan.MinLength, RailLinePlan.MaxUsual), spec.Look.ToString());
                for (int i = 1; i < plan.Count; i++)
                {
                    double dx = plan.X[i] - plan.X[i - 1], dz = plan.Z[i] - plan.Z[i - 1];
                    Assert.That(Math.Sqrt(dx * dx + dz * dz), Is.InRange(6.5, 9.0), "stretch " + i);
                }
            }
        }

        [Test]
        public void NoKink_IsOverTwelveDegrees()
        {
            foreach (RailLineSpec spec in Lines())
            {
                RailLinePlan plan = RailLinePlan.Make(spec);
                for (int i = 1; i < plan.Count - 1; i++)
                {
                    Assert.LessOrEqual(plan.KinkAt(i), RailLinePlan.MaxKink, spec.Look + " at knot " + i);
                }
            }
        }

        [Test]
        public void TheSnow_StaysUnderTheLine()
        {
            foreach (RailLineSpec spec in Lines())
            {
                RailLinePlan plan = RailLinePlan.Make(spec);
                for (int i = 0; i + 1 < plan.Count; i++)
                {
                    double least = i < plan.RampKnot ? 0.0 : 0.15;
                    for (int k = 1; k < 16; k++)
                    {
                        double t = k / 16.0;
                        double x = plan.X[i] + (plan.X[i + 1] - plan.X[i]) * t, z = plan.Z[i] + (plan.Z[i + 1] - plan.Z[i]) * t;
                        Assert.GreaterOrEqual(plan.HeightOn(i, t) - spec.Ground(x, z), least, spec.Look + " stretch " + i);
                    }
                }
            }
        }

        [Test]
        public void TheRamp_StartsAtTheSnow_AndClimbsGently()
        {
            foreach (RailLineSpec spec in Lines())
            {
                RailLinePlan plan = RailLinePlan.Make(spec);
                Assert.Greater(plan.RampKnot, 0);
                Assert.AreEqual(RailLinePlan.RampFoot, plan.Y[0] - plan.Snow[0], 1e-6);
                Assert.Less(plan.Y[0] - plan.Snow[0], GrindLineRules.StepUpHeight, "low enough to ride onto");
                Assert.GreaterOrEqual(plan.Y[plan.RampKnot] - plan.Snow[plan.RampKnot], RailLinePlan.LeastHeight * RailLineLooks.Height(spec.Look) - 1e-6);
            }
        }

        [Test]
        public void NoLeadIn_StartsAtItsFullHeight()
        {
            RailLineSpec spec = RailLineSpec.Straight(RailLineLook.SplitRailFence, 0, 0, 0, 96);
            spec.Ground = Snow(0, 16);
            spec.NoLeadIn = true;
            spec.Height = 1.4;
            RailLinePlan plan = RailLinePlan.Make(spec);
            Assert.AreEqual(0, plan.RampKnot);
            Assert.AreEqual(1.4, plan.Y[0] - plan.Snow[0], 0.02);
        }

        [Test]
        public void Tops_AreRiddenAsGiven()
        {
            RailLineSpec spec = RailLineSpec.Straight(RailLineLook.Handrail, 3, 10, 3, 110);
            spec.Tops = new[] { 8.0, -2.0 };
            RailLinePlan plan = RailLinePlan.Make(spec);
            Assert.IsNotNull(plan, "no snow is needed");
            Assert.AreEqual(0, plan.RampKnot);
            for (int i = 0; i < plan.Count; i++) Assert.AreEqual(8 - 10 * (plan.Z[i] - 10) / 100, plan.Y[i], 1e-9);
        }

        [Test]
        public void ASharpCorner_IsEased()
        {
            var spec = new RailLineSpec { Look = RailLineLook.SteelCable, X = new[] { 0.0, 20.0, 0.0 }, Z = new[] { 0.0, 45.0, 90.0 }, Ground = Snow(0, 16) };
            RailLinePlan plan = RailLinePlan.Make(spec);
            for (int i = 1; i < plan.Count - 1; i++) Assert.LessOrEqual(plan.KinkAt(i), RailLinePlan.MaxKink);
            Assert.AreEqual(0.0, plan.X[0]);
            Assert.AreEqual(90.0, plan.Z[plan.Count - 1], 1e-9, "its ends stay where they were");
        }

        [Test]
        public void Pieces_AreStraightInPlan_AndCoverTheLine()
        {
            foreach (RailLineSpec spec in Lines())
            {
                RailLinePlan plan = RailLinePlan.Make(spec);
                Assert.AreEqual(0, plan.Pieces[0]);
                Assert.AreEqual(plan.Count - 1, plan.Pieces[plan.Pieces.Length - 1]);
                for (int p = 0; p + 1 < plan.Pieces.Length; p++)
                {
                    int a = plan.Pieces[p], b = plan.Pieces[p + 1];
                    Assert.Greater(b, a);
                    double dx = plan.X[b] - plan.X[a], dz = plan.Z[b] - plan.Z[a], length = Math.Sqrt(dx * dx + dz * dz);
                    for (int i = a + 1; i < b; i++)
                    {
                        double off = Math.Abs((plan.X[i] - plan.X[a]) * dz - (plan.Z[i] - plan.Z[a]) * dx) / length;
                        Assert.Less(off, 0.05, spec.Look + " knot " + i + " is off its piece");
                    }
                }
            }
        }

        [Test]
        public void AnUnusableSpec_MakesNoPlan()
        {
            Assert.IsNull(RailLinePlan.Make(default));
            Assert.IsNull(RailLinePlan.Make(RailLineSpec.Straight(RailLineLook.Pipe, 0, 0, 0, 100)), "neither snow nor heights");
            RailLineSpec still = RailLineSpec.Straight(RailLineLook.Pipe, 4, 4, 4, 4);
            still.Ground = Snow(0, 16);
            Assert.IsNull(RailLinePlan.Make(still));
        }

        [Test]
        public void EveryLook_HasAHeightARailTypeAndAName()
        {
            foreach (RailLineLook look in Looks)
            {
                Assert.That(RailLineLooks.Height(look), Is.InRange(0.6, 1.2), look.ToString());
                Assert.Greater(GrindLineRules.PointsPerMetre(RailLineLooks.Type(look)) * 100, 2500, look + ": a whole line pays well");
            }
            Assert.AreEqual(Looks.Length, Looks.Select(RailLineLooks.Name).Distinct().Count(), "each has a name of its own");
            Assert.AreEqual(4000, RailLineLooks.Cap);
            Assert.AreEqual(4000, RailLineLooks.CapFor(85));
            Assert.AreEqual(4000, RailLineLooks.CapFor(120));
            Assert.AreEqual(8333, RailLineLooks.CapFor(250), "as much a metre");
        }

        [Test]
        public void A250MetreLine_IsPlannedLikeTheOthers()
        {
            foreach (RailLineLook look in new[] { RailLineLook.Pipe, RailLineLook.SteelCable, RailLineLook.IceFin, RailLineLook.SnowFence, RailLineLook.RopeLine })
            {
                foreach (double run in new[] { LongRailSupers.MinRun, LongRailSupers.MaxRun })
                {
                    RailLineSpec spec = RailLineSpec.Straight(look, 0, 1000, run * LongRailSupers.MostSlant, 1000 + run);
                    spec.Ground = Snow(0.6, 26);
                    RailLinePlan plan = RailLinePlan.Make(spec);
                    Assert.That(plan.Length, Is.InRange(GrindLineRules.WholeSuper, RailLinePlan.MaxLength), look.ToString());
                    Assert.That(plan.Pieces.Length - 1, Is.InRange(7, 9), look.ToString());
                    for (int i = 0; i < plan.Count; i++) Assert.LessOrEqual(plan.KinkAt(i), RailLinePlan.MaxKink + 0.01, look + " at " + i);
                }
            }
        }

        [Test]
        public void Groups_AreTheLinesOwn_ClearOfTheLifts()
        {
            var seen = new HashSet<int>();
            int same = 0;
            for (int i = 0; i < 40; i++)
            {
                for (int k = -20; k < 20; k++)
                {
                    int group = RailLineLooks.GroupOf(k * 192.0 + 3.3, 700 + 500.0 * i);
                    Assert.AreEqual(group, RailLineLooks.GroupOf(k * 192.0 + 3.3, 700 + 500.0 * i));
                    Assert.That(group, Is.InRange(RailLineLooks.FirstGroup, 2 * RailLineLooks.FirstGroup - 1));
                    if (!seen.Add(group)) same++;
                }
            }
            Assert.Less(2 * RailLineLooks.FirstGroup, 1 << 24, "the lifts' groups start there");
            Assert.LessOrEqual(same, 2, "hardly any two lines share a group");
        }
    }
}
