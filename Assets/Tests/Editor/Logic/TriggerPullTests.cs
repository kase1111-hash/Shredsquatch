using NUnit.Framework;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The right trigger as the toy soldier's: held past a third it keeps the pellets firing, and how
    /// far it is pulled sets how fast they go. (Snowballs: ThrowChargeTests.)
    /// </summary>
    [TestFixture]
    public class TriggerPullTests
    {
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
        public void Pellets_AreHeldPastAThird_AndLetGoALittleUnder()
        {
            var pull = new TriggerPull();
            pull.Step(0.29f);
            Assert.IsFalse(pull.PelletsHeld);
            pull.Step(0.31f);
            Assert.IsTrue(pull.PelletsHeld);
            pull.Step(0.26f);
            Assert.IsTrue(pull.PelletsHeld, "held until under PelletOff");
            pull.Step(0.24f);
            Assert.IsFalse(pull.PelletsHeld);
        }

        [Test]
        public void Reset_StopsThePellets()
        {
            var pull = new TriggerPull();
            pull.Step(1f);
            pull.Reset();
            Assert.IsFalse(pull.PelletsHeld);
            pull.Step(1f);
            Assert.IsTrue(pull.PelletsHeld, "still pulled after a pause: they fire again");
        }

        [Test]
        public void TheLightestPellet_GoesAtAboutFortyFivePercent_AndAFullOneAtFullSpeed()
        {
            Assert.AreEqual(0.45f, ThrowTuning.SpeedShare(TriggerPull.Strength(0.2f)), 1e-4f);
            Assert.AreEqual(1f, ThrowTuning.SpeedShare(TriggerPull.Strength(1f)), 1e-6f);
            Assert.AreEqual(1f, ThrowTuning.SpeedShare(float.NaN));
            Assert.AreEqual(0.45f, ThrowTuning.SpeedShare(-1f), 1e-6f);
            Assert.AreEqual(1f, ThrowTuning.SpeedShare(2f), 1e-6f);
        }

        [Test]
        public void ThePelletsMark_ComesInWithTheStrength_AndIsTwiceTheConesLineAtFull()
        {
            foreach (float along in new[] { -5f, 0f, 12f, 40f })
            {
                float full = QuickAim.MarkDistance(along, true);
                Assert.AreEqual(2f * QuickAim.MarkDistance(along, false), full, 1e-4f);
                Assert.AreEqual(full, QuickAim.PelletMark(along, 1f));
                Assert.AreEqual(full * ThrowTuning.MinSpeedShare, QuickAim.PelletMark(along, 0f), 1e-4f);
                Assert.Less(QuickAim.PelletMark(along, 0.3f), full);
            }
        }
    }
}
