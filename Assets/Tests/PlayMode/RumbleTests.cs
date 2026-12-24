using System.Collections;
using NUnit.Framework;
using Shredsquatch.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// When the pad rumbles and when it is quiet (GameFeedback): a shot runs its time out, over the results too, and a
    /// pause, a window that is no longer in front, the setting and the end of it all stop it at once. What
    /// is mixed is read, not the motors: a simulated pad has none. How the shots and the chase mix is
    /// RumbleMixerTests'. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class RumbleTests : InputTestFixture
    {
        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _feedbackObject;
        private GameFeedback _feedback;
        private bool _savedHaptics;
        private float _savedCaptureDeltaTime;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Gamepad>();      // and so Gamepad.current
            _savedHaptics = GameSettings.Haptics;
            GameSettings.Haptics = true;
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;

            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            if (_feedbackObject != null) Object.DestroyImmediate(_feedbackObject);
            if (_managerObject != null) Object.DestroyImmediate(_managerObject);
            GameSettings.Haptics = _savedHaptics;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            base.TearDown();
        }

        // A run under way with a feedback that has seen the pad
        private IEnumerator Ready()
        {
            if (GameFeedback.Instance != null) Object.DestroyImmediate(GameFeedback.Instance.gameObject);
            yield return null;
            _feedbackObject = new GameObject("GameFeedback");
            _feedback = _feedbackObject.AddComponent<GameFeedback>();
            yield return null;
            _manager.StartRun();
            yield return null;
            _feedback.SendMessage("OnApplicationFocus", true);      // a test run's window need not be in front
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.AreEqual(Vector2.zero, _feedback.Rumble);
        }

        [UnityTest]
        public IEnumerator AShot_RunsItsTimeOut_ByTheRealClock()
        {
            yield return Ready();
            _feedback.TriggerRumble(0.8f, 1f, 0.2f);
            Assert.AreEqual(new Vector2(0.8f, 1f), _feedback.Rumble);
            float end = Time.unscaledTime + 1f;
            while (_feedback.Rumble != Vector2.zero && Time.unscaledTime < end) yield return null;
            Assert.AreEqual(Vector2.zero, _feedback.Rumble);
        }

        [UnityTest]
        public IEnumerator APause_AWindowLeft_AndTheSetting_StopItAtOnce()
        {
            yield return Ready();

            _feedback.TriggerRumble(1f, 1f, 5f);
            _manager.PauseGame();
            Assert.AreEqual(Vector2.zero, _feedback.Rumble, "paused");
            _manager.ResumeGame();

            _feedback.TriggerRumble(1f, 1f, 5f);
            _feedback.SendMessage("OnApplicationFocus", false);
            Assert.AreEqual(Vector2.zero, _feedback.Rumble, "another window in front");
            _feedback.TriggerRumble(1f, 1f, 5f);
            Assert.AreEqual(Vector2.zero, _feedback.Rumble, "and it stays quiet behind it");
            _feedback.SendMessage("OnApplicationFocus", true);

            _feedback.TriggerRumble(1f, 1f, 5f);
            GameSettings.Haptics = false;
            Assert.AreEqual(Vector2.zero, _feedback.Rumble, "switched off");
            _feedback.TriggerRumble(1f, 1f, 5f);
            _feedback.TestBuzz();
            Assert.AreEqual(Vector2.zero, _feedback.Rumble);

            GameSettings.Haptics = true;
            _feedback.TestBuzz();
            Assert.Greater(_feedback.Rumble.x, 0f, "switched on, it can be felt");
            Assert.Greater(_feedback.Rumble.y, 0f);
        }

        [UnityTest]
        public IEnumerator TheResults_LetTheLastShotRunOut()
        {
            yield return Ready();
            _feedback.TriggerRumble(1f, 1f, 5f);
            _manager.EndRun();
            Assert.AreEqual(GameState.GameOver, _manager.CurrentState);
            Assert.AreEqual(Vector2.one, _feedback.Rumble);
            yield return null;
            Assert.AreEqual(Vector2.one, _feedback.Rumble);
        }
    }
}
