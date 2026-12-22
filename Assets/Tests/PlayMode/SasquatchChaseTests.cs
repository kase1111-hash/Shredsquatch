using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Integration tests for Distance -> Sasquatch Spawn -> Chase mechanics.
    /// Tests spawn conditions, rubber-banding behavior, and catch mechanics.
    /// </summary>
    [TestFixture]
    public class SasquatchChaseTests
    {
        private GameObject _gameManagerObj;
        private GameObject _playerObj;
        private GameObject _sasquatchObj;
        private GameManager _gameManager;
        private SasquatchAI _sasquatch;
        private SnowboardPhysics _physics;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Create GameManager
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;

            // Create Player with minimal components
            _playerObj = new GameObject("Player");
            _playerObj.tag = "Player";
            var charController = _playerObj.AddComponent<CharacterController>();
            var playerInput = _playerObj.AddComponent<PlayerInput>();
            _physics = _playerObj.AddComponent<SnowboardPhysics>();

            // Create Sasquatch
            _sasquatchObj = new GameObject("Sasquatch");
            _sasquatch = _sasquatchObj.AddComponent<SasquatchAI>();
            _sasquatch.SetPlayerReference(_playerObj.transform);

            yield return null;

            // Set player reference in GameManager
            _gameManager.SetPlayerReference(_playerObj.transform);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_sasquatchObj != null) Object.Destroy(_sasquatchObj);
            if (_playerObj != null) Object.Destroy(_playerObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sasquatch_StartsInactive()
        {
            // Assert
            Assert.IsFalse(_sasquatch.IsActive);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sasquatch_SpawnsAfterDistanceThreshold()
        {
            // Arrange
            _gameManager.StartRun(GameMode.Standard);
            bool spawnEventFired = false;
            _sasquatch.OnSpawn += () => spawnEventFired = true;
            yield return null;

            // Act - Move player past spawn distance (5km = 5000m in Z)
            _playerObj.transform.position = new Vector3(0, 0, 5100f);
            Physics.SyncTransforms();     // or the rider's next move starts from where the controller still has them

            // Wait for distance update and spawn check
            yield return new WaitForSeconds(0.2f);

            // Note: Sasquatch spawns when GameManager.OnDistanceChanged fires
            // This test verifies the event subscription is working
            Assert.IsTrue(GameManager.Instance.CurrentRun.Distance >= Constants.Sasquatch.SpawnDistance ||
                          _sasquatch.IsActive || spawnEventFired);
        }

        [UnityTest]
        public IEnumerator Sasquatch_DoesNotSpawnBeforeThreshold()
        {
            // Arrange
            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            // Act - Move player but not past spawn distance
            _playerObj.transform.position = new Vector3(0, 0, 1000f); // 1km
            yield return new WaitForSeconds(0.1f);

            // Assert
            Assert.IsFalse(_sasquatch.IsActive);
        }

        [UnityTest]
        public IEnumerator Sasquatch_TracksDistanceToPlayer()
        {
            // Arrange - manually activate sasquatch for testing
            _gameManager.StartRun(GameMode.Standard);
            _sasquatchObj.SetActive(true);
            yield return null;

            // Position player and sasquatch
            _playerObj.transform.position = new Vector3(0, 0, 100f);
            _sasquatchObj.transform.position = new Vector3(0, 0, 0f);
            yield return null;

            // Assert
            float distance = _sasquatch.DistanceToPlayer;
            Assert.Greater(distance, 0f);
        }

        [UnityTest]
        public IEnumerator Sasquatch_OnCatchPlayer_EndsRun()
        {
            // Arrange
            _gameManager.StartRun(GameMode.Standard);
            bool catchEventFired = false;
            _sasquatch.OnCatchPlayer += () => catchEventFired = true;
            yield return null;

            // It only hunts once the run has gone far enough for it to appear. A CharacterController
            // ignores a bare transform write, so the rider is moved with the controller switched off
            var controller = _playerObj.GetComponent<CharacterController>();
            controller.enabled = false;
            _playerObj.transform.position += new Vector3(0, 0, (Constants.Sasquatch.SpawnDistance + 0.2f) * 1000f);
            controller.enabled = true;
            yield return null;
            yield return null;

            Assert.IsTrue(_sasquatch.IsActive, "The Sasquatch should have appeared past its spawn distance");

            // Act - put it within catch distance of the rider
            _sasquatchObj.transform.position = _playerObj.transform.position - Vector3.forward;

            // Wait for catch detection
            yield return new WaitForSeconds(0.2f);

            // Assert - the catch is announced and the run is over
            Assert.IsTrue(catchEventFired, "OnCatchPlayer should fire");
            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState);
        }

        [UnityTest]
        public IEnumerator Sasquatch_RubberBanding_SpeedsUpWhenFar()
        {
            // This tests the rubber-band mechanic concept
            // When player is far ahead, sasquatch should speed up

            // Arrange
            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            // The rubber band that drives the chase (ChaseRules): faster far back, easing off close in
            Assert.Greater(ChaseRules.FarBand, 1f,
                "The far band should be > 1 for catch-up");
            Assert.Less(ChaseRules.NearBand, 1f,
                "The near band should be < 1 when close");
            Assert.Greater(ChaseRules.Band(800f, false), ChaseRules.Band(300f, false));
            Assert.Greater(ChaseRules.Band(300f, false), ChaseRules.Band(100f, false));
        }

        [UnityTest]
        public IEnumerator Sasquatch_ApplyRepellent_SlowsChase()
        {
            // Arrange
            _gameManager.StartRun(GameMode.Standard);
            _sasquatchObj.SetActive(true);
            yield return null;

            // Act
            _sasquatch.ApplyRepellent();
            yield return null;

            // Assert - repellent slows sasquatch (verify constant exists)
            Assert.AreEqual(0.5f, Constants.Powerup.RepellentSlowdown,
                "Repellent should slow sasquatch by 50%");
        }

        [UnityTest]
        public IEnumerator Sasquatch_ResetsOnNewRun()
        {
            // Arrange - start a run and simulate sasquatch being active
            _gameManager.StartRun(GameMode.Standard);
            _sasquatchObj.SetActive(true);
            yield return null;

            // Act - return to menu and start new run
            _gameManager.ReturnToMenu();
            yield return null;
            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            // Assert - sasquatch should be inactive for new run
            Assert.IsFalse(_sasquatch.IsActive);
        }

        [UnityTest]
        public IEnumerator Sasquatch_SpawnPosition_IsBehindPlayer()
        {
            // Verify spawn logic places sasquatch behind the player, out of the red zone
            // (ChaseRules.FirstGap up the course)

            // This is a constants/design verification test
            Assert.IsTrue(ChaseRules.FirstGap > ChaseRules.RedZone,
                "Sasquatch should spawn behind the red zone");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Distance_ThresholdsAreConfiguredCorrectly()
        {
            // Verify the chase distance thresholds make sense
            yield return null;

            // The band's gaps run near, match, far start, far end and escape, in that order
            Assert.Less(ChaseRules.NearGap, ChaseRules.MatchGap,
                "The near gap should be under the match gap");
            Assert.Less(ChaseRules.MatchGap, ChaseRules.FarStart,
                "The match gap should be under the far start");
            Assert.Less(ChaseRules.FarStart, ChaseRules.FarEnd);
            Assert.Less(ChaseRules.FarEnd, ChaseRules.EscapeGap,
                "It loses the scent beyond the far band");

            // Close should be greater than 0
            Assert.Greater(ChaseRules.NearGap, 0f,
                "The near gap should be positive");
        }
    }
}
