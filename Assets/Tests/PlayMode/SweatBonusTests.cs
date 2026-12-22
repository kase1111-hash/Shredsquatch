using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>Every ten kilometres of a run pay once, with a Sasquatch about or none, and are told to the HUD and the sound.</summary>
    [TestFixture]
    public class SweatBonusTests
    {
        private GameObject _gameManagerObj;
        private GameObject _bonusObj;
        private GameManager _gameManager;
        private SweatBonus _bonus;
        private readonly List<ChaseNews> _news = new List<ChaseNews>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _news.Clear();
            ChaseEvents.Happened += Hear;
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            _bonusObj = new GameObject("SweatBonus");
            _bonus = _bonusObj.AddComponent<SweatBonus>();
            yield return null;

            // With no player the run's distance is what the test says it is
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ChaseEvents.Happened -= Hear;
            Time.timeScale = 1f;
            if (_bonusObj != null) Object.Destroy(_bonusObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        private void Hear(ChaseNews news) { _news.Add(news); }

        [UnityTest]
        public IEnumerator TenKilometres_PayOnce()
        {
            _gameManager.CurrentRun.Distance = 9.99f;
            yield return null;
            Assert.AreEqual(0, _news.Count);
            Assert.AreEqual(0, _gameManager.CurrentRun.PointsFrom(ScoreSource.Sweat));

            _gameManager.CurrentRun.Distance = 10.01f;
            yield return null;
            yield return null;
            Assert.AreEqual(2000, _gameManager.CurrentRun.PointsFrom(ScoreSource.Sweat));
            Assert.AreEqual(2000, _gameManager.CurrentRun.TrickScore);
            Assert.AreEqual(0, _gameManager.CurrentRun.TrickCount, "a bonus, not a trick");
            Assert.AreEqual(1, _news.Count);
            Assert.AreEqual(ChaseMoment.SteppedUp, _news[0].Moment);
            Assert.AreEqual(2000, _news[0].Points);
        }

        [UnityTest]
        public IEnumerator AJumpOfSeveralSteps_PaysEach_AndSaysItOnce()
        {
            _gameManager.CurrentRun.Distance = 99.9f;
            yield return null;
            Assert.AreEqual(9, _bonus.StepsPassed);
            Assert.AreEqual(18000, _gameManager.CurrentRun.PointsFrom(ScoreSource.Sweat));
            Assert.AreEqual(9, _gameManager.CurrentRun.TimesFrom(ScoreSource.Sweat));
            Assert.AreEqual(1, _news.Count);
            Assert.AreEqual(18000, _news[0].Points);
        }

        [UnityTest]
        public IEnumerator PausedOrOver_PaysNothing_AndTheNextRunStartsOver()
        {
            _gameManager.PauseGame();
            _gameManager.CurrentRun.Distance = 10.5f;
            yield return null;
            Assert.AreEqual(0, _news.Count);

            _gameManager.ResumeGame();
            yield return null;
            Assert.AreEqual(1, _news.Count);

            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(0, _bonus.StepsPassed);
            Assert.AreEqual(1, _news.Count);

            _gameManager.CurrentRun.Distance = 10.5f;
            yield return null;
            Assert.AreEqual(2, _news.Count);
        }
    }
}
