using System;
using NUnit.Framework;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Footfalls read off a gait's stride phase: one left and one right a cycle, in turn, across
    /// the wrap, none while the phase stands still.
    /// </summary>
    [TestFixture]
    public class FootfallTests
    {
        private const float Pi = (float)Math.PI;

        [Test]
        public void ACycle_PlantsOneLeftAndOneRight_InTurn()
        {
            float phase = 0.3f;
            int lefts = 0, rights = 0;
            char last = ' ';
            const float step = 0.05f * 2.4f * 2f * Pi;   // the gait's clamped step at a full bound

            for (int i = 0; i < 400; i++)
            {
                float next = (phase + step) % (2f * Pi);
                Footfall.Crossed(phase, next, out bool left, out bool right);
                Assert.IsFalse(left && right, "never both in one step");
                if (left)
                {
                    lefts++;
                    Assert.AreNotEqual('L', last, "feet take turns");
                    last = 'L';
                }
                if (right)
                {
                    rights++;
                    Assert.AreNotEqual('R', last, "feet take turns");
                    last = 'R';
                }
                phase = next;
            }

            float cycles = 400f * step / (2f * Pi);
            Assert.AreEqual(cycles, lefts, 1f);
            Assert.AreEqual(cycles, rights, 1f);
        }

        [Test]
        public void AStillPhase_PlantsNothing()
        {
            Footfall.Crossed(1.2f, 1.2f, out bool left, out bool right);
            Assert.IsFalse(left);
            Assert.IsFalse(right);
        }

        [Test]
        public void TheWrap_IsALeftFootfall()
        {
            Footfall.Crossed(2f * Pi - 0.1f, 0.2f, out bool left, out bool right);
            Assert.IsTrue(left);
            Assert.IsFalse(right);
        }

        [Test]
        public void PassingPi_IsARightFootfall()
        {
            Footfall.Crossed(Pi - 0.1f, Pi + 0.1f, out bool left, out bool right);
            Assert.IsFalse(left);
            Assert.IsTrue(right);
        }

        [Test]
        public void AClampedStep_PlantsAtMostOneFoot()
        {
            const float step = 0.05f * 2.4f * 2f * Pi;
            for (float phase = 0f; phase < 2f * Pi; phase += 0.01f)
            {
                Footfall.Crossed(phase, (phase + step) % (2f * Pi), out bool left, out bool right);
                Assert.IsFalse(left && right, "at " + phase);
            }
        }
    }
}
