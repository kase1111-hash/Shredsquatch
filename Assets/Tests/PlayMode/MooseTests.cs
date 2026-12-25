using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tricks;
using Shredsquatch.Wildlife;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The moose in a code-built world with natural spawning off: warned and run at, paid for a miss, thrown at, let
    /// by, carried along when the world moves. Most of it with a bare rider object the test moves by hand over level
    /// snow at height 0; the knock-down with a whole rider on the bare mountain. Frames are a sixtieth of a second.
    /// </summary>
    [TestFixture]
    public class MooseTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float StartZ = 40f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<WildlifeNews> _news = new List<WildlifeNews>();
        private readonly List<RideNote> _notes = new List<RideNote>();
        private GameManager _game;
        private GameObject _rider;
        private WildlifeDirector _wildlife;
        private float _savedCaptureDeltaTime;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            Time.timeScale = 1f;
            CourseOrigin.Reset();
            _news.Clear();
            _notes.Clear();
            _game = Made("GameManager").AddComponent<GameManager>();
            WildlifeEvents.Happened += HearWildlife;
            RideNews.OnNote += HearNote;
        }

        [TearDown]
        public override void TearDown()
        {
            WildlifeEvents.Happened -= HearWildlife;
            RideNews.OnNote -= HearNote;

            // The rider last made goes first, while its input is still there
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            CourseOrigin.Reset();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            base.TearDown();
        }

        private void HearWildlife(WildlifeNews news) => _news.Add(news);

        // Seeing one for the first time is told as well (OwlTests has that)
        private void HearNote(RideNote note)
        {
            if (note.Kind != RideNoteKind.AnimalSpotted) _notes.Add(note);
        }

        private GameObject Made(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private int Told(WildlifeMoment moment)
        {
            int count = 0;
            foreach (WildlifeNews news in _news) if (news.Moment == moment) count++;
            return count;
        }

        /// <summary>A bare rider at the origin over level snow, in a run.</summary>
        private IEnumerator Bare()
        {
            yield return null;
            _rider = Made("Rider");
            _game.SetPlayerReference(_rider.transform);
            Wildlife();
            yield return null;
            _game.StartRun(GameMode.Standard);
            yield return null;
        }

        private void Wildlife()
        {
            _wildlife = Made("Wildlife").AddComponent<WildlifeDirector>();
            _wildlife.SetPlayer(_rider);
            _wildlife.Spawning = false;
        }

        // The rider along way at speed until done, or for seconds at the most
        private IEnumerator Ride(Vector3 way, float speed, float seconds, System.Func<bool> done = null)
        {
            for (float t = 0f; t < seconds && !(done != null && done()); t += Frame)
            {
                _rider.transform.position += way.normalized * (speed * Frame);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator WhoeverStandsTooClose_IsWarned_AndRunAt_AndPaidIfItMisses()
        {
            yield return Bare();
            MooseActor moose = _wildlife.Moose.SpawnMoose(new Vector3(5f, 0f, 0f), 0f);
            Assert.AreEqual(MooseState.Browsing, moose.State);
            Assert.AreSame(moose, _wildlife.Moose.Current);
            Assert.IsTrue(moose.Body.GetComponent<Collider>().isTrigger, "nobody stops dead against it");

            yield return Ride(Vector3.forward, 0f, 3f, () => moose.State == MooseState.Charging);
            Assert.AreEqual(1, Told(WildlifeMoment.MooseWarned), "warned first");
            Assert.AreEqual(1, Told(WildlifeMoment.MooseCharged));
            Assert.AreEqual(MooseState.Charging, moose.State);

            // Straight up in the air and well over it
            _rider.transform.position += Vector3.up * 4f;
            yield return Ride(Vector3.forward, 0f, 4f, () => moose.State == MooseState.Leaving);
            Assert.AreEqual(MooseState.Leaving, moose.State, "once, and then off");
            Assert.LessOrEqual(moose.ChargeRun, MooseLevel.For(_game.CurrentDifficulty).ChargeLength + 0.5f, "a short charge");
            Assert.AreEqual(0, Told(WildlifeMoment.MooseHit));
            Assert.AreEqual(1, Told(WildlifeMoment.MooseLeft));
            Assert.AreEqual(1, _notes.Count);
            Assert.AreEqual(RideNoteKind.MooseDodged, _notes[0].Kind);

            _rider.transform.position -= Vector3.up * 4f;
            // Not for long: with no mountain under it it is put away after a while
            yield return Ride(Vector3.forward, 0f, 0.3f);
            Assert.Greater(moose.Body.Velocity.magnitude, 3f, "running");
            Assert.AreEqual(1, _notes.Count, "paid once");
            Assert.AreEqual(MooseState.Leaving, moose.State, "it does not come back");
        }

        [UnityTest]
        public IEnumerator WhoeverKeepsWide_IsOnlyWatched()
        {
            yield return Bare();
            MooseActor moose = _wildlife.Moose.SpawnMoose(new Vector3(20f, 0f, 80f), 90f);
            yield return Ride(Vector3.forward, 20f, 3f, () => moose.State == MooseState.Watching);
            Assert.AreEqual(MooseState.Watching, moose.State);
            yield return Ride(Vector3.forward, 20f, 4f);
            Assert.AreEqual(0, _news.Count, "not a sound");
            Assert.AreEqual(0, _notes.Count);
        }

        [UnityTest]
        public IEnumerator AThrow_SendsItOff_BeforeItCharges_ForNothing()
        {
            yield return Bare();
            MooseActor moose = _wildlife.Moose.SpawnMoose(new Vector3(0f, 0f, 30f), 90f);
            yield return null;
            Vector3 at = moose.transform.position + Vector3.up * 1.5f;
            Assert.IsTrue(moose.OnShot(new ShotInfo(AmmoKind.Snowball, at, Vector3.back, Vector3.forward, 30f, Color.white, at - Vector3.forward * 12f)));
            Assert.AreEqual(MooseState.Leaving, moose.State);
            Assert.AreEqual(1, Told(WildlifeMoment.MooseLeft));
            Assert.AreEqual(0, _notes.Count);

            // One that lands beside it does as well
            moose = _wildlife.Moose.SpawnMoose(new Vector3(0f, 0f, 60f), 90f);
            yield return null;
            ToyEvents.ReportShot(new ShotLanded(AmmoKind.Snowball, new Vector3(3f, 0f, 60f), false));
            yield return null;
            Assert.AreEqual(MooseState.Leaving, moose.State);
        }

        [UnityTest]
        public IEnumerator WhenTheWorldMoves_ItGoesWithIt_AndTouchesNobody()
        {
            yield return Bare();
            MooseActor moose = _wildlife.Moose.SpawnMoose(new Vector3(7f, 0f, 0f), 0f);
            yield return Ride(Vector3.forward, 0f, 0.5f);
            Vector3 before = moose.transform.position - _rider.transform.position;

            var delta = new Vector3(0f, 900f, -4096f);
            _rider.transform.position += delta;
            CourseOrigin.Shift(4096.0, -900.0);
            Assert.Less(Vector3.Distance(before, moose.transform.position - _rider.transform.position), 0.02f, "at once");
            Assert.AreEqual(MooseState.Warning, moose.State, "it never noticed");
        }

        [UnityTest]
        public IEnumerator BehindTheResults_ItLeavesTheRiderAlone_AndANewRunIsClear()
        {
            yield return Bare();
            MooseActor moose = _wildlife.Moose.SpawnMoose(new Vector3(7f, 0f, 0f), 0f);
            yield return Ride(Vector3.forward, 0f, 0.4f);
            _game.EndRun();
            int told = _news.Count;
            yield return Ride(Vector3.forward, 0f, 3f);
            Assert.AreNotEqual(MooseState.Charging, moose.State);
            Assert.AreEqual(told, _news.Count, "nothing is told once the run is over");
            Assert.AreEqual(0, _notes.Count);

            _game.StartRun(GameMode.Standard);
            Assert.AreEqual(0, _wildlife.Moose.ActiveCount);
        }

        [UnityTest]
        public IEnumerator RidingIntoIt_PutsTheRiderDown_AndItRunsOff()
        {
            yield return null;
            _rider = Made("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, StartZ);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            var physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            var crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();

            var terrain = Made("TerrainGenerator").AddComponent<TerrainGenerator>();
            terrain.Features.Enabled = false;
            terrain.SetPlayerReference(_rider.transform);
            terrain.GenerateInitialChunks();
            Assert.IsTrue(terrain.TryGetSurfaceHeight(0f, StartZ, out float ground));
            _rider.transform.position = new Vector3(0f, ground + 0.05f, StartZ);

            _rider.SetActive(true);
            _game.SetPlayerReference(_rider.transform);
            Wildlife();
            _wildlife.SetTerrain(terrain);
            Physics.SyncTransforms();
            yield return null;
            _game.StartRun(GameMode.Standard);
            yield return null;
            yield return null;

            physics.ApplyBoost(Mathf.Max(0f, 50f - physics.CurrentSpeedKmh) / 3.6f);
            MooseActor moose = _wildlife.Moose.SpawnMoose(_rider.transform.position + _rider.transform.forward * 14f, 90f);
            for (int i = 0; i < 180 && !crash.IsDown; i++) yield return null;
            Assert.IsTrue(crash.IsDown, "a standing one is as solid as a running one");
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(1, Told(WildlifeMoment.MooseHit));
            Assert.AreEqual(MooseState.Leaving, moose.State);
            Assert.AreEqual(0, _notes.Count, "nothing is paid for that");
        }
    }
}
