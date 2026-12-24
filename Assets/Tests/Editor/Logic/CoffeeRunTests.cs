using System;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What a run counts for the receipt and the credits, and the coffee paid out of it.
    /// </summary>
    [TestFixture]
    public class CoffeeRunTests
    {
        private static RunStats Run(int coins, float km, int score)
        {
            var run = new RunStats { CoinsCollected = coins, Distance = km };
            run.AddPoints(ScoreSource.Trick, score);
            return run;
        }

        [Test]
        public void ACoffee_IsPaidFromTheCoinsHeld_AndTakesNothingElse()
        {
            RunStats run = Run(230, 12f, 5000);
            Assert.AreEqual(CoffeeSale.Sold, run.BuyCoffee());
            Assert.AreEqual(130, run.CoinsHeld);
            Assert.AreEqual(230, run.CoinsCollected, "what was collected stays collected");
            Assert.AreEqual(5000, run.TrickScore);

            Assert.AreEqual(CoffeeSale.Sold, run.BuyCoffee());
            Assert.AreEqual(CoffeeSale.TooPoor, run.BuyCoffee(), "30 coins left");
            Assert.AreEqual(30, run.CoinsHeld);
            Assert.AreEqual(200, run.CoinsSpent);
            Assert.AreEqual(2, run.Coffees);
        }

        [Test]
        public void TheCoinBonus_AndTheLifetimeCoins_LoseNothingToACoffee()
        {
            RunStats run = Run(100, 3f, 0);
            Assert.AreEqual(CoffeeSale.Sold, run.BuyCoffee());
            Assert.AreEqual(0, run.CoinsHeld);
            Assert.IsTrue(run.CoinBonusActive);

            var progress = new PlayerProgress();
            progress.RecordRun(run);
            Assert.AreEqual(100, progress.TotalCoins);
        }

        [Test]
        public void ACoffee_IsJudgedOnTheRunAsItStands()
        {
            Assert.AreEqual(CoffeeSale.TooPoor, Run(99, 150f, 200000).BuyCoffee());
            Assert.AreEqual(CoffeeSale.Sold, Run(100, 100f, 100000).BuyCoffee(), "exactly 100 km is not past it");
            Assert.AreEqual(CoffeeSale.Sold, Run(100, 100.01f, 99999).BuyCoffee());
            Assert.AreEqual(CoffeeSale.SoldAndDone, Run(100, 100.01f, 100000).BuyCoffee());

            // The run's difficulty has its say
            Assert.AreEqual(CoffeeSale.Sold, Run(100, 100.01f, 999999).BuyCoffee(true, Difficulty.Hard));
            Assert.AreEqual(CoffeeSale.SoldAndDone, Run(100, 100.01f, 1000000).BuyCoffee(true, Difficulty.Hard));
            Assert.AreEqual(CoffeeSale.Sold, Run(100, 100.01f, 999999).BuyCoffee(true, Difficulty.Extreme));
            Assert.AreEqual(CoffeeSale.SoldAndDone, Run(100, 100.01f, 1000000).BuyCoffee(true, Difficulty.Extreme));

            // In a mode with nothing giving chase it is a coffee like any other, paid for all the same
            RunStats run = Run(100, 100.01f, 100000);
            Assert.AreEqual(CoffeeSale.Sold, run.BuyCoffee(false));
            Assert.AreEqual(0, run.CoinsHeld);
            Assert.AreEqual(CoffeeSale.TooPoor, run.BuyCoffee(false));
        }

        [Test]
        public void HitRate_IsAShareOfWhatWasThrown()
        {
            var run = new RunStats();
            Assert.AreEqual(0f, run.HitRate);
            run.Throws = 8;
            run.Hits = 6;
            Assert.AreEqual(0.75f, run.HitRate, 1e-6f);
            run.Hits = 9;   // one thrown before the run was counted
            Assert.AreEqual(1f, run.HitRate);
        }

        [Test]
        public void Air_AndGrinds_KeepTheLongest()
        {
            var run = new RunStats();
            run.RecordAir(1.2f);
            run.RecordAir(3.4f);
            run.RecordAir(2f);
            run.RecordAir(float.NaN);
            Assert.AreEqual(3.4f, run.BestAir);

            run.RecordGrind(12f);
            run.RecordGrind(30f);
            run.RecordGrind(0f);
            Assert.AreEqual(3, run.Grinds);
            Assert.AreEqual(42f, run.GrindMetres, 1e-4f);
            Assert.AreEqual(30f, run.LongestGrind);
        }

        [Test]
        public void ALineFallenOff_KeepsItsMetres_ButIsNoGrindLanded()
        {
            var run = new RunStats();
            run.RecordGrind(12f);
            run.RecordGrindMetres(90f);
            run.RecordGrindMetres(0f);
            run.RecordGrindMetres(-3f);
            run.RecordGrindMetres(float.NaN);
            Assert.AreEqual(1, run.Grinds);
            Assert.AreEqual(102f, run.GrindMetres, 1e-4f);
            Assert.AreEqual(90f, run.LongestGrind);
        }

        [Test]
        public void ANewRun_StartsEveryCountFromNothing()
        {
            // Every public number, so one added later cannot be forgotten in Reset
            var run = new RunStats();
            FieldInfo[] fields = typeof(RunStats).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.Greater(fields.Length, 20);
            foreach (FieldInfo field in fields) field.SetValue(run, Convert.ChangeType(7, field.FieldType));
            run.AddPoints(ScoreSource.Bear, 500);

            run.Reset();
            foreach (FieldInfo field in fields)
            {
                Assert.AreEqual(0.0, Convert.ToDouble(field.GetValue(run)), field.Name);
            }
            Assert.AreEqual(0, run.TimesFrom(ScoreSource.Bear));
        }
    }
}
