using NUnit.Framework;
using Shredsquatch.Audio;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When the rider speaks: fear as the Sasquatch closes in (not every frame, not while it is
    /// dazed), joy when a trick lands (not for plain air, not on every trick), an oof at a
    /// wipeout and a scream down a crevasse, through one mouth.
    /// </summary>
    [TestFixture]
    public class VoiceMoodTests
    {
        private RiderMood _mood;

        [SetUp]
        public void SetUp()
        {
            _mood = new RiderMood();
        }

        private RiderLine Chase(float time, float distance, bool stunned = false)
        {
            return _mood.UpdateChase(time, true, distance, stunned);
        }

        // ------------------------------------------------------------------ fear

        [Test]
        public void Gasp_OnceWhenItFirstComesWithin150m()
        {
            Assert.AreEqual(RiderLine.None, Chase(0f, 400f));
            Assert.AreEqual(RiderLine.None, Chase(1f, 151f));
            Assert.AreEqual(RiderLine.Gasp, Chase(2f, 149f));
            Assert.AreEqual(RiderLine.None, Chase(3f, 140f), "not every frame");
            Assert.AreEqual(RiderLine.None, Chase(9f, 60f));
            Assert.AreEqual(RiderLine.None, Chase(20f, 149f));
        }

        [Test]
        public void Gasp_ComesAgainOnlyOnceItHasDroppedFarBehind()
        {
            Assert.AreEqual(RiderLine.Gasp, Chase(0f, 140f));

            // Dropping back a little is not a new approach...
            Assert.AreEqual(RiderLine.None, Chase(5f, 250f));
            Assert.AreEqual(RiderLine.None, Chase(10f, 140f));

            // ... falling far behind (a nitro, a repellent) is
            Assert.AreEqual(RiderLine.None, Chase(15f, RiderMood.GaspRearmDistance + 1f));
            Assert.AreEqual(RiderLine.Gasp, Chase(30f, 140f));
        }

        [Test]
        public void Gasp_ComesAgainAfterTheSasquatchHasGone()
        {
            Assert.AreEqual(RiderLine.Gasp, Chase(0f, 140f));
            Assert.AreEqual(RiderLine.None, _mood.UpdateChase(1f, false, float.MaxValue, false));
            Assert.AreEqual(RiderLine.Gasp, Chase(2f, 140f));
        }

        [Test]
        public void Yelp_RightBehind_WithACooldown()
        {
            Assert.AreEqual(RiderLine.Yelp, Chase(0f, 49f));
            Assert.AreEqual(RiderLine.None, Chase(0.1f, 45f), "not every frame");
            Assert.AreEqual(RiderLine.None, Chase(RiderMood.YelpInterval - 0.01f, 30f));
            Assert.AreEqual(RiderLine.Yelp, Chase(RiderMood.YelpInterval, 30f));
            Assert.AreEqual(RiderLine.None, Chase(RiderMood.YelpInterval + 1f, 30f));
            Assert.AreEqual(RiderLine.Yelp, Chase(2f * RiderMood.YelpInterval, 20f));
        }

        [Test]
        public void Yelp_StandsInForTheGasp_WhenItArrivesAllAtOnce()
        {
            Assert.AreEqual(RiderLine.Yelp, Chase(0f, 40f));
            Assert.AreEqual(RiderLine.None, Chase(1f, 120f), "it has already been close: no gasp on the way back out");
        }

        [Test]
        public void NoFear_WhileItIsDazed()
        {
            Assert.AreEqual(RiderLine.None, Chase(0f, 30f, true));
            Assert.AreEqual(RiderLine.None, Chase(1f, 140f, true));

            // It wakes up still close: now the rider is scared
            Assert.AreEqual(RiderLine.Gasp, Chase(2f, 140f));
            Assert.AreEqual(RiderLine.None, Chase(3f, 40f, true));
            Assert.AreEqual(RiderLine.Yelp, Chase(4f, 40f));
        }

        [Test]
        public void NoFear_BeforeItIsOut()
        {
            Assert.AreEqual(RiderLine.None, _mood.UpdateChase(0f, false, 10f, false));
            Assert.AreEqual(RiderLine.None, _mood.UpdateChase(0f, false, float.MaxValue, false));
        }

        [Test]
        public void TheRoar_BringsAGaspAMomentLater()
        {
            _mood.SasquatchAppeared(10f);
            Assert.AreEqual(RiderLine.None, _mood.Update(10f));
            Assert.AreEqual(RiderLine.None, _mood.Update(10f + RiderMood.RoarGaspDelay - 0.01f));
            Assert.AreEqual(RiderLine.Gasp, _mood.Update(10f + RiderMood.RoarGaspDelay));
            Assert.AreEqual(RiderLine.None, _mood.Update(20f), "once");
        }

        [Test]
        public void Phew_OnlyWhenItIsDazedRightBehind()
        {
            _mood.SasquatchDazed(0f, RiderMood.PhewDistance + 1f);
            Assert.AreEqual(RiderLine.None, _mood.Update(5f));

            _mood.SasquatchDazed(10f, 60f);
            Assert.AreEqual(RiderLine.None, _mood.Update(10f), "the bonk lands first");
            Assert.AreEqual(RiderLine.Phew, _mood.Update(10f + RiderMood.PhewDelay));
        }

        // ------------------------------------------------------------------ joy

        [Test]
        public void Cheer_FollowsTheTrickStingThenRests()
        {
            _mood.TrickLanded(0f, "Backflip", 800, 1);
            Assert.AreEqual(RiderLine.None, _mood.Update(0f));
            Assert.AreEqual(RiderLine.SmallCheer, _mood.Update(RiderMood.CheerDelay));

            // Within the cooldown another trick gets no cheer of its own...
            _mood.TrickLanded(1f, "Frontflip", 800, 1);
            Assert.AreEqual(RiderLine.None, _mood.Update(2f));
            _mood.TrickLanded(RiderMood.CheerCooldown - 0.01f, "Frontflip", 9000, 5);
            Assert.AreEqual(RiderLine.None, _mood.Update(RiderMood.CheerCooldown + 1f));

            // ... after it, it does
            _mood.TrickLanded(RiderMood.CheerCooldown + 1f, "Backflip", 800, 1);
            Assert.AreEqual(RiderLine.SmallCheer, _mood.Update(RiderMood.CheerCooldown + 1f + RiderMood.CheerDelay));
        }

        [Test]
        public void Cheer_SkipsPlainAirAndTricksWorthNothing()
        {
            _mood.TrickLanded(0f, RiderMood.PlainAir, 400, 1);
            _mood.TrickLanded(0f, "Backflip", 0, 1);
            _mood.TrickLanded(0f, null, 400, 1);
            _mood.TrickLanded(0f, "", 400, 1);
            Assert.AreEqual(RiderLine.None, _mood.Update(1f));

            // None of them used up the cooldown
            _mood.TrickLanded(1f, "Backflip", 400, 1);
            Assert.AreEqual(RiderLine.SmallCheer, _mood.Update(2f));
        }

        [TestCase(2999, 2, RiderLine.SmallCheer)]
        [TestCase(3000, 1, RiderLine.BigCheer)]
        [TestCase(100, 3, RiderLine.BigCheer)]
        [TestCase(50000, 9, RiderLine.BigCheer)]
        public void BigScoresAndLongCombos_GetTheBigCheer(int points, int combo, RiderLine expected)
        {
            _mood.TrickLanded(0f, "360 Indy", points, combo);
            Assert.AreEqual(expected, _mood.Update(1f));
        }

        [TestCase(999, RiderLine.None)]
        [TestCase(1000, RiderLine.SmallCheer)]
        [TestCase(2999, RiderLine.SmallCheer)]
        [TestCase(3000, RiderLine.BigCheer)]
        public void OnlyALongGrind_IsCheered(int points, RiderLine expected)
        {
            _mood.GrindLanded(0f, points);
            Assert.AreEqual(expected, _mood.Update(1f));
        }

        // ------------------------------------------------------------------ wipeouts and the fall

        [Test]
        public void Crash_GivesAnOof_AndDropsAWaitingCheer()
        {
            _mood.TrickLanded(0f, "Backflip", 5000, 1);
            Assert.AreEqual(RiderLine.Oof, _mood.Crashed());
            Assert.AreEqual(RiderLine.None, _mood.Update(1f));
        }

        [Test]
        public void Crash_KeepsAWaitingGasp()
        {
            _mood.SasquatchAppeared(0f);
            Assert.AreEqual(RiderLine.Oof, _mood.Crashed());
            Assert.AreEqual(RiderLine.Gasp, _mood.Update(RiderMood.RoarGaspDelay));
        }

        [Test]
        public void Fall_ScreamsOnce_ThenThereIsNothingMoreToSay()
        {
            _mood.SasquatchAppeared(0f);
            Assert.AreEqual(RiderLine.FallScream, _mood.Fell());
            Assert.IsTrue(_mood.IsFalling);
            Assert.AreEqual(RiderLine.None, _mood.Fell(), "once");

            Assert.AreEqual(RiderLine.None, _mood.Update(5f), "the waiting gasp is gone");
            Assert.AreEqual(RiderLine.None, _mood.Crashed());
            Assert.AreEqual(RiderLine.None, Chase(6f, 20f));
            _mood.TrickLanded(7f, "Backflip", 5000, 3);
            _mood.SasquatchDazed(7f, 10f);
            Assert.AreEqual(RiderLine.None, _mood.Update(9f));

            Assert.IsTrue(_mood.CanSay(RiderLine.FallScream, 10f));
            Assert.IsFalse(_mood.CanSay(RiderLine.Yelp, 10f));
            Assert.IsFalse(_mood.CanSay(RiderLine.SmallCheer, 10f));
        }

        // ------------------------------------------------------------------ one mouth

        [Test]
        public void Priorities_RunFromTheScreamDownToTheSmallCheer()
        {
            Assert.Greater(RiderMood.Priority(RiderLine.FallScream), RiderMood.Priority(RiderLine.Yelp));
            Assert.AreEqual(RiderMood.Priority(RiderLine.Yelp), RiderMood.Priority(RiderLine.Gasp));
            Assert.AreEqual(RiderMood.Priority(RiderLine.Gasp), RiderMood.Priority(RiderLine.Oof));
            Assert.Greater(RiderMood.Priority(RiderLine.Oof), RiderMood.Priority(RiderLine.BigCheer));
            Assert.Greater(RiderMood.Priority(RiderLine.BigCheer), RiderMood.Priority(RiderLine.SmallCheer));
            Assert.AreEqual(RiderMood.Priority(RiderLine.SmallCheer), RiderMood.Priority(RiderLine.Phew));
            Assert.Greater(RiderMood.Priority(RiderLine.Phew), RiderMood.Priority(RiderLine.None));
        }

        [Test]
        public void ALine_CutsOffOnlyALineThatMattersLess()
        {
            Assert.IsTrue(_mood.CanSay(RiderLine.SmallCheer, 0f), "the mouth starts free");
            Assert.IsFalse(_mood.CanSay(RiderLine.None, 0f));

            _mood.Said(RiderLine.SmallCheer, 0f, 0.5f);
            Assert.AreEqual(RiderLine.SmallCheer, _mood.SpeakingAt(0.2f));
            Assert.IsFalse(_mood.CanSay(RiderLine.Phew, 0.2f));
            Assert.IsFalse(_mood.CanSay(RiderLine.SmallCheer, 0.2f));
            Assert.IsTrue(_mood.CanSay(RiderLine.BigCheer, 0.2f));
            Assert.IsTrue(_mood.CanSay(RiderLine.Gasp, 0.2f));

            _mood.Said(RiderLine.Yelp, 1f, 0.4f);
            Assert.IsFalse(_mood.CanSay(RiderLine.Oof, 1.2f));
            Assert.IsFalse(_mood.CanSay(RiderLine.BigCheer, 1.2f));
            Assert.IsTrue(_mood.CanSay(RiderLine.FallScream, 1.2f));

            // Once the line is over, anything goes
            Assert.AreEqual(RiderLine.None, _mood.SpeakingAt(1.4f));
            Assert.IsTrue(_mood.CanSay(RiderLine.Phew, 1.4f));
        }

        [Test]
        public void Said_WithNoLength_LeavesTheMouthFree()
        {
            _mood.Said(RiderLine.Yelp, 0f, -1f);
            Assert.AreEqual(RiderLine.None, _mood.SpeakingAt(0f));
            Assert.IsTrue(_mood.CanSay(RiderLine.SmallCheer, 0f));
        }

        [Test]
        public void AWaitingLine_GivesWayOnlyToOneThatMattersAsMuch()
        {
            // A cheer cannot push the roar's gasp out of the queue...
            _mood.SasquatchAppeared(0f);
            _mood.TrickLanded(0.5f, "Backflip", 5000, 1);
            Assert.AreEqual(RiderLine.None, _mood.Update(0.9f));
            Assert.AreEqual(RiderLine.Gasp, _mood.Update(RiderMood.RoarGaspDelay));

            // ... but the gasp pushes out a waiting cheer
            _mood.Reset();
            _mood.TrickLanded(0f, "Backflip", 5000, 1);
            _mood.SasquatchAppeared(0.05f);
            Assert.AreEqual(RiderLine.None, _mood.Update(0.5f));
            Assert.AreEqual(RiderLine.Gasp, _mood.Update(0.05f + RiderMood.RoarGaspDelay));
        }

        [Test]
        public void Reset_ForgetsTheLastRun()
        {
            Assert.AreEqual(RiderLine.Gasp, Chase(0f, 140f));
            _mood.TrickLanded(1f, "Backflip", 500, 1);
            _mood.Said(RiderLine.FallScream, 1f, 10f);
            _mood.Fell();

            _mood.Reset();

            Assert.IsFalse(_mood.IsFalling);
            Assert.AreEqual(RiderLine.None, _mood.SpeakingAt(1.5f));
            Assert.AreEqual(RiderLine.None, _mood.Update(2f), "nothing left waiting");

            // A new run starts at time 0 again: no cooldown, no yelp timer and the gasp armed
            Assert.AreEqual(RiderLine.Gasp, Chase(0f, 140f));
            Assert.AreEqual(RiderLine.Yelp, Chase(0f, 40f));
            _mood.TrickLanded(0f, "Backflip", 500, 1);
            Assert.AreEqual(RiderLine.SmallCheer, _mood.Update(RiderMood.CheerDelay));
        }
    }
}
