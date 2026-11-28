using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// PlayerProgress.RecordRun: bests, totals and what the results screen is told a run earned.
    /// </summary>
    [TestFixture]
    public class ProgressTests
    {
        private static RunStats Run(float distance, int trickScore = 0, int combo = 0, int coins = 0)
        {
            return new RunStats { Distance = distance, TrickScore = trickScore, MaxCombo = combo, CoinsCollected = coins };
        }

        [Test]
        public void FirstRun_SetsEveryBest()
        {
            var progress = new PlayerProgress();
            RunResult result = progress.RecordRun(Run(1.5f, 4200, 3, 12));

            Assert.IsTrue(result.NewBestDistance);
            Assert.IsTrue(result.NewBestTrickScore);
            Assert.AreEqual(0f, result.PreviousBestDistance);
            Assert.AreEqual(0, result.PreviousBestTrickScore);

            Assert.AreEqual(1.5f, progress.BestDistance);
            Assert.AreEqual(4200, progress.BestTrickScore);
            Assert.AreEqual(3, progress.BestCombo);
            Assert.AreEqual(1, progress.TotalRuns);
            Assert.AreEqual(1.5f, progress.TotalDistance, 0.0001f);
            Assert.AreEqual(12, progress.TotalCoins);
        }

        [Test]
        public void ShorterRun_KeepsBestsAndReportsThePreviousOnes()
        {
            var progress = new PlayerProgress();
            progress.RecordRun(Run(6f, 9000, 5));
            RunResult result = progress.RecordRun(Run(2f, 500, 1));

            Assert.IsFalse(result.NewBestDistance);
            Assert.IsFalse(result.NewBestTrickScore);
            Assert.AreEqual(6f, result.PreviousBestDistance);
            Assert.AreEqual(9000, result.PreviousBestTrickScore);
            Assert.AreEqual(6f, progress.BestDistance);
            Assert.AreEqual(9000, progress.BestTrickScore);
            Assert.AreEqual(5, progress.BestCombo);
            Assert.AreEqual(2, progress.TotalRuns);
            Assert.AreEqual(8f, progress.TotalDistance, 0.0001f);
        }

        [Test]
        public void TrickScoreBest_IsIndependentOfDistance()
        {
            var progress = new PlayerProgress();
            progress.RecordRun(Run(6f, 1000));
            RunResult result = progress.RecordRun(Run(1f, 20000));

            Assert.IsFalse(result.NewBestDistance);
            Assert.IsTrue(result.NewBestTrickScore);
            Assert.AreEqual(20000, progress.BestTrickScore);
        }

        [Test]
        public void ZeroDistanceRun_IsNotARecord()
        {
            var progress = new PlayerProgress();
            RunResult result = progress.RecordRun(Run(0f));

            Assert.IsFalse(result.NewBestDistance);
            Assert.AreEqual(0, result.Unlocks.Count);
            Assert.AreEqual(1, progress.TotalRuns);
        }

        [Test]
        public void Unlocks_AreReportedOnceWhenTheirDistanceIsFirstCrossed()
        {
            var progress = new PlayerProgress();

            Assert.AreEqual(0, progress.RecordRun(Run(4.9f)).Unlocks.Count);

            RunResult first = progress.RecordRun(Run(5.2f));
            Assert.AreEqual(1, first.Unlocks.Count);
            Assert.AreEqual(PlayerProgress.Unlocks[0].Description, first.Unlocks[0]);

            // Same mark again: nothing new
            Assert.AreEqual(0, progress.RecordRun(Run(7f)).Unlocks.Count);

            // One long run can cross several marks at once
            RunResult big = progress.RecordRun(Run(21f));
            Assert.AreEqual(3, big.Unlocks.Count);
            Assert.IsTrue(progress.NightModeUnlocked);
            Assert.IsTrue(progress.AvalancheModeUnlocked);
            Assert.IsTrue(progress.StormModeUnlocked);
            Assert.IsFalse(progress.GoldenSasquatchUnlocked);
        }

        [Test]
        public void ModeUnlocks_FollowTheirDistances()
        {
            var progress = new PlayerProgress();
            Assert.IsTrue(progress.IsModeUnlocked(GameMode.Standard));
            Assert.IsFalse(progress.IsModeUnlocked(GameMode.Avalanche));
            Assert.IsFalse(progress.IsModeUnlocked(GameMode.Storm));

            progress.RecordRun(Run(PlayerProgress.ModeUnlockDistance(GameMode.Avalanche)));
            Assert.IsTrue(progress.IsModeUnlocked(GameMode.Avalanche));
            Assert.IsFalse(progress.IsModeUnlocked(GameMode.Storm));

            progress.RecordRun(Run(PlayerProgress.ModeUnlockDistance(GameMode.Storm)));
            Assert.IsTrue(progress.IsModeUnlocked(GameMode.Storm));
        }

        [Test]
        public void NextUnlock_IsTheNearestOneAhead()
        {
            var progress = new PlayerProgress();
            Assert.IsTrue(progress.TryGetNextUnlock(out DistanceUnlock next));
            Assert.AreEqual(5f, next.DistanceKm);

            progress.RecordRun(Run(12f));
            Assert.IsTrue(progress.TryGetNextUnlock(out next));
            Assert.AreEqual(15f, next.DistanceKm);

            progress.RecordRun(Run(31f));
            Assert.IsFalse(progress.TryGetNextUnlock(out _));
        }

        [Test]
        public void UnlockTable_IsSortedAndMatchesTheModeDistances()
        {
            for (int i = 1; i < PlayerProgress.Unlocks.Length; i++)
            {
                Assert.Greater(PlayerProgress.Unlocks[i].DistanceKm, PlayerProgress.Unlocks[i - 1].DistanceKm);
            }

            bool avalanche = false;
            bool storm = false;
            foreach (DistanceUnlock unlock in PlayerProgress.Unlocks)
            {
                if (unlock.DistanceKm == PlayerProgress.ModeUnlockDistance(GameMode.Avalanche)) avalanche = true;
                if (unlock.DistanceKm == PlayerProgress.ModeUnlockDistance(GameMode.Storm)) storm = true;
            }
            Assert.IsTrue(avalanche, "Avalanche Mode's unlock distance is in the table");
            Assert.IsTrue(storm, "Storm Mode's unlock distance is in the table");
        }

        [Test]
        public void TotalScore_IsDistanceScaledByTricks()
        {
            var run = Run(10f, 20000);
            Assert.AreEqual(30f, run.CalculateTotalScore(), 0.0001f);
        }
    }
}
