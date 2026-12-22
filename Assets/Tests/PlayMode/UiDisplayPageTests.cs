using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>The settings' DISPLAY page by the keys: into it from the settings, its three choices, and back out a page at a time.</summary>
    [TestFixture]
    public class UiDisplayPageTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private GameObject _gameManagerObj;
        private GameObject _menusObj;
        private GameObject _eventSystemObj;
        private GameManager _gameManager;
        private int _limit;
        private bool _showFps;
        private bool _edges;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _limit = GameSettings.FrameRateLimit;
            _showFps = GameSettings.ShowFps;
            _edges = GameSettings.SmoothEdges;
            GameSettings.FrameRateLimit = 60;
            GameSettings.ShowFps = false;
            GameSettings.SmoothEdges = true;

            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            _menusObj = new GameObject("GameFlowUI");
            _menusObj.AddComponent<GameFlowUI>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObj = made != null ? made.gameObject : null;
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so they let go of what they hold in it
            if (_menusObj != null) Object.DestroyImmediate(_menusObj);
            if (_gameManagerObj != null) Object.DestroyImmediate(_gameManagerObj);
            if (_eventSystemObj != null) Object.DestroyImmediate(_eventSystemObj);
            GameSettings.FrameRateLimit = _limit;
            GameSettings.ShowFps = _showFps;
            GameSettings.SmoothEdges = _edges;
            Time.timeScale = 1f;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator TheKeys_OpenIt_ChangeEachChoice_AndComeBackAPageAtATime()
        {
            yield return null;
            Click(MenuLayout.TitleSettings);
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.SetMaster), "the settings are up");

            // Up from the first row is BACK, the last; left of it is DISPLAY
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.AreEqual(DisplayText.PageHint, Words(MenuLayout.SetHint));
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(string.Empty, Words(MenuLayout.SetHint), "and right of that is BACK again");
            yield return Tap(_keyboard.leftArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(IsUp(MenuLayout.DispLimit), "the display page is up");
            Assert.IsFalse(IsUp(MenuLayout.SetMaster), "in the settings' place");
            Assert.AreEqual(DisplayText.Limit(60), Words(MenuLayout.DispLimit + MenuLayout.ValueSuffix));
            Assert.AreEqual(DisplayText.DefaultLimitHint, Words(MenuLayout.DispHint));

            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(120, GameSettings.FrameRateLimit);
            Assert.AreEqual(DisplayText.Limit(120), Words(MenuLayout.DispLimit + MenuLayout.ValueSuffix));
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(240, GameSettings.FrameRateLimit);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.AreEqual(120, GameSettings.FrameRateLimit);

            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(DisplayText.EdgesOnHint, Words(MenuLayout.DispHint));
            Assert.AreEqual("ON", Words(MenuLayout.DispEdges + MenuLayout.ValueSuffix));
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(GameSettings.SmoothEdges);
            Assert.AreEqual("OFF", Words(MenuLayout.DispEdges + MenuLayout.ValueSuffix));
            Assert.AreEqual(DisplayText.EdgesOffHint, Words(MenuLayout.DispHint));

            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(DisplayText.CounterHint, Words(MenuLayout.DispHint));
            Assert.AreEqual("OFF", Words(MenuLayout.DispFps + MenuLayout.ValueSuffix));
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(GameSettings.ShowFps);
            Assert.AreEqual("ON", Words(MenuLayout.DispFps + MenuLayout.ValueSuffix));

            // Esc leaves for the settings with the cursor on DISPLAY, and again for the title
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.SetMaster));
            Assert.IsFalse(IsUp(MenuLayout.DispLimit));
            Assert.AreEqual(DisplayText.PageHint, Words(MenuLayout.SetHint));
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.TitlePlay));
        }

        [UnityTest]
        public IEnumerator FromAPause_ItComesBackToThePause()
        {
            yield return null;
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            ControlScheme.RequestPause();
            Click(MenuLayout.PauseSettings);
            Click(MenuLayout.SetDisplay);
            Assert.IsTrue(IsUp(MenuLayout.DispLimit));
            Click(MenuLayout.DispBack);
            Assert.IsTrue(IsUp(MenuLayout.SetMaster));
            Click(MenuLayout.SetBack);
            Assert.IsTrue(IsUp(MenuLayout.PauseResume), "back over the stopped run");
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        private static void Click(string id)
        {
            Transform row = Node(id);
            row.GetComponent<UiClickable>().OnPointerClick(new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, row.position)
            });
        }

        private static bool IsUp(string id) => Node(id).gameObject.activeInHierarchy;

        private static string Words(string id) => Node(id).GetComponent<Text>().text;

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
