using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Progression;
using Shredsquatch.Slalom;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The slalom's achievement: a clean course unlocks Slalom Ace, once; nothing else does.</summary>
    [TestFixture]
    public class SlalomAchievementsTests
    {
        private sealed class Keeper : IAchievementKeeper
        {
            public readonly HashSet<AchievementId> Unlocked = new HashSet<AchievementId>();
            public int Calls;
            public bool TryUnlock(AchievementId id)
            {
                Calls++;
                return Unlocked.Add(id);
            }
            public void UpdateProgress(AchievementId id, float currentValue) { }
        }

        [Test]
        public void ACleanCourse_UnlocksSlalomAce_Once()
        {
            var keeper = new Keeper();
            SlalomResult clean = SlalomJudge.Score(10, 0, 12, 14.27, 2625);
            Assert.IsTrue(SlalomAchievements.OnCourseFinished(clean, keeper));
            Assert.IsFalse(SlalomAchievements.OnCourseFinished(clean, keeper), "once");
            CollectionAssert.AreEquivalent(new[] { AchievementId.SlalomAce }, keeper.Unlocked);

            var news = new Keeper();
            Assert.IsTrue(SlalomAchievements.OnNews(new SlalomNews(SlalomMoment.Finished, 3, 10, 10, 10, 4425, 12f, true), news));
            CollectionAssert.AreEquivalent(new[] { AchievementId.SlalomAce }, news.Unlocked);
        }

        [Test]
        public void AnUncleanCourse_DoesNot()
        {
            var keeper = new Keeper();
            Assert.IsFalse(SlalomAchievements.OnCourseFinished(SlalomJudge.Score(9, 1, 12, 14.27, 2400), keeper));
            Assert.IsFalse(SlalomAchievements.OnNews(new SlalomNews(SlalomMoment.Finished, 3, 10, 10, 0, 2400, 12f, false), keeper));
            foreach (SlalomMoment moment in new[] { SlalomMoment.Entered, SlalomMoment.GatePassed, SlalomMoment.GateMissed, SlalomMoment.Abandoned })
            {
                Assert.IsFalse(SlalomAchievements.OnNews(new SlalomNews(moment, 3, 1, 10, 1, 150, 1f, true), keeper), moment.ToString());
            }
            Assert.AreEqual(0, keeper.Unlocked.Count);
            Assert.AreEqual(0, keeper.Calls);
        }

        [Test]
        public void ANullKeeper_IsSafe()
        {
            Assert.IsFalse(SlalomAchievements.OnCourseFinished(SlalomJudge.Score(10, 0, 12, 14.27, 2625), null));
            Assert.IsFalse(SlalomAchievements.OnNews(new SlalomNews(SlalomMoment.Finished, 0, 10, 10, 10, 4125, 13f, true), null));
        }
    }
}
