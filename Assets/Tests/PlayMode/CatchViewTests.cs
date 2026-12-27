using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Object = UnityEngine.Object;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A catch is seen before its results: the view leaves the rider for a spot in front of the Sasquatch, the
    /// results wait two and a half seconds or for a press, and every other ending has them at once. The run is
    /// over and recorded from the first moment, and the next one has the rider's own view again.
    /// </summary>
    [TestFixture]
    public class CatchViewTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private GameObject _managerObject, _menusObject, _eventSystemObject, _playerObject, _beastObject, _snowObject;
        private GameManager _game;
        private GameFlowUI _menus;
        private FirstPersonCamera _view;
        private SasquatchAI _beast;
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
            GameSettings.ThirdPerson = false;
            GameSettings.CalmCamera = false;
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so they let go of what they hold in it
            foreach (GameObject thing in new[] { _menusObject, _beastObject, _playerObject, _snowObject, _managerObject, _eventSystemObject })
            {
                if (thing != null) Object.DestroyImmediate(thing);
            }
            GameSettings.ThirdPerson = _savedThirdPerson;
            GameSettings.CalmCamera = _savedCalm;
            Time.timeScale = _savedTimeScale;
            ControlScheme.SetTouch(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            base.TearDown();
        }

        /// <summary>A rider built as the scene builds one, on a run far enough for the Sasquatch, with snow under them.</summary>
        private IEnumerator Ride()
        {
            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _managerObject = new GameObject("GameManager");
            _game = _managerObject.AddComponent<GameManager>();
            _menusObject = new GameObject("GameFlowUI");
            _menus = _menusObject.AddComponent<GameFlowUI>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObject = made != null ? made.gameObject : null;
            yield return null;

            _playerObject = new GameObject("Player");
            _playerObject.tag = "Player";
            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_playerObject.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera");
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            _playerObject.AddComponent<CharacterController>();
            _playerObject.AddComponent<PlayerInput>();
            _playerObject.AddComponent<SnowboardPhysics>();
            _view = holder.AddComponent<FirstPersonCamera>();
            _playerObject.AddComponent<RiderAnimator>();

            _beastObject = new GameObject("Sasquatch");
            _beast = _beastObject.AddComponent<SasquatchAI>();
            _beast.SetPlayerReference(_playerObject.transform);
            yield return null;
            _game.SetPlayerReference(_playerObject.transform);

            _game.StartRun(GameMode.Standard);
            yield return null;
            var controller = _playerObject.GetComponent<CharacterController>();
            controller.enabled = false;
            _playerObject.transform.position += new Vector3(0f, 0f, (Constants.Sasquatch.SpawnDistance + 0.2f) * 1000f);
            controller.enabled = true;
            yield return null;
            yield return null;
            Assert.IsTrue(_beast.IsActive, "the Sasquatch should have appeared past its spawn distance");

            _snowObject = new GameObject("Snow");
            _snowObject.layer = LayerMask.NameToLayer("Ground");
            _snowObject.transform.position = _playerObject.transform.position + Vector3.down * 0.5f;
            _snowObject.AddComponent<BoxCollider>().size = new Vector3(80f, 1f, 80f);
            Physics.SyncTransforms();
        }

        private IEnumerator BeCaught()
        {
            _beastObject.transform.position = _playerObject.transform.position - Vector3.forward * 2f;
            yield return Until(() => _game.CurrentState == GameState.GameOver, 2f, "it should have caught the rider");
            Assert.AreEqual(RunEndReason.Caught, _game.LastEndReason);
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(done(), what);
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>A node of the menus that is in the picture, or null.</summary>
        private static GameObject Shown(string id)
        {
            GameObject canvas = GameObject.Find("Menu Canvas");
            Assert.IsNotNull(canvas, "the menus are built");
            foreach (RectTransform node in canvas.GetComponentsInChildren<RectTransform>(false))
            {
                if (node.name == id) return node.gameObject;
            }
            return null;
        }

        private static bool ResultsUp() => Shown(MenuLayout.OverAgain) != null;

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ACatch_IsSeenFromOutside_BeforeItsResultsComeUp()
        {
            yield return Ride();
            yield return BeCaught();
            float caught = Time.realtimeSinceStartup;
            Assert.IsNotNull(_game.LastRunResult, "recorded at the catch, not after it");

            yield return Wait(0.5f);
            if (Time.realtimeSinceStartup - caught < 2f)
            {
                Assert.IsFalse(ResultsUp(), "no results over it yet");
                Assert.IsTrue(_menus.IsMenuUp, "but the ride is over");
                Assert.AreEqual("SQUATCHED!", Shown(MenuLayout.CatchTitle).GetComponent<Text>().text);
            }

            // Outside, near, over the snow, with the Sasquatch in the picture
            Assert.IsTrue(_view.IsStaged);
            Camera eye = _view.ViewCamera;
            Vector3 beast = _beastObject.transform.position;
            Assert.That(Vector3.Distance(eye.transform.position, beast), Is.InRange(3f, 9f));
            Assert.Greater(eye.transform.position.y, _snowObject.transform.position.y + 0.8f);
            Vector3 seen = eye.WorldToViewportPoint(beast + Vector3.up * 1.4f);
            Assert.Greater(seen.z, 0f, "in front of the lens");
            Assert.That(seen.x, Is.InRange(0.05f, 0.95f));
            Assert.That(seen.y, Is.InRange(0.15f, 0.85f));
            Assert.IsFalse(_view.CameraAtHead, "the rider's own head and body are drawn");

            yield return Until(ResultsUp, 3.5f, "the results came up by themselves");
            Assert.That(Time.realtimeSinceStartup - caught, Is.GreaterThan(2.3f));
            Assert.IsTrue(_view.IsStaged, "the Sasquatch is still behind them");
        }

        [UnityTest]
        public IEnumerator ARiderCaughtInTheAir_ComesDownOntoTheSnow()
        {
            yield return Ride();
            var physics = _playerObject.GetComponent<SnowboardPhysics>();
            var controller = _playerObject.GetComponent<CharacterController>();
            controller.enabled = false;
            _playerObject.transform.position += Vector3.up * 2f;
            controller.enabled = true;
            yield return BeCaught();
            yield return Wait(1.2f);
            float snow = _snowObject.transform.position.y + 0.5f;
            Assert.AreEqual(snow, _playerObject.transform.position.y, 0.15f, "not hanging in the air");
            Assert.IsTrue(physics.IsGrounded);
        }

        [UnityTest]
        public IEnumerator ARiderCaughtMidTumble_StopsLyingInTheSnow()
        {
            yield return Ride();
            var crash = _playerObject.GetComponent<CrashHandler>();
            if (crash == null) crash = _playerObject.AddComponent<CrashHandler>();
            yield return null;
            _playerObject.GetComponent<SnowboardPhysics>().TriggerCrash(_playerObject.transform.position, 60f);
            yield return null;
            Assert.AreEqual(WipeoutPhase.Tumble, crash.Phase);
            yield return BeCaught();
            yield return Wait(2f);
            Assert.AreEqual(WipeoutPhase.Settle, crash.Phase, "the roll is over, and nobody gets up");
        }

        [UnityTest]
        public IEnumerator APress_BringsTheResults_ButNotOneOfTheMashedOnes_AndDoesNotRideAgain()
        {
            yield return Ride();
            yield return BeCaught();
            float caught = Time.realtimeSinceStartup;
            yield return Tap(_keyboard[Key.Space]);
            if (Time.realtimeSinceStartup - caught < 0.5f) Assert.IsFalse(ResultsUp(), "still mashing");

            yield return Wait(0.8f);
            yield return Tap(_keyboard[Key.Space]);
            Assert.IsTrue(ResultsUp(), "at once");
            yield return Tap(_keyboard[Key.Space]);
            Assert.AreEqual(GameState.GameOver, _game.CurrentState, "the same presses did not ride again");
        }

        [UnityTest]
        public IEnumerator ARunEndedByTheRider_HasItsResultsAtOnce()
        {
            yield return Ride();
            _game.EndRun(RunEndReason.Quit);
            yield return null;
            Assert.IsTrue(ResultsUp());
            Assert.IsFalse(_view.IsStaged);
        }

        [UnityTest]
        public IEnumerator TheNextRun_AndTheTitle_HaveTheRidersOwnViewAgain()
        {
            yield return Ride();
            yield return BeCaught();
            yield return Wait(0.8f);
            yield return Tap(_keyboard[Key.Enter]);
            Assert.IsTrue(ResultsUp());

            // Past the page's own wait, RIDE AGAIN
            yield return Wait(1.1f);
            yield return Tap(_keyboard[Key.Enter]);
            Assert.AreEqual(GameState.Playing, _game.CurrentState);
            yield return null;
            Assert.IsFalse(_view.IsStaged);
            Assert.IsFalse(_view.IsCatching);
            Assert.IsNull(Shown(MenuLayout.CatchTitle));
            Assert.Less(Vector3.Distance(_view.ViewCamera.transform.position, _playerObject.transform.position), 3f, "back in their eyes");
        }

        [UnityTest]
        public IEnumerator WithTheCalmCamera_ItCutsThere()
        {
            GameSettings.CalmCamera = true;
            yield return Ride();
            yield return BeCaught();
            yield return null;
            Vector3 at = _view.ViewCamera.transform.position;
            Assert.IsTrue(_view.IsStaged);
            yield return Wait(0.6f);
            Assert.Less(Vector3.Distance(at, _view.ViewCamera.transform.position), 0.05f, "it was there from the first frame");
        }
    }
}
