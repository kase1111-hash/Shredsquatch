using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The Sasquatch's breathing (its proximity loop) is loud while it closes in, and fades out
    /// once the rider has dropped into a crevasse: nothing of the chase reaches the bottom. A catch ends
    /// it for good, and after a catch it is heard to eat, once.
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
        private GameObject _audioObj;
        private GameObject _directorObj;
        private GameObject _floorObj;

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
            if (_floorObj != null) Object.Destroy(_floorObj);
            if (_directorObj != null) Object.Destroy(_directorObj);
            if (_audioObj != null) Object.Destroy(_audioObj);
            if (_sasquatchObj != null) Object.Destroy(_sasquatchObj);
            if (_playerObj != null) Object.Destroy(_playerObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Breathing_FadesOut_WhenTheRiderDropsIntoACrevasse()
        {
            Assume.That(GameSettings.SfxVolume, Is.GreaterThan(0f), "sound effects are muted in this player's settings");

            yield return BeHunted();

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

        [UnityTest]
        public IEnumerator Breathing_StopsForGood_WhenTheRiderIsCaught()
        {
            Assume.That(GameSettings.SfxVolume, Is.GreaterThan(0f), "sound effects are muted in this player's settings");

            yield return BeHunted();
            ParticleSystem trail = GiveItASnowTrail();

            _sasquatchObj.transform.position = _playerObj.transform.position - Vector3.forward * 100f;
            yield return null;
            AudioSource breath = _sasquatchObj.GetComponent<AudioSource>();
            Assert.Greater(breath.volume, 0f, "It should be heard as it closes in");

            // The catch itself used to start the breath again, at its loudest, with nothing left to stop it
            yield return BeCaught();
            for (int frame = 0; frame < 5; frame++)
            {
                Assert.AreEqual(0f, breath.volume, "Its breathing should be over with the catch");
                Assert.IsFalse(breath.isPlaying);
                Assert.IsFalse(trail.emission.enabled, "No snow flies up behind a Sasquatch at its meal");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ACatchInMidLeap_BringsItDownToTheSnow_ToEat()
        {
            yield return BeHunted();

            _floorObj = new GameObject("Snow");
            _floorObj.layer = LayerMask.NameToLayer("Ground");
            Vector3 rider = _playerObj.transform.position;
            _floorObj.transform.position = rider + Vector3.down * 0.5f;
            _floorObj.AddComponent<BoxCollider>().size = new Vector3(40f, 1f, 40f);
            Physics.SyncTransforms();

            // Dropping onto the rider from over their head, as off the edge of a cliff
            _sasquatchObj.transform.position = rider + new Vector3(0f, 2.5f, -1f);
            for (int frame = 0; frame < 10 && _gameManager.CurrentState != GameState.GameOver; frame++) yield return null;
            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState, "It should have caught the rider");
            Assert.Greater(_sasquatchObj.transform.position.y, rider.y + 1f, "in the air still");

            yield return new WaitForSeconds(CatchMeal.StartsAt);
            Assert.AreEqual(rider.y, _sasquatchObj.transform.position.y, 0.05f, "It should be on the snow to eat");
        }

        [UnityTest]
        public IEnumerator ACatch_IsFollowedByOneMeal()
        {
            yield return HearIt();
            yield return BeHunted();
            Assert.IsNull(Moment().clip, "Nothing to eat yet");

            yield return BeCaught();
            yield return new WaitForSeconds(CatchMeal.StartsAt + 0.3f);

            // The clip is what is checked, not whether it plays: a test run may have no sound device
            Assert.IsNotNull(Moment().clip, "It should be heard to eat");
            Assert.AreEqual(SoundId.SasquatchMunch.ToString(), Moment().clip.name);
            Assert.IsFalse(Moment().loop, "once");
        }

        [UnityTest]
        public IEnumerator ANewRun_TakesTheMealAway()
        {
            yield return HearIt();
            yield return BeHunted();
            yield return BeCaught();
            yield return null;

            _gameManager.StartRun(GameMode.Standard);
            yield return new WaitForSeconds(CatchMeal.StartsAt + 0.3f);

            Assert.IsNull(Moment().clip, "Nobody is eaten in a run that has just begun");
        }

        /// <summary>
        /// A run ridden far enough for the Sasquatch to appear. A CharacterController ignores a bare
        /// transform write, so the rider is moved with the controller switched off.
        /// </summary>
        private IEnumerator BeHunted()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            var controller = _playerObj.GetComponent<CharacterController>();
            controller.enabled = false;
            _playerObj.transform.position += new Vector3(0f, 0f, (Constants.Sasquatch.SpawnDistance + 0.2f) * 1000f);
            controller.enabled = true;
            yield return null;
            yield return null;
            Assert.IsTrue(_sasquatch.IsActive, "The Sasquatch should have appeared past its spawn distance");
        }

        private IEnumerator BeCaught()
        {
            _sasquatchObj.transform.position = _playerObj.transform.position - Vector3.forward;
            float waited = 0f;
            while (_gameManager.CurrentState != GameState.GameOver && waited < 1f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState, "It should have caught the rider");
        }

        /// <summary>The game's sound and its director, listening to this Sasquatch.</summary>
        private IEnumerator HearIt()
        {
            // One AudioManager at a time: one left over from another test would win
            if (AudioManager.Instance != null)
            {
                Object.Destroy(AudioManager.Instance.gameObject);
                yield return null;
            }
            if (GameAudioDirector.Instance != null)
            {
                Object.Destroy(GameAudioDirector.Instance.gameObject);
                yield return null;
            }

            _audioObj = new GameObject("AudioManager");
            _audioObj.AddComponent<AudioManager>();
            _directorObj = new GameObject("GameAudioDirector");
            var director = _directorObj.AddComponent<GameAudioDirector>();
            yield return null;
            director.SetSasquatch(_sasquatch);
        }

        /// <summary>The channel for one long sound at a time.</summary>
        private AudioSource Moment()
        {
            Transform child = _audioObj.transform.Find("Moment");
            Assert.IsNotNull(child, "AudioManager should have a source for long moments");
            return child.GetComponent<AudioSource>();
        }

        private ParticleSystem GiveItASnowTrail()
        {
            var trail = new GameObject("SnowTrail").AddComponent<ParticleSystem>();
            trail.transform.SetParent(_sasquatchObj.transform, false);
            typeof(SasquatchAI).GetField("_snowTrail", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_sasquatch, trail);
            return trail;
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
