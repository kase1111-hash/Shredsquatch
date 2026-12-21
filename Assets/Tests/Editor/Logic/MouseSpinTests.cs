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
