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
    /// Avalanche Mode's wall of snow in a scene: it comes in the Sasquatch's place and not on Easy, closes the weather in,
    /// waits outside a building, and ends the run of a rider who stands still, who is then dug out by the ski
    /// patrol. The rider stands on a level floor and is moved by hand; every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class AvalancheWallTests
    {
        private const float Frame = 1f / 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime, _savedTimeScale;
        private WeatherChoice _savedWeather;
        private FogChoice _savedFog;
        private GameManager _manager;
        private GameObject _player;
        private AvalancheDirector _director;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedTimeScale = Time.timeScale;
            _savedWeather = GameSettings.Weather;
            _savedFog = GameSettings.Fog;
            GameSettings.Weather = WeatherChoice.Clear;
            GameSettings.Fog = FogChoice.Natural;
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _manager = Make("GameManager").AddComponent<GameManager>();
            yield return null;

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
            _player.AddComponent<SnowboardPhysics>();
            _player.AddComponent<CrashHandler>();
            _player.AddComponent<IndoorWatcher>();
            GameObject eye = Make("MainCamera");
            eye.tag = "MainCamera";
            eye.AddComponent<Camera>();
            Make("Environment").AddComponent<EnvironmentController>();
            yield return null;
            _manager.SetPlayerReference(_player.transform);

            _director = Make("AvalancheDirector").AddComponent<AvalancheDirector>();
            _director.SetPlayer(_player);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameSettings.Weather = _savedWeather;
            GameSettings.Fog = _savedFog;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = _savedTimeScale;
            yield return null;
            Assert.IsNull(AvalancheDirector.Wall, "it goes with its director");
        }

        [UnityTest]
        public IEnumerator OnNormal_TheWallComes_AndIsDrawn()
        {
            yield return Ride(Difficulty.Normal, 1f);
            Assert.IsNull(AvalancheDirector.Wall, "not yet");
            MoveRider(ChaseTuning.Normal.SpawnKm * 1000f);
            yield return Frames(3);
            AvalancheFront wall = AvalancheDirector.Wall;
            Assert.IsNotNull(wall);
            Assert.That(wall.Gap, Is.InRange(300f, AvalancheFront.Farthest(Difficulty.Normal)));

            MoveRider(3000f);
            yield return Frames(2);
            Assert.AreSame(wall, AvalancheDirector.Wall, "nobody gets rid of it");
            Assert.AreEqual(500f, wall.Gap, 2f);

            // Looked back at
            Camera.main.transform.SetPositionAndRotation(_player.transform.position + Vector3.up * 2f, Quaternion.Euler(0f, 180f, 0f));
            yield return Frames(3);
            Assert.IsTrue(_director.WallView.Renderer.enabled, "it fills the slope behind");
            Camera.main.transform.rotation = Quaternion.identity;
            yield return Frames(2);
            Assert.IsFalse(_director.WallView.Renderer.enabled, "and costs nothing with one's back to it");
        }

        [UnityTest]
        public IEnumerator OnEasy_ThereIsNone()
        {
            yield return Ride(Difficulty.Easy, 9f);
            yield return Frames(30);
            Assert.IsNull(AvalancheDirector.Wall);
            Assert.IsNull(_director.WallView, "nor anything made for it");
        }

        [UnityTest]
        public IEnumerator TheAirClosesIn_AsItComes_AndClearsIndoors()
        {
            yield return Ride(Difficulty.Normal, 9f);
            float clear = EnvironmentController.Instance.Visibility;
            yield return Until(() => AvalancheDirector.Wall.Gap < 90f, 60f);
            yield return Frames(60);
            Assert.Less(EnvironmentController.Instance.Visibility, Mathf.Min(clear, 200f));
            Assert.Greater(_director.WallView.Snowballs, 0, "and snowballs overtake the rider");

            IndoorZone lodge = Make("Lodge").AddComponent<IndoorZone>();
            lodge.transform.position = _player.transform.position;
            lodge.Kind = IndoorKind.OpenAir;
            lodge.Center = Vector3.zero;
            lodge.Size = new Vector3(200f, 60f, 1000f);
            // The haze thins first, and the sky eases after it in real seconds
            float from = Time.realtimeSinceStartup;
            while (EnvironmentController.Instance.Visibility <= clear * 0.8f && Time.realtimeSinceStartup - from < 30f) yield return null;
            yield return Frames(60);
            Assert.IsTrue(AvalancheDirector.Wall.Held);
            Assert.AreEqual(0, _director.WallView.Snowballs);
            Assert.Greater(EnvironmentController.Instance.Visibility, clear * 0.8f);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);

            lodge.gameObject.SetActive(false);
            yield return Frames(70);
            Assert.IsFalse(AvalancheDirector.Wall.Held);
            Assert.Greater(AvalancheDirector.Wall.Gap, ChaseTuning.Normal.LodgeMinGap - 30f, "a stretch to ride away from it");
        }

        [UnityTest]
        public IEnumerator ARiderWhoStandsStill_IsBuried_AndDugOut_UntilTheNextRun()
        {
            yield return Ride(Difficulty.Normal, 9f);
            yield return Until(() => _manager.CurrentState == GameState.GameOver, 120f);
            Assert.AreEqual(RunEndReason.Buried, _manager.LastEndReason);
            AvalancheBurial burial = AvalancheDirector.Burial;
            Assert.IsNotNull(burial);
            Assert.IsNotNull(burial.Focus, "there is something to look at");
            Assert.IsNull(AvalancheDirector.Wall);

            yield return Until(() => burial.Age > 3f, 5f);
            Assert.IsTrue(burial.MoundShown);
            Assert.IsFalse(_director.WallView.Renderer.enabled, "the wall is gone behind the white");
            Assert.IsFalse(burial.PatrollerShown(0), "nobody yet");
            Assert.AreEqual(_player.transform.position.z - 1.2f, burial.Focus.position.z, 0.1f);

            yield return Until(() => burial.Age > 6f, 5f);
            Assert.IsTrue(burial.PatrollerShown(0) && burial.PatrollerShown(1), "the ski patrol is on its way");
            Assert.IsFalse(burial.PatrollerDigs(0));
            yield return Until(() => burial.Age > 9f, 5f);
            Assert.IsTrue(burial.PatrollerDigs(0) && burial.PatrollerDigs(1));
            yield return Until(() => burial.Age > 25f, 20f);
            Assert.IsTrue(burial.PatrollerDigs(0), "they go on for as long as anybody looks on");

            _manager.StartRun(GameMode.Avalanche, Difficulty.Normal);
            yield return null;
            Assert.IsFalse(burial.IsOn);
            Assert.IsFalse(burial.MoundShown || burial.PatrollerShown(0));
            Assert.IsNull(burial.Focus);
        }

        #region The rider

        private IEnumerator Ride(Difficulty difficulty, float km)
        {
            _manager.StartRun(GameMode.Avalanche, difficulty);
            yield return null;
            MoveRider(km * 1000f);
            yield return Frames(3);
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            for (float t = 0f; t < seconds && !done(); t += Frame) yield return null;
            Assert.IsTrue(done(), "it took too long");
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
