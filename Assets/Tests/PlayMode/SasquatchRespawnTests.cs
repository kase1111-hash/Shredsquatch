using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The chase's cycle in the game: an escape pays and switches the Sasquatch off, the next one
    /// comes on behind and faster once the rider is up, nothing counts on outside a run, a stuck
    /// one is put back on the snow, and a new run starts the cycle over. No TerrainGenerator, as
    /// in SasquatchChaseTests: the ground is the raycast's (none here, so the rider's height).
    /// </summary>
    [TestFixture]
    public class SasquatchRespawnTests
    {
        private GameObject _gameManagerObj;
        private GameObject _playerObj;
        private GameObject _sasquatchObj;
        private GameManager _gameManager;
        private SasquatchAI _sasquatch;
        private readonly List<ChaseNews> _news = new List<ChaseNews>();
        private int _spawns;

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
            _playerObj.AddComponent<CrashHandler>();

            _sasquatchObj = new GameObject("Sasquatch");
            _sasquatch = _sasquatchObj.AddComponent<SasquatchAI>();
            _sasquatch.SetPlayerReference(_playerObj.transform);
            _sasquatch.OnSpawn += () => _spawns++;
            yield return null;

            _gameManager.SetPlayerReference(_playerObj.transform);
            _news.Clear();
            _spawns = 0;
            ChaseEvents.Happened += Hear;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ChaseEvents.Happened -= Hear;
            if (_sasquatchObj != null) Object.Destroy(_sasquatchObj);
            if (_playerObj != null) Object.Destroy(_playerObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        private void Hear(ChaseNews news)
        {
            _news.Add(news);
        }

        [UnityTest]
        public IEnumerator Escape_PaysAndSwitchesItOff()
        {
            yield return StartAndSpawn();
            int before = _gameManager.CurrentRun.TrickScore;

            MoveRider(1100f);
            yield return null;

            Assert.IsFalse(_sasquatch.IsActive);
            Assert.IsFalse(_sasquatchObj.activeSelf);
            Assert.AreEqual(ChasePhase.Gone, _sasquatch.Phase);
            Assert.IsTrue(_sasquatch.IsGone);
            Assert.AreEqual(1, _sasquatch.Escapes);
            Assert.AreEqual(before + ChaseRules.EscapePoints, _gameManager.CurrentRun.TrickScore);

            ChaseNews escaped = Only(ChaseMoment.Escaped);
            Assert.AreEqual(ChaseRules.EscapePoints, escaped.Points);
            Assert.AreEqual(0, escaped.Generation);
            Assert.AreEqual(1, escaped.Escapes);

            SasquatchClock clock = Object.FindAnyObjectByType<SasquatchClock>();
            Assert.IsNotNull(clock, "the clock that counts the gone spell lives on");
            Assert.IsTrue(clock.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Respawn_ComesBehindAndFaster()
        {
            yield return StartAndSpawn();
            MoveRider(1100f);
            yield return null;
            Assert.IsTrue(_sasquatch.IsGone);

            _sasquatch.TickGone(ChaseRules.RespawnMaxSeconds + 10f);
            Assert.IsTrue(_sasquatch.IsActive);
            Assert.IsTrue(_sasquatchObj.activeSelf);
            Assert.AreEqual(1, _sasquatch.Generation);
            Assert.That(_sasquatch.ChaseGap, Is.InRange(ChaseRules.RespawnMinGap, ChaseRules.RespawnMaxGap));
            Assert.AreEqual(2, _spawns, "OnSpawn fires for the next one too");
            Assert.AreEqual(1, Only(ChaseMoment.Respawned).Generation);

            yield return null;
            float km = _gameManager.CurrentRun.Distance;
            float grade = (float)CourseMap.Grade(_sasquatchObj.transform.position.z);
            Assert.AreEqual(ChaseRules.Pace(km, 1, _sasquatch.ChaseGap, false, grade), _sasquatch.ChasePace, 0.3f);
            Assert.Greater(ChaseRules.Base(km, 1), ChaseRules.Base(km, 0) * 1.049f, "the next one is faster");
        }

        [UnityTest]
        public IEnumerator OnHard_ItStartsCloser_AndTheNextRunIsItsOwnDifficultys()
        {
            yield return StartAndSpawn(Difficulty.Hard);
            yield return null;
            float km = _gameManager.CurrentRun.Distance;
            float grade = (float)CourseMap.Grade(_sasquatchObj.transform.position.z);
            Assert.AreEqual(ChaseRules.Pace(km, 0, _sasquatch.ChaseGap, false, grade, ChaseTuning.Hard), _sasquatch.ChasePace, 0.3f);
            MoveRider(1100f);
            yield return null;
            _sasquatch.TickGone(ChaseTuning.Hard.RespawnMaxSeconds + 1f);
            Assert.IsTrue(_sasquatch.IsActive);
            Assert.That(_sasquatch.ChaseGap, Is.InRange(ChaseTuning.Hard.RespawnMinGap, ChaseTuning.Hard.RespawnMaxGap));

            _gameManager.ReturnToMenu();
            _news.Clear();
            yield return null;
            yield return StartAndSpawn();
        }

        [UnityTest]
        public IEnumerator Respawn_WaitsForTheRiderToBeUp()
        {
            yield return StartAndSpawn();
            MoveRider(1100f);
            yield return null;

            // Put down through the wipeout itself (no ground here, so the tumble waits out its air hold)
            CrashHandler crash = _playerObj.GetComponent<CrashHandler>();
            Assert.IsTrue(crash.Knockdown(_playerObj.transform.position + Vector3.forward, 60f), "the knockdown should take");
            Assert.IsTrue(crash.IsDown);
            _sasquatch.TickGone(ChaseRules.RespawnMaxSeconds + 10f);
            Assert.IsTrue(_sasquatch.IsGone, "never while the rider is down");

            float waited = 0f;
            while (crash.IsDown && waited < 10f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(crash.IsDown, "the rider gets back up");
            _sasquatch.TickGone(0.1f);
            Assert.IsTrue(_sasquatch.IsActive);
        }

        [UnityTest]
        public IEnumerator Gone_DoesNotTickOutsidePlaying()
        {
            yield return StartAndSpawn();
            MoveRider(1100f);
            yield return null;

            _gameManager.PauseGame();
            _sasquatch.TickGone(500f);
            Assert.IsTrue(_sasquatch.IsGone);
            _gameManager.ResumeGame();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stuck_PutsItBackOnTheSnow()
        {
            yield return StartAndSpawn();

            // Snow for the raycast to find, a metre under the rider (10 km of plane each way)
            Vector3 rider = _playerObj.transform.position;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) ground.layer = groundLayer;
            ground.transform.position = new Vector3(rider.x, rider.y - 1f, rider.z);
            ground.transform.localScale = new Vector3(2000f, 1f, 2000f);
            yield return new WaitForFixedUpdate();

            // Hung 300 m up at a 400 m gap
            _sasquatchObj.transform.position = new Vector3(rider.x, rider.y + 300f, rider.z - 400f);
            yield return new WaitForSeconds(StuckWatch.Grace + 0.5f);

            Vector3 at = _sasquatchObj.transform.position;
            Assert.Less(Mathf.Abs(at.y - ground.transform.position.y), 1f, "back on the snow");
            Assert.GreaterOrEqual(_sasquatch.ChaseGap, StuckWatch.MinPutBackGap, "never put back on top of the rider");
            Assert.IsTrue(_sasquatch.IsActive);
            Object.Destroy(ground);
        }

        [UnityTest]
        public IEnumerator NewRun_ResetsTheCycle()
        {
            yield return StartAndSpawn();
            MoveRider(1100f);
            yield return null;
            Assert.AreEqual(1, _sasquatch.Escapes);

            _gameManager.ReturnToMenu();
            yield return null;
            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            Assert.AreEqual(0, _sasquatch.Generation);
            Assert.AreEqual(0, _sasquatch.Escapes);
            Assert.IsFalse(_sasquatch.IsActive);
            Assert.AreEqual(ChasePhase.Waiting, _sasquatch.Phase);
        }

        private IEnumerator StartAndSpawn(Difficulty difficulty = Difficulty.Normal)
        {
            _gameManager.StartRun(GameMode.Standard, difficulty);
            yield return null;

            MoveRider((ChaseRules.SpawnKm + 0.2f) * 1000f);
            yield return null;
            yield return null;
            Assert.IsTrue(_sasquatch.IsActive, "it appears past its spawn distance");
            Assert.AreEqual(ChaseTuning.For(difficulty).FirstGap, _sasquatch.ChaseGap, 1f);
            Assert.AreEqual(1, _news.Count);
            Assert.AreEqual(ChaseMoment.Spawned, _news[0].Moment);
        }

        // A CharacterController ignores a bare transform write, so the rider is moved with it off
        private void MoveRider(float metres)
        {
            var controller = _playerObj.GetComponent<CharacterController>();
            controller.enabled = false;
            _playerObj.transform.position += new Vector3(0f, 0f, metres);
            controller.enabled = true;
        }

        private ChaseNews Only(ChaseMoment moment)
        {
            ChaseNews found = default;
            int count = 0;
            foreach (ChaseNews news in _news)
            {
                if (news.Moment != moment) continue;
                found = news;
                count++;
            }
            Assert.AreEqual(1, count, "one " + moment + " news");
            return found;
        }
    }
}
