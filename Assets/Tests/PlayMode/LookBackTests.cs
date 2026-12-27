using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Object = UnityEngine.Object;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The look-back key (B, left stick click) turns either view round while it is held and lets it come back
    /// after; and with the calm camera nothing shakes, kicks or widens the view.
    /// </summary>
    [TestFixture]
    public class LookBackTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private GameObject _managerObject, _rider;
        private GameManager _game;
        private FirstPersonCamera _view;
        private PlayerInput _input;
        private bool _savedThirdPerson, _savedCalm;
        private float _savedTimeScale;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 1f;

            // The settings are the player's own: put them back afterwards
            _savedThirdPerson = GameSettings.ThirdPerson;
            _savedCalm = GameSettings.CalmCamera;
            GameSettings.CalmCamera = false;
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so they let go of what they hold in it
            if (_rider != null) Object.DestroyImmediate(_rider);
            if (_managerObject != null) Object.DestroyImmediate(_managerObject);
            GameSettings.ThirdPerson = _savedThirdPerson;
            GameSettings.CalmCamera = _savedCalm;
            Time.timeScale = _savedTimeScale;
            ControlScheme.SetTouch(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            base.TearDown();
        }

        private IEnumerator Ride(bool chaseView)
        {
            GameSettings.ThirdPerson = chaseView;
            _managerObject = new GameObject("GameManager");
            _game = _managerObject.AddComponent<GameManager>();
            yield return null;

            // Far from anything else in the test scene, and standing still: no physics to move it
            _rider = new GameObject("Rider");
            _rider.transform.position = new Vector3(3000f, 900f, 0f);
            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera");
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            _input = _rider.AddComponent<PlayerInput>();
            _view = holder.AddComponent<FirstPersonCamera>();
            _rider.AddComponent<RiderAnimator>();
            yield return null;

            _game.StartRun(GameMode.Standard);
            yield return Wait(0.4f);
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            int frames = 0;
            while (Time.realtimeSinceStartup < end || frames++ < 3) yield return null;
        }

        private Vector3 Ahead()
        {
            Vector3 ahead = _view.ViewCamera.transform.forward;
            ahead.y = 0f;
            return ahead.normalized;
        }

        private IEnumerator BackAndForth(ButtonControl key)
        {
            Assert.AreEqual(0f, _view.LookYaw, 1f);
            Assert.Greater(Ahead().z, 0.95f, "down the slope");

            Press(key, queueEventOnly: true);
            yield return Wait(0.4f);
            Assert.IsTrue(_input.LookBackHeld);
            Assert.Greater(Mathf.Abs(_view.LookYaw), 178f, "a quick throw goes back there");
            Assert.Less(Ahead().z, -0.95f, "up the slope");

            Release(key, queueEventOnly: true);
            yield return Wait(0.4f);
            Assert.AreEqual(0f, _view.LookYaw, 1f);
            Assert.Greater(Ahead().z, 0.95f, "and back");
        }

        [UnityTest]
        public IEnumerator Held_TheEyesLookBack_AndComeBack()
        {
            yield return Ride(false);
            yield return BackAndForth(_keyboard[Key.B]);

            // Wherever the player was looking before
            _view.SetLook(-40f, 10f);
            yield return BackAndForthFrom();
        }

        private IEnumerator BackAndForthFrom()
        {
            Press(_keyboard[Key.B], queueEventOnly: true);
            yield return Wait(0.4f);
            Assert.Greater(Mathf.Abs(_view.LookYaw), 178f);
            Release(_keyboard[Key.B], queueEventOnly: true);
            yield return Wait(0.4f);
            Assert.AreEqual(0f, _view.LookYaw, 1f, "straight ahead");
        }

        [UnityTest]
        public IEnumerator Held_TheChaseViewStandsBelowTheRider_AndToOneSide()
        {
            yield return Ride(true);
            float z = _rider.transform.position.z;
            Assert.Less(_view.ViewCamera.transform.position.z, z - 3f, "behind them");
            Press(_keyboard[Key.B], queueEventOnly: true);
            yield return Wait(0.4f);
            Assert.Greater(_view.ViewCamera.transform.position.z, z + 3f, "in front of them");
            Assert.Greater(Mathf.Abs(_view.ViewCamera.transform.position.x - _rider.transform.position.x), 0.7f,
                "the rider does not hide what is behind them");
            Release(_keyboard[Key.B], queueEventOnly: true);
            yield return Wait(0.4f);
            Assert.Less(_view.ViewCamera.transform.position.z, z - 3f);
        }

        [UnityTest]
        public IEnumerator AMenu_EndsIt_UntilTheKeyIsPressedAgain()
        {
            yield return Ride(false);
            Press(_keyboard[Key.B], queueEventOnly: true);
            yield return Wait(0.4f);
            _game.PauseGame();
            yield return Wait(0.1f);
            Assert.IsFalse(_input.LookBackHeld);
            Assert.AreEqual(0f, _view.LookYaw, 1f);

            _game.ResumeGame();
            yield return Wait(0.4f);
            Assert.IsFalse(_input.LookBackHeld, "held since the menu");
            Release(_keyboard[Key.B], queueEventOnly: true);
            yield return null;
            Press(_keyboard[Key.B], queueEventOnly: true);
            yield return Wait(0.4f);
            Assert.Greater(Mathf.Abs(_view.LookYaw), 178f);

            ControlScheme.SetTouch(true);
            yield return null;
            Assert.IsFalse(_input.LookBackHeld, "not on the touch controls");
        }

        [UnityTest]
        public IEnumerator TheCalmCamera_DoesNotShakeOrKick_AndIsStillAtOnceUnderThePauseMenu()
        {
            yield return Ride(false);
            Quaternion still = _view.ViewCamera.transform.rotation;
            _view.AddShake(20f);
            _view.AddKick(6f);
            yield return null;
            yield return null;
            Assert.Greater(Quaternion.Angle(still, _view.ViewCamera.transform.rotation), 0.2f, "it moves as a rule");

            _game.PauseGame();
            GameSettings.CalmCamera = true;
            yield return null;
            Quaternion calm = _view.ViewCamera.transform.rotation;
            yield return null;
            Assert.Less(Quaternion.Angle(calm, _view.ViewCamera.transform.rotation), 0.05f, "changed in the menu, still at once");

            _game.ResumeGame();
            yield return Wait(0.3f);
            calm = _view.ViewCamera.transform.rotation;
            _view.AddShake(20f);
            _view.AddKick(6f);
            yield return null;
            yield return null;
            Assert.Less(Quaternion.Angle(calm, _view.ViewCamera.transform.rotation), 0.5f, "nothing shakes it");
        }
    }
}
