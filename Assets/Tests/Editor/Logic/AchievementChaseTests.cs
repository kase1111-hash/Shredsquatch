using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Progression;
using Shredsquatch.Sasquatch;
using Shredsquatch.Slalom;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Escape Artist and Slalom Ace, fed the news the way AchievementManager feeds it.</summary>
    [TestFixture]
    public class AchievementChaseTests
    {
        private sealed class Keeper : IAchievementKeeper
        {
            public readonly List<AchievementId> Unlocked = new List<AchievementId>();

            public bool TryUnlock(AchievementId id)
            {
                if (Unlocked.Contains(id)) return false;
                Unlocked.Add(id);
                return true;
            }

            public void UpdateProgress(AchievementId id, float currentValue)
            {
                Assert.Fail(id + " is not cumulative");
            }
        }

        [Test]
        public void AnEscape_UnlocksEscapeArtist_AGiveUpDoesNot()
        {
            var keeper = new Keeper();
            Assert.IsFalse(ChaseAchievements.OnChase(ChaseMoment.GaveUp, keeper));
            Assert.IsFalse(ChaseAchievements.OnChase(ChaseMoment.Spawned, keeper));
            Assert.IsFalse(ChaseAchievements.OnChase(ChaseMoment.Respawned, keeper));
            Assert.IsEmpty(keeper.Unlocked);

            Assert.IsTrue(ChaseAchievements.OnChase(ChaseMoment.Escaped, keeper));
            Assert.AreEqual(new[] { AchievementId.EscapeArtist }, keeper.Unlocked);
        }

        [Test]
        public void ACleanSlalom_UnlocksSlalomAce()
        {
            var keeper = new Keeper();
            Assert.IsFalse(ChaseAchievements.OnSlalom(SlalomMoment.Finished, false, keeper));
            Assert.IsFalse(ChaseAchievements.OnSlalom(SlalomMoment.GatePassed, true, keeper));
            Assert.IsFalse(ChaseAchievements.OnSlalom(SlalomMoment.Abandoned, true, keeper));
            Assert.IsEmpty(keeper.Unlocked);

            Assert.IsTrue(ChaseAchievements.OnSlalom(SlalomMoment.Finished, true, keeper));
            Assert.AreEqual(new[] { AchievementId.SlalomAce }, keeper.Unlocked);
        }

        [Test]
        public void NoKeeper_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => ChaseAchievements.OnChase(ChaseMoment.Escaped, null));
            Assert.DoesNotThrow(() => ChaseAchievements.OnSlalom(SlalomMoment.Finished, true, null));
        }
    }
}
