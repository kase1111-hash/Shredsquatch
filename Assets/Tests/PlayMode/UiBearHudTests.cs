using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The HUD hears the bear chase through the wildlife news: "BEAR!" when one breaks into a
    /// run, "BEAR TAGGED!" with the points when the rider catches it, a moment of "BEAR  GOT
    /// AWAY" on the meter when it escapes, and never over the Sasquatch's own announcement.
    /// </summary>
    [TestFixture]
    public class UiBearHudTests
    {
        private GameObject _gameManagerObj;
        private GameObject _hudObj;
        private GameManager _gameManager;
        private HUDController _hud;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;

            _hudObj = new GameObject("HUD");
            _hud = _hudObj.AddComponent<HUDController>();
            yield return null;

            // The HUD shows the animals' news only during a run
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_hudObj != null) Object.Destroy(_hudObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        private static void Tell(WildlifeMoment moment, int points = 0, BearEnd end = BearEnd.None)
        {
            WildlifeEvents.Raise(new WildlifeNews(moment, Vector3.zero, null, 1, points, end));
        }

        [UnityTest]
        public IEnumerator ABear_IsAnnounced_AndSoIsItsTag()
        {
            Assert.IsFalse(_hud.IsAnnouncing);

            Tell(WildlifeMoment.BearAppeared);
            Assert.IsTrue(_hud.IsAnnouncing);
            Assert.AreEqual(WildlifeText.BearTitle, TextOf(HudLayout.Announce));
            Assert.AreEqual(WildlifeText.BearSubtitle, TextOf(HudLayout.AnnounceSub));
            yield return null;

            Tell(WildlifeMoment.BearTagged, Constants.Targets.BearTag, BearEnd.Tagged);
            Assert.AreEqual(WildlifeText.TaggedTitle, TextOf(HudLayout.Announce));
            Assert.AreEqual("+2,000", TextOf(HudLayout.AnnounceSub));
            Assert.IsFalse(_hud.IsBearMeterVisible, "a tag takes the meter down");
        }

        [UnityTest]
        public IEnumerator ABearThatGetsAway_SaysSoOnTheMeter_ThenTheMeterGoes()
        {
            Tell(WildlifeMoment.BearGotAway, 0, BearEnd.Outran);
            Assert.IsTrue(_hud.IsBearMeterVisible);
            Assert.IsTrue(IsShown(HudLayout.BearPanel));
            Assert.AreEqual(HudLayout.BearGotAway, TextOf(HudLayout.BearLabel));
            Assert.IsFalse(_hud.IsAnnouncing, "an escape is not announced: the slot may be the Sasquatch's");

            yield return new WaitForSeconds(BearMeter.GotAwaySeconds + 0.3f);
            Assert.IsFalse(_hud.IsBearMeterVisible);
            Assert.IsFalse(IsShown(HudLayout.BearPanel));
        }

        [UnityTest]
        public IEnumerator ANewRun_StartsWithNoBearMeter()
        {
            Tell(WildlifeMoment.BearGotAway, 0, BearEnd.Passed);
            Assert.IsTrue(_hud.IsBearMeterVisible);

            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            Assert.IsFalse(_hud.IsBearMeterVisible);
            Assert.IsFalse(IsShown(HudLayout.BearPanel));
            Assert.AreEqual(HudLayout.BearName, TextOf(HudLayout.BearLabel));
        }

        [UnityTest]
        public IEnumerator ABearsLine_NeverCoversTheSasquatchs()
        {
            // The Sasquatch appears (its handler is private: the HUD hears it from SasquatchAI)
            MethodInfo spawn = typeof(HUDController).GetMethod("OnSasquatchSpawn", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(spawn, "HUDController.OnSasquatchSpawn was renamed: update this test");
            spawn.Invoke(_hud, null);
            Assert.AreEqual("SASQUATCH!", TextOf(HudLayout.Announce));

            Tell(WildlifeMoment.BearAppeared);
            Assert.AreEqual("SASQUATCH!", TextOf(HudLayout.Announce), "the Sasquatch wins");
            Tell(WildlifeMoment.BearTagged, Constants.Targets.BearTag, BearEnd.Tagged);
            Assert.AreEqual("SASQUATCH!", TextOf(HudLayout.Announce), "the Sasquatch wins");

            // Once its line has gone, the bear's next one shows
            yield return new WaitForSeconds(3.8f);
            Assert.IsFalse(_hud.IsAnnouncing);
            Tell(WildlifeMoment.BearAppeared);
            Assert.AreEqual(WildlifeText.BearTitle, TextOf(HudLayout.Announce));

            // ...and any other line still takes the slot from the bear's
            _hud.Announce("NEW BEST!", "Every metre from here is a record");
            Assert.AreEqual("NEW BEST!", TextOf(HudLayout.Announce));
        }

        [UnityTest]
        public IEnumerator OutsideARun_TheNewsIsNotShown()
        {
            _gameManager.PauseGame();
            Tell(WildlifeMoment.BearAppeared);
            Assert.IsFalse(_hud.IsAnnouncing);
            _gameManager.ResumeGame();
            yield return null;
        }

        private static GameObject Node(string id)
        {
            RectTransform[] rects = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i].name == id) return rects[i].gameObject;
            }

            Assert.Fail("No HUD node " + id);
            return null;
        }

        private static bool IsShown(string id)
        {
            return Node(id).activeSelf;
        }

        /// <summary>
        /// What a HUD text node says. Its Text lives in UnityEngine.UI, which this test assembly
        /// does not reference, so it is read by name.
        /// </summary>
        private static string TextOf(string id)
        {
            Component text = Node(id).GetComponent("Text");
            Assert.IsNotNull(text, id + " has no Text");
            return text.GetType().GetProperty("text").GetValue(text) as string;
        }
    }
}
