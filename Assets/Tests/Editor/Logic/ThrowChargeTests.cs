using System;
using NUnit.Framework;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How hard a snowball is thrown: pull times time. A quick tap of the trigger or a key is the
    /// shortest toss, a full pull held under half a second the longest throw, a lighter pull takes
    /// longer to get there; it goes when the pull is let go, or by itself once fully charged, once
    /// per pull, the same at any frame rate.
    /// </summary>
    [TestFixture]
    public class ThrowChargeTests
    {
        private const float Dt = 1f / 60f;

        /// <summary>Feeds a pull over time until a throw goes; returns when it went (s), or -1 within two seconds.</summary>
        private static float Play(ThrowCharge charge, Func<float, float> pull, float fps, out float strength)
        {
            float dt = 1f / fps;
            for (float t = dt; t < 2f; t += dt)
                if (charge.Step(pull(t), dt, out strength)) return t;
            strength = -1f;
            return -1f;
        }

        /// <summary>The trigger pushed to its stop and let go: 50 ms down, 50 ms up, seconds from the first touch to the last.</summary>
        private static Func<float, float> Trigger(float peak, float seconds)
        {
            return t => peak * Math.Clamp(Math.Min(t / 0.05f, (seconds - t) / 0.05f), 0f, 1f);
        }

        private static Func<float, float> Key(float seconds) => t => t < seconds ? 1f : 0f;

        [Test]
        public void AQuickTap_IsTheShortestToss()
        {
            foreach (float fps in new[] { 30f, 60f, 144f })
            {
                foreach (float seconds in new[] { 0.08f, 0.11f, 0.14f, 0.17f })
                {
                    float at = Play(new ThrowCharge(), Trigger(1f, seconds), fps, out float s);
                    Assert.That(at, Is.InRange(0.04f, seconds + 1f / fps + 1e-4f), $"{seconds} s press at {fps} fps goes as it is let go");
                    Assert.Less(s, 0.1f, $"{seconds} s press at {fps} fps");
                }
                Play(new ThrowCharge(), Key(0.1f), fps, out float key);
                Assert.Less(key, 0.1f, "a tap of the key too");
            }
        }

        [Test]
        public void AFullPullHeld_GoesByItself_AtFullStrength()
        {
            foreach (float fps in new[] { 30f, 60f, 144f })
            {
                float at = Play(new ThrowCharge(), _ => 1f, fps, out float s);
                Assert.AreEqual(1f, s, 1e-3f);
                Assert.That(at, Is.InRange(ThrowCharge.ChargeFull - 1e-3f, ThrowCharge.ChargeFull + 2f / fps));
            }
            Assert.AreEqual(ThrowTuning.SnowballInterval, ThrowCharge.ChargeFull, "charging takes no longer than the arm's reload");
        }

        [Test]
        public void TheLongerItIsHeld_TheHarder_AndAFullerPullIsHarderThanALightOne()
        {
            float last = -1f;
            foreach (float held in new[] { 0.1f, 0.2f, 0.25f, 0.3f, 0.35f, 0.4f, 0.5f })
            {
                Play(new ThrowCharge(), Key(held), 60f, out float s);
                Assert.GreaterOrEqual(s, last, $"held {held} s");
                last = s;
            }
            Assert.AreEqual(1f, last, 1e-3f);

            Play(new ThrowCharge(), Trigger(1f, 0.4f), 60f, out float full);
            Play(new ThrowCharge(), Trigger(0.5f, 0.4f), 60f, out float half);
            Assert.Greater(full, half + 0.3f, "for as long, a full pull throws harder");

            float at = Play(new ThrowCharge(), _ => 0.5f, 60f, out float slow);
            Assert.AreEqual(1f, slow, 1e-3f, "a half pull gets there too");
            Assert.AreEqual(2f * ThrowCharge.ChargeFull, at, 0.05f, "in twice the time");
        }

        [Test]
        public void TheFrameRate_ChangesLittle()
        {
            foreach (float held in new[] { 0.2f, 0.3f, 0.4f })
            {
                Play(new ThrowCharge(), Trigger(1f, held), 60f, out float at60);
                Play(new ThrowCharge(), Trigger(1f, held), 30f, out float at30);
                Play(new ThrowCharge(), Trigger(1f, held), 144f, out float at144);
                Assert.AreEqual(at60, at30, 0.1f, $"held {held} s");
                Assert.AreEqual(at60, at144, 0.1f, $"held {held} s");
            }
        }

        [Test]
        public void OncePerPull_UntilTheTriggerComesBack()
        {
            var charge = new ThrowCharge();
            Assert.Greater(Play(charge, _ => 1f, 60f, out _), 0f);
            Assert.AreEqual(-1f, Play(charge, _ => 1f, 60f, out _), "held on: no more");
            Assert.AreEqual(-1f, Play(charge, _ => 0.2f, 60f, out _), "not all the way back");
            Assert.IsFalse(charge.Charging);
            Assert.IsFalse(charge.Step(ThrowCharge.Rearm - 0.01f, Dt, out _));
            Assert.Greater(Play(charge, Key(0.1f), 60f, out _), 0f, "a new pull throws");
        }

        [Test]
        public void ASofterGrip_IsNotALetGo()
        {
            var charge = new ThrowCharge();
            for (int i = 0; i < 6; i++) Assert.IsFalse(charge.Step(1f, Dt, out _));
            Assert.IsFalse(charge.Step(0.6f, Dt, out _), "eased off a little: still charging");
            Assert.IsTrue(charge.Charging);
            Assert.IsTrue(charge.Step(ThrowCharge.LetGo, Dt, out _), "half way back: it goes");
            Assert.IsFalse(charge.Charging);
        }

        [Test]
        public void AFlickBetweenTwoFrames_StillThrows()
        {
            // PlayerInput feeds the highest pull since the last frame: 1 for a key that came and went
            var charge = new ThrowCharge();
            Assert.IsFalse(charge.Step(1f, Dt, out _));
            Assert.IsTrue(charge.Step(0f, Dt, out float s));
            Assert.AreEqual(0f, s);
            Assert.IsFalse(charge.Step(0f, Dt, out _));
        }

        [Test]
        public void UnderArm_NothingHappens()
        {
            Assert.AreEqual(-1f, Play(new ThrowCharge(), _ => ThrowCharge.Arm - 0.01f, 60f, out _));
            Assert.AreEqual(-1f, Play(new ThrowCharge(), _ => float.NaN, 60f, out _));
        }

        [Test]
        public void Reset_ForgetsTheThrow_AndCanWaitForTheTriggerToComeBack()
        {
            var charge = new ThrowCharge();
            charge.Step(1f, Dt, out _);
            charge.Reset(true);
            Assert.IsFalse(charge.Charging);
            Assert.IsFalse(charge.Step(1f, Dt, out _), "held through a pause");
            Assert.IsFalse(charge.Charging);
            Assert.IsFalse(charge.Step(0f, Dt, out _), "and let go after it: no throw");
            Assert.IsFalse(charge.Step(1f, Dt, out _));
            Assert.IsTrue(charge.Step(0f, Dt, out _), "the next press throws");
        }

        [Test]
        public void AHitch_DoesNotTurnATapIntoALongThrow()
        {
            var charge = new ThrowCharge();
            Assert.IsFalse(charge.Step(1f, 0.6f, out _), "one long frame with the key down");
            Assert.IsTrue(charge.Step(0f, Dt, out float s));
            Assert.AreEqual(0f, s);
            Assert.AreEqual(0f, ThrowCharge.Seconds(-1f));
            Assert.AreEqual(0f, ThrowCharge.Seconds(float.NaN));
            Assert.AreEqual(ThrowCharge.LongestFrame, ThrowCharge.Seconds(float.PositiveInfinity));
        }
    }
}
