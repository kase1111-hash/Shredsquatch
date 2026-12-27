using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// SPACE and the gamepad's A close a page and jump. The press that closed one (RESUME, a
    /// receipt, RIDE AGAIN) never jumps, however long it is held, through the count before the ride
    /// goes on too; the next press does. A rider put
    /// together in code on a slope, with the menus up.
    /// </summary>
    [TestFixture]
    public class PageJumpTests : InputTestFixture
    {
        private const string ProgressKey = "PlayerProgress";
        private const float Frame = 1f / 60f;
        private const float Grade = 0.23f;

        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private float _savedCaptureDeltaTime;
        private string _savedProgress;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _menusObject;
        private GameObject _eventSystemObject;
        private GameObject _slope;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private JumpController _jump;
        private GameFlowUI _menus;
        private int _jumps;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _jumps = 0;

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
            _menusObject = new GameObject("GameFlowUI");
            _menus = _menusObject.AddComponent<GameFlowUI>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObject = made != null ? made.gameObject : null;
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so they let go of what they hold in it
            if (_rider != null) Object.DestroyImmediate(_rider);
            if (_slope != null) Object.DestroyImmediate(_slope);
            if (_menusObject != null) Object.DestroyImmediate(_menusObject);
            if (_managerObject != null) Object.DestroyImmediate(_managerObject);
            if (_eventSystemObject != null) Object.DestroyImmediate(_eventSystemObject);

            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            if (_savedProgress != null) PlayerPrefs.SetString(ProgressKey, _savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Resume_ByTheSpaceBar_IsNoJump_AndTheNextPressIs()
        {
            yield return Riding();
            _manager.PauseGame();
            yield return Frames(3);
            yield return ClosesThePage_WithoutAJump(_keyboard.spaceKey);
        }

        [UnityTest]
        public IEnumerator Resume_ByTheGamepadsA_IsNoJump_AndTheNextPressIs()
        {
            yield return Riding();
            _manager.PauseGame();
            yield return Frames(3);
            yield return ClosesThePage_WithoutAJump(_gamepad.buttonSouth);
        }

        [UnityTest]
        public IEnumerator Resume_ByATapInOneFrame_IsNoJump()
        {
            yield return Riding();
            _manager.PauseGame();
            yield return Frames(3);
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            yield return CountedIn();
            yield return Frames(30);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.AreEqual(0, _jumps);
        }

        [UnityTest]
        public IEnumerator AReceipt_ByTheSpaceBar_IsNoJump()
        {
            yield return Riding();
            yield return SoldACoffee();
            yield return ClosesThePage_WithoutAJump(_keyboard.spaceKey);
        }

        [UnityTest]
        public IEnumerator AReceipt_ByTheGamepadsA_IsNoJump()
        {
            yield return Riding();
            yield return SoldACoffee();
            yield return ClosesThePage_WithoutAJump(_gamepad.buttonSouth);
        }

        [UnityTest]
        public IEnumerator RideAgain_ByTheGamepadsA_IsNoJump()
        {
            yield return Riding();
            _manager.EndRun(RunEndReason.Caught);
            yield return Unlocked(1.2f);
            yield return ClosesThePage_WithoutAJump(_gamepad.buttonSouth);
        }

        [UnityTest]
        public IEnumerator RideAgain_ByTheSpaceBar_IsNoJump()
        {
            yield return Riding();
            _manager.EndRun(RunEndReason.Caught);
            yield return Unlocked(1.2f);
            yield return ClosesThePage_WithoutAJump(_keyboard.spaceKey);
        }

        [UnityTest]
        public IEnumerator AGrind_IsNotATrickLanded()
        {
            yield return Riding();
            _manager.AddTrickScore(500, 1);
            _manager.AddTrickScore(900, 4, ScoreSource.Grind);
            RunStats run = _manager.CurrentRun;
            Assert.AreEqual(1, run.TrickCount);
            Assert.AreEqual(500, run.BestTrick, "the best of the tricks");
            Assert.AreEqual(4, run.MaxCombo, "a grind keeps the combo");
            Assert.AreEqual(1, run.TimesFrom(ScoreSource.Trick));
            Assert.AreEqual(1, run.TimesFrom(ScoreSource.Grind));
            Assert.AreEqual(1400, run.TrickScore);
        }

        /// <summary>
        /// Press the button on the page that is up and keep it down into the ride, let it go, and
        /// press it again: only that one is a jump.
        /// </summary>
        private IEnumerator ClosesThePage_WithoutAJump(ButtonControl button)
        {
            Assert.AreNotEqual(GameState.Playing, _manager.CurrentState, "a page is up");
            Press(button);
            yield return Frames(2);
            yield return CountedIn();
            yield return Frames(10);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState, "the press closed the page");
            Release(button);
            yield return Frames(30);
            Assert.AreEqual(0, _jumps, "and was not a jump");

            yield return Until(() => _physics.IsGrounded, 2f);
            Assert.IsTrue(_physics.IsGrounded, "on the snow for a jump");
            Press(button);
            yield return Frames(8);
            Release(button);
            yield return Frames(6);
            Assert.AreEqual(1, _jumps, "the next press is one");
        }

        private IEnumerator SoldACoffee()
        {
            _manager.CurrentRun.CoinsCollected = 130;
            Assert.AreEqual(CoffeeSale.Sold, _manager.BuyCoffee());
            yield return Unlocked(0.8f);

            // The first press prints the rest of the receipt
            Press(_keyboard.enterKey);
            yield return null;
            Release(_keyboard.enterKey);
            Assert.AreEqual(GameState.Paused, _manager.CurrentState);
            yield return Unlocked(0.6f);
        }

        /// <summary>A long slope with the rider on it, set off and on the snow.</summary>
        private IEnumerator Riding()
        {
            float angle = Mathf.Atan(Grade) * Mathf.Rad2Deg;
            Quaternion tilt = Quaternion.Euler(angle, 0f, 0f);
            _slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _slope.name = "Slope";
            _slope.transform.rotation = tilt;
            _slope.transform.position = tilt * new Vector3(0f, -0.5f, 450f);
            _slope.transform.localScale = new Vector3(60f, 1f, 1000f);

            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 0f), Quaternion.identity);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _jump = _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            yield return Until(() => _physics.IsGrounded, 2f);
            yield return Frames(20);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            _jump.OnJump += airtime => _jumps++;
        }

        /// <summary>Past the moment a new page takes no presses.</summary>
        private static IEnumerator Unlocked(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until) yield return null;
        }

        /// <summary>Through 3, 2, 1, which a rider at speed gets before a stopped ride goes on.</summary>
        private IEnumerator CountedIn()
        {
            float until = Time.realtimeSinceStartup + 20f;
            while (_menus.IsCountingIn && Time.realtimeSinceStartup < until) yield return null;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }
    }
}
