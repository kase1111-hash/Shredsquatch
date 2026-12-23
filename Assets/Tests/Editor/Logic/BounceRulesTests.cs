using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The bounce off a car's roof: a share of the fall within bounds, dying out, and one to a roof.</summary>
    [TestFixture]
    public class BounceRulesTests
    {
        [Test]
        public void Rebound_IsAShareOfTheFall_WithinBounds()
        {
            Assert.AreEqual(0f, BounceRules.Rebound(0f));
            Assert.AreEqual(0f, BounceRules.Rebound(2.9f), "stepping down onto one is no bounce");
            Assert.AreEqual(0f, BounceRules.Rebound(float.NaN));
            Assert.AreEqual(BounceRules.Least, BounceRules.Rebound(BounceRules.LeastFall));
            Assert.AreEqual(4.4f, BounceRules.Rebound(11f), 1e-4f, "3 m down");
            Assert.AreEqual(BounceRules.Most, BounceRules.Rebound(40f));
        }

        [Test]
        public void Bounces_DieOut()
        {
            // Down again at the height it went up from, a bounce comes back as fast as it went
            for (float fall = 3f; fall < 60f; fall += 0.5f)
            {
                float speed = fall;
                int bounces = 0;
                while ((speed = BounceRules.Rebound(speed)) > 0f)
                {
                    Assert.Less(speed, fall, "lower than the fall before");
                    Assert.LessOrEqual(++bounces, 2, "a rider slides on after two at the most");
                }
            }
        }

        [Test]
        public void OneRoof_BouncesOnce_AndTheNextCarAgain()
        {
            Assert.IsTrue(BounceRules.MayBounce(false, 0f, 0f));
            Assert.IsFalse(BounceRules.MayBounce(true, 0.4f, 2f));
            Assert.IsTrue(BounceRules.MayBounce(true, BounceRules.AgainSeconds, 0f));
            Assert.IsTrue(BounceRules.MayBounce(true, 0.4f, BounceRules.AgainMetres), "the parked cars of a chunk are one collider");
        }
    }
}
