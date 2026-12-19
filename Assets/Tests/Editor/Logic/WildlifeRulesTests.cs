using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What every species shares: where animals may be, their own block of hash salts, the
    /// sizes their bodies are built to, and the bear chase as the HUD reads it.
    /// </summary>
    [TestFixture]
    public class WildlifeRulesTests
    {
        [Test]
        public void Salts_AreUniqueAndInTheAnimalsBlock()
        {
            var seen = new HashSet<int>();
            foreach (int salt in WildlifeRules.Salts)
            {
                Assert.IsTrue(seen.Add(salt), "salt " + salt + " is used twice");
                Assert.That(salt, Is.InRange(101, 119), "salt " + salt + " is outside the animals' block");
            }
        }

        [Test]
        public void Animals_KeepToTheSnowAboveTheGlacier()
        {
            Assert.Less(WildlifeRules.StartZ, WildlifeRules.LimitZ);
            Assert.AreEqual(NpcSpawnRules.LimitZ, WildlifeRules.LimitZ, "the same limit as the riders");
            Assert.Greater(WildlifeRules.StartZ, 0f, "the start line stays empty");
        }

        [Test]
        public void Bodies_AreBuiltAheadOnlyAtQuietMoments()
        {
            Assert.IsTrue(WildlifeRules.CanWarmUp(false, 5000f), "the title, a pause, the results");
            Assert.IsTrue(WildlifeRules.CanWarmUp(true, 0f), "the first metres of a run");
            Assert.IsFalse(WildlifeRules.CanWarmUp(true, WildlifeRules.StartZ), "where animals are placed");
        }

        [Test]
        public void EveryKind_HasASensibleSize()
        {
            foreach (CritterKind kind in Enum.GetValues(typeof(CritterKind)))
            {
                CritterSize size = CritterSize.Of(kind);
                string what = kind.ToString();

                Assert.Greater(size.Shoulder, 0f, what);
                Assert.Greater(size.Height, size.Shoulder, what + ": the head is above the back");
                Assert.Greater(size.Length, size.Width, what + ": longer than wide");
                Assert.Greater(size.HitRadius, 0f, what);
                Assert.GreaterOrEqual(size.HitLength, 2f * size.HitRadius, what + ": a capsule, not a squashed ball");
                Assert.Greater(size.HitCentreY, 0f, what + ": the hit capsule stands on the snow");
                Assert.LessOrEqual(size.HitCentreY - size.HitRadius, size.Shoulder, what + ": it covers the body");
                Assert.Greater(size.PrintLength, 0f, what);
                Assert.Greater(size.PrintWidth, 0f, what);
                Assert.Greater(size.PrintSpread, 0f, what);
                Assert.Less(size.PrintSpread, size.Width, what + ": the feet are under the body");
            }
        }

        [Test]
        public void TheFox_IsTheSmallestAndTheBullTheTallest()
        {
            float fox = CritterSize.Of(CritterKind.Fox).Height;
            float bear = CritterSize.Of(CritterKind.Bear).Height;
            float cow = CritterSize.Of(CritterKind.ElkCow).Height;
            float bull = CritterSize.Of(CritterKind.ElkBull).Height;
            Assert.Less(fox, bear);
            Assert.Less(bear, cow);
            Assert.Less(cow, bull);
        }

        [Test]
        public void BearMeter_FillsAsTheRiderClosesIn()
        {
            Assert.AreEqual(0f, default(BearStatus).Closeness, "no chase, an empty meter");

            Assert.AreEqual(1f, new BearStatus(true, 3.5f, 200f, 3.5f, false).Closeness, 1e-5f, "at the tag");
            Assert.AreEqual(0f, new BearStatus(true, 200f, 200f, 3.5f, false).Closeness, 1e-5f, "at the escape gap");
            Assert.AreEqual(0.5f, new BearStatus(true, 101.75f, 200f, 3.5f, false).Closeness, 1e-5f, "half way");
            Assert.AreEqual(0f, new BearStatus(true, 260f, 200f, 3.5f, false).Closeness, 1e-5f, "beyond the escape gap");
            Assert.AreEqual(1f, new BearStatus(true, 1f, 200f, 3.5f, false).Closeness, 1e-5f, "inside the tag radius");
            Assert.AreEqual(0f, new BearStatus(false, 10f, 200f, 3.5f, false).Closeness, 1e-5f, "a chase that is over");
        }
    }
}
