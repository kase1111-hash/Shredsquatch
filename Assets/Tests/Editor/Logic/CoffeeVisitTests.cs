using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>One coffee to a visit (CoffeeVisit): none twice at one lodge, one at each of the next, and a new run starts afresh.</summary>
    [TestFixture]
    public class CoffeeVisitTests
    {
        private static double Bar(int cycle) => CourseMap.SectionStart(CourseSection.Lodge, cycle) + LodgePlan.MatV0;

        // What the mat does each time a rider comes on to it
        private static CoffeeSale Ask(CoffeeVisit visit, RunStats run, double x, double z)
        {
            if (!visit.MaySell(x, z, run)) return CoffeeSale.None;
            CoffeeSale sale = run.BuyCoffee();
            visit.Note(x, z, sale, run);
            return sale;
        }

        [Test]
        public void ALodge_SellsOneCoffee_HoweverOftenTheRiderComesBackToTheMat()
        {
            var visit = new CoffeeVisit();
            var run = new RunStats { CoinsCollected = 500 };
            Assert.AreEqual(CoffeeSale.Sold, Ask(visit, run, 7, Bar(0)));
            for (int i = 0; i < 5; i++) Assert.AreEqual(CoffeeSale.None, Ask(visit, run, 7 - i, Bar(0) + 4 * i));
            Assert.AreEqual(1, run.Coffees);
            Assert.AreEqual(400, run.CoinsHeld, "and takes no more coins");
        }

        [Test]
        public void TheNextLodge_SellsAgain_AndSoDoesTheOneInTheNextLane()
        {
            var visit = new CoffeeVisit();
            var run = new RunStats { CoinsCollected = 500 };
            Assert.AreEqual(CoffeeSale.Sold, Ask(visit, run, 7, Bar(0)));
            Assert.AreEqual(CoffeeSale.Sold, Ask(visit, run, -7, Bar(1)), "10 km on");
            Assert.AreEqual(CoffeeSale.Sold, Ask(visit, run, 512 - 7, Bar(2)), "in another lane");
            Assert.AreEqual(CoffeeSale.None, Ask(visit, run, 512 - 7, Bar(2)));
            Assert.AreEqual(3, run.Coffees);
        }

        [Test]
        public void ANewRun_BuysAtTheSameLodgeAgain()
        {
            var visit = new CoffeeVisit();
            var run = new RunStats { CoinsCollected = 500 };
            Ask(visit, run, 7, Bar(0));
            Ask(visit, run, 7, Bar(1));
            for (int again = 0; again < 3; again++)
            {
                run.Reset();        // the game keeps one RunStats for every run
                run.CoinsCollected = 500;
                Assert.AreEqual(CoffeeSale.Sold, Ask(visit, run, 7, Bar(1)), "past the first bar without stopping, at the second");
                Assert.AreEqual(CoffeeSale.None, Ask(visit, run, 7, Bar(1)));
            }

            run.Reset();
            run.CoinsCollected = 500;
            Assert.AreEqual(CoffeeSale.Sold, Ask(visit, run, 7, Bar(0)));
            Assert.AreEqual(CoffeeSale.Sold, Ask(visit, run, 7, Bar(1)));
        }

        [Test]
        public void ARiderTurnedAway_MayComeBackWithTheCoins()
        {
            var visit = new CoffeeVisit();
            var run = new RunStats { CoinsCollected = 97 };
            Assert.AreEqual(CoffeeSale.TooPoor, Ask(visit, run, 7, Bar(0)));
            run.CoinsCollected = 103;
            Assert.AreEqual(CoffeeSale.Sold, Ask(visit, run, 7, Bar(0)));
            Assert.AreEqual(CoffeeSale.None, Ask(visit, run, 7, Bar(0)));
            Assert.IsFalse(new CoffeeVisit().MaySell(7, Bar(0), null));
        }
    }
}
