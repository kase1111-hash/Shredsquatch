using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A how-to prompt still up when the rider switches between the keys and the on-screen touch
    /// controls takes the new controls' words for the time it has left, comes down when they have
    /// nothing to say, and is left alone when it reads the same either way.
    /// </summary>
    [TestFixture]
    public class UiTutorialWordingTests
    {
        private const string KeysLine = "Press the keys";
        private const string TouchLine = "Use your thumbs";

        private GameObject _gameManagerObj;
        private GameObject _hudObj;
        private GameObject _promptsObj;
        private GameManager _gameManager;
        private HUDController _hud;
        private TutorialPrompts _prompts;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            ControlScheme.SetTouch(false);

            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;

            _hudObj = new GameObject("HUD");
            _hud = _hudObj.AddComponent<HUDController>();
            _promptsObj = new GameObject("TutorialPrompts");
            _prompts = _promptsObj.AddComponent<TutorialPrompts>();
            yield return null;

            // The HUD counts a prompt's time down only during a run
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ControlScheme.SetTouch(false);

            if (_promptsObj != null) Object.Destroy(_promptsObj);
            if (_hudObj != null) Object.Destroy(_hudObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator APromptUp_TakesTheNewControlsWords_ForTheTimeItHasLeft()
        {
            Show(KeysLine, TouchLine);
            Assert.IsTrue(_hud.IsPromptVisible);
            Assert.AreEqual(KeysLine, PromptText());

            // Two seconds into its five, the rider puts a thumb on the screen
            yield return new WaitForSeconds(2f);
            ControlScheme.SetTouch(true);
            Assert.IsTrue(_hud.IsPromptVisible, "still up");
            Assert.AreEqual(TouchLine, PromptText());

            // ...and back on the keys
            ControlScheme.SetTouch(false);
            Assert.AreEqual(KeysLine, PromptText());

            // The rewording did not start its five seconds again
            yield return new WaitForSeconds(3.4f);
            Assert.IsFalse(_hud.IsPromptVisible, "gone when its first five seconds ran out");
        }

        [UnityTest]
        public IEnumerator APromptTouchHasNoWordsFor_ComesDownOnTouch()
        {
            // The keys' crosshair line: the on-screen controls have no crosshair button
            Show(KeysLine, null);
            yield return null;
            Assert.IsTrue(_hud.IsPromptVisible);

            ControlScheme.SetTouch(true);
            Assert.IsFalse(_hud.IsPromptVisible);
        }

        [UnityTest]
        public IEnumerator APromptThatReadsTheSameEitherWay_IsLeftAsItIs()
        {
            Show(KeysLine, TouchLine);
            yield return null;

            // A prompt with no keys or thumbs in it replaces it, and forgets its two wordings
            ShowSame(ToyHints.Bear);
            Assert.AreEqual(ToyHints.Bear, PromptText());

            ControlScheme.SetTouch(true);
            Assert.IsTrue(_hud.IsPromptVisible);
            Assert.AreEqual(ToyHints.Bear, PromptText());
        }

        [UnityTest]
        public IEnumerator NoPromptUp_ASwitchPutsNoneUp()
        {
            Show(KeysLine, TouchLine);
            yield return null;
            _hud.ShowPrompt(null);
            Assert.IsFalse(_hud.IsPromptVisible);

            ControlScheme.SetTouch(true);
            Assert.IsFalse(_hud.IsPromptVisible, "a switch rewords a prompt that is up, and puts none up");
        }

        /// <summary>TutorialPrompts' own way of putting up a prompt in both wordings.</summary>
        private void Show(string keys, string touch)
        {
            MethodInfo show = typeof(TutorialPrompts).GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(string), typeof(string) }, null);
            Assert.IsNotNull(show, "TutorialPrompts.Show(keys, touch) was renamed: update this test");
            show.Invoke(_prompts, new object[] { keys, touch });
        }

        /// <summary>TutorialPrompts' way of putting up a prompt that reads the same on either.</summary>
        private void ShowSame(string message)
        {
            MethodInfo show = typeof(TutorialPrompts).GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(string) }, null);
            Assert.IsNotNull(show, "TutorialPrompts.Show(message) was renamed: update this test");
            show.Invoke(_prompts, new object[] { message });
        }

        private static string PromptText()
        {
            RectTransform[] rects = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i].name != HudLayout.PromptText) continue;
                Text text = rects[i].GetComponent<Text>();
                Assert.IsNotNull(text, "the prompt's text node has no Text");
                return text.text;
            }

            Assert.Fail("No HUD node " + HudLayout.PromptText);
            return null;
        }
    }
}
