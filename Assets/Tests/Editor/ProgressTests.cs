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
        public void EachDifficulty_HasItsOwnBests()
        {
            var progress = new PlayerProgress();
            progress.RecordRun(Run(6f, 9000));
            RunResult hard = progress.RecordRun(Run(4f, 500), RunEndReason.Caught, Difficulty.Hard);
            Assert.IsTrue(hard.NewBestDistance, "the first on Hard, though Normal's went further");
            Assert.IsTrue(hard.NewBestTrickScore);
            Assert.AreEqual(0f, hard.PreviousBestDistance);

            RunResult easy = progress.RecordRun(Run(20f, 30000), RunEndReason.Caught, Difficulty.Easy);
            Assert.IsTrue(easy.NewBestDistance);
            Assert.AreEqual(20f, progress.BestDistance, "the best of all is any difficulty's");
            Assert.AreEqual(30000, progress.BestTrickScore);
            Assert.AreEqual(6f, progress.BestDistanceOn(Difficulty.Normal));
            Assert.AreEqual(9000, progress.BestTrickScoreOn(Difficulty.Normal));
            Assert.AreEqual(4f, progress.BestDistanceOn(Difficulty.Hard));
            Assert.AreEqual(500, progress.BestTrickScoreOn(Difficulty.Hard));
            Assert.AreEqual(20f, progress.BestDistanceOn(Difficulty.Easy));

            RunResult normal = progress.RecordRun(Run(7f, 100));
            Assert.IsTrue(normal.NewBestDistance);
            Assert.AreEqual(6f, normal.PreviousBestDistance);
            Assert.IsFalse(normal.NewBestTrickScore);
            Assert.AreEqual(9000, normal.PreviousBestTrickScore);
            Assert.AreEqual(4, progress.TotalRuns, "one count of runs for them all");
        }

        [Test]
        public void ExtremesBest_IsNotTakenForNormals()
        {
            // Normal's can stand in the best of all alone, and that is where a longer run on Extreme goes
            var progress = new PlayerProgress { BestDistance = 32.4f, BestTrickScore = 88000 };
            RunResult result = progress.RecordRun(Run(80f, 900000), RunEndReason.Caught, Difficulty.Extreme);
            Assert.AreEqual(0f, result.PreviousBestDistance);
            Assert.IsTrue(result.NewBestDistance);
            Assert.IsTrue(result.NewBestTrickScore);
            Assert.AreEqual(80f, progress.BestDistance);
            Assert.AreEqual(80f, progress.BestDistanceOn(Difficulty.Extreme));
            Assert.AreEqual(900000, progress.BestTrickScoreOn(Difficulty.Extreme));
            Assert.AreEqual(32.4f, progress.BestDistanceOn(Difficulty.Normal));
            Assert.AreEqual(88000, progress.BestTrickScoreOn(Difficulty.Normal));

            progress.RecordRun(Run(1f, 10));
            Assert.AreEqual(32.4f, progress.BestDistanceOn(Difficulty.Normal), "nor is it written there by the next run");
            Assert.AreEqual(88000, progress.BestTrickScoreOn(Difficulty.Normal));
            Assert.AreEqual(0f, progress.BestDistanceOn(Difficulty.Hard));
        }

        [Test]
        public void ADistance_UnlocksOnAnyDifficulty_AndOnce()
        {
            float first = PlayerProgress.Unlocks[0].DistanceKm;
            var progress = new PlayerProgress();
            CollectionAssert.Contains(progress.RecordRun(Run(first), RunEndReason.Caught, Difficulty.Easy).Unlocks, PlayerProgress.Unlocks[0].Description);
            CollectionAssert.DoesNotContain(progress.RecordRun(Run(first)).Unlocks, PlayerProgress.Unlocks[0].Description);
        }

        [Test]
        public void ASaveFromBeforeTheDifficulties_IsNormals()
        {
            // As JsonUtility reads it: the new numbers are 0
            var progress = new PlayerProgress { BestDistance = 32.4f, BestTrickScore = 88000 };
            Assert.AreEqual(32.4f, progress.BestDistanceOn(Difficulty.Normal));
            Assert.AreEqual(88000, progress.BestTrickScoreOn(Difficulty.Normal));
            Assert.AreEqual(0f, progress.BestDistanceOn(Difficulty.Easy));
            Assert.AreEqual(0f, progress.BestDistanceOn(Difficulty.Hard));

            // ...and stays so when another difficulty takes the best of all
            RunResult further = progress.RecordRun(Run(50f, 100), RunEndReason.Caught, Difficulty.Easy);
            Assert.AreEqual(0f, further.PreviousBestDistance);
            Assert.AreEqual(32.4f, progress.BestDistanceOn(Difficulty.Normal));
            Assert.AreEqual(88000, progress.BestTrickScoreOn(Difficulty.Normal));
            Assert.AreEqual(100, progress.BestTrickScoreOn(Difficulty.Easy));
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
    }
}
