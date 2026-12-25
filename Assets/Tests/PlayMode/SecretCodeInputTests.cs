using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The old button sequence on the title, on the pause page and in a run: it goes on and off again, a page
    /// never acts on its last two presses, and the title is as it was when it began.
    /// </summary>
    [TestFixture]
    public class SecretCodeInputTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Gamepad _pad;
        private GameObject _gameManagerObj, _menusObj, _eventSystemObj;
        private GameManager _game;
        private GameFlowUI _menus;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            SecretCode.Set(false);
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            ControlScheme.SetTouch(false);

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _gameManagerObj = new GameObject("GameManager");
            _game = _gameManagerObj.AddComponent<GameManager>();
            _menusObj = new GameObject("GameFlowUI");
            _menus = _menusObj.AddComponent<GameFlowUI>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObj = made != null ? made.gameObject : null;
        }

        [TearDown]
        public override void TearDown()
        {
            SecretCode.Set(false);

            // Gone before the Input System is put back, so they let go of what they hold in it
            if (_menusObj != null) Object.DestroyImmediate(_menusObj);
            if (_gameManagerObj != null) Object.DestroyImmediate(_gameManagerObj);
            if (_eventSystemObj != null) Object.DestroyImmediate(_eventSystemObj);
            ControlScheme.SetTouch(false);
            Time.timeScale = 1f;
            base.TearDown();
        }

        private ButtonControl[] Keys() => new ButtonControl[]
        {
            _keyboard.upArrowKey, _keyboard.wKey, _keyboard.downArrowKey, _keyboard.sKey, _keyboard.aKey, _keyboard.dKey,
            _keyboard.leftArrowKey, _keyboard.rightArrowKey, _keyboard[Key.B], _keyboard.aKey
        };

        private ButtonControl[] Buttons() => new ButtonControl[]
        {
            _pad.dpad.up, _pad.dpad.up, _pad.dpad.down, _pad.dpad.down, _pad.dpad.left, _pad.dpad.right,
            _pad.dpad.left, _pad.dpad.right, _pad.buttonEast, _pad.buttonSouth
        };

        private IEnumerator Enter(ButtonControl[] presses)
        {
            foreach (ButtonControl press in presses)
            {
                Press(press, queueEventOnly: true);
                yield return null;
                Release(press, queueEventOnly: true);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator OnTheTitle_ByKeys_ThenByThePad_ItGoesOnAndOff_AndTheTitleIsAsItWas()
        {
            yield return null;      // the title comes up
            string before = Selected();
            Assert.IsNotNull(before, "a row is lit");
            GameMode mode = _menus.SelectedMode;

            yield return Enter(Keys());
            Assert.IsTrue(SecretCode.On);
            Assert.AreEqual(GameState.MainMenu, _game.CurrentState, "no run started");
            Assert.AreEqual(before, Selected(), "the cursor");
            Assert.AreEqual(mode, _menus.SelectedMode);

            yield return Enter(Buttons());
            Assert.IsFalse(SecretCode.On);
            Assert.AreEqual(GameState.MainMenu, _game.CurrentState, "A did not start a run");
            Assert.AreEqual(before, Selected());
            Assert.AreEqual(mode, _menus.SelectedMode);
        }

        [UnityTest]
        public IEnumerator OnThePausePage_ItsBDoesNotCloseIt()
        {
            yield return null;
            _game.StartRun(GameMode.Standard);
            yield return null;
            _game.PauseGame();
            yield return null;
            Assert.AreEqual(GameState.Paused, _game.CurrentState);

            yield return Enter(Buttons());
            Assert.IsTrue(SecretCode.On);
            Assert.AreEqual(GameState.Paused, _game.CurrentState);
            Assert.IsTrue(_menus.IsMenuUp);

            // By itself B still closes it
            yield return Enter(new ButtonControl[] { _pad.buttonEast });
            Assert.AreEqual(GameState.Playing, _game.CurrentState);
        }

        [UnityTest]
        public IEnumerator InARun_ItGoesOnWhileRiding()
        {
            yield return null;
            _game.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(GameState.Playing, _game.CurrentState);

            yield return Enter(Keys());
            Assert.IsTrue(SecretCode.On);
            Assert.AreEqual(GameState.Playing, _game.CurrentState);

            // Half of it before a pause and half after is not it
            ButtonControl[] keys = Keys();
            for (int i = 0; i < 5; i++) yield return Enter(new[] { keys[i] });
            _game.PauseGame();
            yield return null;
            for (int i = 5; i < keys.Length; i++) yield return Enter(new[] { keys[i] });
            Assert.IsTrue(SecretCode.On, "still on");
        }

        // The row that is lit on the title
        private static string Selected()
        {
            Color lit = UiFactory.ToColor(UiColors.ButtonSelected);
            foreach (string id in MenuLayout.TitleItems)
            {
                GameObject row = GameObject.Find(id);
                var image = row != null ? row.GetComponent<UnityEngine.UI.Image>() : null;
                if (image != null && image.color == lit) return id;
            }
            return null;
        }
    }
}
