using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A scattered rail is pitched to the snow it stands on, never buried by a hump nor floating
    /// over a dip, and its ride-on ramp starts on the snow and clears it.
    /// </summary>
    [TestFixture]
    public class ScatterRailsTests
    {
        private static readonly RailSpec Fence = RailArt.Spec(RailKind.Fence);

        // Snow samples along a rail's axis on a plane falling grade a metre, 10 m up where the line starts
        private static float[] Plane(in RailSpec spec, float grade)
        {
            var snow = new float[ScatterRails.SampleCount(spec)];
            for (int k = 0; k < snow.Length; k++)
            {
                float along = -spec.EntryRamp + k * ScatterRails.SampleStep;
                snow[k] = 10f - grade * along;
            }
            return snow;
        }

        private static int At(in RailSpec spec, float along)
        {
            return (int)Math.Round((along + spec.EntryRamp) / ScatterRails.SampleStep);
        }

        [Test]
        public void SampleCount_ReachesTheLineEnd()
        {
            foreach (RailKind kind in new[] { RailKind.Fence, RailKind.Metal, RailKind.Pipe })
            {
                RailSpec spec = RailArt.Spec(kind);
                int n = ScatterRails.SampleCount(spec);
                Assert.GreaterOrEqual(-spec.EntryRamp + (n - 1) * ScatterRails.SampleStep, spec.Length - 1e-4f, kind.ToString());
                Assert.Less(-spec.EntryRamp + (n - 2) * ScatterRails.SampleStep, spec.Length, kind.ToString());
            }
        }

        [Test]
        public void APlanarSlope_PitchesTheLineToIt()
        {
            RailPlan plan = ScatterRails.Plan(Fence, Plane(Fence, 0.23f));
            Assert.IsTrue(plan.Ok, plan.Reject);
            Assert.AreEqual(13f, plan.PitchDeg, 1e-4f, "atan 0.23 = 12.95, to the half degree");
            Assert.AreEqual(0f, plan.Lift, 0.02f);
            Assert.AreEqual(10f + 1.05f, plan.LineStartY, 0.02f);
            Assert.AreEqual(10f - 12f * 0.23f + 1.05f, plan.LineEndY, 0.03f);
            Assert.AreEqual(10f + 2.5f * 0.23f + 0.05f, plan.RampStartY, 0.02f, "about 0.05 m over the snow where the ramp starts");
            float t = (float)Math.Tan(plan.PitchDeg * Math.PI / 180.0);
            Assert.AreEqual(plan.LineStartY - 1.05f + 2.5f * t + RailArt.RampLift, plan.RampStartY, 1e-4f, "where RailArt draws the ramp's foot");
        }

        [Test]
        public void TooSteep_OrClimbing_IsRejected()
        {
            RailPlan steep = ScatterRails.Plan(Fence, Plane(Fence, 0.6f));
            Assert.IsFalse(steep.Ok);
            Assert.AreEqual("pitch", steep.Reject);
            Assert.AreEqual(31f, steep.PitchDeg, 1e-4f);

            RailPlan rising = ScatterRails.Plan(Fence, Plane(Fence, -0.1f));
            Assert.IsFalse(rising.Ok);
            Assert.AreEqual("pitch", rising.Reject);
            Assert.AreEqual(-5.5f, rising.PitchDeg, 1e-4f);
        }

        [Test]
        public void AHump_LiftsTheLineALittle_OrRejectsIt()
        {
            float[] big = Plane(Fence, 0.23f);
            big[At(Fence, 6f)] += 0.15f;
            RailPlan humped = ScatterRails.Plan(Fence, big);
            Assert.IsFalse(humped.Ok);
            Assert.AreEqual("hump", humped.Reject);

            float[] small = Plane(Fence, 0.23f);
            small[At(Fence, 6f)] += 0.08f;
            RailPlan lifted = ScatterRails.Plan(Fence, small);
            Assert.IsTrue(lifted.Ok, lifted.Reject);
            Assert.AreEqual(0.08f, lifted.Lift, 0.01f);
            Assert.AreEqual(10f + 1.05f + lifted.Lift, lifted.LineStartY, 1e-4f);
        }

        [Test]
        public void ADeepDip_IsRejected()
        {
            float[] snow = Plane(Fence, 0.23f);
            snow[At(Fence, 6f)] -= 0.7f;
            RailPlan plan = ScatterRails.Plan(Fence, snow);
            Assert.IsFalse(plan.Ok);
            Assert.AreEqual("dip", plan.Reject);

            float[] shallow = Plane(Fence, 0.23f);
            shallow[At(Fence, 6f)] -= 0.4f;
            Assert.IsTrue(ScatterRails.Plan(Fence, shallow).Ok, "0.4 m under the line's 1.05 is fine");
        }

        [Test]
        public void SnowThroughTheRamp_OrASteepRamp_IsRejected()
        {
            // The ramp's top stands about 0.45 m over the snow a metre in: a 0.6 m lump pokes through
            float[] snow = Plane(Fence, 0.23f);
            snow[At(Fence, -1.5f)] += 0.6f;
            RailPlan plan = ScatterRails.Plan(Fence, snow);
            Assert.IsFalse(plan.Ok);
            Assert.AreEqual("ramp", plan.Reject);

            var tall = new RailSpec { Length = 12f, Top = 2f, EntryRamp = 2f, PostSpacing = 3f };
            RailPlan steep = ScatterRails.Plan(tall, Plane(tall, 0.23f));
            Assert.IsFalse(steep.Ok);
            Assert.AreEqual("ramp", steep.Reject, "a 2 m rail over a 2 m ramp rises at 44 degrees");

            // A hollow where the ramp starts would leave a step at its foot
            float[] hollow = Plane(Fence, 0.23f);
            hollow[0] -= 0.4f;
            RailPlan stepped = ScatterRails.Plan(Fence, hollow);
            Assert.IsFalse(stepped.Ok);
            Assert.AreEqual("ramp", stepped.Reject, "the ramp would start 0.45 m over the snow");
        }

        [Test]
        public void EveryKind_FitsTheGameSlopes_AndTheirRampsAreGentle()
        {
            foreach (RailKind kind in new[] { RailKind.Fence, RailKind.Metal, RailKind.Pipe })
            {
                RailSpec spec = RailArt.Spec(kind);
                foreach (float grade in new[] { 0f, 0.1f, 0.23f, 0.4f })
                {
                    RailPlan plan = ScatterRails.Plan(spec, Plane(spec, grade));
                    Assert.IsTrue(plan.Ok, kind + " at " + grade + ": " + plan.Reject);
                }
                double rampDeg = Math.Atan((spec.Top - RailArt.RampLift) / spec.EntryRamp) * 180.0 / Math.PI;
                Assert.Less(rampDeg, ScatterRails.MaxRampOverSnow, kind.ToString());
            }
        }

        [Test]
        public void Plan_IsTheSameEveryTime()
        {
            float[] snow = Plane(Fence, 0.31f);
            snow[3] += 0.05f;
            RailPlan a = ScatterRails.Plan(Fence, snow);
            RailPlan b = ScatterRails.Plan(Fence, (float[])snow.Clone());
            Assert.AreEqual(a.Ok, b.Ok);
            Assert.AreEqual(a.PitchDeg, b.PitchDeg);
            Assert.AreEqual(a.Lift, b.Lift);
            Assert.AreEqual(a.LineStartY, b.LineStartY);
            Assert.AreEqual(a.LineEndY, b.LineEndY);
            Assert.AreEqual(a.RampStartY, b.RampStartY);
        }
    }
}
