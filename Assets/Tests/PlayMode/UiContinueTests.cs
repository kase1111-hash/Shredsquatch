using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The title with a run that was cut off: CONTINUE stands first with the cursor on it and rides on in the
    /// run's own mode and difficulty, DROP IN counts it before a new one starts, a locked mode takes nothing
    /// away, and progress that is replaced under the title shows at once with the cursor where it was.
    /// </summary>
    [TestFixture]
    public class UiContinueTests : InputTestFixture
    {
        private const double Metres = 1240.0;
        private const float StartZ = 5f;
        private const string ModeKey = "LastMode";
        private const string DifficultyKey = "LastDifficulty";

        private static readonly string[] Saves =
        {
            KeptRunStore.Key, "LastBankedRun", "PlayerProgress", "Achievements", "LocalLeaderboard",
            GhostTapeStore.Key, GhostTapeStore.EasyKey, GhostTapeStore.HardKey, GhostTapeStore.ExtremeKey
        };

        private readonly string[] _saved = new string[Saves.Length];
        private int _savedMode, _savedDifficulty;
        private bool _savedEnabled;
        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private GameManager _gameManager;
        private GameFlowUI _menus;
        private GameObject _rider;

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
            _savedMode = PlayerPrefs.GetInt(ModeKey, -1);
            _savedDifficulty = PlayerPrefs.GetInt(DifficultyKey, -1);
            PlayerPrefs.DeleteKey(ModeKey);
            PlayerPrefs.DeleteKey(DifficultyKey);
            _savedEnabled = KeptRunStore.Enabled;
            KeptRunStore.Enabled = true;

            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            // The course the run is on. With nobody to build snow around it builds none
            TerrainGenerator terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            SetField(terrain, "_loadDistance", 300f);
            SetField(terrain, "_unloadDistance", 700f);
            terrain.SetSeed(42);
        }

        [TearDown]
        public override void TearDown()
        {
            // The last made first: the menus let go of the game before it goes, all before the Input System is put back
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            CourseOrigin.Reset();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            KeptRunStore.Enabled = _savedEnabled;
            for (int i = 0; i < Saves.Length; i++)
            {
                if (_saved[i] != null) PlayerPrefs.SetString(Saves[i], _saved[i]);
                else PlayerPrefs.DeleteKey(Saves[i]);
            }
            PutBack(ModeKey, _savedMode);
            PutBack(DifficultyKey, _savedDifficulty);
            PlayerPrefs.Save();
            base.TearDown();
        }

        #region The row

        [UnityTest]
        public IEnumerator WithNoRunCutOff_TheTitleIsAsItWas()
        {
            Open(null);
            yield return null;
            Assert.IsFalse(IsUp(MenuLayout.TitleContinue));
            AssertCursorOn(MenuLayout.TitlePlay);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
        }

        [UnityTest]
        public IEnumerator ContinueStandsFirst_WithTheCursorOnIt_AndTheLineSaysWhatBecomesOfTheRun()
        {
            Open(CutOff());
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.TitleContinue));
            Assert.AreEqual("CONTINUE 1.24 KM", Label(MenuLayout.TitleContinue));
            AssertCursorOn(MenuLayout.TitleContinue);
            Assert.Greater(Bottom(MenuLayout.TitleContinue), Top(MenuLayout.TitlePlay), "over DROP IN");
            StringAssert.Contains("(Standard, Hard)", Words(MenuLayout.TitleModeHint));

            // Across does nothing on it; down is DROP IN, whose line says that the run is counted first
            yield return Tap(_keyboard.dKey);
            AssertCursorOn(MenuLayout.TitleContinue);
            yield return Tap(_keyboard.sKey);
            AssertCursorOn(MenuLayout.TitlePlay);
            Assert.AreEqual(CutOffText.DropInHint, Words(MenuLayout.TitleModeHint));

            // To the settings and back: the cursor is on the row that led there, not on one beside it
            Click(MenuLayout.TitleSettings);
            Assert.IsFalse(IsUp(MenuLayout.TitleContinue));
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.TitleContinue));
            AssertCursorOn(MenuLayout.TitleSettings);
        }

        #endregion

        #region What the two rows do

        [UnityTest]
        public IEnumerator Continue_RidesOn_InTheRunsOwnModeAndDifficulty_AndTellsNothingTwice()
        {
            PlayerPrefs.SetInt(DifficultyKey, (int)Difficulty.Easy);
            KeptRun run = CutOff();
            run.Stats.CoinsCollected = Constants.Score.CoinBonusCoins + 2;
            run.BestBeaten = true;
            run.BearsTagged = 1;
            run.MogulsMugged = 1;
            run.Achievements = new[] { "A Medal" };
            AddRider();
            Open(run);
            Make("HUD").AddComponent<HUDController>();
            Make("TutorialPrompts").AddComponent<TutorialPrompts>();
            yield return null;
            Assert.AreEqual(Difficulty.Easy, _menus.SelectedDifficulty, "the title's own choice is another");

            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(_menus.IsCountingIn, "3, 2, 1 before the board is off again");
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            yield return CountedIn();
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.IsFalse(_menus.IsMenuUp);
            Assert.AreEqual(GameMode.Standard, _gameManager.CurrentMode);
            Assert.AreEqual(Difficulty.Hard, _gameManager.CurrentDifficulty);
            Assert.AreEqual(1.24f, _gameManager.CurrentRun.Distance, 0.1f);
            Assert.AreEqual(4321, _gameManager.CurrentRun.TrickScore);
            Assert.AreEqual(0, _gameManager.Progress.TotalRuns, "it is the same run still");
            Assert.AreEqual("NEW BEST!", Words(HudLayout.Best, "HUD Canvas"));

            // The coin bonus is told as a run goes on after a pause, but once a run
            _gameManager.PauseGame();
            yield return null;
            _gameManager.ResumeGame();
            StringAssert.DoesNotContain("COIN BONUS", Words(HudLayout.Announce, "HUD Canvas"));

            // A new player's first steps are behind this run
            float until = Time.time + 2f;
            while (Time.time < until) yield return null;
            Assert.AreNotEqual(TutorialText.Steer, Words(HudLayout.PromptText, "HUD Canvas"));

            _gameManager.EndRun(RunEndReason.Quit);
            string news = Words(MenuLayout.OverNews);
            StringAssert.Contains(WildlifeText.BearsTagged(1), news);
            StringAssert.Contains(MogulText.Mugged(1), news);
            StringAssert.Contains("Achievement: A Medal", news);

            _gameManager.ReturnToMenu();
            Assert.IsFalse(IsUp(MenuLayout.TitleContinue), "it has been counted");
            AssertCursorOn(MenuLayout.TitlePlay);
            Assert.AreEqual(1, _gameManager.Progress.TotalRuns);
        }

        [UnityTest]
        public IEnumerator DropIn_CountsTheRunFirst_ThenStartsANewOne()
        {
            Open(CutOff());
            yield return null;
            yield return Tap(_keyboard.sKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(1, _gameManager.Progress.TotalRuns);
            Assert.AreEqual(1.24f, _gameManager.Progress.BestDistanceOn(Difficulty.Hard), 0.005f, "on its own difficulty");
            Assert.AreEqual(Difficulty.Normal, _gameManager.CurrentDifficulty, "the new one on the title's");
            Assert.AreEqual(0, _gameManager.CurrentRun.TrickScore);

            _gameManager.ReturnToMenu();
            Assert.IsFalse(IsUp(MenuLayout.TitleContinue));
            Assert.AreEqual(1, _gameManager.Progress.TotalRuns, "once");
        }

        [UnityTest]
        public IEnumerator ALockedMode_TakesNothingAway()
        {
            Open(CutOff());
            yield return null;
            Click(MenuLayout.TitleMode, 0.8f);
            Assert.IsFalse(_gameManager.Progress.IsModeUnlocked(_menus.SelectedMode), "a new player has one mode");
            Click(MenuLayout.TitlePlay);
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            StringAssert.Contains("unlocks at", Words(MenuLayout.TitleModeHint), "why, not what would become of the run");
            Assert.AreEqual(0, _gameManager.Progress.TotalRuns);
            Assert.IsNotNull(_gameManager.CutOffRun);
            Assert.IsTrue(IsUp(MenuLayout.TitleContinue));
        }

        #endregion

        #region Progress from elsewhere

        [UnityTest]
        public IEnumerator ReplacedProgress_ShowsAtOnce_WithTheCursorWhereItWas()
        {
            Open(CutOff());
            yield return null;
            yield return Tap(_keyboard.sKey);
            yield return Tap(_keyboard.sKey);
            AssertCursorOn(MenuLayout.TitleDifficulty);

            Replace(new PlayerProgress { TotalRuns = 77, TotalCoins = 5555 });
            StringAssert.Contains("\n77\n", Words(MenuLayout.TitleRecordValues));
            StringAssert.Contains(UiText.Number(5555), Words(MenuLayout.TitleRecordValues));
            AssertCursorOn(MenuLayout.TitleDifficulty);

            // The run is counted under the title: its row goes, and the cursor stays on its own
            Assert.IsTrue(_gameManager.BankCutOffRun());
            _gameManager.ReloadProgress();
            Assert.IsFalse(IsUp(MenuLayout.TitleContinue));
            AssertCursorOn(MenuLayout.TitleDifficulty);
            StringAssert.Contains("\n78\n", Words(MenuLayout.TitleRecordValues));
        }

        [UnityTest]
        public IEnumerator WhenContinueGoesFromUnderTheCursor_ItIsOnDropIn()
        {
            Open(CutOff());
            yield return null;
            AssertCursorOn(MenuLayout.TitleContinue);
            Assert.IsTrue(_gameManager.BankCutOffRun());
            _gameManager.ReloadProgress();
            Assert.IsFalse(IsUp(MenuLayout.TitleContinue));
            AssertCursorOn(MenuLayout.TitlePlay);
        }

        [UnityTest]
        public IEnumerator ReplacedProgress_DoesNotDrawTheTitleOverAnotherPage()
        {
            Open(null);
            yield return null;
            Click(MenuLayout.TitleSettings);
            Replace(new PlayerProgress { TotalRuns = 77 });
            Assert.IsFalse(IsUp(MenuLayout.TitlePlay), "the settings are still up");
            Assert.IsTrue(IsUp(MenuLayout.SetBack));

            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.TitlePlay));
            StringAssert.Contains("\n77\n", Words(MenuLayout.TitleRecordValues));
        }

        [UnityTest]
        public IEnumerator ALongerBestThatCameInMeanwhile_TakesNewBestAway_AndSeenHintsStaySeen()
        {
            int seen = PlayerPrefs.GetInt(ToyHints.BearSeenKey, 0);
            PlayerPrefs.DeleteKey(ToyHints.BearSeenKey);
            KeptRun run = CutOff();
            run.BestBeaten = true;
            AddRider();
            Open(run);
            Make("HUD").AddComponent<HUDController>();
            TutorialPrompts prompts = Make("TutorialPrompts").AddComponent<TutorialPrompts>();
            yield return null;
            Replace(new PlayerProgress { TotalRuns = 9, BestDistance = 9f, BestDistanceHard = 9f });
            PlayerPrefs.SetInt(ToyHints.BearSeenKey, 1);

            yield return Tap(_keyboard.enterKey);
            yield return CountedIn();
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreNotEqual("NEW BEST!", Words(HudLayout.Best, "HUD Canvas"));
            FieldInfo known = typeof(TutorialPrompts).GetField("_bearHintSeen", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsTrue((bool)known.GetValue(prompts));
            PlayerPrefs.SetInt(ToyHints.BearSeenKey, seen);
        }

        /// <summary>As the account's copy does it: written over the saved progress, then read again.</summary>
        private void Replace(PlayerProgress progress)
        {
            PlayerPrefs.SetString("PlayerProgress", JsonUtility.ToJson(progress));
            _gameManager.ReloadProgress();
        }

        #endregion

        #region Making things

        /// <summary>A run on Hard, cut off a little over a kilometre down.</summary>
        private static KeptRun CutOff()
        {
            return new KeptRun
            {
                RunId = Guid.NewGuid().ToString("N"),
                Serial = 1,
                Mode = GameMode.Standard,
                Difficulty = Difficulty.Hard,
                Seed = 42,
                StartCourseZ = StartZ,
                CourseZ = StartZ + Metres,
                Metres = Metres,
                Stats = new RunStats { Distance = (float)(Metres / 1000.0), RunSeconds = 95.0, TrickScore = 4321, TrickCount = 5, CoinsCollected = 3 }
            };
        }

        /// <summary>The game as it opens on a page with this run kept in it, or none.</summary>
        private void Open(KeptRun run)
        {
            if (run != null) KeptRunStore.Write(run);

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _gameManager = Make("GameManager").AddComponent<GameManager>();
            if (_rider != null) _gameManager.SetPlayerReference(_rider.transform);
            _menus = Make("GameFlowUI").AddComponent<GameFlowUI>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            if (made != null) _made.Add(made.gameObject);
        }

        /// <summary>Somebody to ride on, on snow of their own.</summary>
        private void AddRider()
        {
            TerrainGenerator terrain = Object.FindAnyObjectByType<TerrainGenerator>();
            _rider = Make("Player");
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, terrain.GroundHeightAt(0f, StartZ) + 0.05f, StartZ);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<Shredsquatch.Player.PlayerInput>();
            _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<PlayerController>();
            terrain.SetPlayerReference(_rider.transform);

            CourseOriginShifter shifter = Make("CourseOriginShifter").AddComponent<CourseOriginShifter>();
            shifter.SetPlayer(_rider);
            shifter.SetTerrain(terrain);
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, target.GetType().Name + "." + name);
            field.SetValue(target, value);
        }

        private static void PutBack(string key, int value)
        {
            if (value >= 0) PlayerPrefs.SetInt(key, value);
            else PlayerPrefs.DeleteKey(key);
        }

        #endregion

        #region Reading and pressing

        private IEnumerator CountedIn()
        {
            float until = Time.realtimeSinceStartup + 20f;
            while (_menus.IsCountingIn && Time.realtimeSinceStartup < until) yield return null;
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

        private static void AssertCursorOn(string id)
        {
            foreach (string row in MenuLayout.TitleItemsCutOff)
            {
                if (!IsUp(row)) continue;
                bool lit = Node(row).GetComponent<Image>().color == UiFactory.ToColor(UiColors.ButtonSelected);
                Assert.AreEqual(row == id, lit, row + ", with the cursor to be on " + id);
            }
        }

        private static float Bottom(string id) => Corner(id, 0).y;

        private static float Top(string id) => Corner(id, 2).y;

        private static Vector3 Corner(string id, int which)
        {
            var corners = new Vector3[4];
            ((RectTransform)Node(id)).GetWorldCorners(corners);
            return corners[which];
        }

        private static bool IsUp(string id) => Node(id).gameObject.activeInHierarchy;

        private static string Words(string id, string canvas = "Menu Canvas") => Node(id, canvas).GetComponentInChildren<Text>(true).text;

        private static string Label(string id) => Node(id).Find("Label").GetComponent<Text>().text;

        private static Transform Node(string id, string canvasName = "Menu Canvas")
        {
            // The HUD's canvas is off while a page is up, so it is not to be found by name alone
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.name != canvasName) continue;
                foreach (Transform node in canvas.GetComponentsInChildren<Transform>(true))
                {
                    if (node.name == id) return node;
                }
            }
            Assert.Fail("no node " + id + " on the " + canvasName);
            return null;
        }

        #endregion
    }
}
