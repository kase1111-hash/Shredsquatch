using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When the board meets the snow and when a crest throws it off (CrestPop, decision 3): a resting
    /// capsule's gap over the snow, the touchdown reach and test, and the crest pop's rules.
    /// </summary>
    [TestFixture]
    public class CrestPopTests
    {
        private const float Radius = 0.5f;   // the scene's CharacterController
        private const float Skin = 0.08f;

        private static float CosDegrees(float degrees) => MathF.Cos(degrees * MathF.PI / 180f);

        [Test]
        public void RestGap_IsTheCapsulesOnTheSlope()
        {
            Assert.That(CrestPop.RestGap(Radius, Skin, 1f), Is.EqualTo(0.08f).Within(1e-6f), "level snow: the skin");
            Assert.That(CrestPop.RestGap(Radius, Skin, CosDegrees(26.57f)), Is.EqualTo(0.1485f).Within(1e-3f), "a 0.5 grade");
            Assert.That(CrestPop.RestGap(Radius, Skin, CosDegrees(45f)), Is.EqualTo(0.3202f).Within(1e-3f), "the controller's slope limit");
        }

        [Test]
        public void TouchdownReach_IsAtLeast35cm_AndTheRestGapPlusSlack()
        {
            Assert.That(CrestPop.TouchdownReach(Radius, Skin, 1f), Is.EqualTo(0.35f));
            Assert.That(CrestPop.TouchdownReach(Radius, Skin, CosDegrees(45f)), Is.EqualTo(0.3702f).Within(1e-3f));

            for (int i = 0; i <= 100; i++)
            {
                float ny = 0.5f + i * 0.005f;
                float least = Math.Max(CrestPop.TouchdownMin, CrestPop.RestGap(Radius, Skin, ny) + CrestPop.TouchdownSlack);
                Assert.That(CrestPop.TouchdownReach(Radius, Skin, ny), Is.GreaterThanOrEqualTo(least - 1e-6f), "ny " + ny);
            }
        }

        [Test]
        public void Touchdown_NeedsContactOrClosingInWithinReach()
        {
            Assert.That(CrestPop.Touchdown(true, 0.9f, 0.35f, 1f), Is.True, "the controller touched down");
            Assert.That(CrestPop.Touchdown(false, 0.3f, 0.35f, -0.5f), Is.True, "within reach and closing in");
            Assert.That(CrestPop.Touchdown(false, 0.3f, 0.35f, 0.5f), Is.False, "within reach but leaving the snow");
            Assert.That(CrestPop.Touchdown(false, 0.5f, 0.35f, -5f), Is.False, "closing in but out of reach");
        }

        [Test]
        public void ACrest_PopsOnlyWhenTheSnowFallsAwayFromThePath()
        {
            Assert.That(CrestPop.Crossed(0.1f, -0.4f), Is.True, "the face turns down from the motion");
            Assert.That(CrestPop.Crossed(-0.2f, -0.21f), Is.False, "the face follows the motion");

            Assert.That(CrestPop.PathRise(0.1f, 20f, 20f), Is.EqualTo(-0.8f).Within(1e-5f), "0.4 m up, 1.2 m down at 3 g over 0.2 s");
            Assert.That(CrestPop.PathRise(0.1f, 0f, 20f), Is.EqualTo(0f), "no speed, no path");

            Assert.That(CrestPop.Lifts(10f, 0f, 9.7f), Is.True, "the snow ahead 0.3 m under the path");
            Assert.That(CrestPop.Lifts(10f, 0f, 9.8f), Is.False, "only 0.2 m under it");
            Assert.That(CrestPop.Lifts(10f, -0.5f, 9.3f), Is.False, "the path falls with the snow");

            Assert.That(CrestPop.Fast(44.9f), Is.False);
            Assert.That(CrestPop.Fast(45f), Is.True);
        }
    }
}
