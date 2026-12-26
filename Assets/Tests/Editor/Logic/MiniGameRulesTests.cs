using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;
using Shredsquatch.Progression;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Once to a place, what it pays, what it is called, its records and its achievements: the mini games' and the snow gauntlet's.</summary>
    [TestFixture]
    public class MiniGameRulesTests
    {
        private static readonly MiniGameKind[] InTheLodge = { MiniGameKind.Darts, MiniGameKind.Marshmallow, MiniGameKind.Shuffleboard };
        private static readonly MiniGameKind[] New = { MiniGameKind.IceFishing, MiniGameKind.Darts, MiniGameKind.Marshmallow, MiniGameKind.Shuffleboard };

        private sealed class Keeper : IAchievementKeeper
        {
            public readonly List<AchievementId> Unlocked = new List<AchievementId>();

            public bool TryUnlock(AchievementId id)
            {
                if (Unlocked.Contains(id)) return false;
                Unlocked.Add(id);
                return true;
            }

            public void UpdateProgress(AchievementId id, float value) => Assert.Fail("none of them is counted");
        }

        #region Once to a place

        [Test]
        public void TheNumbers_StayWhatTheyAre()
        {
            // A kept run has the kinds in its mask, and every save the sources and the achievements
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, Enum.GetValues(typeof(MiniGameKind)).Cast<MiniGameKind>().Select(kind => (int)kind));
            CollectionAssert.AreEqual(new[] { 29, 30, 31, 32, 33, 34, 35, 36, 37, 38 }, new[]
            {
                ScoreSource.SnowGauntlet, ScoreSource.GauntletHit, ScoreSource.IceFishing, ScoreSource.Darts, ScoreSource.Toasting,
                ScoreSource.Shuffleboard, ScoreSource.SecondRail, ScoreSource.SleighPass,
                ScoreSource.JumpGap, ScoreSource.MooseDodge
            }.Select(source => (int)source));
            Assert.AreEqual(39, Enum.GetValues(typeof(ScoreSource)).Length);
        }

        [Test]
        public void EachGame_IsPlayedOnceToItsPlace_AndAgainAtTheNext()
        {
            var visit = new MiniGameVisit();
            foreach (MiniGameKind kind in New) Assert.IsTrue(visit.MayPlay(kind, 0, 0), kind.ToString());
            Assert.IsFalse(visit.MayPlay(MiniGameKind.None, 0, 0));
            Assert.IsFalse(visit.MayPlay(MiniGameKind.Curling, 0, 0), "CurlingVisit's");

            visit.Note(MiniGameKind.IceFishing, 0, 0);
            visit.Note(MiniGameKind.Darts, 0, 0);
            Assert.IsFalse(visit.MayPlay(MiniGameKind.IceFishing, 0, 0));
            Assert.IsFalse(visit.MayPlay(MiniGameKind.Darts, 0, 0));
            Assert.IsTrue(visit.MayPlay(MiniGameKind.Marshmallow, 0, 0));
            Assert.IsTrue(visit.MayPlay(MiniGameKind.Darts, 0, 1), "the lodge on the next piste");
            Assert.IsTrue(visit.MayPlay(MiniGameKind.IceFishing, 1, 0), "the next lake");

            visit.Note(MiniGameKind.Shuffleboard, 1, 0);
            Assert.IsTrue(visit.MayPlay(MiniGameKind.Darts, 1, 0));
            Assert.IsFalse(visit.MayPlay(MiniGameKind.IceFishing, 0, 0), "the lake is another matter");

            visit.Forget();
            foreach (MiniGameKind kind in New) Assert.IsTrue(visit.MayPlay(kind, 0, 0));
        }

        [Test]
        public void TheHouse_IsWonWithAllThree_InOneLodge()
        {
            var visit = new MiniGameVisit();
            Assert.IsFalse(visit.SweptTheLodge);
            visit.Note(MiniGameKind.Darts, 0, 0, true);
            visit.Note(MiniGameKind.Marshmallow, 0, 0, true);
            visit.Note(MiniGameKind.Shuffleboard, 0, 0);
            Assert.IsFalse(visit.SweptTheLodge, "one was not won");

            foreach (MiniGameKind kind in InTheLodge) visit.Note(kind, 1, 0, kind != MiniGameKind.Darts);
            Assert.IsFalse(visit.SweptTheLodge, "the darts were won in another");
            visit.Note(MiniGameKind.Darts, 1, 0, true);
            Assert.IsTrue(visit.SweptTheLodge);
        }

        [Test]
        public void AKeptRun_KnowsWhatHasBeenPlayed()
        {
            var visit = new MiniGameVisit();
            visit.Note(MiniGameKind.IceFishing, 3, -1);
            visit.Note(MiniGameKind.Darts, 4, 2, true);
            visit.Note(MiniGameKind.Shuffleboard, 4, 2, true);
            var run = new KeptRun();
            visit.Keep(run);

            var again = new MiniGameVisit();
            again.Restore(run);
            Assert.IsFalse(again.MayPlay(MiniGameKind.IceFishing, 3, -1));
            Assert.IsTrue(again.MayPlay(MiniGameKind.IceFishing, 3, 0));
            Assert.IsFalse(again.MayPlay(MiniGameKind.Darts, 4, 2));
            Assert.IsTrue(again.MayPlay(MiniGameKind.Marshmallow, 4, 2));
            again.Note(MiniGameKind.Marshmallow, 4, 2, true);
            Assert.IsTrue(again.SweptTheLodge, "the wins before count");

            // One written down before there were mini games: nothing has been played
            again.Restore(new KeptRun());
            foreach (MiniGameKind kind in New) Assert.IsTrue(again.MayPlay(kind, 0, 0));
            Assert.IsFalse(again.SweptTheLodge);
        }

        #endregion

        #region What they pay

        [Test]
        public void AWinPaysMost_AndPlayingItOutSomething()
        {
            Assert.AreEqual((1000, 500, 200), (MiniGamePay.Points(MiniGameOutcome.Won), MiniGamePay.Points(MiniGameOutcome.Even), MiniGamePay.Points(MiniGameOutcome.Lost)));
            Assert.AreEqual((15, 10, 5), (MiniGamePay.Coins(MiniGameOutcome.Won), MiniGamePay.Coins(MiniGameOutcome.Even), MiniGamePay.Coins(MiniGameOutcome.Lost)));

            var sources = new HashSet<ScoreSource>();
            foreach (MiniGameKind kind in Enum.GetValues(typeof(MiniGameKind)))
            {
                Assert.IsTrue(sources.Add(MiniGamePay.SourceOf(kind)), kind.ToString());
                Assert.AreEqual(kind == MiniGameKind.None, MiniGamePay.SourceOf(kind) == ScoreSource.Other);
            }
        }

        [Test]
        public void AGauntlet_IsWonByLandingMoreThanIsTaken()
        {
            Assert.AreEqual(YukigassenResult.Won, new YukigassenScore(3, 2).Result);
            Assert.AreEqual(YukigassenResult.Even, new YukigassenScore(2, 2).Result);
            Assert.AreEqual(YukigassenResult.Even, new YukigassenScore(0, 0).Result, "riding past everybody wins nothing");
            Assert.AreEqual(YukigassenResult.Lost, new YukigassenScore(0, 1).Result);

            Assert.AreEqual((1500, 750, 300), (YukigassenPay.Points(YukigassenResult.Won), YukigassenPay.Points(YukigassenResult.Even), YukigassenPay.Points(YukigassenResult.Lost)));
            Assert.AreEqual((15, 5, 0), (YukigassenPay.Coins(YukigassenResult.Won), YukigassenPay.Coins(YukigassenResult.Even), YukigassenPay.Coins(YukigassenResult.Lost)));
            Assert.AreEqual(100, YukigassenPay.HitPoints);
        }

        [Test]
        public void EveryRiver_HasANumberOfItsOwn_NeverBelowNone()
        {
            var numbers = new HashSet<long>();
            for (int cycle = 0; cycle < 40; cycle++)
            {
                for (int lane = -20; lane <= 20; lane++)
                {
                    long river = YukigassenPay.River(cycle, lane);
                    Assert.GreaterOrEqual(river, 0L);
                    Assert.IsTrue(numbers.Add(river), cycle + " " + lane);
                }
            }
        }

        #endregion

        #region What is said

        [Test]
        public void EveryGame_HasANameAndACard_ThatFit()
        {
            var names = new HashSet<string>();
            foreach (MiniGameKind kind in New)
            {
                string name = MiniGameText.Name(kind);
                Assert.IsNotEmpty(name);
                Assert.IsTrue(names.Add(name));
                string[] lines = MiniGameText.Card(kind).Split('\n');
                Assert.AreEqual(4, lines.Length, name);
                foreach (string line in lines) Assert.LessOrEqual(line.Length, 46, line);
                foreach (MiniGameOutcome outcome in Enum.GetValues(typeof(MiniGameOutcome)))
                {
                    var result = new MiniGameResult { Kind = kind, Outcome = outcome, Score = 12340, Against = 9999 };
                    string line = MiniGameText.ScoreLine(in result);
                    Assert.LessOrEqual(line.Length, 32, line);
                    if (outcome != MiniGameOutcome.Lost) StringAssert.EndsWith("!", line);
                }
            }
            Assert.AreEqual("4.25 kg: YOU DID IT!", MiniGameText.ScoreLine(new MiniGameResult { Kind = MiniGameKind.IceFishing, Outcome = MiniGameOutcome.Won, Score = 4259 }));
            Assert.AreEqual("THEY WIN 201 TO 180", MiniGameText.ScoreLine(new MiniGameResult { Kind = MiniGameKind.Darts, Score = 180, Against = 201 }));
            Assert.AreEqual("Well played!   +1,000 points, +15 coins", MiniGameText.PayLine(MiniGameOutcome.Won));
            Assert.AreEqual(string.Empty, MiniGameText.Count(0));
            Assert.AreEqual("3", MiniGameText.Count(3));
            Assert.AreEqual(string.Empty, MiniGameText.Count(4));
        }

        [Test]
        public void ANumberOnThePage_IsTheSameStringEveryFrame()
        {
            for (int value = 0; value < 1000; value += 37)
            {
                Assert.AreEqual(value.ToString(), MiniGameText.Number(value));
                Assert.AreSame(MiniGameText.Number(value), MiniGameText.Number(value));
            }
            Assert.AreEqual("12,345", MiniGameText.Number(12345));
        }

        [Test]
        public void AFish_IsWeighedDown()
        {
            Assert.AreEqual("0.00 kg", UiText.Kilos(0));
            Assert.AreEqual("0.00 kg", UiText.Kilos(-5));
            Assert.AreEqual("0.09 kg", UiText.Kilos(99));
            Assert.AreEqual("4.99 kg", UiText.Kilos(4999), "5 kg is 5 kg");
            Assert.AreEqual("12.05 kg", UiText.Kilos(12050));
        }

        #endregion

        #region The records and the run

        [Test]
        public void EachGame_HasItsOwnBest()
        {
            var progress = new PlayerProgress();
            foreach (MiniGameKind kind in InTheLodge)
            {
                Assert.IsFalse(progress.KeepMiniGame(kind, 0), "nothing scored is no record");
                Assert.IsTrue(progress.KeepMiniGame(kind, 10 + (int)kind));
                Assert.IsFalse(progress.KeepMiniGame(kind, 10 + (int)kind));
                Assert.IsFalse(progress.KeepMiniGame(kind, 3));
            }
            foreach (MiniGameKind kind in InTheLodge) Assert.AreEqual(10 + (int)kind, progress.BestOf(kind));
            Assert.IsFalse(progress.KeepMiniGame(MiniGameKind.IceFishing, 9000), "its record is a fish, not a bucket");
            Assert.IsFalse(progress.KeepMiniGame(MiniGameKind.Curling, 5));
            Assert.IsTrue(progress.KeepFish(1200, 2));
            Assert.AreEqual(1200, progress.BestOf(MiniGameKind.IceFishing));
        }

        [Test]
        public void TheNewCounts_AreCopied_AndStartOver()
        {
            var run = new RunStats { GauntletGames = 3, GauntletWins = 2, GauntletTaken = 7, MiniGameWins = 4, BiggestFish = 5100 };
            var copy = new RunStats();
            copy.CopyFrom(run);
            Assert.AreEqual((3, 2, 7, 4, 5100), (copy.GauntletGames, copy.GauntletWins, copy.GauntletTaken, copy.MiniGameWins, copy.BiggestFish));
            StringAssert.Contains("Biggest fish", new CreditsText(copy).Labels);
            copy.Reset();
            Assert.AreEqual((0, 0, 0, 0, 0), (copy.GauntletGames, copy.GauntletWins, copy.GauntletTaken, copy.MiniGameWins, copy.BiggestFish));
            StringAssert.DoesNotContain("Biggest fish", new CreditsText(copy).Labels);
        }

        #endregion

        #region The achievements

        [Test]
        public void ABigFish_AndABullseye_CountAsTheyHappen()
        {
            var keeper = new Keeper();
            Assert.IsFalse(Noted(keeper, new MiniGameResult { Kind = MiniGameKind.IceFishing, Score = 9000, BestGrams = 4999 }), "a full bucket is no big fish");
            Assert.IsTrue(Noted(keeper, new MiniGameResult { Kind = MiniGameKind.IceFishing, BestGrams = 5000 }));
            Assert.IsFalse(Noted(keeper, new MiniGameResult { Kind = MiniGameKind.IceFishing, BestGrams = 6000 }), "once");
            Assert.IsFalse(Noted(keeper, new MiniGameResult { Kind = MiniGameKind.Darts, Score = 180 }));
            Assert.IsTrue(Noted(keeper, new MiniGameResult { Kind = MiniGameKind.Darts, Bullseye = true }));
            CollectionAssert.AreEqual(new[] { AchievementId.GoneFishing, AchievementId.Bullseye }, keeper.Unlocked);
            Assert.IsFalse(Noted(null, new MiniGameResult { Kind = MiniGameKind.Darts, Bullseye = true }));
        }

        private static bool Noted(Keeper keeper, MiniGameResult result) => MiniGameAchievements.OnNoted(in result, keeper);

        [Test]
        public void TheHousesChampion_WinsTheThird()
        {
            var keeper = new Keeper();
            var won = new MiniGameResult { Kind = MiniGameKind.Shuffleboard, Outcome = MiniGameOutcome.Won };
            var lost = new MiniGameResult { Kind = MiniGameKind.Shuffleboard };
            var fished = new MiniGameResult { Kind = MiniGameKind.IceFishing, Outcome = MiniGameOutcome.Won };
            Assert.IsFalse(MiniGameAchievements.OnFinished(in won, false, keeper));
            Assert.IsFalse(MiniGameAchievements.OnFinished(in lost, true, keeper));
            Assert.IsFalse(MiniGameAchievements.OnFinished(in fished, true, keeper), "not the lake's to give");
            Assert.IsTrue(MiniGameAchievements.OnFinished(in won, true, keeper));
            CollectionAssert.AreEqual(new[] { AchievementId.HouseChampion }, keeper.Unlocked);
        }

        [Test]
        public void AWonGauntlet_ATunnelAndASecondRail_UnlockTheirs()
        {
            var keeper = new Keeper();
            Assert.IsFalse(RideAchievements.OnGauntlet(YukigassenResult.Lost, keeper));
            Assert.IsFalse(RideAchievements.OnGauntlet(YukigassenResult.Even, keeper));
            Assert.IsTrue(RideAchievements.OnGauntlet(YukigassenResult.Won, keeper));
            foreach (RideFeat feat in Enum.GetValues(typeof(RideFeat)))
            {
                Assert.IsTrue(RideAchievements.OnFeat(feat, keeper), feat.ToString());
                Assert.IsFalse(RideAchievements.OnFeat(feat, keeper));
                Assert.IsFalse(RideAchievements.OnFeat(feat, null));
            }
            CollectionAssert.AreEqual(new[] { AchievementId.SnowGauntlet, AchievementId.UnderTheIce, AchievementId.SecondRail }, keeper.Unlocked);
        }

        [Test]
        public void AFeat_IsToldToEveryListener_EvenPastOneThatThrows()
        {
            var heard = new List<RideFeat>();
            Action<RideFeat> fails = _ => throw new InvalidOperationException("a listener of the test's");
            Action<RideFeat> hears = feat => heard.Add(feat);
            RideFeats.OnDone += fails;
            RideFeats.OnDone += hears;
            try
            {
                RideFeats.Raise(RideFeat.SecondRail);
            }
            finally
            {
                RideFeats.OnDone -= fails;
                RideFeats.OnDone -= hears;
            }
            RideFeats.Raise(RideFeat.UnderTheIce);
            CollectionAssert.AreEqual(new[] { RideFeat.SecondRail }, heard);
        }

        #endregion
    }
}
