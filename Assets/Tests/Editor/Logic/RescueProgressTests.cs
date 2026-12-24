using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What a ski rescue leaves behind: bests of its own on each difficulty, nothing in any other mode's, and an achievement.</summary>
    [TestFixture]
    public class RescueProgressTests
    {
        private sealed class Keeper : IAchievementKeeper
        {
            public int Unlocked;

            public bool TryUnlock(AchievementId id)
            {
                Assert.AreEqual(AchievementId.SkiPatrol, id);
                Unlocked++;
                return true;
            }

            public void UpdateProgress(AchievementId id, float value)
            {
                Assert.Fail("it is not counted over runs");
            }
        }

        private static RunStats Run(int rescued, int score) => new RunStats
        {
            Rescued = rescued,
            RescueScore = score,
            Distance = 42f,
            TrickScore = 900000,
            CoinsCollected = 60
        };

        [Test]
        public void TheBest_IsKeptByDifficulty()
        {
            var progress = new PlayerProgress();
            RunResult first = progress.RecordRun(Run(2, 2400), RunEndReason.PatientHurt, Difficulty.Easy, GameMode.Rescue);
            Assert.IsTrue(first.NewBestRescue);
            Assert.AreEqual(0, first.PreviousBestRescueScore);
            Assert.AreEqual(2400, progress.BestRescueScoreOn(Difficulty.Easy));
            Assert.AreEqual(2, progress.BestRescuedOn(Difficulty.Easy));
            Assert.AreEqual(0, progress.BestRescueScoreOn(Difficulty.Normal));
            Assert.AreEqual(0, progress.BestRescueScoreOn(Difficulty.Hard));

            progress.RecordRun(Run(1, 1100), RunEndReason.PatientHurt, Difficulty.Extreme, GameMode.Rescue);
            Assert.AreEqual(1100, progress.BestRescueScoreOn(Difficulty.Extreme));
            Assert.AreEqual(1, progress.BestRescuedOn(Difficulty.Extreme));
            Assert.AreEqual(0, progress.BestRescueScoreOn(Difficulty.Normal));

            RunResult worse = progress.RecordRun(Run(1, 1700), RunEndReason.PatientHurt, Difficulty.Easy, GameMode.Rescue);
            Assert.IsFalse(worse.NewBestRescue);
            Assert.AreEqual(2400, worse.PreviousBestRescueScore);
            Assert.AreEqual(2400, progress.BestRescueScoreOn(Difficulty.Easy));
        }

        [Test]
        public void NoOtherBest_AndNoUnlock_ComesOfIt()
        {
            var progress = new PlayerProgress();
            RunResult result = progress.RecordRun(Run(4, 4200), RunEndReason.PatientHurt, Difficulty.Normal, GameMode.Rescue);
            Assert.IsFalse(result.NewBestDistance);
            Assert.IsFalse(result.NewBestTrickScore);
            Assert.IsEmpty(result.Unlocks);
            Assert.AreEqual(0f, progress.BestDistance);
            Assert.AreEqual(0f, progress.BestDistanceOn(Difficulty.Normal));
            Assert.AreEqual(1, progress.TotalRuns, "it was a run all the same");

            // And the other way round
            progress.RecordRun(new RunStats { Distance = 3f }, RunEndReason.Caught, Difficulty.Normal, GameMode.Standard);
            Assert.AreEqual(3f, progress.BestDistanceOn(Difficulty.Normal));
            Assert.AreEqual(4200, progress.BestRescueScoreOn(Difficulty.Normal));
        }

        [Test]
        public void ThreeSkiersInOneRun_UnlockSafeHands()
        {
            var keeper = new Keeper();
            for (int i = 1; i <= 2; i++) Assert.IsFalse(Tell(RescueMoment.Delivered, i, keeper));
            Assert.IsFalse(Tell(RescueMoment.PickedUp, 3, keeper));
            Assert.IsTrue(Tell(RescueMoment.Delivered, 3, keeper));
            Assert.AreEqual(1, keeper.Unlocked);
            Assert.IsFalse(Tell(RescueMoment.Delivered, 3, null));
        }

        private static bool Tell(RescueMoment moment, int delivered, IAchievementKeeper keeper)
        {
            var news = new RescueNews(moment, delivered, 1000, 0.0, false, false);
            return RescueAchievements.OnNews(in news, keeper);
        }

        [Test]
        public void TheNews_ReachEveryListener_EvenPastOneThatFails()
        {
            int heard = 0;
            void Bad(RescueNews news) => throw new System.InvalidOperationException("on purpose");
            void Good(RescueNews news) => heard += news.Delivered;
            RescueEvents.OnNews += Bad;
            RescueEvents.OnNews += Good;
            try
            {
                RescueEvents.Raise(new RescueNews(RescueMoment.Delivered, 2, 1000, 0.0, true, false));
                Assert.AreEqual(2, heard);
            }
            finally
            {
                RescueEvents.OnNews -= Bad;
                RescueEvents.OnNews -= Good;
            }
            RescueEvents.Raise(new RescueNews(RescueMoment.Delivered, 2, 1000, 0.0, true, false));
            Assert.AreEqual(2, heard);
        }
    }
}
