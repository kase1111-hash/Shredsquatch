using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The save as the text the account holds, and the looks as a line of it.</summary>
    [TestFixture]
    public class SaveTextTests
    {
        private static SaveTextKind Read(string text, out SaveFile file) => SaveText.Read(text, SaveProbe.FromJson, out file);

        [Test]
        public void Text_ComesBackAsItWas_AndTellsNobodyWhatIsInIt()
        {
            var random = new Random(5);
            for (int i = 0; i < 100; i++)
            {
                SaveFile file = SaveProbe.Random(random);
                string text = SaveText.Write(file, SaveProbe.ToJson, out _, int.MaxValue);
                StringAssert.StartsWith("SQ4.", text);
                StringAssert.DoesNotContain("Unlocked", text);
                Assert.AreEqual(SaveTextKind.Good, Read(text, out SaveFile back));
                Assert.AreEqual(SaveProbe.Dump(SaveMerge.Normal(file)), SaveProbe.Dump(back));
                Assert.AreEqual(text, SaveText.Write(back, SaveProbe.ToJson, out _, int.MaxValue), "the same content is the same text");
            }
        }

        [Test]
        public void WhatIsNoSave_IsToldFromNothing_AndFromALaterVersion()
        {
            string good = SaveText.Write(new SaveFile { Hints = { "a" } }, SaveProbe.ToJson, out _);
            string body = good.Substring(good.IndexOf('.'));
            foreach (string empty in new[] { null, string.Empty, " \n" }) Assert.AreEqual(SaveTextKind.Empty, Read(empty, out _));
            foreach (string newer in new[] { "SQ5" + body, "SQ17.whatever it is like by then" }) Assert.AreEqual(SaveTextKind.Newer, Read(newer, out _));
            foreach (string damaged in new[]
            {
                "SQ4", "SQ.", "SQ4.", "SQ4.not base64", "SQ-1" + body, "SQ0" + body, "sq2" + body, "SQ99999999999" + body, "{}", "null",
                good.Substring(0, good.Length - 8), good.Substring(0, good.Length / 2), "SQ4." + Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"half"))
            })
            {
                Assert.AreEqual(SaveTextKind.Damaged, Read(damaged, out SaveFile file), damaged);
                Assert.IsNull(file);
            }
        }

        [Test]
        public void TextThatIsTooLong_LosesTheLongestTapes_ThenTheEndsOfTheBoards_AndNeverTheCounts()
        {
            var file = new SaveFile { Devices = { new DeviceCounts { Id = "a", Coins = 5 } } };
            file.Tapes[0] = SaveProbe.Tape(3000, 20);
            file.Tapes[1] = SaveProbe.Tape(600, 20);
            for (int i = 0; i < 200; i++)
            {
                file.Board.DistanceEntries.Add(new LeaderboardEntry { Score = i, TimestampTicks = i, Difficulty = (Difficulty)(i % 2) });
            }
            int whole = SaveText.Write(file, SaveProbe.ToJson, out _, int.MaxValue).Length;

            string text = SaveText.Write(file, SaveProbe.ToJson, out SaveFile kept, whole - 1);
            Assert.Less(text.Length, whole);
            Assert.IsEmpty(kept.Tapes[0], "the longest");
            Assert.AreEqual(file.Tapes[1], kept.Tapes[1]);
            Assert.AreEqual(200, kept.Board.DistanceEntries.Count);

            text = SaveText.Write(file, SaveProbe.ToJson, out kept, 6000);
            Assert.LessOrEqual(text.Length, 6000);
            Assert.IsTrue(kept.Tapes.All(string.IsNullOrEmpty));
            Assert.That(kept.Board.DistanceEntries.Count, Is.InRange(1, 199));
            Assert.AreEqual(199f, kept.Board.DistanceEntries[0].Score, "the best stay");
            Assert.AreEqual(5, kept.Devices[0].Coins);
            Assert.AreEqual(SaveTextKind.Good, Read(text, out _));
            Assert.AreEqual(200, file.Board.DistanceEntries.Count, "the save itself keeps everything");

            Assert.IsNull(SaveText.Write(file, SaveProbe.ToJson, out _, 100), "rather nothing than less than the counts");
        }

        [Test]
        public void TextOfTheFirstVersion_StillReads_WithNothingBeaten_AndRoomForEveryTape()
        {
            // As version 1 is read: three tapes, and what it does not know at its default
            var old = new SaveFile
            {
                Progress = { BestDistance = 104f, BestDistanceHard = 104f, BestTrickScore = 1200000, BestTrickScoreHard = 1200000, GhostModeUnlocked = true },
                Tapes = new[] { SaveProbe.Tape(800, 20), string.Empty, SaveProbe.Tape(900, 20) }
            };
            string text = "SQ1." + Convert.ToBase64String(Encoding.UTF8.GetBytes(SaveProbe.ToJson(old)));

            Assert.AreEqual(SaveTextKind.Good, Read(text, out SaveFile file));
            Assert.AreEqual(Difficulties.Order.Length, file.Tapes.Length);
            Assert.AreEqual(old.Tapes[2], file.Tapes[(int)Difficulty.Hard]);
            Assert.IsEmpty(file.Tapes[(int)Difficulty.Extreme]);
            Assert.AreEqual(104f, file.Progress.BestDistanceOn(Difficulty.Hard));
            Assert.IsTrue(file.Progress.IsModeUnlocked(GameMode.Ghost));
            foreach (Difficulty difficulty in Difficulties.Order) Assert.IsFalse(file.Progress.HasBeaten(difficulty), "it cannot say which it was");
            Assert.IsFalse(file.Progress.IsDifficultyUnlocked(Difficulty.Extreme));
        }

        [Test]
        public void TextOfTheSecondVersion_StillReads_WithoutARecordInAnyMiniGame()
        {
            // As version 2 is read: what it has no word for is at its default
            var old = new SaveFile { Progress = { BestDistance = 104f, BeatenHard = true, TotalRuns = 9 } };
            old.Achievements.Add((int)AchievementId.NotWaldo);
            string text = "SQ2." + Convert.ToBase64String(Encoding.UTF8.GetBytes(SaveProbe.ToJson(old)));

            Assert.AreEqual(SaveTextKind.Good, Read(text, out SaveFile file));
            Assert.AreEqual(104f, file.Progress.BestDistance);
            Assert.IsTrue(file.Progress.BeatenHard);
            CollectionAssert.AreEqual(new[] { (int)AchievementId.NotWaldo }, file.Achievements);
            foreach (MiniGameKind kind in Enum.GetValues(typeof(MiniGameKind))) Assert.AreEqual(0, file.Progress.BestOf(kind), kind.ToString());
        }

        [Test]
        public void TextOfTheVersionBefore_StillReads_WithNoDogsledRacedYet()
        {
            // As version 3 is read
            var old = new SaveFile { Progress = { BestDistance = 104f, BestDarts = 180, TotalRuns = 9 } };
            string text = "SQ3." + Convert.ToBase64String(Encoding.UTF8.GetBytes(SaveProbe.ToJson(old)));

            Assert.AreEqual(SaveTextKind.Good, Read(text, out SaveFile file));
            Assert.AreEqual(180, file.Progress.BestDarts);
            Assert.AreEqual(DogStorySteps.Unheard, file.Progress.DogStory);
            Assert.IsFalse(file.Progress.IsModeUnlocked(GameMode.DogSled));
            foreach (Difficulty difficulty in Difficulties.Order) Assert.AreEqual(0, file.Progress.BestDogLapOn(difficulty));
        }

        // JsonUtility says nothing of a field it does not know: an older build would drop it from the account.
        // Whoever changes this list raises SaveText.Version
        [Test]
        public void WhatIsInAFile_BelongsToItsVersion()
        {
            Assert.AreEqual(4, SaveText.Version);
            Assert.AreEqual("Progress Devices Achievements Board Tapes Hints LooksStamp Looks", Names(typeof(SaveFile)));
            Assert.AreEqual("Id Runs DistanceMm Coins Paid Tricks Bears Flocks RailMm Bike", Names(typeof(DeviceCounts)));
            Assert.AreEqual("PlayerName Score Rank TimestampTicks GameMode Difficulty", Names(typeof(LeaderboardEntry)));
            Assert.AreEqual("DistanceEntries TrickScoreEntries DailyEntries", Names(typeof(LocalLeaderboardData)));
            Assert.AreEqual("BestDistance BestTrickScore BestDistanceNormal BestDistanceEasy BestDistanceHard BestDistanceExtreme BestTrickScoreNormal BestTrickScoreEasy "
                + "BestTrickScoreHard BestTrickScoreExtreme BestRescueScoreEasy BestRescueScoreNormal BestRescueScoreHard BestRescueScoreExtreme "
                + "BestRescuedEasy BestRescuedNormal BestRescuedHard BestRescuedExtreme "
                + "BestCombo TotalRuns TotalDistance TotalCoins CoinsPaid SnowBikeUnlocked NightModeUnlocked AvalancheModeUnlocked StormModeUnlocked "
                + "GoldenSasquatchUnlocked GhostModeUnlocked BeatenEasy BeatenNormal BeatenHard BeatenExtreme "
                + "BestFishGrams BestFishKind BestDarts BestToast BestShuffle "
                + "DogStory BestDogLapEasy BestDogLapNormal BestDogLapHard BestDogLapExtreme UnlockedSkins UnlockedTrails", Names(typeof(PlayerProgress)));
        }

        private static string Names(Type type) => string.Join(" ", SaveProbe.Fields(type).Select(field => field.Name));

        [Test]
        public void Looks_GoOverWhole_AndWhatIsNotPickedIsNotPickedThereEither()
        {
            var here = new Dictionary<string, int> { ["GearHatColor"] = 0, ["RiderSkin"] = 3, ["GearTop"] = 2 };
            string line = SaveLooks.Write(here);
            Assert.AreEqual("RiderSkin=3;GearTop=2;GearHatColor=0;", line);

            var there = new Dictionary<string, int> { ["GearHat"] = 4, ["GearTop"] = 1 };
            SaveLooks.Lay(line, there);
            CollectionAssert.AreEquivalent(here, there);
            Assert.AreEqual(string.Empty, SaveLooks.Write(new Dictionary<string, int>()));
        }

        [Test]
        public void OwnPicture_StaysOnItsDevice()
        {
            var mine = new Dictionary<string, int> { ["GearTop"] = 100, ["GearBase"] = 3 };
            string line = SaveLooks.Write(mine);
            StringAssert.DoesNotContain("100", line);

            var there = new Dictionary<string, int> { ["GearTop"] = 5, ["GearBase"] = 1 };
            SaveLooks.Lay(line, there);
            Assert.AreEqual(5, there["GearTop"], "a picture that is not there");
            Assert.AreEqual(3, there["GearBase"]);

            SaveLooks.Lay("GearTop=7;GearBase=8;", mine);
            Assert.AreEqual(100, mine["GearTop"], "nor is one put aside");
            Assert.AreEqual(8, mine["GearBase"]);
            SaveLooks.Lay(string.Empty, mine);
            Assert.AreEqual(100, mine["GearTop"]);
            SaveLooks.Lay("GearBase=100;GearHat=what;;=;Later=3;GearPants=1;", mine);
            Assert.IsFalse(mine.ContainsKey("GearHat"));
            Assert.IsFalse(mine.ContainsKey("Later"));
            Assert.AreEqual(1, mine["GearPants"]);

            // 100 is a colour like any other
            Assert.AreEqual("GearBoots=100;", SaveLooks.Write(new Dictionary<string, int> { ["GearBoots"] = 100 }));
        }
    }
}
