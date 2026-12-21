using NUnit.Framework;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The right trigger's throw: it leaves when the pull stops rising (falls back, holds still,
    /// or reaches full), as hard as the highest pull; once per pull; and held past a third it
    /// keeps toy pellets firing.
    /// </summary>
    [TestFixture]
    public class TriggerPullTests
    {
        private const float Dt = 1f / 60f;

        private static bool Feed(TriggerPull pull, float value, out float strength) => pull.Step(value, Dt, out strength);

        [Test]
        public void Strength_IsNothingAtALightPull_AndFullAtAFullOne()
        {
            Assert.AreEqual(0f, TriggerPull.Strength(0.1f));
            Assert.AreEqual(0f, TriggerPull.Strength(TriggerPull.LightPull));
            Assert.AreEqual(0.5f, TriggerPull.Strength(0.575f), 1e-4f);
            Assert.AreEqual(1f, TriggerPull.Strength(TriggerPull.FullPull));
            Assert.AreEqual(1f, TriggerPull.Strength(1f));
            Assert.AreEqual(0f, TriggerPull.Strength(float.NaN));
        }

        [Test]
        public void AFullPull_ThrowsAtOnce_AtFullStrength()
        {
            var pull = new TriggerPull();
            Assert.IsFalse(Feed(pull, 0.5f, out _), "still rising");
            Assert.IsTrue(Feed(pull, 1f, out float s), "full: no need to wait");
            Assert.AreEqual(1f, s);
            Assert.IsFalse(Feed(pull, 1f, out _), "once per pull");
            Assert.IsFalse(Feed(pull, 0.5f, out _), "nor on the way back");
        }

        [Test]
        public void APullThatFallsBack_ThrowsAtItsPeak()
        {
            var pull = new TriggerPull();
            Assert.IsFalse(Feed(pull, 0.3f, out _));
            Assert.IsFalse(Feed(pull, 0.6f, out _));
            Assert.IsFalse(Feed(pull, 0.58f, out _), "a little under its peak is a shaky hand, not a let-go");
            Assert.IsTrue(Feed(pull, 0.5f, out float s), "Drop under the peak: it goes");
            Assert.AreEqual(TriggerPull.Strength(0.6f), s, 1e-4f);
        }

        [Test]
        public void APullThatHoldsStill_ThrowsAfterStillTime()
        {
            var pull = new TriggerPull();
            Feed(pull, 0.45f, out _);
            float held = 0f;
            bool thrown = false;
            float s = 0f;
            while (!thrown && held < 1f)
            {
                held += Dt;
                thrown = Feed(pull, 0.45f + (held * 60f % 2f < 1f ? 0.01f : 0f), out s);   // a little jitter
            }
            Assert.IsTrue(thrown);
            Assert.That(held, Is.InRange(TriggerPull.StillTime - 1e-4f, TriggerPull.StillTime + 2f * Dt));
            Assert.AreEqual(TriggerPull.Strength(0.46f), s, 0.02f);
        }

        [Test]
        public void AFlickBetweenTwoFrames_StillThrows()
        {
            // PlayerInput feeds the highest pull since the last frame: 0.5, then back to nothing
            var pull = new TriggerPull();
            Assert.IsFalse(Feed(pull, 0.5f, out _));
            Assert.IsTrue(Feed(pull, 0f, out float s));
            Assert.AreEqual(TriggerPull.Strength(0.5f), s, 1e-4f);
            Assert.IsFalse(Feed(pull, 0f, out _));
        }

        [Test]
        public void UnderArm_NothingHappens()
        {
            var pull = new TriggerPull();
            for (int i = 0; i < 60; i++) Assert.IsFalse(Feed(pull, TriggerPull.Arm - 0.01f, out _));
            Assert.IsFalse(pull.Pulling);
        }

        [Test]
        public void AfterAThrow_TheTriggerMustComeBackBeforeTheNext()
        {
            var pull = new TriggerPull();
            Assert.IsTrue(Feed(pull, 1f, out _));
            Assert.IsFalse(Feed(pull, 0.2f, out _));
            Assert.IsFalse(Feed(pull, 0.6f, out _), "pulled again without letting go: no throw");
            for (int i = 0; i < 30; i++) Assert.IsFalse(Feed(pull, 0.6f, out _));
            Assert.IsFalse(Feed(pull, TriggerPull.Rearm - 0.01f, out _), "let go");
            Assert.IsFalse(Feed(pull, 0.4f, out _));
            Assert.IsTrue(Feed(pull, 0.3f, out float s), "a new pull throws");
            Assert.AreEqual(TriggerPull.Strength(0.4f), s, 1e-4f);
        }

        [Test]
        public void Reset_ForgetsThePull_AndCanWaitForTheTriggerToComeBack()
        {
            var pull = new TriggerPull();
            Feed(pull, 0.5f, out _);
            pull.Reset(true);
            Assert.IsFalse(pull.Pulling);
            Assert.IsFalse(Feed(pull, 0.4f, out _), "still held from before: waits for it to come back");
            Assert.IsFalse(Feed(pull, 0f, out _));
            Assert.IsFalse(Feed(pull, 0.4f, out _));
            Assert.IsTrue(Feed(pull, 0.2f, out _));
        }

        [Test]
        public void Pellets_AreHeldPastAThird_AndLetGoALittleUnder()
        {
            var pull = new TriggerPull();
            Feed(pull, 0.29f, out _);
            Assert.IsFalse(pull.PelletsHeld);
            Feed(pull, 0.31f, out _);
            Assert.IsTrue(pull.PelletsHeld);
            Feed(pull, 0.26f, out _);
            Assert.IsTrue(pull.PelletsHeld, "held until under PelletOff");
            Feed(pull, 0.24f, out _);
            Assert.IsFalse(pull.PelletsHeld);
        }

        [Test]
        public void TheLightestThrow_GoesAtAboutFortyFivePercent_AndAFullOneAtFullSpeed()
        {
            Assert.AreEqual(0.45f, ThrowTuning.SpeedShare(TriggerPull.Strength(0.2f)), 1e-4f);
            Assert.AreEqual(1f, ThrowTuning.SpeedShare(TriggerPull.Strength(1f)), 1e-6f);
            Assert.AreEqual(1f, ThrowTuning.SpeedShare(float.NaN));
            Assert.AreEqual(0.45f, ThrowTuning.SpeedShare(-1f), 1e-6f);
            Assert.AreEqual(1f, ThrowTuning.SpeedShare(2f), 1e-6f);
        }

        [Test]
        public void TheQuickMark_ComesInWithTheStrength_AndIsUnchangedAtFull()
        {
            foreach (float along in new[] { -5f, 0f, 12f, 40f })
            {
                foreach (bool pellets in new[] { false, true })
                {
                    float full = QuickAim.MarkDistance(along, pellets);
                    Assert.AreEqual(full, QuickAim.MarkDistance(along, pellets, 1f), "full strength is as before");
                    Assert.AreEqual(full * ThrowTuning.MinSpeedShare, QuickAim.MarkDistance(along, pellets, 0f), 1e-4f);
                    Assert.Less(QuickAim.MarkDistance(along, pellets, 0.3f), full);
                }
            }
        }
    }
}
