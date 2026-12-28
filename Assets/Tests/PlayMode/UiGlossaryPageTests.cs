using System.Collections;
using System.Reflection;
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
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The mountain guide by the keys, a gamepad and a finger: into it from the title and from pause and back to
    /// where it was opened, over the words and from card to card, with one picture at a time in memory, none once
    /// the card is gone, and the words alone where there is no picture.
    /// </summary>
    [TestFixture]
    public class UiGlossaryPageTests : InputTestFixture
    {
        private const string PictureName = "Glossary Picture";
        private static readonly int Words = GlossaryText.Cards.Length;

        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private GameObject _gameManagerObj, _menusObj, _eventSystemObj;
        private GameManager _gameManager;
        private GameFlowUI _menus;
        private int _asked;
        private static byte[] s_picture;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            ControlScheme.SetTouch(false);

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            _menusObj = new GameObject("GameFlowUI");
            _menus = _menusObj.AddComponent<GameFlowUI>();
            _asked = 0;
            _menus.CardPictureFile = term =>
            {
                _asked++;
                return Picture();
            };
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
            ControlScheme.SetTouch(false);
            Time.timeScale = 1f;
            base.TearDown();
        }

        #region In and out

        [UnityTest]
        public IEnumerator Guide_OpensFromTheTitle_AndComesBackToItsButton()
        {
            yield return null;
            Click(MenuLayout.TitleGuide);
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.GlossaryTitle));
            Assert.IsFalse(IsUp(MenuLayout.TitlePlay));
            AssertCursorOn(MenuLayout.WordItem(0));

            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.TitlePlay));
            AssertCursorOn(MenuLayout.TitleGuide);

            // And by BACK itself
            Click(MenuLayout.TitleGuide);
            Click(MenuLayout.GlossaryBack);
            yield return null;
            AssertCursorOn(MenuLayout.TitleGuide);
        }

        [UnityTest]
        public IEnumerator Guide_OpensFromPause_AndTheRunStaysPaused()
        {
            yield return null;
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            _gameManager.PauseGame();
            yield return null;
            Click(MenuLayout.PauseGuide);
            Click(MenuLayout.WordItem((int)MountainTerm.Couloir));
            yield return null;
            Assert.AreEqual(GlossaryText.Of(MountainTerm.Couloir).Name, Say(MenuLayout.CardTitle));
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            Assert.AreEqual(0f, Time.timeScale);

            yield return Tap(_gamepad.buttonEast);
            Assert.IsTrue(IsUp(MenuLayout.GlossaryTitle), "a page at a time");
            AssertCursorOn(MenuLayout.WordItem((int)MountainTerm.Couloir));
            yield return Tap(_gamepad.buttonEast);
            Assert.IsTrue(IsUp(MenuLayout.PauseResume));
            AssertCursorOn(MenuLayout.PauseGuide);
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
        }

        [UnityTest]
        public IEnumerator GearSettingsGuide_GoRoundWithLeftAndRight()
        {
            yield return null;
            string[] row = { MenuLayout.TitleGear, MenuLayout.TitleSettings, MenuLayout.TitleGuide };
            Click(MenuLayout.TitleGuide);
            yield return Tap(_keyboard.escapeKey);
            for (int i = 0; i < row.Length; i++)
            {
                yield return Tap(_keyboard.rightArrowKey);
                AssertCursorOn(row[i]);
            }
            for (int i = row.Length - 2; i >= -1; i--)
            {
                yield return Tap(_gamepad.dpad.left);
                AssertCursorOn(row[(i + row.Length) % row.Length]);
            }
            Assert.IsTrue(IsUp(MenuLayout.TitlePlay), "nothing was opened by it");
        }

        #endregion

        #region Over the words

        [UnityTest]
        public IEnumerator Keys_GoOverTheWords_AndOpenOne()
        {
            yield return null;
            Click(MenuLayout.TitleGuide);
            yield return null;
            int columns = MenuLayout.GlossaryColumns(UiFormats.ForScreen(Screen.width, Screen.height));

            yield return Tap(_keyboard.rightArrowKey);
            AssertCursorOn(MenuLayout.WordItem(1));
            yield return Tap(_keyboard.sKey);
            AssertCursorOn(MenuLayout.WordItem(1 + columns));
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.aKey);
            AssertCursorOn(MenuLayout.WordItem(0));
            yield return Tap(_keyboard.leftArrowKey);
            AssertCursorOn(MenuLayout.WordItem(Words - 1));
            yield return Tap(_keyboard.downArrowKey);
            AssertCursorOn(MenuLayout.GlossaryBack);
            yield return Tap(_keyboard.downArrowKey);
            AssertCursorOn(MenuLayout.WordItem(0));

            yield return Tap(_keyboard.spaceKey);
            Assert.AreEqual(GlossaryText.Cards[0].Name, Say(MenuLayout.CardTitle));
            AssertCursorOn(MenuLayout.CardNext);
            yield return Tap(_keyboard.spaceKey);
            Assert.AreEqual(GlossaryText.Cards[1].Name, Say(MenuLayout.CardTitle), "SPACE leafs on");
        }

        [UnityTest]
        public IEnumerator AHeldKey_RunsOverTheWords()
        {
            yield return null;
            Click(MenuLayout.TitleGuide);
            yield return null;
            Press(_keyboard.dKey, queueEventOnly: true);
            float until = Time.unscaledTime + 1.5f;
            while (Time.unscaledTime < until && !IsLit(MenuLayout.WordItem(3))) yield return null;
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return null;
            Assert.IsFalse(IsLit(MenuLayout.WordItem(0)) || IsLit(MenuLayout.WordItem(1)), "it goes on by itself");
        }

        #endregion

        #region From card to card

        [UnityTest]
        public IEnumerator Gamepad_TurnsCards_OncePerPress()
        {
            yield return null;
            Click(MenuLayout.TitleGuide);
            yield return Tap(_gamepad.buttonSouth);
            Press(_gamepad.dpad.right, queueEventOnly: true);
            float until = Time.unscaledTime + 0.8f;
            while (Time.unscaledTime < until) yield return null;
            Release(_gamepad.dpad.right, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(GlossaryText.Cards[1].Name, Say(MenuLayout.CardTitle), "held, it turns one card");

            // Down and up are for the three buttons
            yield return Tap(_gamepad.dpad.up);
            AssertCursorOn(MenuLayout.CardAll);
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsTrue(IsUp(MenuLayout.GlossaryTitle));
            AssertCursorOn(MenuLayout.WordItem(1));
        }

        [UnityTest]
        public IEnumerator NextAndPrevious_GoRound()
        {
            yield return null;
            Click(MenuLayout.TitleGuide);
            Click(MenuLayout.WordItem(0));
            yield return null;
            Click(MenuLayout.CardPrevious);
            Assert.AreEqual(GlossaryText.Cards[Words - 1].Name, Say(MenuLayout.CardTitle));
            Click(MenuLayout.CardNext);
            Assert.AreEqual(GlossaryText.Cards[0].Name, Say(MenuLayout.CardTitle));
        }

        [UnityTest]
        public IEnumerator ACard_ShowsItsWords_AndHidesAnEmptySafetyLine()
        {
            yield return null;
            Click(MenuLayout.TitleGuide);
            Click(MenuLayout.WordItem(0));
            yield return null;
            for (int i = 0; i < Words; i++)
            {
                GlossaryCard card = GlossaryText.Cards[i];
                Assert.AreEqual(card.Name, Say(MenuLayout.CardTitle));
                StringAssert.EndsWith(card.Say, Say(MenuLayout.CardSay));
                Assert.AreEqual(card.What, Say(MenuLayout.CardWhat));
                Assert.AreEqual(card.Meet, Say(MenuLayout.CardMeet));
                Assert.AreEqual(card.Care != null, IsUp(MenuLayout.CardCareHead), card.Name);
                if (card.Care != null) Assert.AreEqual(card.Care, Say(MenuLayout.CardCare));
                foreach (string id in new[] { MenuLayout.CardWhat, MenuLayout.CardMeet, MenuLayout.CardCare })
                {
                    if (!IsUp(id)) continue;
                    Text text = Node(id).GetComponent<Text>();
                    Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 0.5f, card.Name + ": all of " + id + " is seen");
                }
                yield return Tap(_keyboard.rightArrowKey);
            }
            Assert.AreEqual(GlossaryText.Cards[0].Name, Say(MenuLayout.CardTitle), "all round");
        }

        #endregion

        #region Its picture

        [UnityTest]
        public IEnumerator OnePictureAtATime_AndNoneAfterwards()
        {
            yield return null;
            Click(MenuLayout.TitleGuide);
            Assert.AreEqual(0, _asked, "none is loaded for the words");
            Click(MenuLayout.WordItem(2));
            yield return null;
            Assert.AreEqual(1, Pictures());
            RawImage shown = Shown();
            Assert.IsTrue(shown.enabled);
            Assert.AreEqual(GlossaryText.PictureWidth, shown.texture.width);
            Assert.AreEqual(GlossaryText.PictureHeight, shown.texture.height);
            for (int i = 0; i < 3; i++)
            {
                yield return Tap(_keyboard.rightArrowKey);
                Assert.AreEqual(1, Pictures(), "the one before is gone");
            }
            Assert.AreEqual(4, _asked);

            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(0, Pictures(), "none behind the words");

            // Nor when the menus go with a card up
            Click(MenuLayout.WordItem(2));
            Object.DestroyImmediate(_menusObj);
            yield return null;
            Assert.AreEqual(0, Pictures());
        }

        [UnityTest]
        public IEnumerator AMissingOrBrokenPicture_LeavesTheWordsAndAnEmptyFrame([Values] bool missing)
        {
            _menus.CardPictureFile = term => missing ? null : new byte[] { 1, 2, 3 };
            yield return null;
            Click(MenuLayout.TitleGuide);
            Click(MenuLayout.WordItem(0));
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.CardPicturePanel), "its frame");
            Assert.IsFalse(Shown().enabled, "and no white box in it");
            Assert.AreEqual(GlossaryText.Cards[0].What, Say(MenuLayout.CardWhat));
            Assert.AreEqual(0, Pictures());

            // One that is there comes after it all the same
            _menus.CardPictureFile = term => Picture();
            yield return Tap(_keyboard.rightArrowKey);
            Assert.IsTrue(Shown().enabled);
        }

        /// <summary>The game's own pictures, by the way the game loads them, for each that is in the project.</summary>
        [UnityTest]
        public IEnumerator TheGamesOwnPictures_AreShown()
        {
            _menus.CardPictureFile = null;
            yield return null;
            Click(MenuLayout.TitleGuide);
            Click(MenuLayout.WordItem(0));
            yield return null;
            for (int i = 0; i < Words; i++)
            {
                TextAsset file = Resources.Load<TextAsset>(GlossaryText.PictureOf(GlossaryText.Cards[i].Term));
                Assert.AreEqual(file != null, Shown().enabled, GlossaryText.Cards[i].Name);
                yield return Tap(_keyboard.rightArrowKey);
            }
        }

        #endregion

        #region Touch, and the page turned

        [UnityTest]
        public IEnumerator Taps_Work_AndTheFootersSayHow()
        {
            yield return null;
            ControlScheme.SetTouch(true);
            yield return null;
            Click(MenuLayout.TitleGuide);
            yield return null;
            Assert.AreEqual(TouchText.GlossaryNav, Say(MenuLayout.GlossaryNavHint));
            Click(MenuLayout.WordItem((int)MountainTerm.Serac));
            yield return null;
            Assert.AreEqual(TouchText.CardNav, Say(MenuLayout.CardNavHint));
            Assert.AreEqual(GlossaryText.Of(MountainTerm.Serac).Name, Say(MenuLayout.CardTitle));
            Click(MenuLayout.CardNext);
            Assert.AreEqual(GlossaryText.Of(MountainTerm.Spur).Name, Say(MenuLayout.CardTitle), "one tap, one card");
            Click(MenuLayout.CardAll);
            Assert.IsTrue(IsUp(MenuLayout.GlossaryTitle));
            AssertCursorOn(MenuLayout.WordItem((int)MountainTerm.Spur));

            ControlScheme.SetTouch(false);
            yield return null;
            Assert.AreNotEqual(TouchText.GlossaryNav, Say(MenuLayout.GlossaryNavHint), "the keys' words again");
        }

        /// <summary>The screen has another shape than the pages were laid out for: they are placed anew, and the card stays up.</summary>
        [UnityTest]
        public IEnumerator Turning_TheScreen_KeepsTheCard()
        {
            yield return null;
            Click(MenuLayout.TitleGuide);
            Click(MenuLayout.WordItem((int)MountainTerm.Moraine));
            yield return null;
            RectTransform panel = Node(MenuLayout.CardPanel).GetComponent<RectTransform>();
            Vector2 place = panel.anchoredPosition, size = panel.rect.size;

            FieldInfo format = typeof(GameFlowUI).GetField("_format", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(format);
            UiFormat other = (UiFormat)format.GetValue(_menus) == UiFormat.Wide ? UiFormat.Tall : UiFormat.Wide;
            format.SetValue(_menus, other);
            panel.anchoredPosition = Vector2.zero;
            yield return null;

            Assert.AreEqual(0f, (place - panel.anchoredPosition).magnitude, 0.01f, "where this shape has it");
            Assert.AreEqual(0f, (size - panel.rect.size).magnitude, 0.01f);
            Assert.AreEqual(GlossaryText.Of(MountainTerm.Moraine).Name, Say(MenuLayout.CardTitle));
            AssertCursorOn(MenuLayout.CardNext);
            Assert.IsTrue(Shown().enabled);
            Vector2 box = Node(MenuLayout.CardPicture).GetComponent<RectTransform>().rect.size;
            Assert.AreEqual(0f, (box - Shown().rectTransform.rect.size).magnitude, 0.01f, "the picture fills its place");
            Assert.AreEqual(1, Pictures());
            Assert.AreEqual(1, _asked, "and is not read again");
        }

        #endregion

        private static byte[] Picture()
        {
            if (s_picture != null) return s_picture;
            var texture = new Texture2D(GlossaryText.PictureWidth, GlossaryText.PictureHeight, TextureFormat.RGB24, false);
            s_picture = texture.EncodeToJPG(50);
            Object.DestroyImmediate(texture);
            return s_picture;
        }

        private static int Pictures()
        {
            int found = 0;
            foreach (Texture2D texture in Resources.FindObjectsOfTypeAll<Texture2D>())
            {
                if (texture.name == PictureName) found++;
            }
            return found;
        }

        private static RawImage Shown() => Node(MenuLayout.CardPicture).GetComponentInChildren<RawImage>(true);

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

        private static bool IsLit(string id)
        {
            Color lit = UiFactory.ToColor(UiColors.ButtonSelected), now = Node(id).GetComponent<Image>().color;
            return Mathf.Abs(lit.r - now.r) + Mathf.Abs(lit.g - now.g) + Mathf.Abs(lit.b - now.b) < 0.01f;
        }

        private static void AssertCursorOn(string id) => Assert.IsTrue(IsUp(id) && IsLit(id), "the cursor is on " + id);

        private static string Say(string id)
        {
            Transform node = Node(id);
            Text text = node.GetComponent<Text>();
            return (text != null ? text : node.GetComponentInChildren<Text>(true)).text;
        }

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
