using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;
using Shredsquatch.Progression;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A run and its mini games, as the game keeps them: paused for one, noted at the first thing that counts, paid for
    /// once, and played once to its place; and the snow gauntlet, which pays in the middle of the ride. No game is
    /// drawn or played here, only told of.
    /// </summary>
    [TestFixture]
    public class MiniGameRunTests
    {
        private static readonly string[] Keys = { "PlayerProgress", "Achievements" };

        private readonly Dictionary<string, string> _savedPrefs = new Dictionary<string, string>();
        private readonly List<GameObject> _made = new List<GameObject>();
        private GameManager _manager;
        private AchievementManager _achievements;
        private int _noted, _finished, _gauntlets;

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
            _noted = _finished = _gauntlets = 0;
            _manager.OnMiniGameNoted += _ => _noted++;
            _manager.OnMiniGameFinished += _ => _finished++;
            _manager.OnYukigassenFinished += _ => _gauntlets++;
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            for (int i = _made.Count - 1; i >= 0; i--) if (_made[i] != null) Object.Destroy(_made[i]);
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

        private static MiniGameResult Of(MiniGameKind kind, MiniGameOutcome outcome, int score)
        {
            return new MiniGameResult { Kind = kind, Outcome = outcome, Score = score };
        }

        [UnityTest]
        public IEnumerator AGame_PausesTheRun_PaysOnce_AndIsPlayedOnceToItsPlace()
        {
            Assert.IsFalse(_manager.StartMiniGame(MiniGameKind.Curling, 0, 0), "that one has a call of its own");
            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.Darts, 0, 0));
            Assert.AreEqual(GameState.Paused, _manager.CurrentState);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(MiniGameKind.Darts, _manager.AtGame);
            Assert.IsFalse(_manager.AtCurling);

            MiniGameResult won = Of(MiniGameKind.Darts, MiniGameOutcome.Won, 301);
            Assert.IsFalse(_manager.FinishMiniGame(Of(MiniGameKind.Shuffleboard, MiniGameOutcome.Won, 9)), "not the one that is on");
            int coins = _manager.CurrentRun.CoinsCollected;
            Assert.IsTrue(_manager.FinishMiniGame(won), "the best yet");
            Assert.IsFalse(_manager.FinishMiniGame(won), "once");
            Assert.AreEqual(MiniGamePay.Points(MiniGameOutcome.Won), _manager.CurrentRun.PointsFrom(ScoreSource.Darts));
            Assert.AreEqual(1, _manager.CurrentRun.TimesFrom(ScoreSource.Darts));
            Assert.AreEqual(coins + MiniGamePay.Coins(MiniGameOutcome.Won), _manager.CurrentRun.CoinsCollected);
            Assert.AreEqual(1, _manager.CurrentRun.MiniGameWins);
            Assert.AreEqual(301, _manager.Progress.BestDarts);
            Assert.AreEqual(1, _finished);

            // Another at the same stop, without the run going on in between
            Assert.IsFalse(_manager.StartMiniGame(MiniGameKind.Darts, 0, 0), "played here");
            Assert.AreEqual(MiniGameKind.Darts, _manager.AtGame);
            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.Marshmallow, 0, 0));
            Assert.IsFalse(Has(AchievementId.HouseChampion));
            _manager.FinishMiniGame(Of(MiniGameKind.Marshmallow, MiniGameOutcome.Won, 27));
            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.Shuffleboard, 0, 0));
            _manager.FinishMiniGame(Of(MiniGameKind.Shuffleboard, MiniGameOutcome.Won, 11));
            Assert.IsTrue(Has(AchievementId.HouseChampion));

            _manager.ResumeGame();
            Assert.AreEqual(MiniGameKind.None, _manager.AtGame);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.Darts, 1, 0), "the next lodge has them all again");
            _manager.ResumeGame();
            yield return null;
        }

        [UnityTest]
        public IEnumerator AFishThatWasLanded_StaysLanded_WhenTheGameIsLeft()
        {
            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.IceFishing, 0, 0));
            _manager.ResumeGame();
            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.IceFishing, 0, 0), "nothing had counted yet");

            _manager.NoteMiniGame(new MiniGameResult { Kind = MiniGameKind.IceFishing, Score = 6400, BestGrams = 5200, BestKind = 3 });
            int score = _manager.CurrentRun.TrickScore;
            Assert.AreEqual(1, _noted);
            Assert.IsTrue(Has(AchievementId.GoneFishing));
            _manager.ResumeGame();
            Assert.AreEqual(score, _manager.CurrentRun.TrickScore, "leaving pays nothing");
            Assert.AreEqual(5200, _manager.CurrentRun.BiggestFish);
            Assert.AreEqual(5200, _manager.Progress.BestFishGrams);
            Assert.AreEqual(3, _manager.Progress.BestFishKind);
            Assert.IsFalse(_manager.StartMiniGame(MiniGameKind.IceFishing, 0, 0), "this lake has been fished on");

            _manager.StartRun(GameMode.Standard);
            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.IceFishing, 0, 0), "a new run, a new lake");
            Assert.AreEqual(0, _manager.CurrentRun.BiggestFish);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ARecordFish_IsTheBestYet_ThoughItWasKeptAsItWasLanded()
        {
            MiniGameResult Fish(int grams) => new MiniGameResult { Kind = MiniGameKind.IceFishing, Outcome = MiniGameOutcome.Won, Score = grams, BestGrams = grams, BestKind = 2 };

            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.IceFishing, 0, 0));
            _manager.NoteMiniGame(Fish(3000));
            Assert.IsTrue(_manager.FinishMiniGame(Fish(3000)), "the first");
            _manager.ResumeGame();

            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.IceFishing, 1, 0), "the next lake");
            _manager.NoteMiniGame(Fish(2000));
            Assert.IsFalse(_manager.FinishMiniGame(Fish(2000)), "a smaller one");
            _manager.ResumeGame();

            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.IceFishing, 2, 0));
            _manager.NoteMiniGame(Fish(1000));
            _manager.NoteMiniGame(Fish(4000));
            Assert.IsTrue(_manager.FinishMiniGame(Fish(4000)), "the heaviest yet");
            Assert.AreEqual(4000, _manager.Progress.BestFishGrams);
            _manager.ResumeGame();
            yield return null;
        }

        [UnityTest]
        public IEnumerator AGauntlet_PaysOnceToARiver_WhileItIsRidden()
        {
            long river = YukigassenPay.River(0, 0);
            Assert.IsTrue(_manager.FinishYukigassen(river, new YukigassenScore(3, 1)));
            Assert.IsFalse(_manager.FinishYukigassen(river, new YukigassenScore(9, 0)), "once");
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.AreEqual(1500, _manager.CurrentRun.PointsFrom(ScoreSource.SnowGauntlet));
            Assert.AreEqual((1, 1, 1), (_manager.CurrentRun.GauntletGames, _manager.CurrentRun.GauntletWins, _manager.CurrentRun.GauntletTaken));
            Assert.IsTrue(Has(AchievementId.SnowGauntlet));

            _manager.PauseGame();
            Assert.IsFalse(_manager.FinishYukigassen(YukigassenPay.River(1, 0), new YukigassenScore(0, 2)), "nobody is riding");
            _manager.ResumeGame();
            Assert.IsTrue(_manager.FinishYukigassen(YukigassenPay.River(1, 0), new YukigassenScore(0, 2)));
            Assert.AreEqual((2, 1, 3), (_manager.CurrentRun.GauntletGames, _manager.CurrentRun.GauntletWins, _manager.CurrentRun.GauntletTaken));
            Assert.AreEqual(2, _gauntlets);

            // The tunnel and the second rail are told of the same way
            RideFeats.Raise(RideFeat.UnderTheIce);
            RideFeats.Raise(RideFeat.SecondRail);
            Assert.IsTrue(Has(AchievementId.UnderTheIce));
            Assert.IsTrue(Has(AchievementId.SecondRail));
            yield return null;
        }
    }
}
