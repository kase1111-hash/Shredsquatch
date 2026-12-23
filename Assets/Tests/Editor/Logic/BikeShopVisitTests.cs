using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When the bike shop speaks up (BikeShopVisit): once a visit to a rider without the bike, to anybody
    /// who stops, and never over and over.
    /// </summary>
    [TestFixture]
    public class BikeShopVisitTests
    {
        private const float Dt = 0.02f;

        private static double Shop(int cycle) => CourseMap.SectionStart(CourseSection.Lodge, cycle) + LodgePlan.BikeMatV0 + 4;

        // A ride over the mat, a second long: how often the shop spoke
        private static int Cross(BikeShopVisit visit, double x, double z, int run, bool owned, float kmh, float seconds = 1f)
        {
            int said = 0;
            for (float t = 0f; t < seconds; t += Dt)
            {
                if (visit.Step(x, z, run, owned, kmh, Dt)) said++;
            }
            visit.Leave();
            return said;
        }

        [Test]
        public void ARiderWithoutTheBike_IsSpokenToOnceAVisit()
        {
            var visit = new BikeShopVisit();
            Assert.AreEqual(1, Cross(visit, -8, Shop(0), 1, false, 90f));
            Assert.AreEqual(0, Cross(visit, -8, Shop(0) + 8, 1, false, 90f), "back on the mat of the same shop");
            Assert.AreEqual(0, Cross(visit, -7, Shop(0), 1, false, 40f));
            Assert.AreEqual(1, Cross(visit, 8, Shop(1), 1, false, 90f), "the next lodge");
            Assert.AreEqual(1, Cross(visit, 512 - 8, Shop(1), 1, false, 90f), "the lodge in the next lane");
            Assert.AreEqual(1, Cross(visit, 512 - 8, Shop(1), 2, false, 90f), "another run");
        }

        [Test]
        public void StoppingOnTheMat_AsksAgain_ButOnlyOnceAStop()
        {
            var visit = new BikeShopVisit();
            Assert.AreEqual(1, Cross(visit, -8, Shop(0), 1, false, 90f));
            Assert.AreEqual(1, Cross(visit, -8, Shop(0), 1, false, 3f, 10f), "came back and stopped, for a long while");
            Assert.AreEqual(1, Cross(visit, -8, Shop(0), 1, false, 3f, 10f));
        }

        [Test]
        public void ARiderWhoOwnsIt_IsOnlyAskedWhenTheyStop()
        {
            var visit = new BikeShopVisit();
            Assert.AreEqual(0, Cross(visit, -8, Shop(0), 1, true, 60f, 5f));
            Assert.AreEqual(0, Cross(visit, -8, Shop(0), 1, true, 0f, BikeShopVisit.StopSeconds - 0.1f), "not stopped for long enough");
            Assert.AreEqual(1, Cross(visit, -8, Shop(0), 1, true, 0f, 5f));
            Assert.AreEqual(1, Cross(visit, -8, Shop(0), 1, true, 0f, 5f), "each time");
        }

        [Test]
        public void HavingJustBought_NothingMoreIsSaidUntilTheyLeave()
        {
            var visit = new BikeShopVisit();
            Assert.IsTrue(visit.Step(-8, Shop(0), 1, false, 0f, Dt));
            for (int i = 0; i < 200; i++) Assert.IsFalse(visit.Step(-8, Shop(0), 1, true, 0f, Dt));
            visit.Leave();
            Assert.AreEqual(1, Cross(visit, -8, Shop(0), 1, true, 0f, 2f));
        }
    }
}
