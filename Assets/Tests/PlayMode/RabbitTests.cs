using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The rabbits in a code-built world: a game in a Standard run, a bare rider object the test
    /// moves by hand, and the wildlife director with natural spawning off, so the only rabbits are
    /// the scripted ones. Level snow at height 0 unless a test makes the mountain; no camera
    /// unless a test makes one (nothing is in sight). Frames are a sixtieth of a second.
    /// </summary>
    [TestFixture]
    public class RabbitTests
    {
        private const float Frame = 1f / 60f;

        private GameObject _gameObj;
        private GameObject _rider;
        private GameObject _wildlifeObj;
        private GameObject _terrainObj;
        private GameObject _cameraObj;
        private GameManager _game;
        private WildlifeDirector _wildlife;
        private float _savedTimeScale;
        private float _savedCaptureDeltaTime;
        private int _payouts;
        private readonly List<WildlifeNews> _news = new List<WildlifeNews>();
        private readonly List<RabbitActor> _out = new List<RabbitActor>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedTimeScale = Time.timeScale;
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.timeScale = 1f;
            CourseOrigin.Reset();

            _gameObj = new GameObject("GameManager");
            _game = _gameObj.AddComponent<GameManager>();
            yield return null;

            _rider = new GameObject("Rider");
            _rider.transform.position = Vector3.zero;
            _game.SetPlayerReference(_rider.transform);

            _wildlifeObj = new GameObject("Wildlife");
            _wildlife = _wildlifeObj.AddComponent<WildlifeDirector>();
            _wildlife.SetPlayer(_rider);
            _wildlife.Spawning = false;

            _payouts = 0;
            _news.Clear();
            _game.OnTargetScored += CountPayout;
            WildlifeEvents.Happened += Listen;
            yield return null;      // the director finds the game in Start

            _game.StartRun(GameMode.Standard);
            Time.captureDeltaTime = Frame;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WildlifeEvents.Happened -= Listen;
            if (_game != null) _game.OnTargetScored -= CountPayout;

            if (_wildlifeObj != null) Object.Destroy(_wildlifeObj);
            if (_terrainObj != null) Object.Destroy(_terrainObj);
            if (_cameraObj != null) Object.Destroy(_cameraObj);
            if (_rider != null) Object.Destroy(_rider);
            if (_gameObj != null) Object.Destroy(_gameObj);

            CourseOrigin.Reset();
            Time.timeScale = _savedTimeScale;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            yield return null;
        }

        private void CountPayout(TargetScore score) => _payouts++;

        private void Listen(WildlifeNews news) => _news.Add(news);

        private int Told(WildlifeMoment moment)
        {
            int count = 0;
            foreach (WildlifeNews news in _news) if (news.Moment == moment) count++;
            return count;
        }

        // The rider straight down the slope (+Z) at speed until done, or for seconds at the most
        private IEnumerator Ride(float speed, float seconds, System.Func<bool> done = null)
        {
            for (float t = 0f; t < seconds && !(done != null && done()); t += Frame)
            {
                _rider.transform.position += Vector3.forward * (speed * Frame);
                yield return null;
            }
        }

        // A camera behind the rider that sees the rabbits: seen, they dive rather than just go
        private void Watch()
        {
            _cameraObj = new GameObject("Camera") { tag = "MainCamera" };
            var view = _cameraObj.AddComponent<Camera>();
            view.fieldOfView = 90f;
            view.aspect = 2f;
            _cameraObj.transform.SetParent(_rider.transform, false);
            _cameraObj.transform.localPosition = new Vector3(0f, 3f, -6f);
        }

        private static ShotInfo SnowballAt(RabbitActor rabbit)
        {
            Vector3 at = rabbit.transform.position + Vector3.up * 0.4f;
            return new ShotInfo(AmmoKind.Snowball, at, Vector3.back, Vector3.forward, 30f, Color.white, at - Vector3.forward * 12f);
        }

        [UnityTest]
        public IEnumerator ARabbit_RunsAheadOfTheRider_ShootsOffAside_AndDivesAway()
        {
            Watch();
            RabbitActor rabbit = _wildlife.Rabbits.SpawnRabbits(new Vector3(5f, 0f, 90f), 1, 90f);
            Assert.AreEqual(RabbitState.Sitting, rabbit.State);
            Assert.AreEqual(1, _wildlife.Rabbits.ActiveCount);
            Assert.IsTrue(rabbit.Body.GetComponent<Collider>().isTrigger, "the rider rides through it");

            yield return Ride(20f, 10f, () => rabbit.State == RabbitState.Leading);
            Assert.AreEqual(RabbitState.Leading, rabbit.State, "off it dashes");
            Assert.AreEqual(1, Told(WildlifeMoment.RabbitAlerted), "it sat up first");
            Assert.AreEqual(1, Told(WildlifeMoment.RabbitBolted));

            yield return Ride(20f, 1.4f);
            float closest = float.MaxValue;
            yield return Ride(20f, 6f, () =>
            {
                if (rabbit.State != RabbitState.Leading) return true;
                float ahead = rabbit.transform.position.z - _rider.transform.position.z;
                closest = Mathf.Min(closest, ahead);
                Assert.That(ahead, Is.InRange(7f, 17f), "a few metres ahead");
                return false;
            });
            Assert.AreEqual(RabbitState.Bolting, rabbit.State);
            Assert.Greater(rabbit.Body.Velocity.magnitude, 15f, "its body says how it moves");

            float side = rabbit.BoltSide;
            yield return Ride(20f, 3f, () => rabbit.State == RabbitState.Diving);
            Assert.AreEqual(RabbitState.Diving, rabbit.State, "seen, it dives");
            Assert.Greater(side * (rabbit.transform.position.x - _rider.transform.position.x), 10f, "well off to the side");

            yield return Ride(20f, 1f, () => rabbit.State == RabbitState.Gone);
            Assert.AreEqual(RabbitState.Gone, rabbit.State);
            Assert.IsFalse(rabbit.gameObject.activeSelf, "nothing of it is left");
            Assert.AreEqual(0, _wildlife.Rabbits.ActiveCount);
            Assert.AreEqual(1, Told(WildlifeMoment.RabbitVanished));
            Assert.AreEqual(1, Told(WildlifeMoment.RabbitBolted), "told once");
            Assert.AreEqual(0, _payouts, "rabbits pay nothing");
        }

        [UnityTest]
        public IEnumerator ThreeRabbits_GoOneAfterAnother_AndAreToldOfOnce()
        {
            Watch();
            _wildlife.Rabbits.SpawnRabbits(new Vector3(-6f, 0f, 90f), 3, 90f);
            _wildlife.Rabbits.GetActive(_out);
            Assert.AreEqual(3, _out.Count);

            int sides = 0;
            yield return Ride(25f, 14f, () =>
            {
                foreach (RabbitActor rabbit in _out)
                {
                    if (rabbit.State != RabbitState.Bolting) continue;
                    sides |= rabbit.BoltSide < 0 ? 1 : 2;
                }
                return _wildlife.Rabbits.ActiveCount == 0;
            });
            Assert.AreEqual(0, _wildlife.Rabbits.ActiveCount, "all gone");
            Assert.AreEqual(3, sides, "to both sides");
            Assert.AreEqual(1, Told(WildlifeMoment.RabbitAlerted));
            Assert.AreEqual(1, Told(WildlifeMoment.RabbitBolted));
            Assert.AreEqual(1, Told(WildlifeMoment.RabbitVanished));
            foreach (WildlifeNews news in _news) Assert.AreEqual(3, news.Count);
        }

        [UnityTest]
        public IEnumerator AHit_MakesItJumpAndGo_ForNoPoints()
        {
            RabbitActor rabbit = _wildlife.Rabbits.SpawnRabbits(new Vector3(0f, 0f, 60f), 1, 0f);
            yield return null;
            Assert.IsTrue(rabbit.OnShot(SnowballAt(rabbit)), "it reacts, so the hit marker shows");
            Assert.AreEqual(RabbitState.Bolting, rabbit.State);

            float highest = 0f;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                highest = Mathf.Max(highest, rabbit.Body.Pose.Position[(int)RabbitBone.Body].Y);
            }
            Assert.Greater(highest, 0.5f, "a great jump");

            yield return Ride(0f, 3f, () => rabbit.State == RabbitState.Gone);
            Assert.AreEqual(RabbitState.Gone, rabbit.State);
            Assert.IsFalse(rabbit.OnShot(SnowballAt(rabbit)), "gone");
            Assert.AreEqual(0, _payouts);
            Assert.AreEqual(0, _game.CurrentRun.TargetPoints);
        }

        [UnityTest]
        public IEnumerator AThrowLandingBesideIt_ScaresIt_OneFurtherOffDoesNot()
        {
            RabbitActor rabbit = _wildlife.Rabbits.SpawnRabbits(new Vector3(0f, 0f, 60f), 1, 0f);
            yield return null;
            ToyEvents.ReportShot(new ShotLanded(AmmoKind.Snowball, new Vector3(8f, 0f, 60f), false));
            Assert.AreEqual(RabbitState.Sitting, rabbit.State);
            ToyEvents.ReportShot(new ShotLanded(AmmoKind.Snowball, new Vector3(2f, 0f, 60f), false));
            Assert.AreEqual(RabbitState.Bolting, rabbit.State);
        }

        [UnityTest]
        public IEnumerator WhenTheWorldMoves_ItKeepsItsPlaceAheadOfTheRider()
        {
            Watch();
            RabbitActor rabbit = _wildlife.Rabbits.SpawnRabbits(new Vector3(4f, 0f, 70f), 1, 90f);
            yield return Ride(20f, 10f, () => rabbit.State == RabbitState.Leading);
            yield return Ride(20f, 1.4f);
            Vector3 before = rabbit.transform.position - _rider.transform.position;

            var delta = new Vector3(0f, 900f, -4096f);
            _rider.transform.position += delta;
            CourseOrigin.Shift(4096.0, -900.0);
            Assert.Less(Vector3.Distance(before, rabbit.transform.position - _rider.transform.position), 0.02f, "at once");

            yield return Ride(20f, 0.3f);
            Assert.AreEqual(RabbitState.Leading, rabbit.State, "it never noticed");
            Assert.AreEqual(before.z, rabbit.transform.position.z - _rider.transform.position.z, 2f);
            Assert.AreEqual(900f, rabbit.transform.position.y, 0.9f);
        }

        [UnityTest]
        public IEnumerator BehindTheResults_ItRunsOffQuietly_AndANewRunIsClear()
        {
            RabbitActor rabbit = _wildlife.Rabbits.SpawnRabbits(new Vector3(4f, 0f, 70f), 1, 90f);
            yield return Ride(20f, 10f, () => rabbit.State == RabbitState.Leading);
            _game.EndRun();
            int told = _news.Count;
            yield return Ride(0f, 3f, () => rabbit.State == RabbitState.Gone);
            Assert.AreEqual(RabbitState.Gone, rabbit.State);
            Assert.AreEqual(told, _news.Count, "nothing is told once the run is over");

            _wildlife.Rabbits.SpawnRabbits(new Vector3(4f, 0f, 200f), 2, 90f);
            _game.StartRun(GameMode.Standard);
            Assert.AreEqual(0, _wildlife.Rabbits.ActiveCount);
        }

        [UnityTest]
        public IEnumerator OnTheMountain_ItRunsOverTheSnow_AndIsGone()
        {
            // Down where the animals live
            const float start = WildlifeRules.StartZ + 60f;
            _rider.transform.position = new Vector3(0f, 0f, start);
            yield return null;
            _terrainObj = new GameObject("TerrainGenerator");
            var terrain = _terrainObj.AddComponent<TerrainGenerator>();
            terrain.Features.Enabled = false;
            terrain.SetPlayerReference(_rider.transform);
            terrain.GenerateInitialChunks();
            _wildlife.SetTerrain(terrain);

            RabbitActor rabbit = _wildlife.Rabbits.SpawnRabbits(new Vector3(3f, 0f, start + 60f), 1, 90f);
            int frames = 0;
            yield return Ride(15f, 9f, () =>
            {
                Vector3 r = _rider.transform.position;
                if (terrain.TryGetGroundHeight(r.x, r.z, out float under)) _rider.transform.position = new Vector3(r.x, under, r.z);
                if (rabbit.State == RabbitState.Gone) return true;
                Vector3 at = rabbit.transform.position;
                if (terrain.TryGetGroundHeight(at.x, at.z, out float snow))
                {
                    Assert.That(at.y - snow, Is.InRange(-0.3f, 1.1f), "on the snow, or just over it");
                    if (rabbit.State == RabbitState.Leading) frames++;
                }
                return false;
            });
            Assert.Greater(frames, 100, "it ran ahead over the snow");
            Assert.AreEqual(RabbitState.Gone, rabbit.State, "and went");
        }
    }
}
