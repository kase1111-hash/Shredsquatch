using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The combo (the player's Bug 1): plain airs never link, tricks do, the same trick twice adds no link.</summary>
    [TestFixture]
    public class ComboRulesTests
    {
        private static readonly int Spin360 = TrickMove.Air(2, 0, false, false), Spin540 = TrickMove.Air(3, 0, false, true);

        [Test]
        public void HopHopHop_NeverCombos()
        {
            var s = new ComboState();
            float t = 0f;
            for (int i = 0; i < 10; i++)
            {
                float start = t; t += 0.5f;
                Assert.That(ComboRules.Land(ref s, false, TrickMove.None, start, t), Is.EqualTo(ComboStep.None));
                Assert.That(s.Count, Is.EqualTo(0));
                t += 0.3f;
            }
        }

        [Test]
        public void APlainAirInsideACombo_DoesNotKeepItAlive()
        {
            var s = new ComboState();
            ComboRules.Land(ref s, true, Spin360, 0f, 1f);
            Assert.That(ComboRules.Land(ref s, false, TrickMove.None, 1.3f, 1.8f), Is.EqualTo(ComboStep.None));
            Assert.That(s.LastLinkTime, Is.EqualTo(1f), "its landing does not refresh the window");
            Assert.That(ComboRules.Land(ref s, true, Spin540, 2.3f, 3.8f), Is.EqualTo(ComboStep.Started), "1.3 s after the 360: a new combo");
            Assert.That(s.Count, Is.EqualTo(1));
        }

        [Test]
        public void TheSameTrickTwice_AddsNoLink_ButKeepsTheChain()
        {
            var s = new ComboState();
            Assert.That(ComboRules.Land(ref s, true, Spin360, 0f, 1f), Is.EqualTo(ComboStep.Started));
            Assert.That(ComboRules.Land(ref s, true, Spin360, 1.3f, 2.3f), Is.EqualTo(ComboStep.Repeated));
            Assert.That(s.Count, Is.EqualTo(1));
            Assert.That(ComboRules.Land(ref s, true, Spin540, 2.6f, 4.1f), Is.EqualTo(ComboStep.Extended), "the repeat kept the window");
            Assert.That(s.Count, Is.EqualTo(2));
        }

        [Test]
        public void DifferentTricks_Link()
        {
            var s = new ComboState();
            ComboRules.Land(ref s, true, Spin360, 0f, 1f);
            Assert.That(ComboRules.Land(ref s, true, Spin540, 1.3f, 2.8f), Is.EqualTo(ComboStep.Extended));
            Assert.That(s.Count, Is.EqualTo(2));
            Assert.That(ComboRules.Multiplier(s.Count), Is.EqualTo(1.5f));
        }

        [Test]
        public void TheWindow_IsASecondFromTheLastLinksLanding()
        {
            var s = new ComboState();
            ComboRules.Land(ref s, true, Spin360, 0f, 1f);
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
            var inACombo = new float[7];
            var fresh = new float[7];
            for (int before = 0; before < 7; before++)
            {
                inACombo[before] = ComboRules.RepeatFactor(before, false);
                fresh[before] = ComboRules.RepeatFactor(before, true);
            }
            Assert.That(inACombo, Is.EqualTo(new[] { 1f, 1f, 0.5f, 0.25f, 0.1f, 0.1f, 0.1f }));
            Assert.That(fresh, Is.EqualTo(new[] { 1f, 1f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f }), "a trick that starts a combo is never under a half");
            Assert.That(ComboRules.IsLink(false, false, false), Is.False);
            Assert.That(ComboRules.IsLink(true, false, false) && ComboRules.IsLink(false, true, false) && ComboRules.IsLink(false, false, true), Is.True);
        }

        [Test]
        public void OnARail_TheWindowWaits_AndStartsAfreshAfterIt()
        {
            var s = new ComboState();
            ComboRules.Hold(ref s, 5f);
            Assert.That(s.Active, Is.False, "nothing to hold");
            Assert.That(ComboRules.Lapsed(s, 9f), Is.False);

            ComboRules.Land(ref s, true, Spin360, 0f, 1f);
            for (float t = 1.5f; t <= 9f; t += 0.5f) ComboRules.Hold(ref s, t);
            Assert.That(ComboRules.Lapsed(s, 9.9f), Is.False, "0.9 s after the rail");
            Assert.That(ComboRules.Lapsed(s, 10.1f), Is.True);
            Assert.That(ComboRules.Land(ref s, true, Spin360, 9.5f, 10.5f), Is.EqualTo(ComboStep.Repeated), "and the last link is still the 360");
            Assert.That(ComboRules.Land(ref s, true, TrickMove.Grind(RailType.PipeRail), 12f, 12f), Is.EqualTo(ComboStep.Started));
        }

        [Test]
        public void TheSameMove_WhicheverWayTheFlipGoes_AndWhicheverGrab()
        {
            Assert.That(TrickMove.Air(0, 0, false, false), Is.EqualTo(TrickMove.None));
            Assert.That(TrickMove.Air(0, 0, false, true), Is.EqualTo(TrickMove.Grab), "grabs alone are one move");
            Assert.That(TrickMove.Air(1, 1, false, true), Is.EqualTo(TrickMove.Air(1, 1, false, false)));

            // Every tier, count of flips and rodeo is a move of its own, and so is every kind of thing to grind
            var seen = new System.Collections.Generic.HashSet<int> { TrickMove.None, TrickMove.Grab };
            for (int flips = 0; flips <= 9; flips++)
            {
                for (int tier = 0; tier <= SpinRules.TopTier; tier++)
                {
                    if (flips + tier > 0) Assert.That(seen.Add(TrickMove.Air(tier, flips, false, false)), Is.True, flips + " flips, tier " + tier);
                }
                if (flips > 0) Assert.That(seen.Add(TrickMove.Air(0, flips, true, false)), Is.True, flips + " rodeo");
            }
            foreach (RailType type in new[] { RailType.FunBox, RailType.FenceRail, RailType.FallenPine, RailType.MetalBarrier, RailType.CabinRidge, RailType.PipeRail, RailType.Bench, RailType.Ledge, RailType.Cable })
            {
                Assert.That(seen.Add(TrickMove.Grind(type)), Is.True, type.ToString());
            }
            Assert.That(TrickMove.Grind(RailType.DownBox), Is.EqualTo(TrickMove.Grind(RailType.FunBox)));
            Assert.That(TrickMove.Grind(RailType.FlatBox), Is.EqualTo(TrickMove.Grind(RailType.FunBox)));
            Assert.That(TrickMove.Grind(RailType.LogPile), Is.EqualTo(TrickMove.Grind(RailType.FallenPine)));
            Assert.That(TrickMove.Grind(RailType.ChairliftCable), Is.EqualTo(TrickMove.Grind(RailType.Cable)));
        }

        [Test]
        public void TheMemory_HoldsTheLastEight()
        {
            var memory = new MoveMemory();
            Assert.That(memory.Count(Spin360), Is.EqualTo(0));
            for (int i = 0; i < 12; i++) memory.Add(Spin360);
            Assert.That(memory.Count(Spin360), Is.EqualTo(Constants.Combo.RepeatMemory));
            for (int i = 0; i < 7; i++) memory.Add(Spin540);
            Assert.That(memory.Count(Spin360), Is.EqualTo(1));
            memory.Add(Spin540);
            Assert.That(memory.Count(Spin360), Is.EqualTo(0));
            memory.Clear();
            Assert.That(memory.Count(Spin540), Is.EqualTo(0), "a new run");
        }
    }
}
