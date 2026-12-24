using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Which copy of a kept run counts, which can be ridden on, and what of it is settled first.</summary>
    [TestFixture]
    public class KeptRunRulesTests
    {
        private static KeptRun Run(string id, int serial, float km = 3f)
        {
            return new KeptRun
            {
                RunId = id,
                Serial = serial,
                Seed = 42,
                StartCourseZ = 2.0,
                CourseZ = km * 1000.0 - 10.0,
                Metres = km * 1000.0,
                Stats = new RunStats { Distance = km, RunSeconds = 200.0 }
            };
        }

        [Test]
        public void TheFilesCopy_UnlessThePagesIsNewer()
        {
            KeptRun file = Run("a", 5), page = Run("a", 7);
            Assert.AreSame(page, KeptRunRules.Pick(file, page, "", out KeptRun also));
            Assert.IsNull(also);
            Assert.AreSame(file, KeptRunRules.Pick(file, Run("a", 5), "", out _), "as new");
            Assert.AreSame(file, KeptRunRules.Pick(file, Run("a", 4), "", out _), "older");
            Assert.AreSame(file, KeptRunRules.Pick(file, null, null, out _));
            Assert.IsNull(KeptRunRules.Pick(null, null, "", out also));
            Assert.IsNull(also);
        }

        [Test]
        public void ThePagesAlone_UnlessItsRunHasCounted()
        {
            KeptRun page = Run("a", 7);
            Assert.AreSame(page, KeptRunRules.Pick(null, page, "", out _));
            Assert.AreSame(page, KeptRunRules.Pick(null, page, "b", out _));
            Assert.IsNull(KeptRunRules.Pick(null, page, "a", out _));
            Assert.IsNull(KeptRunRules.Pick(null, page, "c;a;b", out _));
        }

        [Test]
        public void TwoRuns_NeitherCounted_TheFilesCountsFirst()
        {
            KeptRun file = Run("a", 30), page = Run("b", 2);
            Assert.AreSame(page, KeptRunRules.Pick(file, page, "z", out KeptRun also));
            Assert.AreSame(file, also);

            Assert.AreSame(file, KeptRunRules.Pick(file, page, "b", out also), "the page's is an old one that has counted");
            Assert.IsNull(also);
            Assert.AreSame(page, KeptRunRules.Pick(file, page, "a", out also));
            Assert.IsNull(also);
        }

        [Test]
        public void TextThatIsNoRun_IsNone()
        {
            KeptRun nowhere = Run("a", 1), endless = Run("b", 1), empty = Run("c", 1);
            nowhere.Stats.Distance = float.NaN;
            endless.Stats.RunSeconds = double.PositiveInfinity;
            empty.Stats = null;
            foreach (KeptRun run in new[] { nowhere, endless, empty })
            {
                Assert.IsNull(KeptRunRules.Pick(run, null, "", out _));
                Assert.IsNull(KeptRunRules.Pick(null, run, "", out _));
                Assert.IsFalse(KeptRunRules.CanRideOn(run, 42));
                KeptRun good = Run("d", 1);
                Assert.AreSame(good, KeptRunRules.Pick(run, good, "", out KeptRun also));
                Assert.IsNull(also);
            }
        }

        [Test]
        public void TheListOfCountedRuns_RemembersTheLastFew()
        {
            string banked = "";
            for (int i = 0; i < 20; i++) banked = KeptRunRules.AddBanked(banked, "run" + i);
            Assert.AreEqual("run19;run18;run17;run16;run15;run14;run13;run12", banked);
            Assert.AreEqual(banked, KeptRunRules.AddBanked(banked, "run15"), "once is enough");
            Assert.AreEqual(banked, KeptRunRules.AddBanked(banked, ""));
            Assert.AreEqual(string.Empty, KeptRunRules.AddBanked(null, null));
            Assert.IsTrue(KeptRunRules.IsBanked(banked, "run12"));
            Assert.IsFalse(KeptRunRules.IsBanked(banked, "run1"), "part of a name is no name");
            Assert.IsFalse(KeptRunRules.IsBanked(banked, ""));
            Assert.IsFalse(KeptRunRules.IsBanked(null, "run12"));
        }

        [Test]
        public void RiddenOn_OnlyOnTheSameMountain_ByTheSameGame_AndNotOnceLost()
        {
            Assert.IsTrue(KeptRunRules.CanRideOn(Run("a", 1), 42));
            Assert.IsTrue(KeptRunRules.CanRideOn(Run("a", 1), null), "no mountain to compare with");
            Assert.IsFalse(KeptRunRules.CanRideOn(Run("a", 1), 43));
            Assert.IsFalse(KeptRunRules.CanRideOn(null, 42));

            KeptRun run = Run("a", 1);
            run.Over = true;
            Assert.IsFalse(KeptRunRules.CanRideOn(run, 42), "lost");
            run = Run("a", 1);
            run.Version++;
            Assert.IsFalse(KeptRunRules.CanRideOn(run, 42), "another version");
            run = Run("a", 1);
            run.Mode = (GameMode)99;
            Assert.IsFalse(KeptRunRules.CanRideOn(run, 42), "a mode nobody knows");
            Assert.IsTrue(KeptRunRules.CanRideOn(Run("a", 1, 150f), 42), "past 100 km");
        }

        [Test]
        public void APlaceNobodyCanStand_IsNotRiddenOnFrom()
        {
            KeptRun run = Run("a", 1);
            run.CourseZ = double.NaN;
            Assert.IsFalse(KeptRunRules.CanRideOn(run, 42));
            run = Run("a", 1);
            run.X = float.NaN;
            Assert.IsFalse(KeptRunRules.CanRideOn(run, 42));
            run = Run("a", 1);
            run.X = 1e6f;
            Assert.IsFalse(KeptRunRules.CanRideOn(run, 42));
            run = Run("a", 1);
            run.StartCourseZ = run.CourseZ + 5.0;
            Assert.IsFalse(KeptRunRules.CanRideOn(run, 42), "above its own start");
            run = Run("a", 1);
            run.Metres = double.NegativeInfinity;
            Assert.IsFalse(KeptRunRules.CanRideOn(run, 42));
            run = Run("a", 1);
            run.StartCourseZ = double.NaN;
            Assert.IsFalse(KeptRunRules.CanRideOn(run, 42));
        }

        [Test]
        public void KilometresToTheSide_IsStillTheMountain()
        {
            KeptRun run = Run("a", 1);
            run.X = 5000f;
            Assert.IsTrue(KeptRunRules.CanRideOn(run, 42));
            run.X = -5000f;
            Assert.IsTrue(KeptRunRules.CanRideOn(run, 42));
        }

        [Test]
        public void ABikeTheProgressNeverHeardOf_IsPaidForOnce()
        {
            // The shop, and the page closing before the progress was on the disk
            var bought = new PlayerProgress { TotalCoins = 900 };
            var onDisk = new PlayerProgress { TotalCoins = 900 };
            KeptRun run = Run("a", 9);
            run.Stats.CoinsCollected = 300;
            Assert.IsTrue(bought.BuySnowBike(run.Stats));

            Assert.IsTrue(KeptRunRules.SettleBike(run, onDisk));
            Assert.IsTrue(onDisk.SnowBikeUnlocked);
            Assert.AreEqual(bought.CoinsPaid, onDisk.CoinsPaid);
            Assert.IsFalse(KeptRunRules.SettleBike(run, onDisk), "once");
            Assert.AreEqual(bought.CoinsPaid, onDisk.CoinsPaid);

            onDisk.RecordRun(run.Stats, RunEndReason.Quit);
            Assert.AreEqual(900 + 300 - BikeShopRules.Price, onDisk.TotalCoins - onDisk.CoinsPaid);

            var other = new PlayerProgress();
            Assert.IsFalse(KeptRunRules.SettleBike(Run("b", 1), other), "nothing bought");
            Assert.IsFalse(KeptRunRules.SettleBike(null, other));
            Assert.IsFalse(other.SnowBikeUnlocked);
        }
    }
}
