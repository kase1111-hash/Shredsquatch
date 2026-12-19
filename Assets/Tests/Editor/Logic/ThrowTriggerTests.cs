using NUnit.Framework;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The throwing arm's rhythm: one snowball per press at most every 0.45 s, toy pellets on a
    /// steady beat while the trigger is held, and early presses remembered rather than lost.
    /// </summary>
    [TestFixture]
    public class ThrowTriggerTests
    {
        private static ThrowTrigger Snowballs() =>
            new ThrowTrigger(ThrowTuning.SnowballInterval, false, ThrowTuning.PressBuffer);

        private static ThrowTrigger Pellets() =>
            new ThrowTrigger(ThrowTuning.PelletInterval, true, ThrowTuning.PressBuffer);

        /// <summary>Hold the trigger for seconds at a steady frame rate; how many shots went.</summary>
        private static int HoldFor(ThrowTrigger trigger, float seconds, float frame)
        {
            int shots = 0;
            int frames = (int)(seconds / frame);
            for (int i = 0; i < frames; i++)
            {
                if (trigger.Update(frame, i == 0, true)) shots++;
            }
            return shots;
        }

        [Test]
        public void TheFirstPress_ThrowsAtOnce()
        {
            ThrowTrigger trigger = Snowballs();
            Assert.IsTrue(trigger.Ready);
            Assert.AreEqual(1f, trigger.ReadyFraction);
            Assert.IsTrue(trigger.Update(1f / 60f, true, true));
            Assert.IsFalse(trigger.Ready);
            Assert.Less(trigger.ReadyFraction, 0.1f);
        }

        [Test]
        public void Snowballs_WaitTheirInterval_AndNeedANewPress()
        {
            ThrowTrigger trigger = Snowballs();
            const float frame = 1f / 60f;
            Assert.IsTrue(trigger.Update(frame, true, true));

            // Held down, a snowball arm does not keep throwing
            Assert.AreEqual(0, HoldForWithoutPress(trigger, 2f, frame));

            // A fresh press throws again
            Assert.IsTrue(trigger.Update(frame, true, true));
        }

        private static int HoldForWithoutPress(ThrowTrigger trigger, float seconds, float frame)
        {
            int shots = 0;
            for (float t = 0f; t < seconds; t += frame)
            {
                if (trigger.Update(frame, false, true)) shots++;
            }
            return shots;
        }

        [Test]
        public void APressJustBeforeTheArmIsReady_ThrowsAsSoonAsItIs()
        {
            ThrowTrigger trigger = Snowballs();
            const float frame = 0.01f;
            Assert.IsTrue(trigger.Update(frame, true, false));

            // Pressed 0.1 s early: remembered, and thrown the moment the interval is up
            float t = 0f;
            for (; t < ThrowTuning.SnowballInterval - 0.1f; t += frame) Assert.IsFalse(trigger.Update(frame, false, false));
            Assert.IsFalse(trigger.Update(frame, true, false));
            t += frame;

            bool thrown = false;
            for (; t < ThrowTuning.SnowballInterval + 0.05f && !thrown; t += frame) thrown = trigger.Update(frame, false, false);
            Assert.IsTrue(thrown);
            Assert.AreEqual(ThrowTuning.SnowballInterval, t, 0.03f);
        }

        [Test]
        public void APressFarTooEarly_IsForgotten()
        {
            ThrowTrigger trigger = Snowballs();
            const float frame = 0.01f;
            Assert.IsTrue(trigger.Update(frame, true, false));
            Assert.IsFalse(trigger.Update(frame, true, false), "a press straight after a throw does not throw");

            int shots = 0;
            for (float t = 0f; t < 1f; t += frame)
            {
                if (trigger.Update(frame, false, false)) shots++;
            }
            Assert.AreEqual(0, shots, "it is not saved up for later either");
        }

        [Test]
        public void HeldPellets_KeepTheBeat_AtAnyFrameRate()
        {
            // 0.16 s between shots: ten in 1.6 s, counting the first
            int smooth = HoldFor(Pellets(), 1.6f, 1f / 144f);
            int choppy = HoldFor(Pellets(), 1.6f, 1f / 30f);
            int odd = HoldFor(Pellets(), 1.6f, 1f / 47f);

            Assert.AreEqual(10, smooth, 1);
            Assert.AreEqual(smooth, choppy, 1);
            Assert.AreEqual(smooth, odd, 1);
        }

        [Test]
        public void AHitch_NeverFiresTwoShotsInOneFrame_OrBunchesThemUp()
        {
            ThrowTrigger trigger = Pellets();
            Assert.IsTrue(trigger.Update(1f / 60f, true, true));
            Assert.IsTrue(trigger.Update(1f, false, true), "a one-second hitch: one shot");
            Assert.IsFalse(trigger.Update(1f / 60f, false, true), "and not another the very next frame");
        }

        [Test]
        public void ReleasingTheTrigger_StopsTheShots_AndOwesNothing()
        {
            ThrowTrigger trigger = Pellets();
            Assert.IsTrue(trigger.Update(0.01f, true, true));

            int shots = 0;
            for (int i = 0; i < 100; i++)
            {
                if (trigger.Update(0.01f, false, false)) shots++;
            }
            Assert.AreEqual(0, shots);
            Assert.AreEqual(1f, trigger.ReadyFraction);

            // The next pull fires at once and the one after waits a full beat
            Assert.IsTrue(trigger.Update(0.01f, true, true));
            Assert.IsFalse(trigger.Update(ThrowTuning.PelletInterval - 0.02f, false, true));
        }

        [Test]
        public void ReadyFraction_RisesSteadilyToOne()
        {
            ThrowTrigger trigger = Snowballs();
            trigger.Update(0f, true, false);
            float last = trigger.ReadyFraction;
            for (int i = 0; i < 50; i++)
            {
                trigger.Update(0.01f, false, false);
                Assert.GreaterOrEqual(trigger.ReadyFraction, last);
                last = trigger.ReadyFraction;
            }
            Assert.AreEqual(1f, last);
        }

        [Test]
        public void Reset_MakesItReady_AndForgetsPresses()
        {
            ThrowTrigger trigger = Snowballs();
            trigger.Update(0.01f, true, false);
            trigger.Update(0.01f, true, false);
            trigger.Reset();

            Assert.IsTrue(trigger.Ready);
            Assert.IsFalse(trigger.Update(0.01f, false, false), "the remembered press went with the reset");
            Assert.IsTrue(trigger.Update(0.01f, true, false));
        }

        [Test]
        public void ChangingOutfit_ChangesTheRhythm()
        {
            ThrowTrigger trigger = Snowballs();
            trigger.Configure(ThrowTuning.PelletInterval, true);
            Assert.IsTrue(trigger.Automatic);
            Assert.AreEqual(ThrowTuning.PelletInterval, trigger.Interval);
            Assert.AreEqual(10, HoldFor(trigger, 1.6f, 1f / 120f), 1);
        }
    }
}
