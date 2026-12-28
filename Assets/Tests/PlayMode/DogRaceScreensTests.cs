using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Dogsled racing on the screens: the title lists it once it is open, the camp's card comes up in place of the pause
    /// page and starts a race or lets the rider go on, and the HUD's places are the race's until another run.
    /// </summary>
    [TestFixture]
    public class DogRaceScreensTests
    {
        private const string ProgressKey = "PlayerProgress";
        private GameObject _gameManagerObj, _menusObj, _hudObj, _eventSystemObj;
        private GameManager _gameManager;
        private GameFlowUI _menus;
        private string _savedProgress;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            PlayerPrefs.DeleteKey(ProgressKey);
            ControlScheme.SetTouch(false);

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            _menusObj = new GameObject("GameFlowUI");
            _menus = _menusObj.AddComponent<GameFlowUI>();
            _hudObj = new GameObject("HUD");
            _hudObj.AddComponent<HUDController>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObj = made != null ? made.gameObject : null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            foreach (GameObject made in new[] { _hudObj, _menusObj, _gameManagerObj, _eventSystemObj })
            {
                if (made != null) Object.Destroy(made);
            }
            yield return null;
            if (_savedProgress != null) PlayerPrefs.SetString(ProgressKey, _savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator TheTitle_ListsTheRace_OnlyOnceItIsOpen()
        {
            Assert.IsFalse(CyclesPastTheRace());
            _gameManager.Progress.DogStory = DogStorySteps.Found;
            Assert.IsTrue(CyclesPastTheRace());
            Assert.AreEqual(DogRaceText.LapsTitle, Words(MenuLayout.TitleBoardTitle));
            Assert.AreEqual(DogRaceText.NoLaps, Words(MenuLayout.TitleBoardRuns));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheCampsCard_StartsARace_OrLetsTheRiderGoOn()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            Assert.IsFalse(_gameManager.VisitSledCamp(), "racing is not open yet");

            _gameManager.Progress.DogStory = DogStorySteps.Found;
            _gameManager.Progress.BestDogLapNormal = 96427;
            Assert.IsTrue(_gameManager.VisitSledCamp());
            Assert.IsTrue(IsUp(MenuLayout.CampRace));
            Assert.IsFalse(IsUp(MenuLayout.PauseResume), "the card and not the pause page");
            StringAssert.Contains("16:04.27", Words(MenuLayout.CampBest));

            yield return new WaitForSecondsRealtime(1.2f);
            Click(MenuLayout.CampRideOn);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(GameMode.Standard, _gameManager.CurrentMode, "the same run goes on");
            Assert.IsFalse(IsUp(MenuLayout.CampRace));

            _gameManager.PauseGame();
            Assert.IsTrue(IsUp(MenuLayout.PauseResume), "and the next pause is the pause page's");
            _gameManager.ResumeGame();

            Assert.IsTrue(_gameManager.VisitSledCamp());
            yield return new WaitForSecondsRealtime(1.2f);
            Click(MenuLayout.CampRace);
            Assert.AreEqual(GameMode.DogSled, _gameManager.CurrentMode);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.IsFalse(IsUp(MenuLayout.CampRace));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheHudsPlaces_AreTheRaces_AndGoBackAfterIt()
        {
            _gameManager.Progress.DogStory = DogStorySteps.Found;
            _gameManager.Progress.BestDogLapNormal = 96427;
            _gameManager.StartRun(GameMode.DogSled);
            yield return null;
            Assert.AreEqual(DogRaceText.Best(96427), HudWords(HudLayout.Best));
            Assert.AreEqual(DogRaceText.LastLap, HudWords(HudLayout.ScoreLabel));
            Assert.AreEqual(DogRaceText.NoTime, HudWords(HudLayout.Score));

            DogRaceEvents.Raise(new DogRaceNews
            {
                Moment = DogRaceMoment.Split, Section = CourseSection.TreeLine, Lap = 1, Place = 2, Hundredths = 25205, Compared = true, Behind = -130
            });
            Assert.AreEqual("-1.30", HudWords(HudLayout.LastTrick));
            StringAssert.Contains("4:12.05", HudWords(HudLayout.AnnounceSub));

            DogRaceEvents.Raise(new DogRaceNews { Moment = DogRaceMoment.Lap, Section = CourseSection.IceRiver, Lap = 1, Place = 1, Hundredths = 95810 });
            Assert.AreEqual(DogRaceText.NewBest, HudWords(HudLayout.Announce));
            Assert.AreEqual(DogRaceText.Best(95810), HudWords(HudLayout.Best));
            Assert.AreEqual("15:58.10", HudWords(HudLayout.Score));

            DogRaceEvents.RaisePassed(0, true);
            DogRaceEvents.RaisePassed(0, false);
            yield return null;
            yield return null;
            Assert.AreEqual(DogRaceText.Passed(0, true), HudWords(HudLayout.RideNote), "and not the same rival twice at once");

            _gameManager.ReturnToMenu();
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(HudLayout.ScoreCaption, HudWords(HudLayout.ScoreLabel));
            Assert.AreEqual(HudLayout.LastTrickCaption, HudWords(HudLayout.LastLabel));
            Assert.AreEqual("0", HudWords(HudLayout.Score));
            Assert.IsTrue(Find("HUD Canvas", HudLayout.ChaseRun).gameObject.activeSelf);
        }

        // Once round the modes with taps on the row's right half: whether the race is among them. Stops on it.
        private bool CyclesPastTheRace()
        {
            for (int i = 0; i < 8; i++)
            {
                Click(MenuLayout.TitleMode, 0.8f);
                if (_menus.SelectedMode == GameMode.DogSled) return true;
            }
            return false;
        }

        /// <summary>A tap on a row, this far along it.</summary>
        private static void Click(string id, float along = 0.5f)
        {
            Transform row = Find("Menu Canvas", id);
            UiClickable clickable = row.GetComponent<UiClickable>();
            Assert.IsNotNull(clickable, id + " takes clicks");
            var corners = new Vector3[4];
            ((RectTransform)row).GetWorldCorners(corners);
            clickable.OnPointerClick(new PointerEventData(EventSystem.current)
            {
                position = new Vector2(Mathf.Lerp(corners[0].x, corners[2].x, along), (corners[0].y + corners[2].y) * 0.5f)
            });
        }

        private static string Words(string id) => WordsOf(Find("Menu Canvas", id));

        private static string HudWords(string id) => WordsOf(Find("HUD Canvas", id));

        // A text's own words, or a button's
        private static string WordsOf(Transform node)
        {
            Text text = node.GetComponent<Text>();
            return (text != null ? text : node.GetComponentInChildren<Text>(true)).text;
        }

        private static bool IsUp(string id) => Find("Menu Canvas", id).gameObject.activeInHierarchy;

        private static Transform Find(string canvas, string id)
        {
            GameObject root = GameObject.Find(canvas);
            Assert.IsNotNull(root, canvas);
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                if (node.name == id) return node;
            }
            Assert.Fail(id + " is not on the " + canvas);
            return null;
        }
    }
}
