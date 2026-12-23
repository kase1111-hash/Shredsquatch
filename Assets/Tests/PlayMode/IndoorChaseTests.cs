using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// What waits outside while the rider is in a building: the Sasquatch stands still, pays nothing and
    /// comes on round the building after the exit; no first or next one appears; boulders are gone and
    /// gusts push nothing until 3 s after; no snow falls under a roof. The building is one zone, the
    /// rider is moved by hand over a level floor, and every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class IndoorChaseTests
    {
        private const float Frame = 1f / 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<ChaseNews> _news = new List<ChaseNews>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private GameObject _player;
        private SnowboardPhysics _physics;
        private SasquatchAI _sasquatch;
        private IndoorZone _lodge;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _manager = Make("GameManager").AddComponent<GameManager>();
            yield return null;

            // Level ground a metre under the rider, 30 km of it
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(ground);
            ground.layer = 8;
            ground.transform.position = new Vector3(0f, -1.6f, 0f);
            ground.transform.localScale = new Vector3(600f, 1f, 30000f);
            Physics.SyncTransforms();

            _player = Make("Player");
            _player.tag = "Player";
            _player.AddComponent<CharacterController>();
            _player.AddComponent<PlayerInput>();
            _physics = _player.AddComponent<SnowboardPhysics>();
            _player.AddComponent<CrashHandler>();
            _player.AddComponent<IndoorWatcher>();
            yield return null;
            _manager.SetPlayerReference(_player.transform);

            _news.Clear();
            ChaseEvents.Happened += Hear;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ChaseEvents.Happened -= Hear;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            yield return null;
        }

        private void Hear(ChaseNews news) => _news.Add(news);

        [UnityTest]
        public IEnumerator TheSasquatch_WaitsOutside_ThenComesRoundTheBuilding()
        {
            yield return SpawnSasquatch();
            _sasquatch.transform.position = _player.transform.position - new Vector3(0f, 0f, 500f);
            yield return null;
            int score = _manager.CurrentRun.TrickScore;
            _news.Clear();

            // In, and on through 720 m of building: 1220 m clear by the raw distance
            GoIn();
            yield return Frames(2);
            Assert.IsTrue(_sasquatch.IsWaitingOutside);
            Vector3 stands = _sasquatch.transform.position;
            float gap = _sasquatch.ChaseGap, distance = _sasquatch.DistanceToPlayer;
            Assert.AreEqual(500f, gap, 3f);
            for (int i = 0; i < 12; i++)
            {
                MoveRider(60f);
                yield return Frames(10);
            }
            Assert.AreEqual(stands, _sasquatch.transform.position, "it stands where it was");
            Assert.AreEqual(gap, _sasquatch.ChaseGap, "the gap is held");
            Assert.AreEqual(distance, _sasquatch.DistanceToPlayer, "and the distance it reports");
            Assert.AreEqual(Vector3.zero, _sasquatch.Velocity);
            Assert.IsTrue(_sasquatch.IsActive);
            Assert.AreEqual(0, _news.Count, "no escape for riding through a building");

            // Out: a second later it is on again, beside the building
            GoOut();
            yield return Frames(55);
            Assert.IsTrue(_sasquatch.IsWaitingOutside, "not yet: that could be a gap between two halls");
            yield return Frames(10);
            Assert.IsFalse(_sasquatch.IsWaitingOutside);
            Assert.AreEqual(500f, _sasquatch.ChaseGap, 8f, "the gap at the door");
            Assert.AreEqual(110f, Mathf.Abs(_sasquatch.transform.position.x), 0.5f, "outside the walls");
            float z = _sasquatch.transform.position.z;
            yield return Frames(60);
            Assert.Greater(_sasquatch.transform.position.z, z + 15f, "running down past the building");
            Assert.AreEqual(110f, Mathf.Abs(_sasquatch.transform.position.x), 0.5f, "never through it");
            Assert.AreEqual(0, _news.Count);
            Assert.AreEqual(score, _manager.CurrentRun.TrickScore, "nothing was paid");
        }

        [UnityTest]
        public IEnumerator ItCannotCatch_ARiderIndoors_AndLetsThemOffAtTheExit()
        {
            yield return SpawnSasquatch();
            _sasquatch.transform.position = _player.transform.position - new Vector3(0f, 0f, 30f);
            GoIn();
            yield return Frames(2);
            _sasquatch.transform.position = _player.transform.position - Vector3.forward;
            yield return Frames(30);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState, "no catch through a wall");

            GoOut();
            yield return Frames(66);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.AreEqual(ChaseTuning.Normal.LodgeMinGap, _sasquatch.ChaseGap, 8f, "a stretch a rider can ride away from");
        }

        [UnityTest]
        public IEnumerator NoneAppears_WhileTheRiderIsIndoors()
        {
            yield return SpawnSasquatch();
            MoveRider(1100f);
            yield return Frames(2);
            Assert.IsTrue(_sasquatch.IsGone, "escaped out on the mountain");
            _news.Clear();

            GoIn();
            yield return Frames(2);
            _sasquatch.TickGone(ChaseRules.RespawnMaxSeconds + 10f);
            Assert.IsTrue(_sasquatch.IsGone, "the gone spell does not count indoors");
            Assert.AreEqual(0, _news.Count);

            GoOut();
            yield return Frames(66);
            _sasquatch.TickGone(ChaseRules.RespawnMaxSeconds + 10f);
            Assert.IsTrue(_sasquatch.IsActive, "it does again outside");
            Assert.AreEqual(110f, Mathf.Abs(_sasquatch.transform.position.x), 0.5f, "and the next one starts outside the walls");
        }

        [UnityTest]
        public IEnumerator Boulders_AreGoneIndoors_AndStayAwayForThreeSeconds()
        {
            var director = Make("AvalancheDirector").AddComponent<AvalancheDirector>();
            director.SetPlayer(_player);
            yield return null;
            _manager.StartRun(GameMode.Avalanche);
            yield return null;
            MoveRider(1000f);

            int frames = 0;
            while (BouldersOut(director) == 0 && frames++ < 1200) yield return null;
            Assert.Greater(BouldersOut(director), 0, "a wave came down out on the mountain");

            GoIn();
            yield return Frames(2);
            Assert.AreEqual(0, BouldersOut(director), "gone at the door");
            for (int i = 0; i < 700; i++)
            {
                yield return null;
                Assert.AreEqual(0, BouldersOut(director), "none in twelve seconds indoors");
            }

            GoOut();
            for (int i = 0; i < 175; i++)
            {
                yield return null;
                Assert.AreEqual(0, BouldersOut(director), "nor for three seconds after");
            }
            frames = 0;
            while (BouldersOut(director) == 0 && frames++ < 1200) yield return null;
            Assert.Greater(BouldersOut(director), 0, "then they carry on");
        }

        [UnityTest]
        public IEnumerator AGust_DiesAtTheDoor()
        {
            // Feet on the snow: no gust starts on a rider in the air
            var body = _player.GetComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.9f, 0f);
            var director = Make("StormDirector").AddComponent<StormDirector>();
            director.SetPlayer(_player);
            yield return null;
            _manager.StartRun(GameMode.Storm);

            int frames = 0;
            while (Mathf.Abs(_physics.ExternalVelocity.x) < 1f && frames++ < 1800) yield return null;
            Assert.GreaterOrEqual(Mathf.Abs(_physics.ExternalVelocity.x), 1f, "a gust is pushing: the steady wind alone never moves a standing rider that fast");

            GoIn();
            yield return Frames(32);
            for (int i = 0; i < 900; i++)
            {
                Assert.AreEqual(0f, _physics.ExternalVelocity.x, 1e-4f, "nothing pushes within half a second of the door");
                yield return null;
            }
            GoOut();
            for (int i = 0; i < 175; i++)
            {
                yield return null;
                Assert.AreEqual(0f, _physics.ExternalVelocity.x, 1e-4f, "nor for three seconds after");
            }
        }

        [UnityTest]
        public IEnumerator NoSnowFalls_UnderARoof()
        {
            GameObject eye = Make("MainCamera");
            eye.tag = "MainCamera";
            eye.AddComponent<Camera>();
            Make("Environment").AddComponent<EnvironmentController>();
            yield return Frames(3);
            Snowfall snow = Snowfall.Instance;
            Assert.IsNotNull(snow, "the environment makes it");
            Assert.IsNotNull(snow.Renderer, "its shader is there");
            Assert.IsTrue(snow.Renderer.enabled && snow.Share == 1f, "it snows on the mountain");

            GoIn(IndoorKind.LowRoof);
            yield return Frames(4);
            Assert.That(snow.Share, Is.InRange(0.01f, 0.99f), "it thins out on the way in");
            yield return Frames(20);
            Assert.AreEqual(0f, snow.Share);
            Assert.IsFalse(snow.Renderer.enabled, "not under a low roof");
            _lodge.Kind = IndoorKind.HighRoof;
            yield return Frames(20);
            Assert.IsFalse(snow.Renderer.enabled, "nor a high one");
            _lodge.Kind = IndoorKind.OpenAir;
            yield return Frames(20);
            Assert.IsTrue(snow.Renderer.enabled && snow.Share == 1f, "in the open hall it does");
        }

        #region The building, the rider and the Sasquatch

        /// <summary>A building round the rider, 1000 m of it ahead.</summary>
        private void GoIn(IndoorKind kind = IndoorKind.OpenAir)
        {
            Vector3 at = _player.transform.position;
            _lodge = Make("Lodge").AddComponent<IndoorZone>();
            _lodge.transform.position = at;
            _lodge.Kind = kind;
            _lodge.Center = new Vector3(0f, 0f, 480f);
            _lodge.Size = new Vector3(200f, 60f, 1000f);
            _lodge.CeilingY = 5f;
        }

        private void GoOut()
        {
            _lodge.gameObject.SetActive(false);
        }

        private IEnumerator SpawnSasquatch()
        {
            _sasquatch = Make("Sasquatch").AddComponent<SasquatchAI>();
            _sasquatch.SetPlayerReference(_player.transform);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            MoveRider((ChaseRules.SpawnKm + 0.2f) * 1000f);
            yield return Frames(2);
            Assert.IsTrue(_sasquatch.IsActive, "it appears past its spawn distance");
        }

        private static int BouldersOut(AvalancheDirector director)
        {
            int count = 0;
            foreach (Transform child in director.transform)
            {
                if (child.gameObject.activeSelf) count++;
            }
            return count;
        }

        // A CharacterController ignores a bare transform write, so the rider is moved with it off
        private void MoveRider(float metres)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position += new Vector3(0f, 0f, metres);
            controller.enabled = true;
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        #endregion
    }
}
