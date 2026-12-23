using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    [TestFixture]
    public class TouchPadCarveTests
    {
        private const float Dt = 1f / 60f;
        private const float R = 120f;
        private static readonly UiRect Zone = new UiRect(0f, 0f, 860f, 900f);
        private static readonly UiRect Home = new UiRect(100f, 100f, 300f, 300f);
        private const float StickX = 400f;
        private const float StickY = 400f;

        private static TouchPad Pad(bool airborne = false)
        {
            var pad = new TouchPad();
            pad.SetLayout(Zone, Home, new[] { new UiRect(1600f, 100f, 240f, 240f), new UiRect(1380f, 120f, 160f, 160f), new UiRect(1640f, 380f, 160f, 160f), new UiRect(1780f, 820f, 110f, 110f), new UiRect(1640f, 820f, 110f, 110f) }, R);
            pad.SetContext(true, airborne, false);
            return pad;
        }

        private static void Push(TouchPad pad, int id, float x, float y) => pad.FingerMove(id, StickX + x * R, StickY + y * R);

        /// <summary>Steps until a carve is pressed or the seconds run out; returns the side and the time it took.</summary>
        private static int HoldFor(TouchPad pad, float seconds, out float took, bool deepCarving = false)
        {
            took = 0f;
            while (took < seconds)
            {
                took += Dt;
                int c = pad.Step(Dt, deepCarving).CarvePressed;
                if (c != 0) return c;
            }
            return 0;
        }

        [Test]
        public void TheStickHeldAtTheRim_StartsADeepCarveThatWay_Once()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 1f, 0f);
            Assert.AreEqual(1, HoldFor(pad, 1f, out float took));
            Assert.That(took, Is.InRange(TouchPad.CarveHold - 1e-4f, TouchPad.CarveHold + Dt + 1e-4f));
            Assert.AreEqual(0, HoldFor(pad, 1f, out _), "once per hold");

            // Back in past CarveRelease and out the other way: a carve that way
            Push(pad, 1, 0.5f, 0f);   // the base was dragged along: this is well inside
            pad.Step(Dt);
            Push(pad, 1, -1.5f, 0f);
            Assert.AreEqual(-1, HoldFor(pad, 1f, out _));
        }

        [Test]
        public void TheCarveIsHeld_WhileTheStickIsOutPastCarveRelease_OnTheSnowAndOff()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Assert.AreEqual(0, pad.Step(Dt).CarveHeld);

            Push(pad, 1, 1f, 0f);
            int side = 0, held = 0;
            for (int i = 0; i < 60 && side == 0; i++)
            {
                TouchCommands c = pad.Step(Dt);
                side = c.CarvePressed;
                held = c.CarveHeld;
            }
            Assert.AreEqual(1, side);
            Assert.AreEqual(1, held, "held from the frame it starts, or it would let go again");

            Push(pad, 1, 0.75f, 0f);
            Assert.AreEqual(1, pad.Step(Dt, true).CarveHeld, "in from the rim a little: still held");
            Assert.AreEqual(1, pad.Step(Dt, true, true).CarveHeld, "over a hop too");
            pad.SetContext(true, true, false);
            Assert.AreEqual(1, pad.Step(Dt, true).CarveHeld, "and in a longer air");
            pad.SetContext(true, false, false);

            Push(pad, 1, 0.65f, 0f);
            Assert.AreEqual(0, pad.Step(Dt, true).CarveHeld, "back inside CarveRelease: let go");
            Push(pad, 1, -0.8f, 0f);
            Assert.AreEqual(-1, pad.Step(Dt).CarveHeld, "the other way");
            pad.FingerUp(1, StickX - 0.8f * R, StickY);
            Assert.AreEqual(0, pad.Step(Dt).CarveHeld, "lifted: let go");
        }

        [Test]
        public void AHardSteerShortOfTheRim_NeverCarves()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 0.85f, 0f);
            Assert.AreEqual(1f, pad.Step(Dt).Steer, 1e-4f, "full lock all the same");
            Assert.AreEqual(0, HoldFor(pad, 2f, out _));
        }

        [Test]
        public void AtTheRim_TheStickNeitherTucksNorBrakes()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 0.9f, 0.43f);
            TouchCommands c = pad.Step(Dt);
            Assert.IsFalse(c.Tuck);
            Assert.IsFalse(c.Brake);
        }

        [Test]
        public void InTheAir_TheHoldStartsOver_AndAThumbStillOutOnLandingMustComeBackFirst()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 1f, 0f);
            Assert.AreEqual(0, HoldFor(pad, 0.3f, out _));

            pad.SetContext(true, true, false);
            Assert.AreEqual(0, HoldFor(pad, 0.5f, out _), "never in the air");

            pad.SetContext(true, false, false);
            Assert.AreEqual(0, HoldFor(pad, 1f, out _), "landed still out at the rim: not counted");

            Push(pad, 1, 0.5f, 0f);
            pad.Step(Dt);
            Push(pad, 1, 1.5f, 0f);
            Assert.AreEqual(1, HoldFor(pad, 1f, out _), "back in and out again: it counts");
        }

        [Test]
        public void WhileADeepCarveIsOn_TheFarRimSteersOut_AndNeverStartsAnother()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 1f, 0f);
            Assert.AreEqual(1, HoldFor(pad, 1f, out _), "the carve starts");

            // The carve is on: the thumb swings out to the far rim to counter-steer
            Push(pad, 1, -1.5f, 0f);
            Assert.AreEqual(0, HoldFor(pad, 1f, out _, deepCarving: true), "a counter-steer, not another carve");

            // The carve has ended with the thumb still out at the far rim: it must come back first
            Assert.AreEqual(0, HoldFor(pad, 1f, out _), "still out from the carve: not counted");

            // Back inside CarveRelease (the thumb resting short of the rim while the carve ran on
            // also re-arms it), then out: that counts
            Push(pad, 1, -0.5f, 0f);
            pad.Step(Dt, true);
            Push(pad, 1, -1.5f, 0f);
            Assert.AreEqual(-1, HoldFor(pad, 1f, out _), "back in and out again after the carve: it counts");
        }

        [Test]
        public void LiftingTheThumb_ForgetsTheHold()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 1f, 0f);
            HoldFor(pad, 0.3f, out _);
            pad.FingerUp(1, StickX + R, StickY);
            pad.Step(Dt);
            pad.FingerDown(2, StickX, StickY);
            Push(pad, 2, 1f, 0f);
            Assert.AreEqual(0, HoldFor(pad, 0.3f, out _), "a new hold starts from nothing");
            Assert.AreEqual(1, HoldFor(pad, 0.2f, out _));
        }

        [Test]
        public void OffTheSnow_TheHoldStartsOver_AndCarvesOnceBackDown()
        {
            TouchPad pad = Pad();
            pad.FingerDown(1, StickX, StickY);
            Push(pad, 1, 1f, 0f);
            float held = 0f;
            while (held < TouchPad.CarveHold - 2f * Dt)
            {
                Assert.AreEqual(0, pad.Step(Dt).CarvePressed);
                held += Dt;
            }

            // A short pop (or a grind): nothing fires, and the hold is not spent
            for (int i = 0; i < 12; i++) Assert.AreEqual(0, pad.Step(Dt, false, true).CarvePressed, "no carve off the snow");

            // Back on the snow it takes a whole CarveHold again, then carves
            Assert.AreEqual(1, HoldFor(pad, 1f, out float took));
            Assert.That(took, Is.InRange(TouchPad.CarveHold - 1e-4f, TouchPad.CarveHold + Dt + 1e-4f));
        }
    }
}
