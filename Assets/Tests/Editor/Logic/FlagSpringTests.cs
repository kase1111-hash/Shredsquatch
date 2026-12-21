using System;
using NUnit.Framework;
using Shredsquatch.Slalom;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>A brushed slalom pole: it swings out about 25 degrees and is still again within a second, at any frame rate.</summary>
    [TestFixture]
    public class FlagSpringTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void AHit_PeaksNear25Degrees_AndSettlesWithin1s(int fps)
        {
            var spring = new FlagSpring();
            Assert.IsTrue(spring.IsAtRest);
            spring.Hit();
            Assert.IsFalse(spring.IsAtRest);

            double dt = 1.0 / fps, peak = 0, settled = double.NaN;
            for (int i = 1; i <= 3 * fps; i++)
            {
                spring.Step(dt);
                peak = Math.Max(peak, spring.Lean);
                if (double.IsNaN(settled) && spring.IsAtRest) settled = i * dt;
                if (!double.IsNaN(settled)) Assert.IsTrue(spring.IsAtRest || Math.Abs(spring.Lean) < 0.05, $"{i * dt:F2} s");
            }

            double degrees = peak * 180 / Math.PI;
            Assert.That(degrees, Is.InRange(21.0, 29.0), "peak lean");
            Assert.That(settled, Is.LessThanOrEqualTo(1.0), "still within a second");
            Assert.LessOrEqual(peak, FlagSpring.MaxLean);
        }

        [Test]
        public void Reset_StandsItUp_AndALongFrameIsClamped()
        {
            var spring = new FlagSpring();
            spring.Hit();
            spring.Step(5);
            Assert.That(Math.Abs(spring.Lean), Is.LessThanOrEqualTo(FlagSpring.MaxLean));
            Assert.AreEqual(FlagSpring.HitSpeed * 0.05 + (-FlagSpring.C * FlagSpring.HitSpeed) * 0.05 * 0.05, spring.Lean, 1e-9, "one 0.05 s step");
            spring.Step(-1);
            spring.Step(double.NaN);
            spring.Reset();
            Assert.AreEqual(0, spring.Lean);
            Assert.AreEqual(0, spring.LeanSpeed);
            Assert.IsTrue(spring.IsAtRest);
        }
    }
}
