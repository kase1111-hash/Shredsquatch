using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A coffee, from the counter to the way out, with the menus up: no sale to a rider short of
    /// coins; a sale pauses the run on the receipt in place of the pause page, which prints line by
    /// line with the clock stopped; CONTINUE goes back to the ride, or, after the coffee that
    /// finishes the game, on to the credits, the results and the title. That run is saved once, at
    /// the counter.
    /// </summary>
    [TestFixture]
    public class CoffeeSaleTests
    {
        private const string ProgressKey = "PlayerProgress";

        private GameObject _gameManagerObj;
        private GameObject _menusObj;
        private GameManager _gameManager;
        private GameFlowUI _menus;
        private GameObject _eventSystemObj;
        private static readonly string[] TapeKeys = { GhostTapeStore.Key, GhostTapeStore.HardKey, GhostTapeStore.ExtremeKey };

        private readonly string[] _savedTapes = new string[TapeKeys.Length];
        private string _savedProgress;
        private int _runsRecorded;
        private int _sales;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // A hundred kilometres here must not become the machine's best run
            _savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            for (int i = 0; i < TapeKeys.Length; i++) _savedTapes[i] = PlayerPrefs.HasKey(TapeKeys[i]) ? PlayerPrefs.GetString(TapeKeys[i]) : null;
            ControlScheme.SetTouch(false);

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            _menusObj = new GameObject("GameFlowUI");
            _menus = _menusObj.AddComponent<GameFlowUI>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObj = made != null ? made.gameObject : null;

            _runsRecorded = 0;
            _sales = 0;
            _gameManager.OnRunRecorded += () => _runsRecorded++;
            _gameManager.OnCoffeeSale += _ => _sales++;

            yield return null;
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_menusObj != null) Object.Destroy(_menusObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            if (_eventSystemObj != null) Object.Destroy(_eventSystemObj);
            yield return null;

            if (_savedProgress != null) PlayerPrefs.SetString(ProgressKey, _savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            for (int i = 0; i < TapeKeys.Length; i++)
            {
                if (_savedTapes[i] != null) PlayerPrefs.SetString(TapeKeys[i], _savedTapes[i]);
                else PlayerPrefs.DeleteKey(TapeKeys[i]);
            }
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator ShortOfCoins_NothingIsSold_AndTheRideGoesOn()
        {
            Has(99, 5f, 1000);

            Assert.AreEqual(CoffeeSale.TooPoor, _gameManager.BuyCoffee());
            yield return null;

            Assert.AreEqual(1, _sales, "the HUD hears of it");
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_menus.IsMenuUp);
            Assert.AreEqual(99, _gameManager.CurrentRun.CoinsHeld);

            // The next pause is a pause
            _gameManager.PauseGame();
            Assert.IsTrue(IsUp(MenuLayout.PauseResume));
            Assert.IsFalse(IsUp(MenuLayout.ReceiptPaper));
        }

        [UnityTest]
        public IEnumerator AnOrdinaryCoffee_PrintsAReceipt_AndTheRideGoesOn()
        {
            Has(130, 12f, 5000);

            Assert.AreEqual(CoffeeSale.Sold, _gameManager.BuyCoffee());
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(IsUp(MenuLayout.ReceiptPaper), "the receipt");
            Assert.IsFalse(IsUp(MenuLayout.PauseResume), "in place of the pause page");
            Assert.AreEqual(30, _gameManager.CurrentRun.CoinsHeld);
            Assert.AreEqual(130, _gameManager.CurrentRun.CoinsCollected);
            Assert.AreEqual(string.Empty, Label(MenuLayout.ReceiptLabels).text, "nothing printed yet");

            // Printing, with the clock stopped: more lines and a longer paper as it goes
            yield return new WaitForSecondsRealtime(0.8f);
            int lines = Lines(MenuLayout.ReceiptLabels);
            float height = ((RectTransform)Node(MenuLayout.ReceiptPaper)).sizeDelta.y;
            Assert.Greater(lines, 0);
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.Greater(Lines(MenuLayout.ReceiptLabels), lines);
            Assert.Greater(((RectTransform)Node(MenuLayout.ReceiptPaper)).sizeDelta.y, height);

            // The first press prints the rest, the next one goes on
            Click(MenuLayout.ReceiptContinue);
            StringAssert.Contains(ReceiptText.Foot, Label(MenuLayout.ReceiptFoot).text);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.ReceiptContinue);

            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_menus.IsMenuUp);
            Assert.AreEqual(0, _runsRecorded, "the run is not over");

            // And the next pause is a pause again
            _gameManager.PauseGame();
            Assert.IsTrue(IsUp(MenuLayout.PauseResume));
        }

        [UnityTest]
        public IEnumerator ALongRunsReceipt_PrintsEveryCount_AndSlidesBackToItsHead()
        {
            Has(130, 80f, 9000);
            RunStats run = _gameManager.CurrentRun;
            foreach (ScoreSource source in System.Enum.GetValues(typeof(ScoreSource)))
            {
                if (source != ScoreSource.Coin) run.AddPoints(source, 10);
            }
            run.Foxes = 3;
            run.Flocks = 4;
            run.Herds = 5;
            run.Wipeouts = 6;
            run.Grabs = 7;
            run.Powerups = 8;
            run.NearMisses = 9;
            run.Slaloms = 2;
            run.CleanSlaloms = 1;
            run.BestTrick = 900;
            run.MaxCombo = 4;
            run.GrindMetres = 300f;
            run.LongestGrind = 120f;

            Assert.AreEqual(CoffeeSale.Sold, _gameManager.BuyCoffee());
            Assert.IsNotNull(Node(MenuLayout.ReceiptWindow).GetComponent<RectMask2D>(), "what is past the screen's end is cut off");
            Assert.AreEqual(string.Empty, Label(MenuLayout.ReceiptLeftLabels).text);
            yield return new WaitForSecondsRealtime(0.7f);
            Click(MenuLayout.ReceiptContinue);
            yield return null;

            string left = Label(MenuLayout.ReceiptLeftLabels).text;
            string right = Label(MenuLayout.ReceiptRightLabels).text;
            foreach (string label in new[] { "Foxes found", "Flocks put up", "Elk herds scattered", "Wipeouts", "Cars jumped", "Moguls mugged", "Power-ups" })
            {
                StringAssert.Contains(label, left + "\n" + right);
            }
            Assert.AreEqual(Lines(MenuLayout.ReceiptLeftLabels), Lines(MenuLayout.ReceiptLeftValues), "a value beside every label");
            Assert.AreEqual(Lines(MenuLayout.ReceiptRightLabels), Lines(MenuLayout.ReceiptRightValues));

            // Whatever the window's size here: the head ends up in sight, by itself if it was not
            var paper = (RectTransform)Node(MenuLayout.ReceiptPaper);
            var window = (RectTransform)Node(MenuLayout.ReceiptWindow);
            Assert.AreEqual(0f, paper.anchoredPosition.y, 0.01f, "standing on the till once printed");
            yield return new WaitForSecondsRealtime(ReceiptSlide.RestSeconds + ReceiptSlide.SlideSeconds + 0.5f);
            float top = paper.anchoredPosition.y + paper.sizeDelta.y;
            Assert.LessOrEqual(top, window.rect.height + 0.5f, "the head of the slip");
            if (paper.sizeDelta.y > window.rect.height) Assert.Less(paper.anchoredPosition.y, 0f);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState, "and it waits for the player");
        }

        [UnityTest]
        public IEnumerator TheLastCoffee_SavesTheRunOnce_ThenCredits_Results_AndTheTitle()
        {
            Has(100, 100.5f, CoffeeRules.FinishScore);

            Assert.AreEqual(CoffeeSale.SoldAndDone, _gameManager.BuyCoffee());
            Assert.AreEqual(1, _runsRecorded, "saved at the counter");
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            Assert.IsTrue(IsUp(MenuLayout.ReceiptPaper), "the same receipt");

            yield return new WaitForSecondsRealtime(0.7f);
            Click(MenuLayout.ReceiptContinue);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.ReceiptContinue);

            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState);
            Assert.AreEqual(RunEndReason.Coffee, _gameManager.LastEndReason);
            Assert.IsTrue(IsUp(MenuLayout.CreditsRoll), "the credits first");
            Assert.IsFalse(IsUp(MenuLayout.OverAgain));

            // They roll by themselves
            yield return new WaitForSecondsRealtime(1.5f);
            float y = ((RectTransform)Node(MenuLayout.CreditsPage)).anchoredPosition.y;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.Greater(((RectTransform)Node(MenuLayout.CreditsPage)).anchoredPosition.y, y);

            // SKIP goes to the end, and the button there on to the results
            Click(MenuLayout.CreditsSkip);
            Assert.IsTrue(IsUp(MenuLayout.CreditsRoll));
            Assert.AreEqual(MenuLayout.CreditsDoneLabel, Node(MenuLayout.CreditsSkip).GetComponentInChildren<Text>().text);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.CreditsSkip);
            Assert.IsTrue(IsUp(MenuLayout.OverAgain), "the results");
            Assert.IsFalse(IsUp(MenuLayout.CreditsRoll));

            yield return new WaitForSecondsRealtime(1.2f);
            Click(MenuLayout.OverMenu);
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            Assert.AreEqual(1, _runsRecorded, "and never saved again");
        }

        [UnityTest]
        public IEnumerator TheCredits_BringBackTheSlopesPeople_AndLetThemGoAgain()
        {
            Has(100, 100.5f, CoffeeRules.FinishScore);
            _gameManager.BuyCoffee();
            yield return new WaitForSecondsRealtime(0.7f);
            Click(MenuLayout.ReceiptContinue);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.ReceiptContinue);

            Transform page = Node(MenuLayout.CreditsPage);
            Transform card = page.Find("CastCard");
            Assert.IsNotNull(card, "the first card");
            Assert.AreEqual(CreditsCast.Count, Cards(page));
            Assert.AreEqual(CreditsCast.Get(0).Name, Find(card, MenuLayout.CastName).GetComponent<Text>().text);
            Assert.IsFalse(Find(card, MenuLayout.CastBubble).gameObject.activeSelf, "nothing said before the picture");

            // In the picture, and then their line and what became of them
            RawImage picture = Find(card, MenuLayout.CastPicture).GetComponentInChildren<RawImage>(true);
            var tale = Find(card, MenuLayout.CastEpilogue).GetComponent<CanvasGroup>();
            float until = Time.realtimeSinceStartup + 20f;
            while (tale.alpha < 1f && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(1f, tale.alpha);
            Assert.IsTrue(picture.enabled);
            Assert.IsNotNull(picture.texture);
            Assert.IsTrue(Find(card, MenuLayout.CastBubble).gameObject.activeInHierarchy);
            Assert.AreEqual(CreditsCast.Get(0).Caption, Find(card, MenuLayout.CastCaption).GetComponent<Text>().text);
            Assert.IsNotNull(Object.FindAnyObjectByType<CastStage>());

            // A card that comes back into sight (a turned phone sees more of the roll) has its picture taken again
            var update = typeof(GameFlowUI).GetMethod("UpdateCast", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(update);
            update.Invoke(_menus, new object[] { -100f });
            Assert.IsFalse(picture.enabled, "out of sight");
            Assert.IsTrue(picture.texture == null);
            update.Invoke(_menus, new object[] { 100f });
            Assert.IsTrue(picture.enabled, "back again");
            Assert.IsNotNull(picture.texture);
            yield return null;

            // Past them all, the pictures are let go; on the results the stage is gone
            Click(MenuLayout.CreditsSkip);
            yield return null;
            Assert.IsFalse(picture.enabled);
            Assert.IsTrue(picture.texture == null);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.CreditsSkip);
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.OverAgain));
            Assert.IsNull(Object.FindAnyObjectByType<CastStage>());
        }

        private static int Cards(Transform page)
        {
            int cards = 0;
            foreach (Transform child in page) if (child.name == "CastCard") cards++;
            return cards;
        }

        private static Transform Find(Transform card, string id)
        {
            foreach (Transform child in card.GetComponentsInChildren<Transform>(true)) if (child.name == id) return child;
            Assert.Fail("no " + id);
            return null;
        }

        [UnityTest]
        public IEnumerator TheLastCoffee_OpensTheGhostsMode_AndOnlyTheResultsSaySo()
        {
            _gameManager.Progress.GhostModeUnlocked = false;
            Has(100, 100.5f, CoffeeRules.FinishScore);
            _gameManager.BuyCoffee();
            Assert.IsTrue(_gameManager.Progress.GhostModeUnlocked, "saved at the counter");
            Assert.IsFalse(AnyTextShowing("ghost"), "the receipt says nothing");

            yield return new WaitForSecondsRealtime(0.7f);
            Click(MenuLayout.ReceiptContinue);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.ReceiptContinue);
            Assert.IsFalse(AnyTextShowing("ghost"), "nor do the credits");
            yield return new WaitForSecondsRealtime(1.2f);      // they take no press at first, so a mashed key skips nothing
            Click(MenuLayout.CreditsSkip);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.CreditsSkip);
            Assert.IsTrue(IsUp(MenuLayout.OverNews));
            StringAssert.Contains(PlayerProgress.GhostUnlock, Label(MenuLayout.OverNews).text);
        }

        [UnityTest]
        public IEnumerator OnHard_TheLastCoffeeAsksForMore_AndTheResultsSayWhatItOpened()
        {
            PlayerProgress progress = _gameManager.Progress;
            progress.GhostModeUnlocked = false;
            progress.BeatenHard = progress.BeatenExtreme = false;
            _gameManager.StartRun(GameMode.Standard, Difficulty.Hard);
            _runsRecorded = 0;
            Has(250, 100.5f, CoffeeRules.FinishScore);
            Assert.AreEqual(CoffeeSale.Sold, _gameManager.BuyCoffee(), "Normal's score is a coffee like any other");
            Assert.AreEqual(0, _runsRecorded);
            Assert.IsFalse(progress.IsDifficultyUnlocked(Difficulty.Extreme));

            _gameManager.ResumeGame();
            Has(250, 100.6f, CoffeeRules.HardFinishScore);
            Assert.AreEqual(CoffeeSale.SoldAndDone, _gameManager.BuyCoffee());
            Assert.AreEqual(1, _runsRecorded);
            Assert.IsTrue(progress.HasBeaten(Difficulty.Hard));
            Assert.IsTrue(progress.IsDifficultyUnlocked(Difficulty.Extreme));
            Assert.IsFalse(AnyTextShowing("extreme"), "the receipt says nothing");

            yield return ToTheCredits();
            StringAssert.Contains(CreditsText.HardNote[CreditsText.HardNote.Length - 1], Label(MenuLayout.CreditsCentre).text, "a note from the hunters");
            StringAssert.DoesNotContain(CreditsText.ThankYou[0], Label(MenuLayout.CreditsCentre).text);
            Assert.IsFalse(AnyTextShowing("extreme"), "nor do the credits");
            Assert.IsFalse(AnyTextShowing("ghost"));

            yield return SkipTheCredits();
            Assert.IsTrue(IsUp(MenuLayout.OverNews));
            StringAssert.Contains(PlayerProgress.ExtremeUnlock, Label(MenuLayout.OverNews).text);
            StringAssert.Contains(PlayerProgress.GhostUnlock, Label(MenuLayout.OverNews).text);
        }

        // Whichever way the credits are left, what follows them is the same (AfterCredits)
        [UnityTest]
        public IEnumerator OnExtreme_TheCreditsAreLeftForTheSamePage_ByTheirButtonAndByBack([Values] bool back)
        {
            _gameManager.Progress.BeatenHard = true;
            _gameManager.StartRun(GameMode.Standard, Difficulty.Extreme);
            Has(150, 100.5f, CoffeeRules.HardFinishScore);
            Assert.AreEqual(CoffeeSale.SoldAndDone, _gameManager.BuyCoffee());
            Assert.IsTrue(_gameManager.Progress.HasBeaten(Difficulty.Extreme));

            yield return ToTheCredits();
            StringAssert.Contains(CreditsText.ExtremeNote[0], Label(MenuLayout.CreditsCentre).text);
            if (back)
            {
                MethodInfo leave = typeof(GameFlowUI).GetMethod("Back", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(leave);
                leave.Invoke(_menus, null);
                yield return null;
            }
            else
            {
                yield return SkipTheCredits();
            }
            Assert.IsFalse(IsUp(MenuLayout.CreditsRoll));
            Assert.IsTrue(IsUp(MenuLayout.OverAgain), "the results");
            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState);
        }

        private IEnumerator ToTheCredits()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            Click(MenuLayout.ReceiptContinue);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.ReceiptContinue);
            Assert.IsTrue(IsUp(MenuLayout.CreditsRoll));
        }

        private IEnumerator SkipTheCredits()
        {
            yield return new WaitForSecondsRealtime(1.2f);      // they take no press at first
            Click(MenuLayout.CreditsSkip);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.CreditsSkip);
        }

        [UnityTest]
        public IEnumerator ACoffeeNeedsARider()
        {
            Has(500, 5f, 1000);
            _gameManager.PauseGame();
            Assert.AreEqual(CoffeeSale.None, _gameManager.BuyCoffee());
            yield return null;
            Assert.AreEqual(0, _sales);
            Assert.AreEqual(500, _gameManager.CurrentRun.CoinsHeld);
            Assert.IsTrue(IsUp(MenuLayout.PauseResume));
        }

        [UnityTest]
        public IEnumerator TheAnimalsMet_AreCountedOnTheRunBeingRidden_AndOnNoOther()
        {
            RunStats run = _gameManager.CurrentRun;
            WildlifeEvents.Raise(new WildlifeNews(WildlifeMoment.FlockFlushed, Vector3.zero, null, 6));
            WildlifeEvents.Raise(new WildlifeNews(WildlifeMoment.HerdScattered, Vector3.zero, null, 4));
            WildlifeEvents.Raise(new WildlifeNews(WildlifeMoment.FoxBolted, Vector3.zero, null));
            Assert.AreEqual(1, run.Flocks);
            Assert.AreEqual(1, run.Herds);
            Assert.AreEqual(1, run.Foxes);

            _gameManager.PauseGame();
            WildlifeEvents.Raise(new WildlifeNews(WildlifeMoment.FoxBolted, Vector3.zero, null));
            Assert.AreEqual(1, run.Foxes, "nobody is riding");

            // And nothing is left listening once the manager is gone
            _gameManager.ResumeGame();
            Object.Destroy(_menusObj);
            Object.Destroy(_gameManagerObj);
            yield return null;
            WildlifeEvents.Raise(new WildlifeNews(WildlifeMoment.FoxBolted, Vector3.zero, null));
            Assert.AreEqual(1, run.Foxes);
        }

        // Whether a word can be read anywhere on the pages that are up
        private static bool AnyTextShowing(string word)
        {
            GameObject canvas = GameObject.Find("Menu Canvas");
            foreach (Text text in canvas.GetComponentsInChildren<Text>(false))
            {
                if (text.text.ToLowerInvariant().Contains(word)) return true;
            }
            return false;
        }

        private void Has(int coins, float km, int score)
        {
            RunStats run = _gameManager.CurrentRun;
            run.CoinsCollected = coins;
            run.Distance = km;
            run.TrickScore = score;
        }

        private static void Click(string id)
        {
            UiClickable clickable = Node(id).GetComponent<UiClickable>();
            Assert.IsNotNull(clickable, id + " takes clicks");
            clickable.OnPointerClick(new PointerEventData(EventSystem.current));
        }

        private static int Lines(string id)
        {
            string text = Label(id).text;
            return text.Length == 0 ? 0 : text.Split('\n').Length;
        }

        private static Text Label(string id)
        {
            Text text = Node(id).GetComponent<Text>();
            Assert.IsNotNull(text, id + " is a text");
            return text;
        }

        private static bool IsUp(string id)
        {
            return Node(id).gameObject.activeInHierarchy;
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
            Assert.Fail(id + " is not on any page");
            return null;
        }
    }
}
