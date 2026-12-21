using NUnit.Framework;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The trick data agrees with SpinRules: a spin of n half turns needs half a second of air per
    /// half turn (the airtime fallback relies on it) and is named by its degrees, and a grab's
    /// MinAirtime is what a grab in an air with no launch needs.
    /// </summary>
    [TestFixture]
    public class TrickRulesTests
    {
        private static readonly TrickType[] SpinsByTier =
        {
            TrickType.Spin180, TrickType.Spin360, TrickType.Spin540,
            TrickType.Spin720, TrickType.Spin900, TrickType.Spin1080
        };

        [Test]
        public void SpinMinAirtime_IsHalfASecondPerHalfTurn()
        {
            Assert.That(SpinsByTier.Length, Is.EqualTo(SpinRules.TopTier));
            for (int tier = 1; tier <= SpinRules.TopTier; tier++)
            {
                TrickDefinition spin = TrickDatabase.GetDefinition(SpinsByTier[tier - 1]);
                Assert.That(spin, Is.Not.Null, "tier " + tier);
                Assert.That(spin.MinAirtime, Is.EqualTo(SpinRules.AirPerHalfTurn * tier).Within(1e-6f), "tier " + tier);
                Assert.That(spin.Name, Is.EqualTo(SpinRules.Degrees(tier).ToString()), "tier " + tier);
            }
        }

        [Test]
        public void FreeGrabAir_IsTheGrabsMinAirtime()
        {
            Assert.That(TrickDatabase.Grabs.Length, Is.GreaterThan(0));
            foreach (TrickDefinition grab in TrickDatabase.Grabs)
            {
                Assert.That(grab.MinAirtime, Is.EqualTo(SpinRules.MinFreeGrabAir), grab.Name);
            }
        }
    }
}
