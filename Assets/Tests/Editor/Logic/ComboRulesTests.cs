using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The combo (the player's Bug 1): plain airs never link, tricks do, the same trick twice adds no link.</summary>
    [TestFixture]
    public class ComboRulesTests
    {
        [Test]
        public void HopHopHop_NeverCombos()
        {
            var s = new ComboState();
            float t = 0f;
            for (int i = 0; i < 10; i++)
            {
                float start = t; t += 0.5f;
                Assert.That(ComboRules.Land(ref s, false, "Air", start, t), Is.EqualTo(ComboStep.None));
                Assert.That(s.Count, Is.EqualTo(0));
                t += 0.3f;
            }
        }

        [Test]
        public void APlainAirInsideACombo_DoesNotKeepItAlive()
        {
            var s = new ComboState();
            ComboRules.Land(ref s, true, "360", 0f, 1f);
            Assert.That(ComboRules.Land(ref s, false, "Air", 1.3f, 1.8f), Is.EqualTo(ComboStep.None));
            Assert.That(s.LastLinkTime, Is.EqualTo(1f), "its landing does not refresh the window");
            Assert.That(ComboRules.Land(ref s, true, "540", 2.3f, 3.8f), Is.EqualTo(ComboStep.Started), "1.3 s after the 360: a new combo");
            Assert.That(s.Count, Is.EqualTo(1));
        }

        [Test]
        public void TheSameTrickTwice_AddsNoLink_ButKeepsTheChain()
        {
            var s = new ComboState();
            Assert.That(ComboRules.Land(ref s, true, "360", 0f, 1f), Is.EqualTo(ComboStep.Started));
            Assert.That(ComboRules.Land(ref s, true, "360", 1.3f, 2.3f), Is.EqualTo(ComboStep.Repeated));
            Assert.That(s.Count, Is.EqualTo(1));
            Assert.That(ComboRules.Land(ref s, true, "540", 2.6f, 4.1f), Is.EqualTo(ComboStep.Extended), "the repeat kept the window");
            Assert.That(s.Count, Is.EqualTo(2));
        }

        [Test]
        public void DifferentTricks_Link()
        {
            var s = new ComboState();
            ComboRules.Land(ref s, true, "360 Indy", 0f, 1f);
            Assert.That(ComboRules.Land(ref s, true, "540", 1.3f, 2.8f), Is.EqualTo(ComboStep.Extended));
            Assert.That(s.Count, Is.EqualTo(2));
            Assert.That(ComboRules.Multiplier(s.Count), Is.EqualTo(1.5f));
        }

        [Test]
        public void TheWindow_IsASecondFromTheLastLinksLanding()
        {
            var s = new ComboState();
            ComboRules.Land(ref s, true, "360", 0f, 1f);
            Assert.That(ComboRules.Chains(s, 2f), Is.True);
            Assert.That(ComboRules.Chains(s, 2.01f), Is.False);
            Assert.That(ComboRules.Lapsed(s, 2f), Is.False);
            Assert.That(ComboRules.Lapsed(s, 2.01f), Is.True);
            Assert.That(ComboRules.ChainWindow, Is.EqualTo(Constants.Combo.ChainWindow));
        }

        [Test]
        public void Multipliers_AndRepeats()
        {
            Assert.That(new[] { ComboRules.Multiplier(1), ComboRules.Multiplier(2), ComboRules.Multiplier(3), ComboRules.Multiplier(4), ComboRules.Multiplier(5), ComboRules.Multiplier(12) },
                Is.EqualTo(new[] { 1f, 1.5f, 2f, 2.5f, 3f, 3f }));
            Assert.That(new[] { ComboRules.RepeatFactor(1), ComboRules.RepeatFactor(2), ComboRules.RepeatFactor(3), ComboRules.RepeatFactor(4), ComboRules.RepeatFactor(5) },
                Is.EqualTo(new[] { 1f, 1f, 0.5f, 0.25f, 0.1f }));
            Assert.That(ComboRules.IsLink(false, false, false), Is.False);
            Assert.That(ComboRules.IsLink(true, false, false) && ComboRules.IsLink(false, true, false) && ComboRules.IsLink(false, false, true), Is.True);
        }
    }
}
