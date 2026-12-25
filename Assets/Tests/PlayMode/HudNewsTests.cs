using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Progression;
using Shredsquatch.Tricks;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// What the HUD tells in passing: the last trick's worth under the score, the ride's own line, and the pop-up
    /// for an achievement with the next one to go for on its other side.
    /// </summary>
    [TestFixture]
    public class HudNewsTests
    {
        private GameObject _gameManagerObj, _hudObj, _achievementsObj;
        private GameManager _gameManager;
        private HUDController _hud;
        private AchievementManager _achievements;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;
            _achievementsObj = new GameObject("Achievements");
            _achievements = _achievementsObj.AddComponent<AchievementManager>();
            _hudObj = new GameObject("HUD");
            _hud = _hudObj.AddComponent<HUDController>();
            _hud.SetAchievementManager(_achievements);
            yield return null;
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_hudObj != null) Object.Destroy(_hudObj);
            if (_achievementsObj != null) Object.Destroy(_achievementsObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheLastTrick_StandsUnderTheScore_AndGoesWithTheRun()
        {
            Assert.AreEqual(HudLayout.NoTrick, TextOf(HudLayout.LastTrick));
            Call("HandleTrickScored", new LastTrick { Kind = LastTrickKind.Air, Points = 3094 });
            Assert.AreEqual("+3,094", TextOf(HudLayout.LastTrick));
            Call("HandleTrickScored", new LastTrick { Kind = LastTrickKind.PlainAir, Points = 50 });
            Assert.AreEqual("+3,094", TextOf(HudLayout.LastTrick), "a hop is no trick");
            yield return null;

            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(HudLayout.NoTrick, TextOf(HudLayout.LastTrick));
        }

        [UnityTest]
        public IEnumerator TheRidesLine_HasAPlaceOfItsOwn_AndLeavesTheTrickBe()
        {
            _hud.ShowBonus("BOULDER HOP", 250);
            RideNews.Raise(new RideNote(RideNoteKind.GapCleared, "ROOFTOP GAP", 400));
            yield return null;
            Assert.IsTrue(Node(HudLayout.RideNote).activeSelf);
            Assert.AreEqual("ROOFTOP GAP  +400", TextOf(HudLayout.RideNote));
            Assert.AreEqual("BOULDER HOP", TextOf(HudLayout.TrickName));

            yield return new WaitForSeconds(RideNoteLine.Seconds + 0.3f);
            Assert.IsFalse(Node(HudLayout.RideNote).activeSelf);
        }

        [UnityTest]
        public IEnumerator AnAchievement_SaysWhatItWasFor_ThenWhatIsNext()
        {
            Achievement unlocked = _achievements.GetAchievement(AchievementId.SlalomAce);
            Call("HandleAchievementUnlocked", unlocked);
            yield return null;
            Assert.IsTrue(Node(HudLayout.Toast).activeSelf);
            Assert.AreEqual(HudLayout.UnlockTitle, TextOf(HudLayout.ToastTitle));
            Assert.AreEqual(unlocked.Name, TextOf(HudLayout.ToastText));
            Assert.AreEqual(unlocked.Description, TextOf(HudLayout.ToastSub));

            yield return new WaitForSeconds(UnlockPopup.SlideInSeconds + UnlockPopup.ReadSeconds + UnlockPopup.TurnSeconds + 0.4f);
            _achievements.CountUnlocked(out int done, out int total);
            Assert.AreEqual(HudLayout.UnlockCount(done, total, false), TextOf(HudLayout.ToastTitle));
            Assert.AreNotEqual(unlocked.Name, TextOf(HudLayout.ToastText));

            yield return new WaitForSeconds(UnlockPopup.NextSeconds + UnlockPopup.SlideOutSeconds + 0.4f);
            Assert.IsFalse(Node(HudLayout.Toast).activeSelf);
        }

        private void Call(string method, object argument)
        {
            MethodInfo info = typeof(HUDController).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, "HUDController." + method + " was renamed: update this test");
            info.Invoke(_hud, new[] { argument });
        }

        private static GameObject Node(string id)
        {
            foreach (RectTransform rect in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rect.name == id) return rect.gameObject;
            }
            Assert.Fail("No HUD node " + id);
            return null;
        }

        private static string TextOf(string id)
        {
            Component text = Node(id).GetComponent("Text");
            Assert.IsNotNull(text, id + " has no Text");
            return text.GetType().GetProperty("text").GetValue(text) as string;
        }
    }
}
