using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The wider view on a narrow screen: a phone held upright still sees a sensible width of
    /// slope, speed and aim widen alike (so aiming still zooms in), nothing goes past 105
    /// degrees, and landscape screens keep the view they always had.
    /// </summary>
    [TestFixture]
    public class ViewFovTests
    {
        private const float BaseFov = 75f;

        /// <summary>Degrees across a camera of this aspect sees at this vertical field of view.</summary>
        private static double Across(float verticalFov, float aspect)
        {
            double half = 0.5 * verticalFov * Math.PI / 180.0;
            return 2.0 * Math.Atan(Math.Tan(half) * aspect) * 180.0 / Math.PI;
        }

        [Test]
        public void LandscapeScreens_KeepTheirView()
        {
            Assert.AreEqual(1f, ViewFov.Factor(16f / 9f, BaseFov));
            Assert.AreEqual(1f, ViewFov.Factor(4f / 3f, BaseFov));
            Assert.AreEqual(1f, ViewFov.Factor(1f, BaseFov));
            Assert.AreEqual(BaseFov, ViewFov.Apply(BaseFov, 16f / 9f, BaseFov));
            Assert.AreEqual(58f, ViewFov.Apply(58f, 21f / 9f, BaseFov));
        }

        [Test]
        public void APhoneHeldUpright_SeesAtLeastFiftyDegreesAcross()
        {
            float aspect = 390f / 844f;
            float factor = ViewFov.Factor(aspect, BaseFov);
            Assert.Greater(factor, 1.1f);

            float widened = ViewFov.Apply(BaseFov, aspect, BaseFov);
            Assert.AreEqual(ViewFov.MinAcross, Across(widened, aspect), 0.01);

            // Without it the slope would be a sliver
            Assert.Less(Across(BaseFov, aspect), 40.0);
        }

        [Test]
        public void SpeedAndAim_WidenByTheSameFactor_SoAimingStillZoomsIn()
        {
            float aspect = 390f / 844f;
            float factor = ViewFov.Factor(aspect, BaseFov);

            float speed = ViewFov.Apply(85f, aspect, BaseFov);
            float aim = ViewFov.Apply(58f, aspect, BaseFov);
            Assert.AreEqual(85f * factor, speed, 1e-3f);
            Assert.AreEqual(58f * factor, aim, 1e-3f);
            Assert.Less(aim, ViewFov.Apply(BaseFov, aspect, BaseFov));
        }

        [Test]
        public void NothingGoesPastTheCap()
        {
            float aspect = 9f / 21f;
            Assert.AreEqual(ViewFov.MaxFov, ViewFov.Apply(100f, aspect, BaseFov));
            Assert.LessOrEqual(ViewFov.Apply(BaseFov, 0.2f, BaseFov), ViewFov.MaxFov);
        }

        [Test]
        public void TheViewIsNeverNarrowed()
        {
            Assert.AreEqual(110f, ViewFov.Widen(110f, 1.5f), "already past the cap: left as it is");
            Assert.AreEqual(60f, ViewFov.Widen(60f, 0.5f));
            Assert.AreEqual(60f, ViewFov.Widen(60f, float.NaN));
        }

        [Test]
        public void NonsenseNumbers_LeaveTheViewAlone()
        {
            Assert.AreEqual(1f, ViewFov.Factor(0f, BaseFov));
            Assert.AreEqual(1f, ViewFov.Factor(-1f, BaseFov));
            Assert.AreEqual(1f, ViewFov.Factor(float.NaN, BaseFov));
            Assert.AreEqual(1f, ViewFov.Factor(float.PositiveInfinity, BaseFov));
            Assert.AreEqual(1f, ViewFov.Factor(0.5f, 0f));
        }
    }
}
