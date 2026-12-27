using System;
using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The red edge of a close chase: pulsing under twice a second, and faint and steady for a calm view.</summary>
    [TestFixture]
    public class DangerGlowTests
    {
        [Test]
        public void ThePulse_NeverComesTwiceASecond()
        {
            for (float danger = 0f; danger <= 1f; danger += 0.1f)
            {
                Assert.Less(DangerGlow.PulseRate(danger) / (2f * MathF.PI), 2f);
            }
            Assert.Greater(DangerGlow.PulseRate(1f), DangerGlow.PulseRate(0f), "faster the closer it is");
        }

        [Test]
        public void Calm_ItIsFaint_AndDoesNotPulse()
        {
            for (float danger = 0f; danger <= 1f; danger += 0.1f)
            {
                float still = DangerGlow.Alpha(danger, 0f, true);
                Assert.AreEqual(still, DangerGlow.Alpha(danger, 1f, true), "steady");
                Assert.LessOrEqual(still, 0.25f);
            }
            Assert.Greater(DangerGlow.Alpha(1f, 0f, true), 0.1f, "but there");
        }

        [Test]
        public void Otherwise_ItIsAsItWas()
        {
            Assert.AreEqual(0.35f, DangerGlow.Alpha(1f, 0f, false), 1e-5f);
            Assert.AreEqual(0.65f, DangerGlow.Alpha(1f, 1f, false), 1e-5f);
            Assert.AreEqual(0f, DangerGlow.Alpha(0f, 1f, false));
            Assert.AreEqual(0f, DangerGlow.Alpha(float.NaN, 1f, false));
        }
    }
}
