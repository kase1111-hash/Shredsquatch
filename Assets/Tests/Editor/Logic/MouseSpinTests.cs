using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Mouse X as a spin (MouseSpin, decision 3): read per second, so it spins alike at any frame
    /// rate, and only in the air, not aiming, not on the touch controls.
    /// </summary>
    [TestFixture]
    public class MouseSpinTests
    {
        [Test]
        public void Rate_IsPerSecond_SoEveryFrameRateSpinsAlike()
        {
            // 600 pixels a second: half speed at 30, 60 and 144 frames a second
            Assert.That(MouseSpin.Rate(20f, 1f / 30f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(MouseSpin.Rate(10f, 1f / 60f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(MouseSpin.Rate(600f / 144f, 1f / 144f), Is.EqualTo(0.5f).Within(1e-4f));

            // 1200 pixels a second is full speed (float rounding may leave it a hair under 1)
            Assert.That(MouseSpin.Rate(20f, 1f / 60f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(MouseSpin.Rate(40f, 1f / 60f), Is.EqualTo(1f), "faster is still full speed");
            Assert.That(MouseSpin.Rate(-10f, 1f / 60f), Is.EqualTo(-0.5f).Within(1e-4f), "to the left");
        }

        [Test]
        public void Rate_IsZeroForABadFrame()
        {
            Assert.That(MouseSpin.Rate(10f, 0f), Is.EqualTo(0f));
            Assert.That(MouseSpin.Rate(10f, -0.01f), Is.EqualTo(0f));
            Assert.That(MouseSpin.Rate(10f, float.NaN), Is.EqualTo(0f));
            Assert.That(MouseSpin.Rate(10f, float.PositiveInfinity), Is.EqualTo(0f));
            Assert.That(MouseSpin.Rate(float.NaN, 0.016f), Is.EqualTo(0f));
        }

        /// <summary>The share of a steady hand's motion that spins, for a mouse that reports so often a second.</summary>
        private static float Kept(int reports, float pixelsPerSecond, int fps)
        {
            float carried = 0f, turned = 0f;
            long seen = 0;
            int frames = fps * 20;
            for (int i = 1; i <= frames; i++)
            {
                long now = (long)((double)i / fps * reports + 1e-9);
                float px = (now - seen) * pixelsPerSecond / reports;
                seen = now;
                turned += MouseSpin.Take(ref carried, px, 1f / fps) / fps;
            }
            return turned / 20f / (pixelsPerSecond / MouseSpin.FullSpeed);
        }

        [Test]
        public void Take_SpinsAsFarAtEveryFrameRate_WhateverTheMouse()
        {
            foreach (int reports in new[] { 125, 500, 1000 })
            foreach (float speed in new[] { 300f, 600f, 1000f, 1150f })
            foreach (int fps in new[] { 60, 120, 144, 240 })
            {
                Assert.GreaterOrEqual(Kept(reports, speed, fps), 0.95f, reports + " a second, " + speed + " px/s at " + fps);
                Assert.LessOrEqual(Kept(reports, speed, fps), 1.001f, "and no further than the hand moved");
            }
        }

        [Test]
        public void Take_AtSixty_IsRate()
        {
            float carried = 0f;
            foreach (float px in new[] { 5f, 20f, 60f, -3f, -80f, 0f, 12f })
            {
                Assert.That(MouseSpin.Take(ref carried, px, 1f / 60f), Is.EqualTo(MouseSpin.Rate(px, 1f / 60f)).Within(1e-4f));
                Assert.That(carried, Is.EqualTo(0f).Within(1e-3f), "nothing is kept past a 60th of a second");
            }
        }

        [Test]
        public void Take_StopsSoonAfterTheHand()
        {
            // A hard flick at 240 frames a second spins on for what is left of a 60th of a second
            float carried = 0f;
            Assert.That(MouseSpin.Take(ref carried, 500f, 1f / 240f), Is.EqualTo(1f).Within(1e-4f));
            Assert.LessOrEqual(carried, MouseSpin.MostCarried);
            for (int i = 0; i < 3; i++) MouseSpin.Take(ref carried, 0f, 1f / 240f);
            Assert.That(MouseSpin.Take(ref carried, 0f, 1f / 240f), Is.EqualTo(0f).Within(1e-4f));

            // ...a hand that turns back takes from it, and a bad frame spins nothing
            MouseSpin.Take(ref carried, 500f, 1f / 240f);
            Assert.Less(MouseSpin.Take(ref carried, -30f, 1f / 240f), 0f);
            Assert.That(MouseSpin.Take(ref carried, 10f, 0f), Is.EqualTo(0f));
            Assert.That(MouseSpin.Take(ref carried, float.NaN, 0.01f), Is.EqualTo(0f));
        }

        [Test]
        public void Spins_OnlyInTheAirNotAimingNotTouch()
        {
            foreach (bool airborne in new[] { false, true })
            foreach (bool aiming in new[] { false, true })
            foreach (bool touch in new[] { false, true })
            {
                bool expected = airborne && !aiming && !touch;
                Assert.That(MouseSpin.Spins(airborne, aiming, touch), Is.EqualTo(expected),
                    "airborne " + airborne + ", aiming " + aiming + ", touch " + touch);
            }
        }
    }
}
