using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Storm Mode's wind on a real board: it turns the nose of one that is steering on the snow and of no
    /// other, a reset clears it, and the storm's director sets it going, holds it in a pause and leaves
    /// nothing blowing afterwards. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class WindTurnTests
    {
        private const float Frame = 1f / 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private GameObject _player;
        private SnowboardPhysics _physics;
        private RailGrindController _rails;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _manager = Make("GameManager").AddComponent<GameManager>();
            yield return null;

            // Level ground just under the rider's feet
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(ground);
            ground.layer = 8;
            ground.transform.position = new Vector3(0f, -0.6f, 0f);
            ground.transform.localScale = new Vector3(6000f, 1f, 6000f);
            Physics.SyncTransforms();

            _player = Make("Player");
            _player.tag = "Player";
            var body = _player.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.9f, 0f);
            _player.AddComponent<PlayerInput>();
            _physics = _player.AddComponent<SnowboardPhysics>();
            _rails = _player.AddComponent<RailGrindController>();
            yield return null;
            _manager.SetPlayerReference(_player.transform);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            yield return null;
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        private float Heading => Mathf.DeltaAngle(0f, _player.transform.eulerAngles.y);

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator ExternalTurn_TurnsABoardOnTheSnow_AndNoOther()
        {
            _manager.StartRun(GameMode.Standard);
            yield return Frames(20);
            Assert.IsTrue(_physics.IsGrounded);
            float from = Heading;

            // Half the board's turn at full steer, which is 100 degrees a second, for half a second
            _physics.ExternalTurn = 0.5f;
            yield return Frames(30);
            float turned = Heading - from;
            Assert.AreEqual(25f, turned, 3f);
            Assert.AreEqual(0f, _physics.LeanAngle, 0.5f, "the board does not lean with it: the stick is let go");

            _physics.MovementLocked = true;
            yield return null;
            from = Heading;
            yield return Frames(10);
            Assert.AreEqual(from, Heading, 0.01f, "not a rider who is down");
            _physics.MovementLocked = false;

            _physics.ApplyJumpForce(8f);
            yield return null;
            from = Heading;
            for (int i = 0; i < 20; i++)
            {
                Assert.IsFalse(_physics.IsGrounded);
                yield return null;
            }
            Assert.AreEqual(from, Heading, 0.01f, "nor one in the air");

            _physics.ResetMotion();
            Assert.AreEqual(0f, _physics.ExternalTurn, "a reset clears it");
        }

        [UnityTest]
        public IEnumerator TheStorm_TurnsAndPushesTheBoard_AndLeavesNothingBlowing()
        {
            var director = Make("StormDirector").AddComponent<StormDirector>();
            director.SetPlayer(_player);
            yield return null;
            _manager.StartRun(GameMode.Storm, Difficulty.Normal);
            yield return null;
            _physics.ApplyBoost(14f);

            // The steady wind is up well before the first gust
            yield return Frames(60 * 7);
            float push = _physics.ExternalVelocity.x, turn = _physics.ExternalTurn;
            Assert.Greater(Mathf.Abs(push), 1f);
            Assert.AreEqual(Mathf.Sign(push), Mathf.Sign(turn), "both one way");
            Assert.AreEqual(Mathf.Sign(push), Mathf.Sign(Heading), "and the nose has gone with it");
            Assert.Greater(Mathf.Abs(Heading), 10f);
            Assert.Less(Mathf.Abs(Heading), WindTuning.Normal.NoseLimit + 1f, "but not past its limit");
            Assert.AreEqual(0f, _rails.WindLean, "no gust, nothing across a rail");

            int frames = 0;
            while (Mathf.Abs(_rails.WindLean) < 0.5f && frames++ < 1200) yield return null;
            Assert.GreaterOrEqual(Mathf.Abs(_rails.WindLean), 0.5f, "a gust is blowing");
            Assert.Greater(Mathf.Abs(_physics.ExternalVelocity.x), Mathf.Abs(push) + 1f);

            _manager.PauseGame();
            yield return Frames(3);
            Assert.AreEqual(Vector3.zero, _physics.ExternalVelocity, "nothing pushes in a pause");
            Assert.AreEqual(0f, _physics.ExternalTurn);
            Assert.AreEqual(0f, _rails.WindLean);
            _manager.ResumeGame();
            yield return Frames(3);
            Assert.Greater(Mathf.Abs(_physics.ExternalVelocity.x), 0.1f, "and it blows on after it");

            _manager.ReturnToMenu();
            yield return Frames(3);
            Assert.AreEqual(Vector3.zero, _physics.ExternalVelocity);
            Assert.AreEqual(0f, _physics.ExternalTurn);
            Assert.AreEqual(0f, _rails.WindLean);
        }

        [UnityTest]
        public IEnumerator AStandardRun_HasNoWind()
        {
            var director = Make("StormDirector").AddComponent<StormDirector>();
            director.SetPlayer(_player);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            for (int i = 0; i < 60 * 12; i++)
            {
                yield return null;
                Assert.AreEqual(Vector3.zero, _physics.ExternalVelocity);
                Assert.AreEqual(0f, _physics.ExternalTurn);
            }
        }

        [UnityTest]
        public IEnumerator ASnowstormInAStandardRun_PushesNobody()
        {
            WeatherChoice was = GameSettings.Weather;
            bool kept = PlayerPrefs.HasKey("Weather");
            try
            {
                GameSettings.Weather = WeatherChoice.Snowstorm;
                var director = Make("StormDirector").AddComponent<StormDirector>();
                director.SetPlayer(_player);
                var sky = Make("Environment").AddComponent<EnvironmentController>();
                yield return null;
                _manager.StartRun(GameMode.Standard);
                for (int i = 0; i < 60 * 12; i++)
                {
                    yield return null;
                    Assert.AreEqual(Vector3.zero, _physics.ExternalVelocity);
                    Assert.AreEqual(0f, _physics.ExternalTurn);
                    Assert.AreEqual(0f, _rails.WindLean);
                }
                Assert.Greater(sky.StormShare, 0.5f, "and it looks like one");
                Assert.AreNotEqual(0f, sky.WindX, "with its snow drifting");
            }
            finally
            {
                GameSettings.Weather = was;
                if (!kept) PlayerPrefs.DeleteKey("Weather");
            }
        }
    }
}
