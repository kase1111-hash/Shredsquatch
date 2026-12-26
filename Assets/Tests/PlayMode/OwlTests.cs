using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Toys;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The owls and the seeing of animals in a code-built world: a game in a Standard run, a bare
    /// rider object the test moves by hand, a camera behind it, and the wildlife director with
    /// natural spawning off. Level snow at height 0 (no mountain). Frames are a sixtieth of a second.
    /// </summary>
    [TestFixture]
    public class OwlTests
    {
        private const float Frame = 1f / 60f;

        private GameObject _gameObj;
        private GameObject _rider;
        private GameObject _wildlifeObj;
        private GameObject _wall;
        private GameManager _game;
        private WildlifeDirector _wildlife;
        private float _savedTimeScale;
        private float _savedCaptureDeltaTime;
        private int _payouts;
        private readonly List<WildlifeNews> _news = new List<WildlifeNews>();
        private readonly List<RideNote> _notes = new List<RideNote>();
        private readonly Dictionary<string, int> _kept = new Dictionary<string, int>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedTimeScale = Time.timeScale;
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.timeScale = 1f;
            CourseOrigin.Reset();
            _kept.Clear();
            foreach (string key in SpottingRules.Keys)
            {
                if (PlayerPrefs.HasKey(key)) _kept[key] = PlayerPrefs.GetInt(key);
            }
            WildlifeSpotting.Forget();

            _gameObj = new GameObject("GameManager");
            _game = _gameObj.AddComponent<GameManager>();
            yield return null;

            _rider = new GameObject("Rider");
            _rider.transform.position = Vector3.zero;
            _game.SetPlayerReference(_rider.transform);
            var cameraObj = new GameObject("Camera") { tag = "MainCamera" };
            var view = cameraObj.AddComponent<Camera>();
            view.fieldOfView = 70f;
            view.aspect = 1.8f;
            cameraObj.transform.SetParent(_rider.transform, false);
            cameraObj.transform.localPosition = new Vector3(0f, 2.5f, -5f);

            _wildlifeObj = new GameObject("Wildlife");
            _wildlife = _wildlifeObj.AddComponent<WildlifeDirector>();
            _wildlife.SetPlayer(_rider);
            _wildlife.Spawning = false;

            _payouts = 0;
            _news.Clear();
            _notes.Clear();
            _game.OnTargetScored += CountPayout;
            WildlifeEvents.Happened += Listen;
            RideNews.OnNote += Note;
            yield return null;      // the director finds the game in Start

            _game.StartRun(GameMode.Standard);
            Time.captureDeltaTime = Frame;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WildlifeEvents.Happened -= Listen;
            RideNews.OnNote -= Note;
            if (_game != null) _game.OnTargetScored -= CountPayout;
            if (_wildlifeObj != null) Object.Destroy(_wildlifeObj);
            if (_wall != null) Object.Destroy(_wall);
            if (_rider != null) Object.Destroy(_rider);
            if (_gameObj != null) Object.Destroy(_gameObj);

            WildlifeSpotting.Forget();
            foreach (KeyValuePair<string, int> was in _kept) PlayerPrefs.SetInt(was.Key, was.Value);
            PlayerPrefs.Save();
            CourseOrigin.Reset();
            Time.timeScale = _savedTimeScale;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            yield return null;
        }

        private void CountPayout(TargetScore score) => _payouts++;
        private void Listen(WildlifeNews news) => _news.Add(news);
        private void Note(RideNote note) => _notes.Add(note);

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

        [UnityTest]
        public IEnumerator AnOwl_WatchesTheRiderCome_ThenGlidesAway()
        {
            OwlActor owl = _wildlife.Owls.SpawnOwl(OwlKind.Brown, new Vector3(9f, 3f, 80f), 180f);
            Assert.AreEqual(OwlState.Perched, owl.State);
            Assert.AreEqual(1, _wildlife.Owls.ActiveCount);
            Assert.IsTrue(owl.Body.GetComponent<Collider>().isTrigger, "the rider rides through it");

            yield return Ride(20f, 6f, () => _rider.transform.position.z > 35f);
            Assert.AreEqual(OwlState.Perched, owl.State);
            Vector3 to = _rider.transform.position - owl.transform.position;
            Assert.Less(Mathf.Abs(OwlBrain.Wrap(owl.FaceYaw - Mathf.Atan2(to.x, to.z))), 0.5f, "its eyes are on the rider");

            yield return Ride(20f, 5f, () => owl.State == OwlState.Flying);
            Assert.AreEqual(OwlState.Flying, owl.State);
            Assert.AreEqual(1, Told(WildlifeMoment.OwlFlew));

            yield return Ride(20f, 1.5f);
            Assert.AreNotEqual(OwlState.Perched, owl.State);
            yield return Ride(0f, 12f, () => owl.State == OwlState.Gone);
            Assert.AreEqual(OwlState.Gone, owl.State);
            Assert.AreEqual(0, _wildlife.Owls.ActiveCount);
            Assert.AreEqual(0, _payouts, "it is worth nothing but the sight of it");
        }

        [UnityTest]
        public IEnumerator AThrowAtIt_SendsItOff_AndPaysNothing()
        {
            OwlActor owl = _wildlife.Owls.SpawnOwl(OwlKind.Snow, new Vector3(12f, 1f, 60f), 180f);
            yield return Ride(0f, 0.2f);
            Vector3 at = owl.transform.position + Vector3.up * 0.5f;
            Assert.IsTrue(owl.OnShot(new ShotInfo(AmmoKind.Snowball, at, Vector3.back, Vector3.forward, 30f, Color.white, _rider.transform.position)));
            yield return Ride(0f, 0.2f);
            Assert.AreEqual(OwlState.Flying, owl.State);
            Assert.AreEqual(0, _payouts);
        }

        [UnityTest]
        public IEnumerator TheMovedWorld_TakesTheOwlAndItsMoundWithIt()
        {
            OwlActor owl = _wildlife.Owls.SpawnOnMound(new Vector3(14f, 0f, 60f), 180f);
            yield return Ride(0f, 0.1f);
            Assert.AreEqual(OwlRules.MoundHeight, owl.transform.position.y, 0.05f);
            Vector3 before = owl.transform.position - _rider.transform.position;

            _rider.transform.position += new Vector3(0f, 900f, -4096f);
            CourseOrigin.Shift(4096.0, -900.0);
            yield return Ride(0f, 0.1f);
            Assert.AreEqual(OwlState.Perched, owl.State, "it never noticed");
            Assert.Less(Vector3.Distance(before, owl.transform.position - _rider.transform.position), 0.05f);
        }

        [UnityTest]
        public IEnumerator ANewRun_StartsWithoutOwls()
        {
            _wildlife.Owls.SpawnOwl(OwlKind.Snow, new Vector3(12f, 1f, 60f), 180f);
            _wildlife.Owls.SpawnOnMound(new Vector3(-12f, 0f, 70f), 180f);
            yield return Ride(0f, 0.1f);
            _game.EndRun();
            yield return Ride(0f, 0.3f);
            Assert.AreEqual(2, _wildlife.Owls.ActiveCount, "behind the results they sit on");
            _game.StartRun(GameMode.Standard);
            Assert.AreEqual(0, _wildlife.Owls.ActiveCount);
        }

        [UnityTest]
        public IEnumerator SeeingAKindForTheFirstTime_IsKept_AndToldOnce()
        {
            _wildlife.Owls.SpawnOwl(OwlKind.Snow, new Vector3(4f, 1f, 30f), 180f);
            yield return Ride(0f, 1.5f);
            Assert.AreEqual(1 << (int)AnimalKind.SnowOwl, WildlifeSpotting.Load());
            Assert.AreEqual(1, _notes.Count);
            Assert.AreEqual(RideNoteKind.AnimalSpotted, _notes[0].Kind);
            Assert.AreEqual("SNOW OWL SPOTTED  1 OF 8", _notes[0].Text);

            yield return Ride(0f, 3f);
            Assert.AreEqual(1, _notes.Count, "once");
        }

        [UnityTest]
        public IEnumerator WhatIsBehindARock_OrBehindTheRider_IsNotSeen()
        {
            _wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _wall.transform.position = new Vector3(4f, 2f, 20f);
            _wall.transform.localScale = new Vector3(12f, 12f, 1f);
            _wildlife.Owls.SpawnOwl(OwlKind.Snow, new Vector3(4f, 1f, 30f), 180f);
            _wildlife.Owls.SpawnOwl(OwlKind.Brown, new Vector3(4f, 1f, -30f), 0f);
            yield return Ride(0f, 1.5f);
            Assert.AreEqual(0, WildlifeSpotting.Load());
            Assert.IsEmpty(_notes);
        }
    }
}
