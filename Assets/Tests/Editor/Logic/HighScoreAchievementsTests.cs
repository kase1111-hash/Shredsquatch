using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The achievements for 100,000, 500,000 and 1,000,000 points in one run, and that their words speak of nothing but the points.</summary>
    [TestFixture]
    public class HighScoreAchievementsTests
    {
        private sealed class Keeper : IAchievementKeeper
        {
            public readonly List<AchievementId> Unlocked = new List<AchievementId>();
            public readonly Dictionary<AchievementId, float> Progress = new Dictionary<AchievementId, float>();

            public bool TryUnlock(AchievementId id)
            {
                if (Unlocked.Contains(id)) return false;
                Unlocked.Add(id);
                return true;
            }

            public void UpdateProgress(AchievementId id, float currentValue) => Progress[id] = currentValue;
        }

        [Test]
        public void EachComesWithItsScore_AndOnce()
        {
            var keeper = new Keeper();
            Assert.AreEqual(0, HighScoreAchievements.OnScore(0, keeper));
            Assert.AreEqual(0, HighScoreAchievements.OnScore(99999, keeper));
            Assert.IsEmpty(keeper.Unlocked);
            Assert.AreEqual(99999f, keeper.Progress[AchievementId.Score100K]);
            Assert.AreEqual(1, HighScoreAchievements.OnScore(100000, keeper));
            Assert.AreEqual(0, HighScoreAchievements.OnScore(100050, keeper), "once");
            Assert.AreEqual(100050f, keeper.Progress[AchievementId.Score1M], "and the others move on");
            Assert.AreEqual(1, HighScoreAchievements.OnScore(999999, keeper));
            Assert.AreEqual(1, HighScoreAchievements.OnScore(1000000, keeper));
            CollectionAssert.AreEqual(new[] { AchievementId.Score100K, AchievementId.Score500K, AchievementId.Score1M }, keeper.Unlocked);
            Assert.AreEqual(0, HighScoreAchievements.OnScore(int.MaxValue, null), "no keeper, no fault");
        }

        [Test]
        public void ABestFromBefore_BringsAllItReached_AtOnce()
        {
            var keeper = new Keeper();
            Assert.AreEqual(2, HighScoreAchievements.OnScore(730000, keeper));
            CollectionAssert.AreEqual(new[] { AchievementId.Score100K, AchievementId.Score500K }, keeper.Unlocked);
            Assert.AreEqual(3, HighScoreAchievements.OnScore(int.MaxValue, new Keeper()));
        }

        [Test]
        public void ASkiRescue_AndTheLastReceipt_CountForNone()
        {
            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                foreach (CoffeeSale sale in Enum.GetValues(typeof(CoffeeSale)))
                {
                    Assert.AreEqual(mode != GameMode.Rescue && mode != GameMode.DogSled && sale != CoffeeSale.SoldAndDone, HighScoreAchievements.Counts(mode, sale), mode + " " + sale);
                }
            }
        }

        [Test]
        public void TheirWords_SayTheScoreAndNothingElse()
        {
            Assert.AreEqual(3, HighScoreAchievements.Steps.Length, "the three come together");
            var names = new HashSet<string>();
            int before = 0;
            foreach (HighScoreAchievements.Step step in HighScoreAchievements.Steps)
            {
                Assert.AreEqual("Score " + step.Points.ToString("N0", CultureInfo.InvariantCulture) + " points in one run", step.Description);
                Assert.LessOrEqual(step.Name.Length, "Get Me Off This Mountain!".Length, step.Name);
                Assert.IsTrue(names.Add(step.Name));
                Assert.Greater(step.Points, before);
                before = step.Points;
                Assert.IsFalse(Regex.IsMatch(step.Name + " " + step.Description,
                    @"coffee|lodge|end|finish|beat|credits|\bkm\b|distance|extreme|hard|easy|normal|difficult|secret|unlock|open|win", RegexOptions.IgnoreCase), step.Name);
            }
        }
    }
}
