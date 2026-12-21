using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The first-person view widens with speed as it always has, up to 180 km/h, and no further:
    /// faster boards do not stretch the view past 82.5 degrees at the game's own numbers.
    /// </summary>
    [TestFixture]
    public class SpeedFovTests
    {
        private const float BaseFov = 75f;
        private const float MaxFov = 100f;
        private const float Influence = 0.2f;

        [Test]
        public void TheViewWidensWithSpeedAsBefore_ThenStopsAt180()
        {
            Assert.AreEqual(75f, SpeedFov.Target(BaseFov, MaxFov, Influence, 0f), 1e-4f, "at rest");
            Assert.AreEqual(77.5f, SpeedFov.Target(BaseFov, MaxFov, Influence, 60f), 1e-4f);
            Assert.AreEqual(80f, SpeedFov.Target(BaseFov, MaxFov, Influence, 120f), 1e-4f);
            Assert.AreEqual(82.5f, SpeedFov.Target(BaseFov, MaxFov, Influence, 180f), 1e-4f, "as wide as it gets");
            Assert.AreEqual(82.5f, SpeedFov.Target(BaseFov, MaxFov, Influence, 216f), 1e-4f, "no wider on faster boards");
            Assert.AreEqual(82.5f, SpeedFov.Target(BaseFov, MaxFov, Influence, 250f), 1e-4f);
            Assert.AreEqual(75f, SpeedFov.Target(BaseFov, MaxFov, Influence, -10f), 1e-4f, "going backwards does not narrow it");
            Assert.AreEqual(75f, SpeedFov.Target(BaseFov, MaxFov, Influence, float.NaN), 1e-4f, "nonsense counts as standing still");
            Assert.AreEqual(82.5f, SpeedFov.Target(BaseFov, MaxFov, Influence, float.PositiveInfinity), 1e-4f);
        }
    }
}
