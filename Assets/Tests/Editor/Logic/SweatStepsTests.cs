using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The ten-kilometre steps of a run: each passed once, however the distance moves.</summary>
    [TestFixture]
    public class SweatStepsTests
    {
        [Test]
        public void EachStep_IsPassedOnce_OnTheWayDown()
        {
            var steps = new SweatSteps();
            int paid = 0;
            for (float km = 0f; km <= 101f; km += 0.013f)
            {
                int passed = steps.Pass(km);
                if (passed > 0) Assert.AreEqual(1, passed, km + " km");
                paid += passed;
                Assert.AreEqual((int)(km / 10f), paid, km + " km");
            }
            Assert.AreEqual(10, steps.Passed);
        }

        [Test]
        public void AJump_PassesEveryStepOnTheWay()
        {
            var steps = new SweatSteps();
            Assert.AreEqual(0, steps.Pass(9.99f));
            Assert.AreEqual(10, steps.Pass(100.4f));
            Assert.AreEqual(0, steps.Pass(100.5f));
            Assert.AreEqual(1, steps.Pass(110f));
        }

        [Test]
        public void GoingBack_PaysNothingAgain()
        {
            var steps = new SweatSteps();
            Assert.AreEqual(2, steps.Pass(20.1f));
            Assert.AreEqual(0, steps.Pass(9f));
            Assert.AreEqual(0, steps.Pass(20.2f));
            Assert.AreEqual(0, steps.Pass(float.NaN));
            Assert.AreEqual(2, steps.Passed);
        }

        [Test]
        public void ANewRun_StartsOver()
        {
            var steps = new SweatSteps();
            steps.Pass(35f);
            steps.Reset();
            Assert.AreEqual(0, steps.Passed);
            Assert.AreEqual(1, steps.Pass(10f));
        }

        [Test]
        public void TheRun_CountsAPaymentAStep()
        {
            // What SweatBonus does for a rider put 100 km on: ten payments of the same amount
            var run = new RunStats();
            var steps = new SweatSteps();
            int passed = steps.Pass(100f);
            for (int i = 0; i < passed; i++) run.AddPoints(ScoreSource.Sweat, ChaseRules.SweatPointsPerStep);
            Assert.AreEqual(20000, run.TrickScore);
            Assert.AreEqual(20000, run.PointsFrom(ScoreSource.Sweat));
            Assert.AreEqual(10, run.TimesFrom(ScoreSource.Sweat));
        }
    }
}
