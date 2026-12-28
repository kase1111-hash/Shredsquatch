using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Progression;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The page hands the game the account's save while it is running: the title takes it over whole and quietly,
    /// a run is left alone, and what was ridden here goes back.
    /// </summary>
    [TestFixture]
    public class AccountSaveTests
    {
        private static readonly string[] Texts =
        {
            "PlayerProgress", "Achievements", "LocalLeaderboard", GhostTapeStore.Key, GhostTapeStore.EasyKey, GhostTapeStore.HardKey, GhostTapeStore.ExtremeKey,
            AccountShelf.LinkKey, AccountShelf.DeviceKey, KeptRunStore.Key, KeptRunStore.BankedKey
        };
        private static readonly string[] Hints = { "HintThrowSeen", "HintDazeSeen", "HintBearSeen", "HintBeltSeen", "HintSmoothSeen", "HintSledSeen",
            "SeenBird", "SeenElk", "SeenFox", "SeenBear", "SeenRabbit", "SeenMoose", "SeenBrownOwl", "SeenSnowOwl" };

        /// <summary>A page with an account.</summary>
        private sealed class Page : IAccountPipe
        {
            public readonly List<string> Sent = new List<string>();
            public int Readied;
            public string Note { get; set; } = string.Empty;
            public void Ready() => Readied++;
            public void Send(string text) => Sent.Add(text);
            public int Agreed;
            public void Agree() => Agreed++;
        }

        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();
        private readonly Dictionary<string, int> _numbers = new Dictionary<string, int>();
        private readonly List<GameObject> _made = new List<GameObject>();
        private Page _page;
        private GameManager _game;
        private AchievementManager _achievements;
        private LeaderboardManager _board;

        private static IEnumerable<string> Numbers()
        {
            foreach (string key in SaveLooks.Keys) yield return key;
            foreach (string key in Hints) yield return key;
        }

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
            foreach (string key in Numbers())
            {
                if (PlayerPrefs.HasKey(key)) _numbers[key] = PlayerPrefs.GetInt(key);
                PlayerPrefs.DeleteKey(key);
            }
            GameSettings.Reload();
            GearSettings.Reload();
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject obj in _made)
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            _made.Clear();
            Time.timeScale = 1f;
            KeptRunStore.Enabled = false;
            KeptRunStore.HasPage = false;
            KeptRunStore.PageText = string.Empty;

            foreach (string key in Texts)
            {
                if (_texts.TryGetValue(key, out string text)) PlayerPrefs.SetString(key, text);
                else PlayerPrefs.DeleteKey(key);
            }
            foreach (string key in Numbers())
            {
                if (_numbers.TryGetValue(key, out int number)) PlayerPrefs.SetInt(key, number);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
            GameSettings.Reload();
            GearSettings.Reload();
        }

        // What this browser has is put into PlayerPrefs before
        private void StartGame()
        {
            _game = Add<GameManager>();
            _achievements = Add<AchievementManager>();
            _board = Add<LeaderboardManager>();
            _page = new Page();
            _made.Add(AccountSave.Make(_page).gameObject);
        }

        private T Add<T>() where T : Component
        {
            var obj = new GameObject(typeof(T).Name);
            _made.Add(obj);
            return obj.AddComponent<T>();
        }

        // As the page does it
        private static void Tell(string text) => GameObject.Find(AccountSave.ObjectName).SendMessage("Take", text);

        private IEnumerator UntilSent(int count)
        {
            float start = Time.realtimeSinceStartup;
            while (_page.Sent.Count < count && Time.realtimeSinceStartup - start < 6f) yield return null;
            Assert.AreEqual(count, _page.Sent.Count, "texts sent");
        }

        private static SaveFile Read(string text)
        {
            Assert.AreEqual(SaveTextKind.Good, SaveText.Read(text, JsonUtility.FromJson<SaveFile>, out SaveFile file));
            return file;
        }

        /// <summary>What another device has put into the account.</summary>
        private static string Other(out string tape)
        {
            var recorder = new GhostRecorder();
            for (int i = 1; i <= 600; i++) recorder.Add(i * 0.1, i * 2.0);
            tape = Convert.ToBase64String(GhostCodec.Encode(recorder.Finish(GameMode.Standard)));
            var file = new SaveFile
            {
                Progress = { BestDistance = 16f, BestDistanceEasy = 16f, NightModeUnlocked = true, AvalancheModeUnlocked = true },
                Devices =
                {
                    new DeviceCounts
                    {
                        Id = "other", Runs = 9, DistanceMm = 42500000, Coins = 1700, Paid = 1100, Bike = true, Tricks = 60, Bears = 1, Flocks = 2, RailMm = 5000
                    }
                },
                Achievements = { (int)AchievementId.FirstRun, (int)AchievementId.Distance10K },
                LooksStamp = 5,
                Looks = "RiderSkin=2;GearHat=3;GearRide=1;GearHatColor=0;"
            };
            file.Board.DistanceEntries.Add(new LeaderboardEntry { PlayerName = "Player", Score = 16f, TimestampTicks = 640000000000000001L, Difficulty = Difficulty.Easy });
            file.Tapes[(int)Difficulty.Easy] = tape;
            return SaveText.Write(file, JsonUtility.ToJson, out _);
        }

        [UnityTest]
        public IEnumerator AccountsSave_IsTakenOverAtTheTitle_Quietly()
        {
            var mine = new PlayerProgress { BestDistance = 3f, BestDistanceNormal = 3f, TotalRuns = 2, TotalDistance = 5f, TotalCoins = 40 };
            PlayerPrefs.SetString("PlayerProgress", JsonUtility.ToJson(mine));
            PlayerPrefs.SetString("Achievements", JsonUtility.ToJson(new AchievementSaveData { TotalTricksLanded = 45, UnlockedIdValues = { (int)AchievementId.FoxSpotter } }));
            StartGame();
            int told = 0, heard = 0;
            bool bikeKnown = false;
            _game.OnProgressReplaced += () => told++;
            _achievements.OnAchievementUnlocked += _ => heard++;
            Action gear = () => bikeKnown = _game.Progress.SnowBikeUnlocked;
            GearSettings.Changed += gear;
            Assert.IsNull(_game.BestTapeFor(Difficulty.Easy));
            yield return null;
            Assert.AreEqual(1, _page.Readied);
            Assert.IsEmpty(_page.Sent);

            Tell(Other(out string tape));
            yield return null;
            yield return null;
            GearSettings.Changed -= gear;

            PlayerProgress progress = _game.Progress;
            Assert.AreEqual(11, progress.TotalRuns);
            Assert.AreEqual(47.5f, progress.TotalDistance);
            Assert.AreEqual(640, progress.Purse);
            Assert.AreEqual(16f, progress.BestDistance);
            Assert.AreEqual(3f, progress.BestDistanceOn(Difficulty.Normal));
            Assert.IsTrue(progress.IsModeUnlocked(GameMode.Avalanche));
            Assert.IsTrue(progress.SnowBikeUnlocked);
            Assert.AreEqual(1, told, "the title is told once");

            Assert.IsTrue(_achievements.GetAchievement(AchievementId.Distance10K).IsUnlocked, "the other's");
            Assert.IsTrue(_achievements.GetAchievement(AchievementId.FoxSpotter).IsUnlocked, "this one's");
            Assert.IsTrue(_achievements.GetAchievement(AchievementId.TrickNovice).IsUnlocked, "105 tricks between them");
            Assert.AreEqual(0, heard, "nobody is shown what was earned some other time");

            Assert.AreEqual(1, _board.GetTopEntries(LeaderboardType.Distance, 5, Difficulty.Easy).Count);
            Assert.AreEqual(60.0, _game.BestTapeFor(Difficulty.Easy).Seconds, 0.01);
            Assert.AreEqual(tape, PlayerPrefs.GetString(GhostTapeStore.EasyKey));

            Assert.AreEqual((RiderSkinType)2, GameSettings.RiderSkin);
            Assert.AreEqual((HatStyle)3, GearSettings.Hat);
            Assert.AreEqual(RideKind.SnowBike, GearSettings.Ride);
            Assert.IsTrue(GearSettings.HasColor(GearSlot.Hat));
            Assert.IsFalse(GearSettings.HasColor(GearSlot.Boots));
            Assert.IsTrue(bikeKnown, "whoever puts the rider on the bike is told once it is known to be owned");

            // And this browser's part goes to the account
            yield return UntilSent(1);
            SaveFile sent = Read(_page.Sent[0]);
            Assert.AreEqual(2, sent.Devices.Count);
            Assert.AreEqual(11, DeviceCounts.Sum(sent.Devices).Runs);
            CollectionAssert.Contains(sent.Achievements, (int)AchievementId.TrickNovice);

            // It comes round again, as a page tells of every change, and nothing counts twice
            Assert.AreEqual(0, _page.Agreed);
            Tell(_page.Sent[0]);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(1, _page.Sent.Count);
            Assert.AreEqual(1, _page.Agreed, "the page can say it is saved");
            Assert.AreEqual(1, told);
            Assert.AreEqual(11, _game.Progress.TotalRuns);
        }

        [UnityTest]
        public IEnumerator Run_IsLeftAlone_AndCountsBesideWhatCameIn()
        {
            StartGame();
            yield return null;
            _game.StartRun();
            Tell(Other(out _));
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.AreEqual(0, _game.Progress.TotalRuns, "not under the rider");
            Assert.IsEmpty(_page.Sent, "there is nothing here that the account has not");
            _achievements.TryUnlock(AchievementId.CloseCall);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsEmpty(_page.Sent, "nothing is put together while riding");

            _game.CurrentRun.Distance = 2f;
            _game.CurrentRun.CoinsCollected = 30;
            _game.EndRun(RunEndReason.Caught);
            yield return null;
            Assert.AreEqual(1, _game.Progress.TotalRuns, "the results are this run's");
            yield return UntilSent(1);
            SaveFile sent = Read(_page.Sent[0]);
            Assert.AreEqual(10, DeviceCounts.Sum(sent.Devices).Runs, "what is sent has both");
            CollectionAssert.Contains(sent.Achievements, (int)AchievementId.CloseCall);

            _game.ReturnToMenu();
            yield return null;
            yield return null;
            Assert.AreEqual(10, _game.Progress.TotalRuns);
            Assert.AreEqual(44.5f, _game.Progress.TotalDistance);
            Assert.AreEqual(630, _game.Progress.Purse);
            Assert.AreEqual(1, _board.GetTopEntries(LeaderboardType.Distance).Count, "this run on Normal's board");
        }

        [UnityTest]
        public IEnumerator FinishedRunTheBrowserLost_ButTheAccountAndThePageHave_CountsOnce()
        {
            KeptRunStore.Enabled = true;
            KeptRunStore.HasPage = true;
            PlayerPrefs.SetString("PlayerProgress", JsonUtility.ToJson(new PlayerProgress { TotalRuns = 3, TotalCoins = 100, TotalDistance = 6f }));
            StartGame();
            yield return null;
            Tell(string.Empty);
            yield return UntilSent(1);
            var file = new Dictionary<string, string>();
            foreach (string key in Texts)
            {
                if (PlayerPrefs.HasKey(key)) file[key] = PlayerPrefs.GetString(key);
            }

            _game.StartRun();
            _game.CurrentRun.Distance = 2f;
            _game.CurrentRun.CoinsCollected = 30;
            _game.EndRun(RunEndReason.Caught);
            yield return UntilSent(2);
            string account = _page.Sent[1], note = _page.Note;
            Assert.AreEqual(4, DeviceCounts.Sum(Read(account).Devices).Runs);
            Assert.IsNotEmpty(KeptRunStore.PageText);
            foreach (GameObject obj in _made) Object.DestroyImmediate(obj);
            _made.Clear();

            // The page closed before the browser had written its file, and the account answers before anything else
            foreach (string key in Texts)
            {
                if (file.TryGetValue(key, out string text)) PlayerPrefs.SetString(key, text);
                else PlayerPrefs.DeleteKey(key);
            }
            StartGame();
            _page.Note = note;
            Tell(account);
            for (int i = 0; i < 8; i++) yield return null;
            Assert.AreEqual(4, _game.Progress.TotalRuns);
            Assert.AreEqual(130, _game.Progress.TotalCoins);
            Assert.AreEqual(8f, _game.Progress.TotalDistance, 1e-4f);
            Assert.AreEqual(1, _board.GetTopEntries(LeaderboardType.Distance).Count, "one line on the board");
            yield return new WaitForSecondsRealtime(1.5f);
            foreach (string sent in _page.Sent) Assert.AreEqual(4, DeviceCounts.Sum(Read(sent).Devices).Runs);
        }

        [UnityTest]
        public IEnumerator CutOffRun_BringsItsTricks_AndTheBikesMedal()
        {
            PlayerPrefs.SetString("Achievements", JsonUtility.ToJson(new AchievementSaveData { TotalTricksLanded = 40 }));
            PlayerPrefs.SetString("PlayerProgress", JsonUtility.ToJson(new PlayerProgress { TotalRuns = 1, SnowBikeUnlocked = true }));
            KeptRunStore.Enabled = true;
            KeptRunStore.Write(new KeptRun
            {
                RunId = "cut off", Serial = 9, Metres = 2000.0, CourseZ = 2000.0, LifeTricks = 45,
                Stats = new RunStats { Distance = 2f, TrickCount = 8 }
            });
            StartGame();
            for (int i = 0; i < 8; i++) yield return null;
            _game.BankCutOffRun();
            Assert.AreEqual(2, _game.Progress.TotalRuns);
            Assert.AreEqual(45, JsonUtility.FromJson<AchievementSaveData>(PlayerPrefs.GetString("Achievements")).TotalTricksLanded);
            Assert.IsTrue(_achievements.GetAchievement(AchievementId.SnowBike).IsUnlocked);
        }

        [UnityTest]
        public IEnumerator FindingTheHiker_IsShownOnce_Saved_AndSentToTheAccount()
        {
            StartGame();
            yield return null;
            Achievement achievement = _achievements.GetAchievement(AchievementId.NotWaldo);
            Assert.AreEqual("You're not Waldo!", achievement.Name);
            Assert.AreEqual("Tag the hiker in red and white stripes", achievement.Description);
            Assert.IsFalse(achievement.IsUnlocked);

            var shown = new List<AchievementId>();
            _achievements.OnAchievementUnlocked += unlocked => shown.Add(unlocked.Id);
            HikerEvents.RaiseTagged();
            HikerEvents.RaiseTagged();
            CollectionAssert.AreEqual(new[] { AchievementId.NotWaldo }, shown, "one toast");
            CollectionAssert.Contains(JsonUtility.FromJson<AchievementSaveData>(PlayerPrefs.GetString("Achievements")).UnlockedIdValues, 28);

            Tell(string.Empty);
            yield return UntilSent(1);
            CollectionAssert.Contains(Read(_page.Sent[0]).Achievements, 28);
        }

        [UnityTest]
        public IEnumerator PageThatHearsLate_IsAnswered_EvenDuringARun()
        {
            PlayerPrefs.SetString("PlayerProgress", JsonUtility.ToJson(new PlayerProgress { TotalRuns = 4, TotalDistance = 8f }));
            StartGame();
            yield return null;
            _game.StartRun();
            Tell(string.Empty);
            yield return UntilSent(1);
            Assert.AreEqual(GameState.Playing, _game.CurrentState);
            Assert.AreEqual(4, DeviceCounts.Sum(Read(_page.Sent[0]).Devices).Runs);
        }

        [UnityTest]
        public IEnumerator PageThatIsHidden_GetsWhatWaits_AtOnce()
        {
            StartGame();
            yield return null;
            var account = GameObject.Find(AccountSave.ObjectName);
            account.SendMessage("Hidden");
            Assert.IsEmpty(_page.Sent, "it has not said what the account holds");

            Tell(string.Empty);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsEmpty(_page.Sent, "a new player has nothing to save");

            _game.StartRun();
            _game.CurrentRun.Distance = 1f;
            _game.EndRun(RunEndReason.Caught);
            account.SendMessage("Hidden");
            Assert.AreEqual(1, _page.Sent.Count);
            Assert.AreEqual(1, DeviceCounts.Sum(Read(_page.Sent[0]).Devices).Runs);
            account.SendMessage("Hidden");
            Assert.AreEqual(1, _page.Sent.Count);
        }

        [UnityTest]
        public IEnumerator PageWithoutAnAccount_ChangesNothing()
        {
            StartGame();
            yield return null;
            _game.StartRun();
            _game.CurrentRun.Distance = 1f;
            _game.EndRun(RunEndReason.Caught);
            GearSettings.Hat = HatStyle.Helmet;
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsEmpty(_page.Sent);
            Assert.IsFalse(PlayerPrefs.HasKey(AccountShelf.LinkKey));
        }
    }
}
