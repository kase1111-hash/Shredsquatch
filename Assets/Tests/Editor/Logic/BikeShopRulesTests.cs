using System;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The snow bike's price and what pays it: every coin saved up over the runs, then the pocket, once and
    /// for good, and nothing about a coffee changes with either.
    /// </summary>
    [TestFixture]
    public class BikeShopRulesTests
    {
        [Test]
        public void TheBike_CostsAThousand()
        {
            Assert.AreEqual(1000, BikeShopRules.Price);
        }

        [TestCase(false, 0, 0, BikeSale.TooPoor)]
        [TestCase(false, 999, 0, BikeSale.TooPoor)]
        [TestCase(false, 0, 999, BikeSale.TooPoor)]
        [TestCase(false, 600, 399, BikeSale.TooPoor)]
        [TestCase(false, 600, 400, BikeSale.CanBuy)]
        [TestCase(false, 1000, 0, BikeSale.CanBuy)]
        [TestCase(false, 0, 1000, BikeSale.CanBuy)]
        [TestCase(false, int.MaxValue, int.MaxValue, BikeSale.CanBuy)]
        [TestCase(true, 0, 0, BikeSale.Owned)]
        [TestCase(true, 5000, 5000, BikeSale.Owned)]
        public void TheShop_CountsTheSavingsAndThePocket(bool owned, int purse, int held, BikeSale expected)
        {
            Assert.AreEqual(expected, BikeShopRules.Judge(owned, purse, held));
        }

        [Test]
        public void TheSavingsPayFirst_AndTheTwoSumToThePrice()
        {
            for (int purse = 0; purse <= 1500; purse += 50)
            for (int held = 0; held <= 1500; held += 50)
            {
                bool can = BikeShopRules.Split(purse, held, out int fromPurse, out int fromPocket);
                Assert.AreEqual(purse + held >= BikeShopRules.Price, can);
                Assert.AreEqual(can ? BikeShopRules.Price : 0, fromPurse + fromPocket);
                if (!can) continue;
                Assert.AreEqual(Math.Min(purse, BikeShopRules.Price), fromPurse);
                Assert.That(fromPocket, Is.InRange(0, held));
            }
        }

        [Test]
        public void Buying_TakesThePriceOnce_AndKeepsTheBike()
        {
            var progress = new PlayerProgress { TotalCoins = 700 };
            var run = new RunStats { CoinsCollected = 450 };
            Assert.IsTrue(progress.BuySnowBike(run));
            Assert.IsTrue(progress.SnowBikeUnlocked);
            Assert.AreEqual(0, progress.Purse);
            Assert.AreEqual(150, run.CoinsHeld);

            progress.TotalCoins += 5000;
            int purse = progress.Purse;
            Assert.IsFalse(progress.BuySnowBike(run), "it is owned already");
            Assert.AreEqual(purse, progress.Purse);
            Assert.AreEqual(150, run.CoinsHeld);
        }

        [Test]
        public void ShortOfCoins_NothingIsTaken()
        {
            var progress = new PlayerProgress { TotalCoins = 500 };
            var run = new RunStats { CoinsCollected = 499 };
            Assert.IsFalse(progress.BuySnowBike(run));
            Assert.IsFalse(progress.SnowBikeUnlocked);
            Assert.AreEqual(500, progress.Purse);
            Assert.AreEqual(499, run.CoinsHeld);
            Assert.IsFalse(progress.BuySnowBike(null), "and without a run the savings alone must do");
        }

        [Test]
        public void AfterTheRun_ThePurseHoldsWhatWasNotSpent()
        {
            var progress = new PlayerProgress { TotalCoins = 700 };
            var run = new RunStats { CoinsCollected = 450, Distance = 3f };
            Assert.IsTrue(progress.BuySnowBike(run));
            run.CoinsCollected += 25;
            progress.RecordRun(run, RunEndReason.Caught);
            Assert.AreEqual(1175, progress.TotalCoins, "every coin ever collected still counts");
            Assert.AreEqual(175, progress.Purse, "1,175 less the thousand");
        }

        [Test]
        public void ThePurse_IsNeverNegative_AndAnOldSaveHasAllItsCoins()
        {
            Assert.AreEqual(640, new PlayerProgress { TotalCoins = 640 }.Purse, "saved before anything was ever paid");
            Assert.AreEqual(0, new PlayerProgress { TotalCoins = 10, CoinsPaid = 50 }.Purse);
        }

        [Test]
        public void ANewRun_StartsWithNothingSpent()
        {
            var run = new RunStats { CoinsCollected = 100, CoinsSpentOnGear = 60 };
            Assert.AreEqual(40, run.CoinsHeld);
            run.Reset();
            Assert.AreEqual(0, run.CoinsSpentOnGear);
            Assert.AreEqual(0, run.CoinsHeld);
        }

        [TestCase(1000, 0)]
        [TestCase(900, 100)]
        [TestCase(0, 1000)]
        public void TheWholePrice_IsOnTheReceipt_WhereverTheCoinsCameFrom(int saved, int held)
        {
            var progress = new PlayerProgress { TotalCoins = saved };
            var run = new RunStats { CoinsCollected = held };
            Assert.IsTrue(progress.BuySnowBike(run));
            Assert.AreEqual(BikeShopRules.Price, run.BikePrice);
            Assert.AreEqual(0, run.CoinsHeld);
            run.Reset();
            Assert.AreEqual(0, run.BikePrice);
        }
    }
}
