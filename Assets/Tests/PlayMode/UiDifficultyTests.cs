using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Progression;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The difficulty beside DROP IN on the title: how the keys reach and step it, what it says and which
    /// runs the board lists, that it is saved with the run it starts, and that another go keeps it.
    /// </summary>
    [TestFixture]
    public class UiDifficultyTests : InputTestFixture
    {
        private const string DifficultyKey = "LastDifficulty";
        private const string ModeKey = "LastMode";
        private static readonly string[] Saves = { "PlayerProgress", "LocalLeaderboard", "Achievements" };

        private readonly string[] _saved = new string[Saves.Length];
        private int _savedDifficulty, _savedMode;
        private Keyboard _keyboard;
        private GameObject _gameManagerObj, _boardObj, _menusObj, _eventSystemObj;
        private GameManager _gameManager;
        private GameFlowUI _menus;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            for (int i = 0; i < Saves.Length; i++)
            {
                _saved[i] = PlayerPrefs.HasKey(Saves[i]) ? PlayerPrefs.GetString(Saves[i]) : null;
                PlayerPrefs.DeleteKey(Saves[i]);
            }
            _savedDifficulty = PlayerPrefs.GetInt(DifficultyKey, -1);
            _savedMode = PlayerPrefs.GetInt(ModeKey, -1);
            PlayerPrefs.DeleteKey(DifficultyKey);
            PlayerPrefs.DeleteKey(ModeKey);

            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);
            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            _boardObj = new GameObject("LeaderboardManager");
            _boardObj.AddComponent<LeaderboardManager>();
            MakeMenus();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObj = made != null ? made.gameObject : null;
        }

        private void MakeMenus()
        {
            _menusObj = new GameObject("GameFlowUI");
            _menus = _menusObj.AddComponent<GameFlowUI>();
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so they let go of what they hold in it
            if (_menusObj != null) Object.DestroyImmediate(_menusObj);
            if (_boardObj != null) Object.DestroyImmediate(_boardObj);
            if (_gameManagerObj != null) Object.DestroyImmediate(_gameManagerObj);
            if (_eventSystemObj != null) Object.DestroyImmediate(_eventSystemObj);
            Time.timeScale = 1f;

            for (int i = 0; i < Saves.Length; i++)
            {
                if (_saved[i] != null) PlayerPrefs.SetString(Saves[i], _saved[i]);
                else PlayerPrefs.DeleteKey(Saves[i]);
            }
            PutBack(DifficultyKey, _savedDifficulty);
            PutBack(ModeKey, _savedMode);
            PlayerPrefs.Save();
            base.TearDown();
        }

        private static void PutBack(string key, int value)
        {
            if (value >= 0) PlayerPrefs.SetInt(key, value);
            else PlayerPrefs.DeleteKey(key);
        }

        [UnityTest]
        public IEnumerator TheKeys_ReachIt_StepIt_AndLeaveItByTheRowsAboveAndBelow()
        {
            yield return null;
            Assert.AreEqual(Difficulty.Normal, _menus.SelectedDifficulty, "a new player's");
            Assert.AreEqual("<  NORMAL  >", Label(MenuLayout.TitleDifficulty));
            string aboutMode = Words(MenuLayout.TitleModeHint);

            // Across from DROP IN: onto it, changing nothing
            yield return Tap(_keyboard.dKey);
            Assert.AreEqual(Difficulty.Normal, _menus.SelectedDifficulty);
            Assert.AreEqual(Difficulties.Hint(Difficulty.Normal), Words(MenuLayout.TitleModeHint));

            // Across again steps it, both ways
            yield return Tap(_keyboard.dKey);
            Assert.AreEqual(Difficulty.Hard, _menus.SelectedDifficulty);
            Assert.AreEqual("<  HARD  >", Label(MenuLayout.TitleDifficulty));
            Assert.AreEqual(Difficulties.Hint(Difficulty.Hard), Words(MenuLayout.TitleModeHint));
            Assert.AreEqual("TOP RUNS: HARD", Words(MenuLayout.TitleBoardTitle));
            yield return Tap(_keyboard.aKey);
            yield return Tap(_keyboard.aKey);
            Assert.AreEqual(Difficulty.Easy, _menus.SelectedDifficulty);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(Difficulty.Normal, _menus.SelectedDifficulty, "Enter steps it on too");
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);

            // Down is the mode, whose line comes back, and up twice is DROP IN
            GameMode mode = _menus.SelectedMode;
            yield return Tap(_keyboard.sKey);
            Assert.AreEqual(aboutMode, Words(MenuLayout.TitleModeHint));
            yield return Tap(_keyboard.wKey);
            Assert.AreEqual(Difficulties.Hint(Difficulty.Normal), Words(MenuLayout.TitleModeHint));
            yield return Tap(_keyboard.wKey);
            Assert.AreEqual(mode, _menus.SelectedMode);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(Difficulty.Normal, _gameManager.CurrentDifficulty);
        }

        [UnityTest]
        public IEnumerator HoldingTheKey_StepsItOnce()
        {
            yield return null;
            yield return Tap(_keyboard.sKey);
            Press(_keyboard.dKey, queueEventOnly: true);
            float until = Time.unscaledTime + 1f;
            while (Time.unscaledTime < until) yield return null;
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(Difficulty.Hard, _menus.SelectedDifficulty);
        }

        [UnityTest]
        public IEnumerator ItIsRidden_Saved_AndKeptByAnotherGo()
        {
            yield return null;
            Click(MenuLayout.TitleDifficulty, 0.8f);
            Assert.AreEqual(Difficulty.Hard, _menus.SelectedDifficulty);
            Click(MenuLayout.TitlePlay);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(Difficulty.Hard, _gameManager.CurrentDifficulty);
            Assert.AreEqual((int)Difficulty.Hard, PlayerPrefs.GetInt(DifficultyKey, 0));

            yield return null;
            ControlScheme.RequestPause();
            StringAssert.EndsWith("Standard, Hard", Words(MenuLayout.PauseStats));
            Click(MenuLayout.PauseRestart);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(Difficulty.Hard, _gameManager.CurrentDifficulty, "RESTART");

            _gameManager.CurrentRun.Distance = 3f;
            _gameManager.EndRun(RunEndReason.Caught);
            yield return new WaitForSecondsRealtime(1f);     // the results take no click at first
            Assert.AreEqual("THIS RUN: HARD", Words(MenuLayout.OverStatsTitle));
            Click(MenuLayout.OverAgain);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(Difficulty.Hard, _gameManager.CurrentDifficulty, "RIDE AGAIN");

            // The next visit starts on it
            _gameManager.ReturnToMenu();
            Object.DestroyImmediate(_menusObj);
            MakeMenus();
            yield return null;
            Assert.AreEqual(Difficulty.Hard, _menus.SelectedDifficulty);
            Assert.AreEqual("<  HARD  >", Label(MenuLayout.TitleDifficulty));
        }

        [UnityTest]
        public IEnumerator TheBoard_ListsTheRunsOfTheDifficultyChosen()
        {
            yield return null;
            Ride(Difficulty.Normal, 7f);
            Ride(Difficulty.Hard, 4f);
            yield return null;
            StringAssert.Contains(UiText.Km(7f), Words(MenuLayout.TitleBoardRuns));
            StringAssert.DoesNotContain(UiText.Km(4f), Words(MenuLayout.TitleBoardRuns));
            Assert.AreEqual("TOP RUNS: NORMAL", Words(MenuLayout.TitleBoardTitle));

            Click(MenuLayout.TitleDifficulty, 0.8f);
            StringAssert.Contains(UiText.Km(4f), Words(MenuLayout.TitleBoardRuns));
            StringAssert.DoesNotContain(UiText.Km(7f), Words(MenuLayout.TitleBoardRuns));
            Assert.AreEqual(7f, _gameManager.Progress.BestDistanceOn(Difficulty.Normal));
            Assert.AreEqual(4f, _gameManager.Progress.BestDistanceOn(Difficulty.Hard));
        }

        [UnityTest]
        public IEnumerator OneThatIsNotOpen_IsNowhereOnTheTitle_NotEvenAsTheLastChoice()
        {
            yield return null;
            Object.DestroyImmediate(_menusObj);
            PlayerPrefs.SetInt(DifficultyKey, (int)Difficulty.Extreme);
            MakeMenus();
            yield return null;
            Assert.AreEqual(Difficulty.Hard, _menus.SelectedDifficulty, "the hardest there is for them");
            for (int i = 0; i < 4; i++)
            {
                Assert.AreNotEqual(Difficulty.Extreme, _menus.SelectedDifficulty);
                Assert.IsFalse(AnyTextSays("extreme"));
                Click(MenuLayout.TitleDifficulty, 0.8f);
            }
            Assert.AreEqual(Difficulty.Easy, _menus.SelectedDifficulty, "four steps on, the round being three");
        }

        [UnityTest]
        public IEnumerator Open_ItIsTheLastStep_WithARowAndABoardOfItsOwn()
        {
            yield return null;
            _gameManager.Progress.BeatenHard = true;
            Ride(Difficulty.Extreme, 4f);
            yield return null;
            Click(MenuLayout.TitleDifficulty, 0.8f);
            Click(MenuLayout.TitleDifficulty, 0.8f);
            Assert.AreEqual(Difficulty.Extreme, _menus.SelectedDifficulty);
            Assert.AreEqual("<  EXTREME  >", Label(MenuLayout.TitleDifficulty));
            Assert.AreEqual(Difficulties.Hint(Difficulty.Extreme), Words(MenuLayout.TitleModeHint));
            Assert.AreEqual("TOP RUNS: EXTREME", Words(MenuLayout.TitleBoardTitle));
            StringAssert.Contains(UiText.Km(4f), Words(MenuLayout.TitleBoardRuns));

            Click(MenuLayout.TitlePlay);
            Assert.AreEqual(Difficulty.Extreme, _gameManager.CurrentDifficulty);
            Assert.AreEqual((int)Difficulty.Extreme, PlayerPrefs.GetInt(DifficultyKey, 0));
        }

        private static bool AnyTextSays(string word)
        {
            foreach (Text text in GameObject.Find("Menu Canvas").GetComponentsInChildren<Text>(true))
            {
                if (text.text.ToLowerInvariant().Contains(word)) return true;
            }
            return false;
        }

        private void Ride(Difficulty difficulty, float km)
        {
            _gameManager.StartRun(GameMode.Standard, difficulty);
            _gameManager.CurrentRun.Distance = km;
            _gameManager.EndRun(RunEndReason.Caught);
            _gameManager.ReturnToMenu();
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        private static void Click(string id, float across = 0.5f)
        {
            var row = (RectTransform)Node(id);
            var corners = new Vector3[4];
            row.GetWorldCorners(corners);
            Vector3 point = (corners[0] + corners[2]) * 0.5f;
            point.x = Mathf.Lerp(corners[0].x, corners[2].x, across);
            row.GetComponent<UiClickable>().OnPointerClick(new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, point)
            });
        }

        private static string Words(string id) => Node(id).GetComponent<Text>().text;

        private static string Label(string id) => Node(id).Find("Label").GetComponent<Text>().text;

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
