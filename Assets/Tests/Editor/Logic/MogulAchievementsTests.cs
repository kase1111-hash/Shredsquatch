using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The business mogul's achievement: mugging him unlocks Hostile Takeover, once; nothing else does.</summary>
    [TestFixture]
    public class MogulAchievementsTests
    {
        private sealed class Keeper : IAchievementKeeper
        {
            public readonly HashSet<AchievementId> Unlocked = new HashSet<AchievementId>();
            public bool TryUnlock(AchievementId id) => Unlocked.Add(id);
            public void UpdateProgress(AchievementId id, float currentValue) { }
        }

        [Test]
        public void MuggingHim_UnlocksHostileTakeover_Once()
        {
            var keeper = new Keeper();
            foreach (ScoreTargetKind kind in Enum.GetValues(typeof(ScoreTargetKind)))
            {
                if (kind == ScoreTargetKind.Mogul) continue;
                Assert.IsFalse(MogulAchievements.OnTargetScored(kind, keeper), kind.ToString());
            }
            Assert.AreEqual(0, keeper.Unlocked.Count, "nothing else unlocks it");

            Assert.IsTrue(MogulAchievements.OnTargetScored(ScoreTargetKind.Mogul, keeper));
            Assert.IsTrue(keeper.Unlocked.Contains(AchievementId.HostileTakeover));
            Assert.AreEqual(1, keeper.Unlocked.Count, "only Hostile Takeover");
            Assert.IsFalse(MogulAchievements.OnTargetScored(ScoreTargetKind.Mogul, keeper), "once");
            Assert.IsFalse(MogulAchievements.OnTargetScored(ScoreTargetKind.Mogul, null), "no keeper, no fault");
        }
    }
}
