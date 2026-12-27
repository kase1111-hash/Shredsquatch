using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// 3, 2, 1 before a paused ride goes on: the slope stands still under the HUD meanwhile, the pause key leads
    /// back to the pause page, a rider who stands goes on at once, and a thumb already on JUMP is taken up.
    /// </summary>
    [TestFixture]
    public class CountInRideTests : InputTestFixture
    {
        private const string ProgressKey = "PlayerProgress";
        private const float Fast = 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private string _savedProgress;
        private GameManager _manager;
        private GameFlowUI _menus;
        private GameObject _rider;
        private PlayerInput _input;
        private SnowboardPhysics _physics;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            EnhancedTouchSupport.Enable();

            _savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Touchscreen>();
            ControlScheme.SetTouch(false);

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _manager = Make("GameManager").AddComponent<GameManager>();
            _menus = Make("GameFlowUI").AddComponent<GameFlowUI>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            if (made != null) _made.Add(made.gameObject);
            Make("HUD").AddComponent<HUDController>();
        }

        [TearDown]
        public override void TearDown()
        {
            // The last made first, all before the Input System is put back
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            ControlScheme.SetTouch(false);
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_savedProgress != null) PlayerPrefs.SetString(ProgressKey, _savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            EnhancedTouchSupport.Disable();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Resume_CountsThreeTwoOne_OverTheStoppedSlope()
        {
            yield return PausedAt(Fast);
            Assert.IsFalse(CanvasOf("HUD Canvas").gameObject.activeSelf, "no HUD under the pause page");
            Vector3 stood = _rider.transform.position;

            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(_menus.IsCountingIn);
            Assert.IsFalse(_menus.IsMenuUp, "the pause page is gone");
            Assert.IsFalse(IsUp(MenuLayout.PauseResume));
            Assert.AreEqual("3", Number());
            Assert.IsTrue(CanvasOf("HUD Canvas").gameObject.activeSelf, "the HUD is back already");

            var shown = new List<string> { "3" };
            yield return CountedOut(() =>
            {
                Assert.AreEqual(0f, Time.timeScale);
                Assert.AreEqual(stood, _rider.transform.position, "nothing moves yet");
                if (shown[shown.Count - 1] != Number()) shown.Add(Number());
            });
            CollectionAssert.AreEqual(new[] { "3", "2", "1" }, shown);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(IsUp(MenuLayout.CountInNumber));
            Assert.Greater(_physics.CurrentSpeedKmh, 10f, "as fast as before the pause");
        }

        [UnityTest]
        public IEnumerator ThePauseKeyInTheCount_LeadsBackToThePausePage()
        {
            foreach (ButtonControl key in new ButtonControl[] { _keyboard.escapeKey, _keyboard.pKey, _gamepad.startButton })
            {
                if (_rider == null) yield return PausedAt(Fast);
                yield return Tap(key);
                Assert.IsTrue(_menus.IsCountingIn, key.name + " resumes, after the count");
                yield return Tap(key);
                Assert.IsFalse(_menus.IsCountingIn);
                Assert.IsTrue(IsUp(MenuLayout.PauseResume), key.name + " in the count pauses again");
                Assert.IsFalse(CanvasOf("HUD Canvas").gameObject.activeSelf);
                Assert.AreEqual(GameState.Paused, _manager.CurrentState);
                Assert.AreEqual(0f, Time.timeScale);
                Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "the mouse is free for the page");
            }

            // And the page works as ever: the next count is a whole one
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("3", Number());
            yield return CountedOut(null);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
        }

        [UnityTest]
        public IEnumerator ARiderWhoStands_GoesOnAtOnce()
        {
            yield return PausedAt(0f);
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(_menus.IsCountingIn);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
        }

        [UnityTest]
        public IEnumerator OnTouch_PausesFromTheCount_AndAThumbHeldOnJumpIsTakenUp()
        {
            Make("TouchControls").AddComponent<TouchControls>();
            yield return PausedAt(Fast);
            ControlScheme.SetTouch(true);

            Click(MenuLayout.PauseResume);
            Assert.IsTrue(_menus.IsCountingIn);
            Assert.AreNotEqual(CursorLockMode.Locked, Cursor.lockState, "fingers need no mouse");
            yield return null;
            yield return Touch(1, PixelCentre(TouchLayout.Pause));
            Assert.IsTrue(IsUp(MenuLayout.PauseResume), "the pause button works in the count");

            Click(MenuLayout.PauseResume);
            yield return null;
            BeginTouch(2, PixelCentre(TouchLayout.Jump), queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.JumpHeld, "nothing reaches the rider in the count");
            yield return CountedOut(null);
            yield return null;
            Assert.IsTrue(_input.JumpHeld, "held as the ride goes on");
            EndTouch(2, PixelCentre(TouchLayout.Jump), queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.JumpHeld);
        }

        [UnityTest]
        public IEnumerator AJumpKeyPressedInTheCount_ChargesAsTheRideGoesOn_ButNotTheOneThatChoseResume()
        {
            yield return PausedAt(Fast);
            var jump = _rider.GetComponent<JumpController>();
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_menus.IsCountingIn);
            yield return CountedOut(null);
            yield return null;
            yield return null;
            Assert.IsFalse(jump.IsCharging, "SPACE is still the page's");
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;

            _physics.SetSpeedAfterRecovery(Fast);
            _manager.PauseGame();
            yield return null;
            yield return null;
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(_menus.IsCountingIn);
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return CountedOut(null);
            yield return null;
            yield return null;
            Assert.IsTrue(jump.IsCharging, "pressed in the count and held");
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
        }

        /// <summary>A run under way with the rider at this speed (km/h), and the pause page up over it.</summary>
        private IEnumerator PausedAt(float kmh)
        {
            GameObject snow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(snow);
            snow.transform.position = new Vector3(0f, -0.5f, 200f);
            snow.transform.localScale = new Vector3(60f, 1f, 500f);

            _rider = Make("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 0f), Quaternion.identity);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _input = _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<PlayerController>();
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            yield return null;
            yield return null;
            _physics.SetSpeedAfterRecovery(kmh);
            _manager.PauseGame();
            yield return null;
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.PauseResume), "the pause page is up");
        }

        /// <summary>Until the count is through, looking on each frame.</summary>
        private IEnumerator CountedOut(System.Action look)
        {
            float until = Time.realtimeSinceStartup + 20f;
            while (_menus.IsCountingIn && Time.realtimeSinceStartup < until)
            {
                look?.Invoke();
                yield return null;
            }
            Assert.AreEqual(GameState.Playing, _manager.CurrentState, "the count came to an end");
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        private IEnumerator Touch(int id, Vector2 at)
        {
            BeginTouch(id, at, queueEventOnly: true);
            yield return null;
            EndTouch(id, at, queueEventOnly: true);
            yield return null;
        }

        /// <summary>The centre of a control, in screen pixels (where touches come from).</summary>
        private static Vector2 PixelCentre(string id)
        {
            if (Screen.width <= 0 || Screen.height <= 0) Assert.Ignore("No screen to touch in this run");
            UiLayoutSolver.CanvasSize(Screen.width, Screen.height, out float width, out float height, out float scale);
            UiRect r = UiLayoutSolver.Solve(TouchLayout.Build(UiFormats.For(width, height)), width, height)[id];
            return new Vector2((r.X + 0.5f * r.W) * scale, (r.Y + 0.5f * r.H) * scale);
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private static void Click(string id)
        {
            Transform row = Node(id, "Menu Canvas");
            row.GetComponent<UiClickable>().OnPointerClick(new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, row.position)
            });
        }

        private static string Number() => Node(MenuLayout.CountInNumber, "Menu Canvas").GetComponent<Text>().text;

        private static bool IsUp(string id, string canvas = "Menu Canvas") => Node(id, canvas).gameObject.activeInHierarchy;

        private static Canvas CanvasOf(string name)
        {
            // The HUD's canvas is off while a page is up, so it is not to be found by name alone
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.name == name) return canvas;
            }
            Assert.Fail("no " + name);
            return null;
        }

        private static Transform Node(string id, string canvas)
        {
            foreach (Transform node in CanvasOf(canvas).GetComponentsInChildren<Transform>(true))
            {
                if (node.name == id) return node;
            }
            Assert.Fail("no node " + id + " on the " + canvas);
            return null;
        }
    }
}
