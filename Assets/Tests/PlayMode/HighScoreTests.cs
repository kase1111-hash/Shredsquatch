using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>The high scores' achievements in a run: as the points come in, wherever they come from, and for a best from before at the next start.</summary>
    [TestFixture]
    public class HighScoreTests
    {
        private static readonly string[] Keys =
        {
            "PlayerProgress", "Achievements", "LocalLeaderboard", KeptRunStore.Key, KeptRunStore.BankedKey,
            GhostTapeStore.Key, GhostTapeStore.EasyKey, GhostTapeStore.HardKey, GhostTapeStore.ExtremeKey
        };

        private readonly Dictionary<string, string> _savedPrefs = new Dictionary<string, string>();
        private readonly List<GameObject> _made = new List<GameObject>();
        private GameManager _manager;
        private AchievementManager _achievements;
        private int _unlocked;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedPrefs.Clear();
            foreach (string key in Keys)
            {
                if (PlayerPrefs.HasKey(key)) _savedPrefs[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            ControlScheme.SetTouch(false);
            _manager = Make<GameManager>("GameManager");
            _achievements = Make<AchievementManager>("AchievementManager");
            _unlocked = 0;
            _achievements.OnAchievementUnlocked += _ => _unlocked++;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            foreach (GameObject made in _made) if (made != null) Object.Destroy(made);
            _made.Clear();
            yield return null;
            foreach (string key in Keys)
            {
                if (_savedPrefs.TryGetValue(key, out string kept)) PlayerPrefs.SetString(key, kept);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        private T Make<T>(string name) where T : Component
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made.AddComponent<T>();
        }

        private bool Has(AchievementId id) => _achievements.GetAchievement(id).IsUnlocked;

        private static IEnumerator AFrameOrTwo()
        {
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheScore_UnlocksThem_AsItPassesThem()
        {
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _manager.AddBonusScore(99990);
            yield return AFrameOrTwo();
            Assert.IsFalse(Has(AchievementId.Score100K));
            Assert.AreEqual(99990f, _achievements.GetAchievement(AchievementId.Score100K).CurrentProgress, "on its way");

            // The last points can come from anything: a coin is 50
            _manager.CollectCoin();
            yield return AFrameOrTwo();
            Assert.IsTrue(Has(AchievementId.Score100K));
            Assert.AreEqual(1, _unlocked);

            // Paid while the run is paused, as a mini game does
            _manager.PauseGame();
            _manager.AddBonusScore(400000);
            yield return AFrameOrTwo();
            Assert.IsTrue(Has(AchievementId.Score500K));
            Assert.IsFalse(Has(AchievementId.Score1M));
            Assert.AreEqual(2, _unlocked);
        }

        [UnityTest]
        public IEnumerator ASkiRescuesPoints_DoNot()
        {
            _manager.StartRun(GameMode.Rescue);
            yield return null;
            _manager.AddBonusScore(2000000);
            yield return AFrameOrTwo();
            _manager.EndRun();
            _manager.StartRun(GameMode.Standard);
            yield return AFrameOrTwo();
            foreach (HighScoreAchievements.Step step in HighScoreAchievements.Steps) Assert.IsFalse(Has(step.Id), step.Name);
        }

        [UnityTest]
        public IEnumerator ABestFromBefore_IsRewardedAtTheNextStart()
        {
            _manager.Progress.BestTrickScore = 612000;
            yield return AFrameOrTwo();
            Assert.IsFalse(Has(AchievementId.Score100K), "not at the title");
            _manager.StartRun(GameMode.Storm);
            Assert.IsTrue(Has(AchievementId.Score100K) && Has(AchievementId.Score500K));
            Assert.IsFalse(Has(AchievementId.Score1M));
            Assert.AreEqual(612000f, _achievements.GetAchievement(AchievementId.Score1M).CurrentProgress);
        }

        [UnityTest]
        public IEnumerator PointsOfTheLastMoment_CountAsTheRunIsOver()
        {
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _manager.AddBonusScore(100000);
            _manager.EndRun();
            Assert.IsTrue(Has(AchievementId.Score100K));
        }

        [UnityTest]
        public IEnumerator WhileTheLastReceiptIsUp_NothingStirs()
        {
            _manager.StartRun(GameMode.Standard);
            yield return null;
            RunStats run = _manager.CurrentRun;
            run.CoinsCollected = 130;
            run.Distance = 101f;
            run.TrickScore = 100000;
            Assert.AreEqual(CoffeeSale.SoldAndDone, _manager.BuyCoffee());
            yield return AFrameOrTwo();
            Assert.IsFalse(Has(AchievementId.Score100K));

            _manager.EndRun(RunEndReason.Coffee);
            _manager.StartRun(GameMode.Standard);
            Assert.IsTrue(Has(AchievementId.Score100K), "and the next run brings what was owed");
        }
    }
}
