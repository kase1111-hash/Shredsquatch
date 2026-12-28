using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The save in PlayerPrefs and in JsonUtility's words: that both keep everything of it, to the last digit.
    /// JsonUtility says nothing of what it leaves out, and a number that came back a little different would make
    /// another run on the board at every exchange.
    /// </summary>
    [TestFixture]
    public class AccountShelfTests
    {
        private static readonly string[] Texts =
        {
            "PlayerProgress", "Achievements", "LocalLeaderboard", GhostTapeStore.Key, GhostTapeStore.EasyKey, GhostTapeStore.HardKey, GhostTapeStore.ExtremeKey,
            AccountShelf.LinkKey, AccountShelf.DeviceKey
        };
        private static readonly string[] Numbers =
        {
            "HintThrowSeen", "HintDazeSeen", "HintBearSeen", "HintBeltSeen", "HintSmoothSeen", "HintSledSeen",
            "SeenBird", "SeenElk", "SeenFox", "SeenBear", "SeenRabbit", "SeenMoose", "SeenBrownOwl", "SeenSnowOwl",
            "SasquatchSkin", "BoardTrail", "RiderSkin", "RiderColor"
        };

        private sealed class NoPage : IAccountPipe
        {
            public string Note { get; set; } = string.Empty;
            public void Ready() { }
            public void Send(string text) { }
            public void Agree() { }
        }

        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();
        private readonly Dictionary<string, int> _numbers = new Dictionary<string, int>();
        private GearPrefsKeeper _gear;

        [SetUp]
        public void SetUp()
        {
            _texts.Clear();
            _numbers.Clear();
            foreach (string key in Texts)
            {
                if (PlayerPrefs.HasKey(key)) _texts[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            foreach (string key in Numbers)
            {
                if (PlayerPrefs.HasKey(key)) _numbers[key] = PlayerPrefs.GetInt(key);
                PlayerPrefs.DeleteKey(key);
            }
            _gear = new GearPrefsKeeper();
        }

        [TearDown]
        public void TearDown()
        {
            _gear.Restore();
            foreach (string key in Texts)
            {
                if (_texts.TryGetValue(key, out string text)) PlayerPrefs.SetString(key, text);
                else PlayerPrefs.DeleteKey(key);
            }
            foreach (string key in Numbers)
            {
                if (_numbers.TryGetValue(key, out int number)) PlayerPrefs.SetInt(key, number);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        [Test]
        public void Json_KeepsEverythingOfAFile()
        {
            var shelf = new AccountShelf(new NoPage());
            var random = new System.Random(11);
            for (int i = 0; i < 200; i++)
            {
                SaveFile file = SaveProbe.Random(random);
                for (int j = 0; j < 20; j++)
                {
                    file = SaveMerge.Normal(file);
                    file.Board.DistanceEntries.Add(new LeaderboardEntry
                    {
                        PlayerName = "Player \"é\"", Score = (float)(random.NextDouble() * 200.0), TimestampTicks = DateTime.Now.Ticks + random.Next(),
                        Difficulty = (Difficulty)random.Next(4)
                    });
                }
                file.Progress.BestDistanceHard = (float)(random.NextDouble() * 100.0);
                file.Devices.Add(new DeviceCounts { Id = "big", DistanceMm = 999999999999999L, Coins = int.MaxValue, Bike = true });

                string text = SaveText.Write(file, shelf.ToJson, out _, int.MaxValue);
                Assert.AreEqual(SaveTextKind.Good, SaveText.Read(text, shelf.FromJson, out SaveFile back));
                Assert.AreEqual(SaveProbe.Dump(SaveMerge.Normal(file)), SaveProbe.Dump(back));
            }
            Assert.AreEqual(SaveTextKind.Damaged, SaveText.Read("SQ" + SaveText.Version + "." + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("{\"Devices\":[}")),
                shelf.FromJson, out _));
        }

        [Test]
        public void Save_ComesBackFromPlayerPrefs_AsItWasPut()
        {
            var shelf = new AccountShelf(new NoPage());
            LocalSave save = shelf.Read();
            Assert.IsNull(save.Link);
            Assert.IsEmpty(save.Looks, "nothing is picked");

            save.Link = SaveLink.First("here");
            save.DeviceId = "here";
            save.Progress.RecordRun(new RunStats { Distance = 12.345f, CoinsCollected = 70, TrickScore = 400 }, RunEndReason.Caught, Difficulty.Hard);
            save.Achievements.Add(AchievementId.CurlingWin);
            save.Achievements.TotalRailMeters = 12.7f;
            save.Board.DistanceEntries.Add(new LeaderboardEntry { PlayerName = "Player", Score = 12.345f, Timestamp = DateTime.Now, Difficulty = Difficulty.Hard });
            save.Tapes[(int)Difficulty.Hard] = SaveProbe.Tape(500, 20);
            save.Tapes[(int)Difficulty.Extreme] = SaveProbe.Tape(300, 20);
            save.Hints.Add("HintBearSeen");
            save.Hints.Add("SeenSnowOwl");
            save.Looks["GearHatColor"] = 0;
            save.Looks["RiderSkin"] = 2;
            save.Link.Advance(save.Counts, SaveLooks.Write(save.Looks), 5);
            PlayerPrefs.SetInt("GearHat", 3);
            shelf.Keep(save);

            LocalSave back = shelf.Read();
            Assert.AreEqual(SaveProbe.Dump(save.ToFile()), SaveProbe.Dump(back.ToFile()));
            Assert.AreEqual(SaveProbe.Dump(save.Link), SaveProbe.Dump(back.Link));
            CollectionAssert.AreEquivalent(save.Looks, back.Looks);
            CollectionAssert.AreEquivalent(new[] { "HintBearSeen", "SeenSnowOwl" }, back.Hints);
            Assert.IsFalse(PlayerPrefs.HasKey("GearHat"), "not picked there, so not picked here");
            Assert.AreEqual("here", back.DeviceId);

            GearSettings.Reload();
            Assert.IsTrue(GearSettings.HasColor(GearSlot.Hat));
            Assert.AreEqual(0u, GearSettings.GetColor(GearSlot.Hat));
        }

        [Test]
        public void OnlyHints_AreWrittenAsHints()
        {
            PlayerPrefs.SetString("PlayerProgress", "{\"TotalRuns\":7}");
            var shelf = new AccountShelf(new NoPage());
            LocalSave save = shelf.Read();
            save.Hints.Add("PlayerProgress");
            save.Hints.Add("HintDazeSeen");
            shelf.Keep(save);
            Assert.AreEqual(1, PlayerPrefs.GetInt("HintDazeSeen"));
            Assert.AreEqual(7, shelf.Read().Progress.TotalRuns);
        }

        // A look that is not in the list would stay behind without a word
        [Test]
        public void EveryLook_IsAmongTheKeysThatTravel()
        {
            var before = new HashSet<string>(new AccountShelf(new NoPage()).Read().Looks.Keys);
            Assert.IsEmpty(before);
            GearSettings.Top = BoardTop.Pines;
            GearSettings.Base = BoardBase.Dots;
            GearSettings.Hat = HatStyle.Bobble;
            GearSettings.Jacket = JacketStyle.Puffer;
            GearSettings.Pants = PantsStyle.Cargo;
            GearSettings.Ride = RideKind.SnowBike;
            GearSettings.Goggles = GoggleStyle.Retro;
            GearSettings.Gloves = GloveStyle.Gauntlets;
            GearSettings.Hair = HairStyle.Pigtails;
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot))) GearSettings.SetColor(slot, 0x102030u + (uint)slot);

            Dictionary<string, int> looks = new AccountShelf(new NoPage()).Read().Looks;
            Assert.AreEqual(9 + Enum.GetValues(typeof(GearSlot)).Length, looks.Count);
            Assert.AreEqual((int)BoardTop.Pines, looks["GearTop"]);
            Assert.AreEqual((int)BoardBase.Dots, looks["GearBase"]);
            Assert.AreEqual((int)RideKind.SnowBike, looks["GearRide"]);
            Assert.AreEqual((int)HairStyle.Pigtails, looks["GearHair"]);
            CollectionAssert.IsSubsetOf(new[] { "SasquatchSkin", "BoardTrail", "RiderSkin", "RiderColor" }, SaveLooks.Keys);
            Assert.AreEqual(looks.Count + 4, SaveLooks.Keys.Length);
        }

        [Test]
        public void SaveThatCannotBeRead_IsNothing_AndIsNotTouched()
        {
            PlayerPrefs.SetString("PlayerProgress", "{\"TotalRuns\":");
            PlayerPrefs.SetString(AccountShelf.LinkKey, "what");
            LocalSave save = new AccountShelf(new NoPage()).Read();
            Assert.AreEqual(0, save.Progress.TotalRuns);
            Assert.IsNull(save.Link);
            Assert.AreEqual("{\"TotalRuns\":", PlayerPrefs.GetString("PlayerProgress"));
        }
    }
}
