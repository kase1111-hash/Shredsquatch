using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the things the rider can hit are worth, and how a run counts them.
    /// </summary>
    [TestFixture]
    public class TargetScoringTests
    {
        [Test]
        public void TargetPoints_GrowWithHowHardTheTargetIsToHit()
        {
            Assert.Greater(Constants.Targets.Balloon, 0);
            Assert.Less(Constants.Targets.Balloon, Constants.Targets.WarningSign);
            Assert.Less(Constants.Targets.WarningSign, Constants.Targets.InfoSign);
            Assert.Less(Constants.Targets.InfoSign, Constants.Targets.Snowman);
            Assert.Less(Constants.Targets.Snowman, Constants.Targets.ChristmasTree);
            Assert.Less(Constants.Targets.ChristmasTree, Constants.Targets.SasquatchStun);
        }

        [Test]
        public void TheStun_IsSlight_AndCannotBeChained()
        {
            Assert.Greater(Constants.Targets.StunSeconds, 0.4f);
            Assert.LessOrEqual(Constants.Targets.StunSeconds, 2f);
            Assert.Greater(Constants.Targets.StunImmunitySeconds, Constants.Targets.StunSeconds);
        }

        [Test]
        public void RunStats_CountTargets_AndResetClearsThem()
        {
            var run = new RunStats();
            run.RecordTarget(Constants.Targets.Balloon);
            run.RecordTarget(Constants.Targets.Snowman);
            Assert.AreEqual(2, run.TargetsHit);
            Assert.AreEqual(350, run.TargetPoints);

            // A hit that pays nothing still counts as a hit, and never takes points away
            run.RecordTarget(0);
            run.RecordTarget(-50);
            Assert.AreEqual(4, run.TargetsHit);
            Assert.AreEqual(350, run.TargetPoints);

            run.Reset();
            Assert.AreEqual(0, run.TargetsHit);
            Assert.AreEqual(0, run.TargetPoints);
        }

        [Test]
        public void RunStats_TargetCounters_NeverOverflow()
        {
            var run = new RunStats { TargetsHit = int.MaxValue, TargetPoints = int.MaxValue - 10 };
            run.RecordTarget(500);
            Assert.AreEqual(int.MaxValue, run.TargetsHit);
            Assert.AreEqual(int.MaxValue, run.TargetPoints);
        }
    }
}
