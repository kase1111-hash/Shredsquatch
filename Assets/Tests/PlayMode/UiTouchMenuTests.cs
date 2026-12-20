using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The menus with the on-screen touch controls: the pause button pauses a run being ridden
    /// and nothing else, a tap on the left of a row that steps through values steps it back and a
    /// tap anywhere else steps it on, and the footers name the controls in use.
    /// </summary>
    [TestFixture]
    public class UiTouchMenuTests
    {
        private GameObject _gameManagerObj;
        private GameObject _menusObj;
        private GameManager _gameManager;
        private GameFlowUI _menus;
        private GameObject _eventSystemObj;
        private float _masterVolume;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _masterVolume = GameSettings.MasterVolume;
            ControlScheme.SetTouch(false);

            // The menus make an EventSystem when there is none; the test takes away only its own
            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;

            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            _menusObj = new GameObject("GameFlowUI");
            _menus = _menusObj.AddComponent<GameFlowUI>();

            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObj = made != null ? made.gameObject : null;

            // Start: the title comes up
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ControlScheme.SetTouch(false);
            GameSettings.MasterVolume = _masterVolume;
            Time.timeScale = 1f;

            if (_menusObj != null) Object.Destroy(_menusObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            if (_eventSystemObj != null) Object.Destroy(_eventSystemObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseButton_PausesARideBeingRidden()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.IsFalse(_menus.IsMenuUp, "no page over a ride");

            ControlScheme.RequestPause();

            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            Assert.AreEqual(0f, Time.timeScale, "the run froze");
            Assert.IsTrue(_menus.IsMenuUp, "the pause page came up");

            // Tapped again over the pause page it does nothing: RESUME is the way back
            yield return null;
            ControlScheme.RequestPause();
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            Assert.IsTrue(_menus.IsMenuUp);
        }

        [UnityTest]
        public IEnumerator PauseButton_DoesNothingOnAMenu()
        {
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            Assert.IsTrue(_menus.IsMenuUp, "the title is up");

            ControlScheme.RequestPause();
            yield return null;

            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(_menus.IsMenuUp, "still on the title");
        }

        [UnityTest]
        public IEnumerator PauseButton_IsLetGoWithTheMenus()
        {
            Object.Destroy(_menusObj);
            _menusObj = null;
            yield return null;

            // Nothing is listening now, so a ride goes on
            _gameManager.StartRun(GameMode.Standard);
            ControlScheme.RequestPause();
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator SettingsRow_TapOnTheLeftStepsBack_ElsewhereStepsOn()
        {
            Tap(MenuLayout.TitleSettings, 0.5f);
            yield return null;
            Assert.IsTrue(Node(MenuLayout.SetMaster).gameObject.activeInHierarchy, "the settings page is up");

            GameSettings.MasterVolume = 0.5f;

            Tap(MenuLayout.SetMaster, 0.8f);
            Assert.AreEqual(0.55f, GameSettings.MasterVolume, 1e-4f, "a tap on the right steps on");

            Tap(MenuLayout.SetMaster, 0.2f);
            Assert.AreEqual(0.5f, GameSettings.MasterVolume, 1e-4f, "a tap on the left steps back");

            Tap(MenuLayout.SetMaster, 0.35f);
            Assert.AreEqual(0.45f, GameSettings.MasterVolume, 1e-4f, "the left is the first 40 % of the row");

            Tap(MenuLayout.SetMaster, 0.45f);
            Assert.AreEqual(0.5f, GameSettings.MasterVolume, 1e-4f, "just past it steps on");

            // Stepping back never wraps round from the bottom
            GameSettings.MasterVolume = 0f;
            Tap(MenuLayout.SetMaster, 0.1f);
            Assert.AreEqual(0f, GameSettings.MasterVolume, 1e-4f);
        }

        [UnityTest]
        public IEnumerator ModeRow_TapOnTheLeftStepsBack_ElsewhereStepsOn()
        {
            GameMode start = _menus.SelectedMode;

            Tap(MenuLayout.TitleMode, 0.8f);
            GameMode next = _menus.SelectedMode;
            Assert.AreNotEqual(start, next, "a tap on the right steps on");

            Tap(MenuLayout.TitleMode, 0.2f);
            Assert.AreEqual(start, _menus.SelectedMode, "a tap on the left steps back");

            // Back from the first of three modes is the third: neither of the others
            Tap(MenuLayout.TitleMode, 0.2f);
            Assert.AreNotEqual(start, _menus.SelectedMode);
            Assert.AreNotEqual(next, _menus.SelectedMode);

            // Any other row still does what selecting it does
            Assert.IsTrue(_menus.IsMenuUp);
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Footers_NameTheControlsInUse()
        {
            Text controls = Label(MenuLayout.TitleControls);
            Text toys = Label(MenuLayout.TitleToyControls);
            Text nav = Label(MenuLayout.TitleNavHint);
            Text settingsNav = Label(MenuLayout.SetNavHint);
            string keysControls = controls.text;
            string keysToys = toys.text;
            string keysNav = nav.text;
            string keysSettingsNav = settingsNav.text;
            StringAssert.Contains("SPACE", keysControls, "the keys to start with");

            ControlScheme.SetTouch(true);
            Assert.AreEqual(TouchText.TitleControls, controls.text);
            Assert.AreEqual(TouchText.TitleToyControls, toys.text);
            Assert.AreEqual(TouchText.TitleNav, nav.text);

            // A page not showing is ready in the touch words for when it opens
            Assert.AreEqual(TouchText.SettingsNav, settingsNav.text);
            Assert.AreEqual(TouchText.PauseNav, Label("pauseNavHint").text);
            Assert.AreEqual(TouchText.ResultsNav, Label("overNavHint").text);

            yield return null;
            ControlScheme.SetTouch(false);
            Assert.AreEqual(keysControls, controls.text);
            Assert.AreEqual(keysToys, toys.text);
            Assert.AreEqual(keysNav, nav.text);
            Assert.AreEqual(keysSettingsNav, settingsNav.text);
        }

        /// <summary>
        /// Taps a menu row this far across it from its left edge, as the EventSystem passes a tap
        /// on: a click on the row's UiClickable at that point on the screen.
        /// </summary>
        private static void Tap(string id, float across)
        {
            var row = (RectTransform)Node(id);
            var corners = new Vector3[4];
            row.GetWorldCorners(corners);
            Vector3 point = (corners[0] + corners[2]) * 0.5f;
            point.x = Mathf.Lerp(corners[0].x, corners[2].x, across);

            Canvas canvas = row.GetComponentInParent<Canvas>().rootCanvas;
            Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var tap = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(eventCamera, point)
            };

            UiClickable clickable = row.GetComponent<UiClickable>();
            Assert.IsNotNull(clickable, id + " takes taps");
            clickable.OnPointerClick(tap);
        }

        private static Text Label(string id)
        {
            Text text = Node(id).GetComponent<Text>();
            Assert.IsNotNull(text, id + " is a text");
            return text;
        }

        /// <summary>A node of the menus by its id, on a page that is showing or not.</summary>
        private static Transform Node(string id)
        {
            GameObject canvas = GameObject.Find("Menu Canvas");
            Assert.IsNotNull(canvas, "the menus' canvas");
            foreach (Transform node in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (node.name == id) return node;
            }
            Assert.Fail("no menu node " + id);
            return null;
        }
    }
}
