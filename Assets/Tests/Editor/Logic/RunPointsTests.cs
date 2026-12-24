using System;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The run's points by source, its clock, and what a coffee comes to.</summary>
    public class RunPointsTests
    {
        [Test]
        public void EverySourceTogether_IsTheTrickScore()
        {
            var run = new RunStats();
            int expected = 0;
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource)))
            {
                int points = 10 + (int)source;
                run.AddPoints(source, points);
                run.AddPoints(source, points);
                expected += 2 * points;
                Assert.AreEqual(2 * points, run.PointsFrom(source));
                Assert.AreEqual(2, run.TimesFrom(source));
            }
            Assert.AreEqual(expected, run.TrickScore);

            run.Reset();
            Assert.AreEqual(0, run.TrickScore);
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource)))
            {
                Assert.AreEqual(0, run.PointsFrom(source));
                Assert.AreEqual(0, run.TimesFrom(source));
            }
        }

        [Test]
        public void AFullScore_StopsInsteadOfWrapping()
        {
            var run = new RunStats();
            run.AddPoints(ScoreSource.Trick, int.MaxValue - 5);
            run.AddPoints(ScoreSource.Coin, 50);
            Assert.AreEqual(int.MaxValue, run.TrickScore);
            Assert.AreEqual(5, run.PointsFrom(ScoreSource.Coin));
        }

        [Test]
        public void NoPoints_CountNothing()
        {
            var run = new RunStats();
            run.AddPoints(ScoreSource.Escape, 0);
            run.AddPoints(ScoreSource.Escape, -5);
            Assert.AreEqual(0, run.TrickScore);
            Assert.AreEqual(0, run.TimesFrom(ScoreSource.Escape));
        }

        [TestCase(ScoreTargetKind.Snowman, ScoreSource.Snowman)]
        [TestCase(ScoreTargetKind.Balloon, ScoreSource.Balloon)]
        [TestCase(ScoreTargetKind.Sasquatch, ScoreSource.SasquatchStun)]
        [TestCase(ScoreTargetKind.Bear, ScoreSource.Bear)]
        [TestCase(ScoreTargetKind.SlalomGate, ScoreSource.SlalomGate)]
        public void EachTarget_HasItsOwnSource(ScoreTargetKind kind, ScoreSource source)
        {
            Assert.AreEqual(source, RunStats.SourceOf(kind));
        }

        [Test]
        public void EveryTargetKind_HasASource()
        {
            foreach (ScoreTargetKind kind in Enum.GetValues(typeof(ScoreTargetKind)))
            {
                Assert.IsTrue(Enum.IsDefined(typeof(ScoreSource), RunStats.SourceOf(kind)), kind.ToString());
            }
        }

        [TestCase(60)]
        [TestCase(240)]
        public void AnHourOfFrames_IsAnHour(int fps)
        {
            var run = new RunStats();
            float frame = 1f / fps;
            for (int i = 0; i < 3600 * fps; i++) run.RunSeconds += frame;
            Assert.AreEqual(3600.0, run.RunSeconds, 0.001);
        }

        [TestCase(99, 150f, 5000000, CoffeeSale.TooPoor)]
        [TestCase(100, 12f, 500000, CoffeeSale.Sold)]
        [TestCase(100, 100f, 500000, CoffeeSale.Sold)]
        [TestCase(100, 100.3f, 99999, CoffeeSale.Sold)]
        [TestCase(100, 100.3f, 100000, CoffeeSale.SoldAndDone)]
        public void ACoffee_IsJudgedByCoinsDistanceAndScore(int coins, float km, int score, CoffeeSale expected)
        {
            Assert.AreEqual(expected, CoffeeRules.Judge(coins, km, score, Difficulty.Easy));
            Assert.AreEqual(expected, CoffeeRules.Judge(coins, km, score, Difficulty.Normal));
        }

        [TestCase(99, 150f, 5000000, CoffeeSale.TooPoor)]
        [TestCase(100, 100f, 5000000, CoffeeSale.Sold)]
        [TestCase(100, 100.3f, 100000, CoffeeSale.Sold)]
        [TestCase(100, 100.3f, 999999, CoffeeSale.Sold)]
        [TestCase(100, 100.3f, 1000000, CoffeeSale.SoldAndDone)]
        public void FromHardOn_ItTakesTenTimesTheScore(int coins, float km, int score, CoffeeSale expected)
        {
            Assert.AreEqual(expected, CoffeeRules.Judge(coins, km, score, Difficulty.Hard));
            Assert.AreEqual(expected, CoffeeRules.Judge(coins, km, score, Difficulty.Extreme));
        }
    }
}
