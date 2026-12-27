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
    /// and nothing else, a tap left of the middle of a stepping row's value (its bar, or the
    /// words of "&lt;  NAME  &gt;") steps it back and a tap right of it steps it on, the footers
    /// name the controls in use, and the rows that throw a run away or leave (RESTART, END RUN,
    /// QUIT) take a second tap on touch, where a click acts at once until the run is a kilometre old.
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

        private RiderSkinType _rider;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _masterVolume = GameSettings.MasterVolume;
            _rider = GameSettings.RiderSkin;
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
            GameSettings.RiderSkin = _rider;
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
            // A ride under way with no page over it, so menus still listening would pause it
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            Assert.IsFalse(_menus.IsMenuUp, "no page over the ride");

            Object.Destroy(_menusObj);
            _menusObj = null;
            yield return null;

            // Nothing is listening now, so the ride goes on
            ControlScheme.RequestPause();
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator LevelRow_TapLeftOfTheBarsMiddleStepsBack_RightOfItStepsOn()
        {
            Tap(MenuLayout.TitleSettings, 0.5f);
            yield return null;
            Assert.IsTrue(Node(MenuLayout.SetMaster).gameObject.activeInHierarchy, "the settings page is up");

            string bar = MenuLayout.SetMaster + MenuLayout.BarSuffix;
            GameSettings.MasterVolume = 0.5f;

            Tap(MenuLayout.SetMaster, 0.75f, bar);
            Assert.AreEqual(0.55f, GameSettings.MasterVolume, 1e-4f, "a tap on the bar's right half steps on");

            Tap(MenuLayout.SetMaster, 0.25f, bar);
            Assert.AreEqual(0.5f, GameSettings.MasterVolume, 1e-4f, "a tap on the bar's left half steps back");

            Tap(MenuLayout.SetMaster, 0.45f, bar);
            Assert.AreEqual(0.45f, GameSettings.MasterVolume, 1e-4f, "just left of the middle is still back");

            Tap(MenuLayout.SetMaster, 0.55f, bar);
            Assert.AreEqual(0.5f, GameSettings.MasterVolume, 1e-4f, "just right of it is on");

            Tap(MenuLayout.SetMaster, 0.05f);
            Assert.AreEqual(0.45f, GameSettings.MasterVolume, 1e-4f, "the row's name, left of the bar, steps back");

            Tap(MenuLayout.SetMaster, 0.97f);
            Assert.AreEqual(0.5f, GameSettings.MasterVolume, 1e-4f, "the level's number, right of the bar, steps on");

            // Neither end wraps round: a tap on the right of a full bar leaves it full, and one on
            // the left of an empty bar leaves it empty
            GameSettings.MasterVolume = 1f;
            Tap(MenuLayout.SetMaster, 0.75f, bar);
            Assert.AreEqual(1f, GameSettings.MasterVolume, 1e-4f, "no wrap from the top");

            GameSettings.MasterVolume = 0f;
            Tap(MenuLayout.SetMaster, 0.25f, bar);
            Assert.AreEqual(0f, GameSettings.MasterVolume, 1e-4f, "no wrap from the bottom");
        }

        [UnityTest]
        public IEnumerator ChoiceRow_TapOnTheBackArrowStepsBack_OnTheOtherStepsOn()
        {
            // Every outfit is open from the start, so the rider's row is a choice: "<  NAME  >",
            // drawn at the right end of its row, so even its "<" is right of the row's middle
            GameSettings.RiderSkin = RiderSkinType.ToySoldier;
            Tap(MenuLayout.TitleSettings, 0.5f);
            yield return null;
            string value = MenuLayout.SetRider + MenuLayout.ValueSuffix;
            StringAssert.StartsWith("<", Label(value).text, "the row shows its arrows");

            TapWords(MenuLayout.SetRider, value, 0.04f);
            Assert.AreEqual(RiderSkinType.Classic, GameSettings.RiderSkin, "a tap on < steps back");

            TapWords(MenuLayout.SetRider, value, 0.96f);
            Assert.AreEqual(RiderSkinType.ToySoldier, GameSettings.RiderSkin, "a tap on > steps on");

            TapWords(MenuLayout.SetRider, value, 0.96f);
            Assert.AreNotEqual(RiderSkinType.ToySoldier, GameSettings.RiderSkin, "and on again");
            Assert.AreNotEqual(RiderSkinType.Classic, GameSettings.RiderSkin);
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
        public IEnumerator DifficultyRow_TapOnTheLeftStepsBack_ElsewhereStepsOn()
        {
            Difficulty start = _menus.SelectedDifficulty;
            GameMode mode = _menus.SelectedMode;

            Tap(MenuLayout.TitleDifficulty, 0.8f);
            Assert.AreEqual(Difficulties.Next(start, 1, _gameManager.Progress), _menus.SelectedDifficulty);
            Assert.AreEqual(DifficultyText.Row(_menus.SelectedDifficulty), RowLabel(MenuLayout.TitleDifficulty).text);
            Assert.AreEqual(Difficulties.Hint(_menus.SelectedDifficulty), Label(MenuLayout.TitleModeHint).text);

            Tap(MenuLayout.TitleDifficulty, 0.2f);
            Assert.AreEqual(start, _menus.SelectedDifficulty);
            Tap(MenuLayout.TitleDifficulty, 0.2f);
            Assert.AreEqual(Difficulties.Next(start, -1, _gameManager.Progress), _menus.SelectedDifficulty);

            Assert.AreEqual(mode, _menus.SelectedMode, "the mode is another row's");
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState, "and nothing was started");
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

        [UnityTest]
        public IEnumerator EndRun_OnTouch_TakesASecondTap()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            PauseTheRide();
            ControlScheme.SetTouch(true);

            // The first tap only asks for another, so a finger that slips off RESUME loses nothing
            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState, "one tap ended the run");
            Assert.AreEqual(TouchText.ConfirmEnd, RowLabel(MenuLayout.PauseEnd).text);

            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState, "the second tap ends the run");
        }

        [UnityTest]
        public IEnumerator Restart_OnTouch_IsTakenBackByATapOnAnotherRow()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            PauseTheRide();
            ControlScheme.SetTouch(true);

            Tap(MenuLayout.PauseRestart, 0.5f);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState, "one tap restarted the run");
            Assert.AreEqual(TouchText.ConfirmRestart, RowLabel(MenuLayout.PauseRestart).text);

            Tap(MenuLayout.PauseResume, 0.5f);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState, "RESUME rides on");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(PauseRowName(MenuLayout.PauseRestart), RowLabel(MenuLayout.PauseRestart).text,
                "RESTART says its own name again");
        }

        [UnityTest]
        public IEnumerator EndRun_WithTheMouse_EndsTheRunAtOnce()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            PauseTheRide();
            Assert.IsFalse(ControlScheme.Touch, "the mouse and keys are in use");

            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState, "a click ends the run at once");
        }

        [UnityTest]
        public IEnumerator PastAKilometre_TheMouseIsAskedTwiceToo()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            PauseTheRide();
            _gameManager.CurrentRun.Distance = 1.2f;
            Assert.IsFalse(ControlScheme.Touch, "the mouse and keys are in use");

            Tap(MenuLayout.PauseRestart, 0.5f);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState, "the first click only asks");
            Assert.AreEqual(PauseText.ConfirmRestart, RowLabel(MenuLayout.PauseRestart).text);

            // Another row asks in its turn, and the first one's asking is taken back
            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(PauseRowName(MenuLayout.PauseRestart), RowLabel(MenuLayout.PauseRestart).text);
            Assert.AreEqual(PauseText.ConfirmEnd, RowLabel(MenuLayout.PauseEnd).text);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);

            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState, "the second click means it");
        }

        [UnityTest]
        public IEnumerator ArmedRow_OnTouch_GoesBackAfterThreeSeconds()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            PauseTheRide();
            ControlScheme.SetTouch(true);

            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(TouchText.ConfirmEnd, RowLabel(MenuLayout.PauseEnd).text);

            // In real time: the pause page has the game's clock stopped
            yield return new WaitForSecondsRealtime(3.2f);
            Assert.AreEqual(PauseRowName(MenuLayout.PauseEnd), RowLabel(MenuLayout.PauseEnd).text, "END RUN says its own name again");
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);

            // ...and the next tap is a first tap again: it asks, and does not end the run
            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState, "a tap after the wait ended the run");
            Assert.AreEqual(TouchText.ConfirmEnd, RowLabel(MenuLayout.PauseEnd).text);
        }

        [UnityTest]
        public IEnumerator ArmedRow_OnTouch_IsTakenBackByArmingAnother()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            PauseTheRide();
            ControlScheme.SetTouch(true);

            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(TouchText.ConfirmEnd, RowLabel(MenuLayout.PauseEnd).text);

            // RESTART arms in its place and the pause page stays up, so nothing but the taking
            // back puts END RUN's own words back
            Tap(MenuLayout.PauseRestart, 0.5f);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState, "one tap restarted the run");
            Assert.AreEqual(TouchText.ConfirmRestart, RowLabel(MenuLayout.PauseRestart).text);
            Assert.AreEqual(PauseRowName(MenuLayout.PauseEnd), RowLabel(MenuLayout.PauseEnd).text,
                "END RUN says its own name again");

            // ...and END RUN takes a first tap again: it asks, and does not end the run
            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState, "a tap on a row taken back ended the run");
            Assert.AreEqual(TouchText.ConfirmEnd, RowLabel(MenuLayout.PauseEnd).text);
            Assert.AreEqual(PauseRowName(MenuLayout.PauseRestart), RowLabel(MenuLayout.PauseRestart).text,
                "RESTART says its own name again");
        }

        [UnityTest]
        public IEnumerator Quit_OnTouch_IsTakenBackByATapOnTheModeRow()
        {
            // QUIT is on the title everywhere but in a browser tab
            ControlScheme.SetTouch(true);
            string quit = MenuLayout.BuildTitle().Find(MenuLayout.TitleQuit).Text;
            GameMode start = _menus.SelectedMode;

            Tap(MenuLayout.TitleQuit, 0.5f);
            Assert.AreEqual(TouchText.ConfirmQuit, RowLabel(MenuLayout.TitleQuit).text, "one tap only asks");

            // The mode row steps and the title stays up, so only the taking back puts QUIT's
            // words back. (No second tap on QUIT here: in the Editor it would stop play mode.)
            Tap(MenuLayout.TitleMode, 0.8f);
            Assert.AreNotEqual(start, _menus.SelectedMode, "the mode stepped on");
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            Assert.IsTrue(Node(MenuLayout.TitleQuit).gameObject.activeInHierarchy, "the title is still up");
            Assert.AreEqual(quit, RowLabel(MenuLayout.TitleQuit).text, "QUIT says its own name again");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ArmedRow_IsTakenBack_WhenTheControlsLeaveTouch()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            PauseTheRide();
            ControlScheme.SetTouch(true);

            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(TouchText.ConfirmEnd, RowLabel(MenuLayout.PauseEnd).text);

            // The keys or a pad take over: they act at once, so the row asks no more
            ControlScheme.SetTouch(false);
            Assert.AreEqual(PauseRowName(MenuLayout.PauseEnd), RowLabel(MenuLayout.PauseEnd).text,
                "END RUN says its own name again");
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);

            // Back on touch, the next tap is a first tap: it asks, and does not end the run
            ControlScheme.SetTouch(true);
            Tap(MenuLayout.PauseEnd, 0.5f);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState, "a tap after the change of controls ended the run");
            Assert.AreEqual(TouchText.ConfirmEnd, RowLabel(MenuLayout.PauseEnd).text);
        }

        /// <summary>The pause button pressed over the ride: the pause page comes up over the stopped run.</summary>
        private void PauseTheRide()
        {
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState, "a run is under way");
            ControlScheme.RequestPause();
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            Assert.IsTrue(Node(MenuLayout.PauseEnd).gameObject.activeInHierarchy, "the pause page is up");
        }

        /// <summary>What a pause row says as laid out: "RESTART", "END RUN".</summary>
        private static string PauseRowName(string id)
        {
            return MenuLayout.BuildPause().Find(id).Text;
        }

        /// <summary>
        /// Taps a menu row this far across it from its left edge (or across one of its parts, such
        /// as its bar), as the EventSystem passes a tap on: a click on the row's UiClickable at
        /// that point on the screen.
        /// </summary>
        private static void Tap(string id, float across, string partId = null)
        {
            var row = (RectTransform)Node(id);
            var part = partId != null ? (RectTransform)Node(partId) : row;
            var corners = new Vector3[4];
            part.GetWorldCorners(corners);
            Vector3 point = (corners[0] + corners[2]) * 0.5f;
            point.x = Mathf.Lerp(corners[0].x, corners[2].x, across);
            Click(row, point);
        }

        /// <summary>
        /// Taps a row this far across the words of one of its right-aligned texts, as drawn: 0 is
        /// the first letter's left edge, 1 the last letter's right edge.
        /// </summary>
        private static void TapWords(string id, string textId, float across)
        {
            var row = (RectTransform)Node(id);
            Text text = Label(textId);
            Assert.AreEqual(TextAnchor.MiddleRight, text.alignment, textId + " is drawn from the right");

            Rect box = text.rectTransform.rect;
            float width = Mathf.Min(text.preferredWidth, box.width);
            float x = Mathf.Lerp(box.xMax - width, box.xMax, across);
            Click(row, text.rectTransform.TransformPoint(new Vector3(x, box.center.y, 0f)));
        }

        private static void Click(RectTransform row, Vector3 point)
        {
            Canvas canvas = row.GetComponentInParent<Canvas>().rootCanvas;
            Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var tap = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(eventCamera, point)
            };

            UiClickable clickable = row.GetComponent<UiClickable>();
            Assert.IsNotNull(clickable, row.name + " takes taps");
            clickable.OnPointerClick(tap);
        }

        private static Text Label(string id)
        {
            Text text = Node(id).GetComponent<Text>();
            Assert.IsNotNull(text, id + " is a text");
            return text;
        }

        /// <summary>The words on a menu row: the text UiFactory puts in a button's "Label" child.</summary>
        private static Text RowLabel(string id)
        {
            Transform label = Node(id).Find("Label");
            Assert.IsNotNull(label, id + " has a label");
            Text text = label.GetComponent<Text>();
            Assert.IsNotNull(text, id + "'s label is a text");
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
