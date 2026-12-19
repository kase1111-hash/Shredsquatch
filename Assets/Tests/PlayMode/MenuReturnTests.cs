using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Going back to the title puts the rider back on the start line the way a run start does,
    /// without starting a run and without recording the finished one a second time.
    /// </summary>
    [TestFixture]
    public class MenuReturnTests
    {
        private GameObject _gameManagerObj;
        private GameObject _playerObj;
        private GameManager _gameManager;
        private PlayerController _player;

        private int _runsStarted;
        private int _runsRecorded;
        private int _menuReturns;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;

            _playerObj = new GameObject("Player");
            _playerObj.tag = "Player";
            _playerObj.AddComponent<CharacterController>();
            _playerObj.AddComponent<PlayerInput>();
            _playerObj.AddComponent<SnowboardPhysics>();
            _playerObj.AddComponent<JumpController>();
            _playerObj.AddComponent<CrashHandler>();
            _player = _playerObj.AddComponent<PlayerController>();
            yield return null;

            _gameManager.SetPlayerReference(_playerObj.transform);

            _runsStarted = 0;
            _runsRecorded = 0;
            _menuReturns = 0;
            _gameManager.OnRunStarted += () => _runsStarted++;
            _gameManager.OnRunRecorded += () => _runsRecorded++;
            _gameManager.OnReturnedToMenu += () => _menuReturns++;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_playerObj != null) Object.Destroy(_playerObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        /// <summary>Ride far enough down the mountain for the run to be worth recording.</summary>
        private IEnumerator RideDownhill()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            _player.TeleportTo(_player.SpawnPosition + new Vector3(15f, 0f, 400f), Quaternion.Euler(0f, 35f, 0f));
            yield return null;

            Assert.Greater(_gameManager.CurrentRun.Distance, 0.3f, "the run should have measured the descent");
        }

        private void AssertOnTheStartLine()
        {
            Assert.Less(Vector3.Distance(_player.SpawnPosition, _playerObj.transform.position), 0.01f,
                "the rider should be back at the spawn point");
            Assert.Less(Quaternion.Angle(_player.SpawnRotation, _playerObj.transform.rotation), 0.1f,
                "the rider should face the way a run starts");
        }

        [UnityTest]
        public IEnumerator ReturnToMenu_FromTheResults_PutsTheRiderBackOnTheStartLine()
        {
            yield return RideDownhill();
            _gameManager.EndRun(RunEndReason.Quit);
            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState);
            Assert.AreEqual(1, _runsRecorded);
            float distance = _gameManager.CurrentRun.Distance;

            _gameManager.ReturnToMenu();

            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            Assert.AreEqual(1, _menuReturns);
            AssertOnTheStartLine();

            // It was not a run start, and the finished run was not recorded again
            Assert.AreEqual(1, _runsStarted);
            Assert.AreEqual(1, _runsRecorded);
            Assert.AreEqual(distance, _gameManager.CurrentRun.Distance, "the last run's stats are left alone");
        }

        [UnityTest]
        public IEnumerator ReturnToMenu_FromPause_RecordsTheRunOnce()
        {
            yield return RideDownhill();
            _gameManager.PauseGame();
            Assert.AreEqual(0, _runsRecorded);

            _gameManager.ReturnToMenu();

            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale, "leaving the pause menu unfreezes time");
            Assert.AreEqual(1, _runsRecorded, "quitting from the pause menu banks the run");
            Assert.AreEqual(1, _runsStarted);
            AssertOnTheStartLine();

            // Asking again changes nothing more
            _gameManager.ReturnToMenu();
            Assert.AreEqual(1, _runsRecorded);
            Assert.AreEqual(1, _runsStarted);
            AssertOnTheStartLine();
        }

        [UnityTest]
        public IEnumerator NextRun_AfterTheMenu_StartsFromTheStartLine()
        {
            yield return RideDownhill();
            _gameManager.EndRun(RunEndReason.Quit);
            _gameManager.ReturnToMenu();
            yield return null;

            _gameManager.StartRun(GameMode.Standard);

            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(2, _runsStarted);
            Assert.AreEqual(0f, _gameManager.CurrentRun.Distance);
            AssertOnTheStartLine();
        }
    }
}
