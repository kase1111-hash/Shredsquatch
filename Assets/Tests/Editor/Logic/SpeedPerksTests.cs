using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Powerups;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The speed the gold skis and Nitro give through the board's speed scales: the gold skis
    /// about 8 % for the rest of a run, won once a run; Nitro the top speed raised by its 50 km/h
    /// while it lasts, easing back over its last moments rather than stopping dead.
    /// </summary>
    [TestFixture]
    public class SpeedPerksTests
    {
        [Test]
        public void GoldSkis_AreAboutEightPercent_AndWonOncePerRun()
        {
            Assert.AreEqual(1.08f, SpeedPerks.GoldSkisScale, 1e-6f);

            var skis = new GoldSkisState();
            Assert.IsFalse(skis.Held);
            Assert.IsTrue(skis.Award(), "the first mug hands them over");
            Assert.IsFalse(skis.Award(), "a second pays points alone");
            Assert.IsTrue(skis.Held);
            Assert.IsTrue(skis.Clear(), "a new run takes them away");
            Assert.IsFalse(skis.Held);
            Assert.IsFalse(skis.Clear(), "nothing to take the second time");
            Assert.IsTrue(skis.Award(), "and the next run can win them again");
        }

        [Test]
        public void Nitro_RaisesTheTopSpeedWhileItLasts_ThenEasesOff()
        {
            Assert.AreEqual(170f / 120f, SpeedPerks.NitroScale, 1e-5f, "50 km/h over the 120 km/h top");
            Assert.AreEqual(SpeedPerks.NitroScale, SpeedPerks.NitroScaleAt(Constants.Powerup.NitroDuration), 1e-6f);
            Assert.AreEqual(SpeedPerks.NitroScale, SpeedPerks.NitroScaleAt(SpeedPerks.NitroFadeSeconds), 1e-6f);
            Assert.AreEqual(1f, SpeedPerks.NitroScaleAt(0f));
            Assert.AreEqual(1f, SpeedPerks.NitroScaleAt(-1f));
            Assert.AreEqual(1f, SpeedPerks.NitroScaleAt(float.NaN));
            Assert.Less(SpeedPerks.NitroFadeSeconds, Constants.Powerup.NitroDuration / 2f, "most of it at full boost");

            // Easing off no faster than letting go of a tuck at the top speed does (35 km/h a second)
            float last = SpeedPerks.NitroScaleAt(Constants.Powerup.NitroDuration);
            for (float remaining = Constants.Powerup.NitroDuration; remaining >= 0f; remaining -= 0.05f)
            {
                float scale = SpeedPerks.NitroScaleAt(remaining);
                Assert.LessOrEqual(scale, last + 1e-6f, "at " + remaining);
                Assert.LessOrEqual((last - scale) * Constants.Speed.TuckMax / 0.05f, 35f + 1e-3f, "at " + remaining);
                last = scale;
            }
        }
    }
}
