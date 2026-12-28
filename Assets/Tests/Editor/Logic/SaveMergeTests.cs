using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Progression;
using Shredsquatch.Terrain;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Two copies of a player's progress as one: the laws of it, over saves made up at random, and each rule by itself.</summary>
    [TestFixture]
    public class SaveMergeTests
    {
        private static string Merged(SaveFile a, SaveFile b) => SaveProbe.Dump(SaveMerge.Merge(a, b));

        [Test]
        public void Merge_IsTheSame_InAnyOrder_AndAnyNumberOfTimes()
        {
            var random = new Random(20261224);
            for (int i = 0; i < 1500; i++)
            {
                SaveFile a = SaveProbe.Random(random), b = SaveProbe.Random(random), c = SaveProbe.Random(random);
                string before = SaveProbe.Dump(a) + SaveProbe.Dump(b);

                SaveFile ab = SaveMerge.Merge(a, b);
                string text = SaveProbe.Dump(ab);
                Assert.AreEqual(text, Merged(b, a), "whichever comes first, round " + i);
                Assert.AreEqual(Merged(ab, c), Merged(a, SaveMerge.Merge(b, c)), "in whatever pairs, round " + i);
                Assert.AreEqual(text, Merged(ab, a), "one of them again, round " + i);
                Assert.AreEqual(text, Merged(ab, ab), "with itself, round " + i);
                Assert.AreEqual(SaveProbe.Dump(SaveMerge.Normal(a)), Merged(a, a), "round " + i);
                Assert.AreEqual(before, SaveProbe.Dump(a) + SaveProbe.Dump(b), "neither is changed, round " + i);
            }
        }

        [Test]
        public void KindsOfAnimalSeen_AddUp_AndAllOfThemTogetherAreTheAchievement()
        {
            var here = new SaveFile();
            var there = new SaveFile();
            for (int i = 0; i < SpottingRules.KindCount; i++) (i < 5 ? here : there).Hints.Add(SpottingRules.Keys[i]);
            there.Hints.Add(SpottingRules.Keys[0]);
            Assert.IsEmpty(SaveMerge.Normal(here).Achievements);

            SaveFile both = SaveMerge.Merge(here, there);
            CollectionAssert.AreEquivalent(SpottingRules.Keys, both.Hints);
            CollectionAssert.AreEqual(new[] { (int)AchievementId.WildlifeSpotter }, both.Achievements);
            CollectionAssert.AreEqual(both.Achievements, SaveMerge.Merge(both, here).Achievements, "once");
        }

        [Test]
        public void Nothing_IsAFileWithNothingInIt()
        {
            string nothing = SaveProbe.Dump(new SaveFile());
            Assert.AreEqual(nothing, Merged(null, null));
            Assert.AreEqual(nothing, Merged(new SaveFile(), null));
        }

        // A field added to the progress and forgotten here would be lost at every merge, without a word
        [Test]
        public void EveryFieldOfTheProgress_ComesFromWhicheverHasIt()
        {
            string[] totals = { nameof(PlayerProgress.TotalRuns), nameof(PlayerProgress.TotalDistance), nameof(PlayerProgress.TotalCoins), nameof(PlayerProgress.CoinsPaid) };
            foreach (FieldInfo field in SaveProbe.Fields(typeof(PlayerProgress)))
            {
                var file = new SaveFile();
                object value = field.FieldType == typeof(int) ? 7 : field.FieldType == typeof(float) ? 7.5f
                    : field.FieldType == typeof(bool) ? true : (object)new[] { "red" };
                field.SetValue(file.Progress, value);
                // What a fish was goes with its weight, and is nothing without
                if (field.Name == nameof(PlayerProgress.BestFishKind)) file.Progress.BestFishGrams = 900;
                foreach (SaveFile merged in new[] { SaveMerge.Merge(file, new SaveFile()), SaveMerge.Merge(new SaveFile(), file) })
                {
                    object found = field.GetValue(merged.Progress);
                    if (totals.Contains(field.Name)) Assert.AreEqual(0.0, Convert.ToDouble(found), field.Name + " is the devices' sum");
                    else Assert.AreEqual(value, found, field.Name);
                }
            }
        }

        [Test]
        public void TheQuickerLap_Stays_AndNoneIsNoTime()
        {
            var a = new SaveFile { Progress = { BestDogLapEasy = 90000, BestDogLapHard = 81234, DogStory = DogStorySteps.Told } };
            var b = new SaveFile { Progress = { BestDogLapEasy = 85000, BestDogLapNormal = 70001, DogStory = DogStorySteps.Found } };
            foreach (SaveFile merged in new[] { SaveMerge.Merge(a, b), SaveMerge.Merge(b, a) })
            {
                Assert.AreEqual(85000, merged.Progress.BestDogLapOn(Difficulty.Easy));
                Assert.AreEqual(70001, merged.Progress.BestDogLapOn(Difficulty.Normal));
                Assert.AreEqual(81234, merged.Progress.BestDogLapOn(Difficulty.Hard));
                Assert.AreEqual(DogStorySteps.Found, merged.Progress.DogStory);
            }

            var progress = new PlayerProgress();
            Assert.IsFalse(progress.KeepDogLap(0, Difficulty.Hard));
            Assert.IsTrue(progress.KeepDogLap(9000, Difficulty.Hard));
            Assert.IsFalse(progress.KeepDogLap(9000, Difficulty.Hard));
            Assert.IsTrue(progress.KeepDogLap(8999, Difficulty.Hard));
            Assert.AreEqual(0, progress.BestDogLapOn(Difficulty.Normal));
        }

        [Test]
        public void TheHeaviestFish_KeepsWhatItWas_AndTheGamesTheirBestScores()
        {
            var a = new SaveFile { Progress = { BestFishGrams = 5200, BestFishKind = 1, BestDarts = 301, BestToast = 12, BestShuffle = 9 } };
            var b = new SaveFile { Progress = { BestFishGrams = 900, BestFishKind = 4, BestDarts = 180, BestToast = 27, BestShuffle = 9 } };
            var c = new SaveFile { Progress = { BestFishGrams = 5200, BestFishKind = 3 } };
            foreach (SaveFile merged in new[] { SaveMerge.Merge(a, b), SaveMerge.Merge(b, a) })
            {
                Assert.AreEqual(5200, merged.Progress.BestFishGrams);
                Assert.AreEqual(1, merged.Progress.BestFishKind, "not the lighter one's");
                Assert.AreEqual(301, merged.Progress.BestDarts);
                Assert.AreEqual(27, merged.Progress.BestToast);
                Assert.AreEqual(9, merged.Progress.BestShuffle);
            }

            // Two as heavy: the same one, whichever device asks, and the one KeepFish keeps
            Assert.AreEqual(3, SaveMerge.Merge(a, c).Progress.BestFishKind);
            Assert.AreEqual(3, SaveMerge.Merge(c, a).Progress.BestFishKind);
            foreach (int[] order in new[] { new[] { 1, 3 }, new[] { 3, 1 } })
            {
                var progress = new PlayerProgress();
                Assert.IsTrue(progress.KeepFish(5200, order[0]));
                Assert.IsFalse(progress.KeepFish(5200, order[1]), "no heavier");
                Assert.AreEqual(3, progress.BestFishKind);
                Assert.IsFalse(progress.KeepFish(0, 9));
            }
        }

        [Test]
        public void EveryCountOfADevice_IsItsHigherOne_AndTheTotalTheirSum()
        {
            foreach (FieldInfo field in SaveProbe.Fields(typeof(DeviceCounts)))
            {
                if (field.FieldType != typeof(long)) continue;
                SaveFile early = Of("a", field, 5), late = Of("a", field, 8), other = Of("b", field, 100);
                SaveFile merged = SaveMerge.Merge(SaveMerge.Merge(late, other), early);
                Assert.AreEqual(2, merged.Devices.Count, field.Name);
                Assert.AreEqual(8L, field.GetValue(merged.Devices[0]), field.Name);
                Assert.AreEqual(108L, field.GetValue(DeviceCounts.Sum(merged.Devices)), field.Name);
            }
        }

        private static SaveFile Of(string id, FieldInfo field, long count)
        {
            var device = new DeviceCounts { Id = id };
            field.SetValue(device, count);
            return new SaveFile { Devices = { device } };
        }

        [Test]
        public void Bike_BoughtOnTwoDevices_IsPaidForOnce()
        {
            var a = new SaveFile { Devices = { new DeviceCounts { Id = "a", Coins = 1500, Paid = 1100, Bike = true } } };
            var b = new SaveFile { Devices = { new DeviceCounts { Id = "b", Coins = 1200, Paid = 1000, Bike = true } } };
            var c = new SaveFile { Devices = { new DeviceCounts { Id = "c", Coins = 50, Paid = 0 } } };
            DeviceCounts sum = DeviceCounts.Sum(SaveMerge.Merge(SaveMerge.Merge(a, b), SaveMerge.Merge(c, a)).Devices);
            Assert.AreEqual(2750, sum.Coins);
            Assert.AreEqual(1100, sum.Paid);
            Assert.IsTrue(sum.Bike);
            Assert.IsTrue(SaveMerge.Merge(a, c).Progress.SnowBikeUnlocked);
        }

        [Test]
        public void BestOfASaveFromBeforeTheDifficulties_IsNotHiddenByTheOthers()
        {
            // 12 km is written as the best of all alone, and is Normal's
            var old = new SaveFile { Progress = { BestDistance = 12f, BestTrickScore = 900 } };
            var easy = new SaveFile { Progress = { BestDistance = 15f, BestDistanceEasy = 15f, BestTrickScore = 1500, BestTrickScoreEasy = 1500 } };
            PlayerProgress merged = SaveMerge.Merge(easy, old).Progress;
            Assert.AreEqual(15f, merged.BestDistance);
            Assert.AreEqual(12f, merged.BestDistanceOn(Difficulty.Normal));
            Assert.AreEqual(15f, merged.BestDistanceOn(Difficulty.Easy));
            Assert.AreEqual(900, merged.BestTrickScoreOn(Difficulty.Normal));
            Assert.AreEqual(1500, merged.BestTrickScore);
        }

        [Test]
        public void ExtremesBests_AreItsOwn_AndDoNotPassForNormals()
        {
            var normal = new SaveFile { Progress = { BestDistance = 12f, BestTrickScore = 900 } };
            var extreme = new SaveFile
            {
                Progress =
                {
                    BestDistance = 80f, BestDistanceExtreme = 80f, BestTrickScore = 7000, BestTrickScoreExtreme = 7000,
                    BestRescueScoreExtreme = 300, BestRescuedExtreme = 2
                }
            };
            foreach (SaveFile merged in new[] { SaveMerge.Merge(normal, extreme), SaveMerge.Merge(extreme, normal) })
            {
                PlayerProgress progress = merged.Progress;
                Assert.AreEqual(80f, progress.BestDistance);
                Assert.AreEqual(80f, progress.BestDistanceOn(Difficulty.Extreme));
                Assert.AreEqual(12f, progress.BestDistanceOn(Difficulty.Normal));
                Assert.AreEqual(0f, progress.BestDistanceOn(Difficulty.Hard));
                Assert.AreEqual(7000, progress.BestTrickScore);
                Assert.AreEqual(7000, progress.BestTrickScoreOn(Difficulty.Extreme));
                Assert.AreEqual(900, progress.BestTrickScoreOn(Difficulty.Normal));
                Assert.AreEqual(300, progress.BestRescueScoreOn(Difficulty.Extreme));
                Assert.AreEqual(2, progress.BestRescuedOn(Difficulty.Extreme));
            }

            // Its own best counts toward the best of all, should a save have lost that
            Assert.AreEqual(80f, SaveMerge.Merge(new SaveFile { Progress = { BestDistanceExtreme = 80f } }, new SaveFile()).Progress.BestDistance);
        }

        [Test]
        public void WhatWasBeatenOnEither_IsBeaten()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                var won = new SaveFile();
                won.Progress.RecordRun(new RunStats { Distance = 100.5f }, RunEndReason.Coffee, difficulty);
                foreach (SaveFile merged in new[] { SaveMerge.Merge(won, new SaveFile()), SaveMerge.Merge(new SaveFile(), won) })
                {
                    foreach (Difficulty other in Difficulties.Order) Assert.AreEqual(other == difficulty, merged.Progress.HasBeaten(other), difficulty + " " + other);
                }
            }
        }

        [Test]
        public void Achievements_AreAllOfThem_AndWhatTheTwoHaveEarnedTogether()
        {
            var a = new SaveFile { Achievements = { 20, 3, 99 }, Devices = { new DeviceCounts { Id = "a", Tricks = 60, RailMm = 700000, Bears = 3, Flocks = 13 } } };
            var b = new SaveFile { Achievements = { 3, 1 }, Devices = { new DeviceCounts { Id = "b", Tricks = 40, RailMm = 299999, Bears = 2, Flocks = 12 } } };
            CollectionAssert.AreEqual(new[] { 1, 3, (int)AchievementId.TrickNovice, (int)AchievementId.BearTracker, (int)AchievementId.Birdwatcher,
                (int)AchievementId.FoxSpotter, 99 }, SaveMerge.Merge(a, b).Achievements, "in order, once each, one nobody knows yet too");
            b.Devices[0].RailMm++;
            CollectionAssert.Contains(SaveMerge.Merge(a, b).Achievements, (int)AchievementId.RailRider);
        }

        [Test]
        public void Boards_AreAllTheRuns_BestFirst_AHundredOfEachDifficulty()
        {
            SaveFile a = new SaveFile(), b = new SaveFile();
            for (int i = 0; i < 90; i++)
            {
                a.Board.DistanceEntries.Add(Run(i, 1000 + i, Difficulty.Normal));
                b.Board.DistanceEntries.Add(Run(i + 0.5f, 2000 + i, Difficulty.Normal));
            }
            a.Board.DistanceEntries.Add(Run(0.25f, 5, Difficulty.Hard));
            b.Board.DistanceEntries.Add(Run(0.25f, 4, Difficulty.Hard));
            b.Board.DistanceEntries.Add(Run(0.25f, 5, Difficulty.Hard));   // the same run as a's

            List<LeaderboardEntry> board = SaveMerge.Merge(a, b).Board.DistanceEntries;
            Assert.AreEqual(100, board.Count(entry => entry.Difficulty == Difficulty.Normal));
            Assert.AreEqual(89.5f, board[0].Score);
            Assert.AreEqual(40f, board[99].Score);
            CollectionAssert.AreEqual(new long[] { 4, 5 }, board.Where(entry => entry.Difficulty == Difficulty.Hard).Select(entry => entry.TimestampTicks),
                "of two as good the older first, and one run once");
        }

        private static LeaderboardEntry Run(float score, long ticks, Difficulty difficulty)
        {
            return new LeaderboardEntry { PlayerName = "Player", Score = score, TimestampTicks = ticks, Difficulty = difficulty };
        }

        [Test]
        public void Tape_IsTheOneThatCameFurther_AndOfTwoFinishedRunsTheQuicker()
        {
            string near = SaveProbe.Tape(800, 30), far = SaveProbe.Tape(2000, 15);
            Assert.AreEqual(far, Better(near, far));
            Assert.AreEqual(near, Better(near, "damaged"));
            Assert.AreEqual(string.Empty, Better("damaged", "bm90aGluZw=="));

            // Runs that finish the game end on the coffee mat of whichever lodge it is, near its top or its bottom
            for (int cycle = 0; cycle < 12; cycle++)
            {
                double mat = CourseMap.HighCountryZ + cycle * CourseMap.CycleLength + CourseMap.LodgeOffset;
                string quick = SaveProbe.Tape(mat + LodgePlan.MatV0, 31), slow = SaveProbe.Tape(mat + LodgePlan.MatV1, 30.5);
                Assert.AreEqual(quick, Better(slow, quick), "cycle " + cycle);
            }
        }

        private static string Better(string a, string b)
        {
            string better = Better(a, b, Difficulty.Hard);
            Assert.AreEqual(better, Better(a, b, Difficulty.Extreme), "every difficulty's by the same rule");
            return better;
        }

        private static string Better(string a, string b, Difficulty difficulty)
        {
            string better = SaveMerge.Merge(With(a, difficulty), With(b, difficulty)).Tapes[(int)difficulty];
            Assert.AreEqual(better, SaveMerge.Merge(With(b, difficulty), With(a, difficulty)).Tapes[(int)difficulty]);
            return better;
        }

        private static SaveFile With(string tape, Difficulty difficulty) => new SaveFile { Tapes = { [(int)difficulty] = tape } };

        [Test]
        public void LifetimeCounts_CatchUpWithACutOffRun_AndNoFurther()
        {
            var saved = new AchievementSaveData { TotalTricksLanded = 40, TotalBearsTagged = 2, TotalFlocksFlushed = 6, TotalRailMeters = 100f };
            var run = new KeptRun
            {
                LifeTricks = 45, LifeBears = 2, LifeFlocks = 5, LifeRailMeters = 130f,
                Stats = new RunStats { TrickCount = 12, Flocks = 1, GrindMetres = 60f }
            };
            Assert.IsTrue(saved.CatchUp(run));
            Assert.AreEqual(45, saved.TotalTricksLanded);
            Assert.AreEqual(2, saved.TotalBearsTagged);
            Assert.AreEqual(6, saved.TotalFlocksFlushed, "never down");
            Assert.AreEqual(130f, saved.TotalRailMeters);
            Assert.IsFalse(saved.CatchUp(run), "once");

            // A browser that lost its file: the run brings what it did itself, not all there ever was
            var lost = new AchievementSaveData();
            Assert.IsTrue(lost.CatchUp(run));
            Assert.AreEqual(12, lost.TotalTricksLanded);
            Assert.AreEqual(1, lost.TotalFlocksFlushed);
            Assert.AreEqual(60f, lost.TotalRailMeters);
            Assert.IsFalse(lost.CatchUp(new KeptRun()), "one written down by an earlier version");
        }

        [Test]
        public void Looks_AreTheLastOnesPicked()
        {
            var old = new SaveFile { LooksStamp = 5, Looks = "RiderSkin=2;" };
            var late = new SaveFile { LooksStamp = 6, Looks = "GearHat=1;" };
            Assert.AreEqual("GearHat=1;", SaveMerge.Merge(old, late).Looks);
            Assert.AreEqual(6, SaveMerge.Merge(late, old).LooksStamp);
        }
    }
}
