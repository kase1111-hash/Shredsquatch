using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Tricks;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What a spin pays and when an air is trick air (SpinRules, decision 3): a half turn counts from
    /// 135 degrees, a spin pays the best tier its airtime met, the steer's take-off guard is the touch
    /// pad's, an air without a launch is trick air after the jump's coyote time, and an air without a
    /// launch spins in full after a fifth of a second.
    /// </summary>
    [TestFixture]
    public class SpinRulesTests
    {
        [Test]
        public void TierFor_AHalfTurnFrom135Degrees()
        {
            Assert.That(SpinRules.TierFor(0f), Is.EqualTo(0));
            Assert.That(SpinRules.TierFor(134.9f), Is.EqualTo(0));
            Assert.That(SpinRules.TierFor(135f), Is.EqualTo(1), "a 180");
            Assert.That(SpinRules.TierFor(314.9f), Is.EqualTo(1));
            Assert.That(SpinRules.TierFor(315f), Is.EqualTo(2), "a 360");
            Assert.That(SpinRules.TierFor(-360f), Is.EqualTo(2), "either way round");
            Assert.That(SpinRules.TierFor(1035f), Is.EqualTo(6), "a 1080");
            Assert.That(SpinRules.TierFor(5000f), Is.EqualTo(6), "nothing past the 1080");
            Assert.That(SpinRules.TierFor(float.NaN), Is.EqualTo(0));
        }

        [Test]
        public void PaidTier_FallsBackToTheTierTheAirMet()
        {
            Assert.That(SpinRules.PaidTier(540f, 1.2f), Is.EqualTo(2), "a 540 with 1.2 s of air pays a 360");
            Assert.That(SpinRules.PaidTier(540f, 1.5f), Is.EqualTo(3), "with 1.5 s it pays the 540");
            Assert.That(SpinRules.PaidTier(540f, 0.49f), Is.EqualTo(0), "too little air for anything");
            Assert.That(SpinRules.PaidTier(180f, 0.5f), Is.EqualTo(1));
            Assert.That(SpinRules.PaidTier(1080f, 2.2f), Is.EqualTo(4), "a 1080 with 2.2 s pays a 720");
            Assert.That(SpinRules.PaidTier(90f, 3f), Is.EqualTo(0), "not a half turn");
            Assert.That(SpinRules.PaidTier(180f, 0.4999f), Is.EqualTo(0));
            Assert.That(SpinRules.PaidTier(180f, 0.49996f), Is.EqualTo(1), "a frame sum short of 0.5 s by a hair still pays");
        }

        [Test]
        public void TheSteerGuard_IsTheTouchPads()
        {
            Assert.That(SpinRules.SteerPush, Is.EqualTo(TouchPad.TakeOffPush));
            Assert.That(SpinRules.SteerRelease, Is.EqualTo(TouchPad.TakeOffRelease));
        }

        [Test]
        public void TheAirGrace_IsTheCoyoteTime()
        {
            Assert.That(SpinRules.AirGrace, Is.EqualTo(Constants.Launch.CoyoteTime));
        }

        [Test]
        public void SteerSpins_AtOnceOffALaunch_AfterAFifthOfASecondOtherwise()
        {
            Assert.That(SpinRules.FullSteerSpin(true, 0f), Is.True, "a jump or a lip spins at once");
            Assert.That(SpinRules.FullSteerSpin(false, 0.12f), Is.False, "a pop steers");
            Assert.That(SpinRules.FullSteerSpin(false, 0.19f), Is.False, "a very short pop only steers");
            Assert.That(SpinRules.FullSteerSpin(false, 0.2f), Is.True, "past a fifth of a second any air spins");
            Assert.That(SpinRules.SteerAirGrace, Is.GreaterThan(SpinRules.AirGrace), "the air is trick air first");
        }

        [Test]
        public void AHopsSteer_TurnsAtTheCarveRate_AndNeverReachesA180()
        {
            Assert.That(SpinRules.HopSteerShare * SpinRules.SpinRate, Is.EqualTo(100f).Within(1e-3f), "the snow's 100 degrees a second");
            Assert.That(SpinRules.HopSteerShare, Is.GreaterThan(SpinRules.DeadZone), "a full steer still turns");

            // The most a hop's steer can turn before full spin: well short of the 135 degrees a 180 needs
            float most = SpinRules.HopSteerShare * SpinRules.SpinRate * SpinRules.SteerAirGrace;
            Assert.That(SpinRules.TierFor(most), Is.EqualTo(0));
            Assert.That(most, Is.LessThan(90f), "nor does it land the rider switch");
        }

        [Test]
        public void Strongest_ThePushHarder()
        {
            Assert.That(SpinRules.Strongest(0.3f, -0.8f), Is.EqualTo(-0.8f));
            Assert.That(SpinRules.Strongest(1f, -1f), Is.EqualTo(1f), "a tie goes to the first");
            Assert.That(SpinRules.Strongest(float.NaN, 0.5f), Is.EqualTo(0.5f), "NaN counts as nothing");
        }
    }
}
