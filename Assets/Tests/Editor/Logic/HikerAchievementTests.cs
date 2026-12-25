using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Finding the hiker, from the news to the achievement: every listener told, unlocked once, and part of what two saves have between them.</summary>
    [TestFixture]
    public class HikerAchievementTests
    {
        private sealed class Keeper : IAchievementKeeper
        {
            public readonly HashSet<AchievementId> Unlocked = new HashSet<AchievementId>();

            public bool TryUnlock(AchievementId id) => Unlocked.Add(id);

            public void UpdateProgress(AchievementId id, float value)
            {
                Assert.Fail("it is not counted");
            }
        }

        [Test]
        public void FindingHim_UnlocksIt_Once()
        {
            var keeper = new Keeper();
            Assert.IsTrue(HikerAchievements.OnTagged(keeper));
            Assert.IsFalse(HikerAchievements.OnTagged(keeper), "found again: nothing new");
            Assert.AreEqual(new[] { AchievementId.NotWaldo }, keeper.Unlocked.ToArray());
            Assert.IsFalse(HikerAchievements.OnTagged(null));
        }

        [Test]
        public void FoundOnOneDevice_ItIsFoundOnTheOther()
        {
            var saved = new AchievementSaveData();
            saved.Add(AchievementId.NotWaldo);
            saved.Add(AchievementId.NotWaldo);
            Assert.AreEqual(new[] { 28 }, saved.UnlockedIdValues.ToArray(), "once, by its number");

            var here = new SaveFile { Achievements = { (int)AchievementId.FirstRun } };
            var there = new SaveFile { Achievements = new List<int>(saved.UnlockedIdValues) };
            CollectionAssert.AreEqual(new[] { (int)AchievementId.FirstRun, 28 }, SaveMerge.Merge(here, there).Achievements);
        }

        [Test]
        public void EveryListener_Hears_EvenPastOneThatThrows()
        {
            int heard = 0;
            Action fails = () => throw new InvalidOperationException("a listener of the test's");
            Action hears = () => heard++;
            HikerEvents.OnTagged += fails;
            HikerEvents.OnTagged += hears;
            try
            {
                HikerEvents.RaiseTagged();
                Assert.AreEqual(1, heard);
                HikerEvents.OnTagged -= hears;
                HikerEvents.RaiseTagged();
                Assert.AreEqual(1, heard, "gone");
            }
            finally
            {
                HikerEvents.OnTagged -= fails;
                HikerEvents.OnTagged -= hears;
            }
            HikerEvents.RaiseTagged();
        }
    }
}
