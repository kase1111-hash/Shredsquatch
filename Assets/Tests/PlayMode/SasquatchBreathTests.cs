using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The Sasquatch's breathing (its proximity loop) is loud while it closes in, and fades out
    /// once the rider has dropped into a crevasse: nothing of the chase reaches the bottom.
    /// </summary>
    [TestFixture]
    public class SasquatchBreathTests
    {
        private GameObject _gameManagerObj;
        private GameObject _playerObj;
        private GameObject _sasquatchObj;
        private GameManager _gameManager;
        private SasquatchAI _sasquatch;
        private CrevasseWatcher _crevasse;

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
            _crevasse = _playerObj.AddComponent<CrevasseWatcher>();

            _sasquatchObj = new GameObject("Sasquatch");
            _sasquatch = _sasquatchObj.AddComponent<SasquatchAI>();
            _sasquatch.SetPlayerReference(_playerObj.transform);
            yield return null;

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
        public IEnumerator Breathing_FadesOut_WhenTheRiderDropsIntoACrevasse()
        {
            Assume.That(GameSettings.SfxVolume, Is.GreaterThan(0f), "sound effects are muted in this player's settings");

            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            // It only hunts once the run has gone far enough for it to appear. A CharacterController
            // ignores a bare transform write, so the rider is moved with the controller switched off
            var controller = _playerObj.GetComponent<CharacterController>();
            controller.enabled = false;
            _playerObj.transform.position += new Vector3(0f, 0f, (Constants.Sasquatch.SpawnDistance + 0.2f) * 1000f);
            controller.enabled = true;
            yield return null;
            yield return null;
            Assert.IsTrue(_sasquatch.IsActive, "The Sasquatch should have appeared past its spawn distance");

            // 100 m behind the rider its breathing is loud
            _sasquatchObj.transform.position = _playerObj.transform.position - Vector3.forward * 100f;
            yield return null;
            AudioSource breath = _sasquatchObj.GetComponent<AudioSource>();
            Assert.IsNotNull(breath, "The Sasquatch should have its proximity loop");
            // Loud for this player's sound-effects setting (it scales the loop)
            Assert.Greater(breath.volume, 0.3f * GameSettings.SfxVolume, "It should be breathing down the rider's neck");

            // The rider drops into a crevasse; the Sasquatch is still close behind
            SetFalling(_crevasse);
            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(_crevasse.IsFalling);
            Assert.Less(_sasquatch.DistanceToPlayer, 300f, "It should still be in earshot");
            Assert.AreEqual(0f, breath.volume, "Its breathing should have faded out down the crevasse");
        }

        /// <summary>
        /// Put the rider into the fall. A real drop needs the glacier 9 km down a generated slope,
        /// so the watcher's state is set directly, through its private setter.
        /// </summary>
        private static void SetFalling(CrevasseWatcher watcher)
        {
            PropertyInfo falling = typeof(CrevasseWatcher).GetProperty(nameof(CrevasseWatcher.IsFalling));
            falling.GetSetMethod(true).Invoke(watcher, new object[] { true });
        }
    }
}
