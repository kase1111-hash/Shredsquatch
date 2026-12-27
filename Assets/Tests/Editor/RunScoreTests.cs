using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// RunStats' score rules: the base score and the three multipliers (no-crash streak, average
    /// speed, ten coins).
    /// </summary>
    [TestFixture]
    public class RunScoreTests
    {
        /// <summary>A run of the given length that took long enough to earn no speed bonus.</summary>
        private static RunStats SlowRun(float distance, int trickScore = 0)
        {
            return new RunStats { Distance = distance, TrickScore = trickScore, RunTime = distance * 3600f / 50f };
        }

        [Test]
        public void BaseScore_IsDistanceScaledByTricks()
        {
            var run = SlowRun(10f, 20000);
            Assert.AreEqual(30f, run.CalculateBaseScore(), 0.0001f);
        }

        [Test]
        public void TotalScore_WithNoBonus_IsTheBaseScore()
        {
            // Under a kilometre, slow, no coins: nothing multiplies
            var run = SlowRun(0.8f, 5000);
            Assert.AreEqual(1f, run.StreakMultiplier);
            Assert.AreEqual(1f, run.SpeedMultiplier);
            Assert.AreEqual(run.CalculateBaseScore(), run.CalculateTotalScore(), 0.0001f);
        }

        [TestCase(0f, 1f)]
        [TestCase(0.99f, 1f)]
        [TestCase(1f, 1.1f)]
        [TestCase(1.99f, 1.1f)]
        [TestCase(3f, 1.3f)]
        [TestCase(3.5f, 1.3f)]
        [TestCase(9.99f, 1.9f)]
        [TestCase(10f, 2f)]
        [TestCase(42f, 2f)]
        public void Streak_AddsATenthPerWholeCleanKm_UpToDouble(float distance, float expected)
        {
            var run = SlowRun(distance);
            Assert.AreEqual(expected, run.StreakMultiplier, 0.0001f);
        }

        [Test]
        public void Streak_StepsExactlyAtTheKilometre_WhateverTheStartingPoint()
        {
            // A stretch that began mid-run is a difference of two floats: 3 km must still count as 3
            for (int i = 0; i < 200; i++)
            {
                float start = 0.0137f * i;
                var run = new RunStats { Distance = start };
                run.RecordWipeout();

                run.Distance = start + 3f;
                Assert.AreEqual(1.3f, run.StreakMultiplier, 0.0001f, "3 km after a wipeout at " + start);

                run.Distance = start + 2.99f;
                Assert.AreEqual(1.2f, run.StreakMultiplier, 0.0001f, "2.99 km after a wipeout at " + start);
            }
        }

        [Test]
        public void Wipeout_StartsTheStretchOver_ButTheLongestOneStillCounts()
        {
            var run = SlowRun(4.2f);
            Assert.AreEqual(1.4f, run.StreakMultiplier, 0.0001f);

            run.RecordWipeout();
            Assert.AreEqual(1, run.Wipeouts);
            Assert.AreEqual(4.2f, run.LongestCleanStretch, 0.0001f);

            // The new stretch is shorter than the old one: the old one is what counts
            run.Distance = 6f;
            Assert.AreEqual(4.2f, run.LongestCleanStretch, 0.0001f);
            Assert.AreEqual(1.4f, run.StreakMultiplier, 0.0001f);

            // ...until it outgrows it
            run.Distance = 9.5f;
            Assert.AreEqual(5.3f, run.LongestCleanStretch, 0.0001f);
            Assert.AreEqual(1.5f, run.StreakMultiplier, 0.0001f);
        }

        [Test]
        public void Wipeout_JustBeforeTheEnd_DoesNotCostTheStreak()
        {
            // The usual end of a run: down, and the Sasquatch arrives
            var run = SlowRun(7.6f);
            run.RecordWipeout();
            run.Distance = 7.62f;

            Assert.AreEqual(1.7f, run.StreakMultiplier, 0.0001f);
        }

        [Test]
        public void RepeatedWipeouts_KeepTheStreakDown()
        {
            var run = new RunStats();
            for (int i = 1; i <= 8; i++)
            {
                run.Distance = i * 0.9f;
                run.RecordWipeout();
            }

            // 7.2 km ridden, never a whole kilometre without going down
            Assert.AreEqual(8, run.Wipeouts);
            Assert.AreEqual(1f, run.StreakMultiplier);
        }

        [Test]
        public void AverageSpeed_IsDistanceOverTime()
        {
            var run = new RunStats { Distance = 2f, RunTime = 90f };
            Assert.AreEqual(80f, run.AverageSpeedKmh, 0.001f);

            // No time on the clock yet: no average, not a division by zero
            Assert.AreEqual(0f, new RunStats { Distance = 2f }.AverageSpeedKmh);
        }

        [Test]
        public void SpeedBonus_NeedsAHundredOnAverage()
        {
            // 2 km in 72 s is exactly 100 km/h
            Assert.AreEqual(1.5f, new RunStats { Distance = 2f, RunTime = 72f }.SpeedMultiplier);
            Assert.AreEqual(1.5f, new RunStats { Distance = 2f, RunTime = 60f }.SpeedMultiplier);
            Assert.AreEqual(1f, new RunStats { Distance = 2f, RunTime = 73f }.SpeedMultiplier);
        }

        [Test]
        public void SpeedBonus_IgnoresRunsTooShortToHaveAnAverage()
        {
            // 0.9 km in 20 s is 162 km/h, and means nothing
            Assert.AreEqual(1f, new RunStats { Distance = 0.9f, RunTime = 20f }.SpeedMultiplier);
            Assert.AreEqual(1.5f, new RunStats { Distance = 1f, RunTime = 30f }.SpeedMultiplier);

            // A run that never started has neither distance nor time
            Assert.AreEqual(1f, new RunStats().SpeedMultiplier);
        }

        [Test]
        public void CoinBonus_StartsWithTheTenthCoin()
        {
            var run = new RunStats { CoinsCollected = 9 };
            Assert.IsFalse(run.CoinBonusActive);
            Assert.AreEqual(1f, run.CoinTrickMultiplier);

            run.CoinsCollected = 10;
            Assert.IsTrue(run.CoinBonusActive);
            Assert.AreEqual(2f, run.CoinTrickMultiplier);

            run.CoinsCollected = 57;
            Assert.AreEqual(2f, run.CoinTrickMultiplier);
        }

        [Test]
        public void TotalScore_IsShownInWholePoints_AThousandTimesTheSum()
        {
            Assert.AreEqual(0, new RunStats().ShownTotalScore);
            Assert.AreEqual(500, new RunStats { Distance = 0.5f, RunSeconds = 600.0 }.ShownTotalScore);
            Assert.AreEqual(1240, new RunStats { Distance = 1.24f, RunSeconds = 600.0, CleanSince = 1.24f }.ShownTotalScore);
            Assert.AreEqual(int.MaxValue, new RunStats { Distance = 1e9f }.ShownTotalScore, "never wraps round");
        }

        [Test]
        public void TotalScore_MultipliesTheBonusesTogether()
        {
            // 5 km clean (x1.5) at 120 km/h (x1.5) with 10,000 trick points (base 5 x 2)
            var run = new RunStats { Distance = 5f, TrickScore = 10000, RunTime = 150f };
            Assert.AreEqual(1.5f, run.StreakMultiplier, 0.0001f);
            Assert.AreEqual(1.5f, run.SpeedMultiplier, 0.0001f);
            Assert.AreEqual(22.5f, run.CalculateTotalScore(), 0.001f);

            // Coins change the trick points as they are earned, never the total directly
            run.CoinsCollected = 30;
            Assert.AreEqual(22.5f, run.CalculateTotalScore(), 0.001f);
        }

        [Test]
        public void Reset_ForgetsTheStreak()
        {
            var run = SlowRun(6f);
            run.CoinsCollected = 12;
            run.RecordWipeout();
            run.Distance = 8f;

            run.Reset();

            Assert.AreEqual(0, run.Wipeouts);
            Assert.AreEqual(0f, run.LongestCleanStretch);
            Assert.AreEqual(1f, run.StreakMultiplier);
            Assert.AreEqual(1f, run.SpeedMultiplier);
            Assert.IsFalse(run.CoinBonusActive);
            Assert.AreEqual(0f, run.CalculateTotalScore());

            // A stretch in the new run is measured from its own start line
            run.Distance = 2.5f;
            Assert.AreEqual(2.5f, run.LongestCleanStretch, 0.0001f);
        }

        [Test]
        public void BonusConstants_AreTheOnesTheReadmeStates()
        {
            Assert.AreEqual(0.1f, Constants.Score.StreakBonusPerKm);
            Assert.AreEqual(2f, Constants.Score.StreakMultiplierMax);
            Assert.AreEqual(100f, Constants.Score.FastRunAverageKmh);
            Assert.AreEqual(1.5f, Constants.Score.FastRunMultiplier);
            Assert.AreEqual(1f, Constants.Score.FastRunMinDistanceKm);
            Assert.AreEqual(10, Constants.Score.CoinBonusCoins);
            Assert.AreEqual(2f, Constants.Score.CoinBonusTrickMultiplier);
        }
    }
}
