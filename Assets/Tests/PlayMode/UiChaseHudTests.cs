using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Sasquatch;
using Shredsquatch.Slalom;
using Shredsquatch.Town;
using Shredsquatch.Tricks;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The HUD hears this batch's news: an escape or a give-up (announced, the chase meter says
    /// LOST and goes), the slalom row in the bear meter's place, the town's hops as bonuses, and
    /// the landing's grade on its trick popup.
    /// </summary>
    [TestFixture]
    public class UiChaseHudTests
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

        [UnityTest]
        public IEnumerator AnEscape_IsAnnounced_AndTheMeterSaysLost()
        {
            ChaseEvents.Raise(new ChaseNews(ChaseMoment.Escaped, 0, 3000, 1000.5f, 1, 0));
            Assert.AreEqual(ChaseText.EscapedTitle, TextOf(HudLayout.Announce));
            Assert.AreEqual("+3,000  It has lost your trail", TextOf(HudLayout.AnnounceSub));
            Assert.AreEqual(HudLayout.ChaseLost, TextOf(HudLayout.ChaseLabel));
            Assert.IsTrue(IsShown(HudLayout.ChasePanel));
            Assert.IsTrue(_hud.IsChaseVisible);

            // An animal's line does not cover it
            WildlifeEvents.Raise(new WildlifeNews(WildlifeMoment.BearAppeared, Vector3.zero, null, 1, 0, BearEnd.None));
            Assert.AreEqual(ChaseText.EscapedTitle, TextOf(HudLayout.Announce));

            yield return new WaitForSeconds(ChaseMeter.LostSeconds + 0.5f);
            Assert.IsFalse(IsShown(HudLayout.ChasePanel));
            Assert.IsFalse(_hud.IsChaseVisible);
        }

        [UnityTest]
        public IEnumerator TheDifficulty_IsNamedUnderTheDistance_UnlessItIsNormal()
        {
            Assert.IsFalse(IsShown(HudLayout.ModeLabel), "a standard run on Normal has no label");
            foreach ((GameMode mode, Difficulty difficulty, string words) in new[]
            {
                (GameMode.Standard, Difficulty.Hard, "HARD"),
                (GameMode.Storm, Difficulty.Easy, "STORM EASY"),
                (GameMode.Avalanche, Difficulty.Normal, "AVALANCHE MODE"),
                (GameMode.Rescue, Difficulty.Normal, "RESCUE MODE")
            })
            {
                _gameManager.ReturnToMenu();
                _gameManager.StartRun(mode, difficulty);
                yield return null;
                Assert.IsTrue(IsShown(HudLayout.ModeLabel), words);
                Assert.AreEqual(words, TextOf(HudLayout.ModeLabel));
            }
        }

        [UnityTest]
        public IEnumerator AGiveUp_IsAnnounced()
        {
            ChaseEvents.Raise(new ChaseNews(ChaseMoment.GaveUp, 0, 2000, 450f, 0, 1));
            Assert.AreEqual(ChaseText.GaveUpTitle, TextOf(HudLayout.Announce));
            Assert.AreEqual("+2,000  You outlasted it", TextOf(HudLayout.AnnounceSub));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TenKilometres_AreAnnounced_InWordsThatFit()
        {
            var title = Node(HudLayout.Announce).GetComponent<UnityEngine.UI.Text>();
            ChaseEvents.Raise(new ChaseNews(ChaseMoment.GaveUp, 0, 2000, 450f, 0, 1));
            int size = title.fontSize;
            bool lost = _hud.IsChaseVisible;

            ChaseEvents.Raise(new ChaseNews(ChaseMoment.SteppedUp, 0, 2000, 300f, 0, 0));
            Assert.AreEqual(ChaseText.SweatTitle, TextOf(HudLayout.Announce));
            Assert.AreEqual(ChaseText.SweatSubtitle, TextOf(HudLayout.AnnounceSub));
            Assert.AreEqual(AnnounceRules.TitleSize(size, title.rectTransform.rect.width, ChaseText.SweatTitle.Length), title.fontSize);
            Assert.LessOrEqual(title.preferredWidth, title.rectTransform.rect.width, "the words fit the box");
            Assert.AreEqual(lost, _hud.IsChaseVisible, "it says nothing about the chase meter");

            // The next line is at the layout's own size again
            ChaseEvents.Raise(new ChaseNews(ChaseMoment.GaveUp, 0, 2000, 450f, 0, 2));
            Assert.AreEqual(size, title.fontSize);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheFirstSasquatch_KeepsItsLine()
        {
            MethodInfo spawn = typeof(HUDController).GetMethod("OnSasquatchSpawn", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(spawn, "HUDController.OnSasquatchSpawn was renamed: update this test");
            spawn.Invoke(_hud, null);
            Assert.AreEqual(ChaseText.SpawnTitle, TextOf(HudLayout.Announce));
            Assert.AreEqual(ChaseText.FirstSubtitle, TextOf(HudLayout.AnnounceSub));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSlalomRow_TakesTheBearMetersPlace()
        {
            Slalom(SlalomMoment.Entered, 0);
            Slalom(SlalomMoment.GatePassed, 1);
            yield return null;
            Assert.IsTrue(_hud.IsSlalomRowVisible);
            Assert.IsTrue(IsShown(HudLayout.BearPanel));
            Assert.AreEqual("GATE 1/10", TextOf(HudLayout.BearLabel));

            Slalom(SlalomMoment.GateMissed, 2, false);
            yield return null;
            Assert.AreEqual("MISSED  2/10", TextOf(HudLayout.BearLabel));

            // A bear that gets away meanwhile is kept underneath, and drawn once the course is left
            WildlifeEvents.Raise(new WildlifeNews(WildlifeMoment.BearGotAway, Vector3.zero, null, 1, 0, BearEnd.Outran));
            yield return null;
            Assert.AreEqual("MISSED  2/10", TextOf(HudLayout.BearLabel));

            Slalom(SlalomMoment.Abandoned, 2, false);
            yield return null;
            Assert.IsFalse(_hud.IsSlalomRowVisible);
            Assert.AreEqual(HudLayout.BearGotAway, TextOf(HudLayout.BearLabel));
            Assert.IsTrue(IsShown(HudLayout.BearPanel));
        }

        [UnityTest]
        public IEnumerator ACarHop_PopsUpAsABonus()
        {
            TrafficEvents.Raise(new TrafficNews(TrafficMoment.CarHop, 250, 0f, 0f, 0f));
            Assert.AreEqual(LandingText.CarHop, TextOf(HudLayout.TrickName));
            Assert.AreEqual("+250", TextOf(HudLayout.TrickPoints));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheLandingsGrade_IsWrittenOnItsPopup()
        {
            MethodInfo showTrick = typeof(HUDController).GetMethod("ShowTrick", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo landed = typeof(HUDController).GetMethod("HandleLanded", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(showTrick, "HUDController.ShowTrick was renamed: update this test");
            Assert.IsNotNull(landed, "HUDController.HandleLanded was renamed: update this test");

            // The popup first, then the grade, in one frame
            showTrick.Invoke(_hud, new object[] { "Backflip", 1000 });
            landed.Invoke(_hud, new object[] { new LandingResult { Grade = LandingGrade.Stomp, IsTrick = true, Points = 1000 } });
            Assert.AreEqual("+1,000  STOMPED!", TextOf(HudLayout.TrickPoints));
            yield return null;

            // The grade first, then the popup
            landed.Invoke(_hud, new object[] { new LandingResult { Grade = LandingGrade.Sketchy, Points = 600 } });
            showTrick.Invoke(_hud, new object[] { "Indy", 600 });
            Assert.AreEqual("+600  SKETCHY", TextOf(HudLayout.TrickPoints));
            yield return null;

            // A smooth one says so beside its grade, and a clean one by itself
            landed.Invoke(_hud, new object[] { new LandingResult { Grade = LandingGrade.Stomp, IsTrick = true, Smooth = true, Points = 3094 } });
            showTrick.Invoke(_hud, new object[] { "360", 3094 });
            Assert.AreEqual("+3,094  STOMPED!  SMOOTH", TextOf(HudLayout.TrickPoints));
            yield return null;
            landed.Invoke(_hud, new object[] { new LandingResult { Grade = LandingGrade.Clean, IsTrick = true, Smooth = true, Points = 2375 } });
            showTrick.Invoke(_hud, new object[] { "360", 2375 });
            Assert.AreEqual("+2,375  SMOOTH", TextOf(HudLayout.TrickPoints));
            yield return null;
            showTrick.Invoke(_hud, new object[] { "Air", 100 });
            Assert.AreEqual("+100", TextOf(HudLayout.TrickPoints), "and the next one does not");
            yield return null;

            // A trick marked down says so, in SMOOTH's place
            landed.Invoke(_hud, new object[] { new LandingResult { Grade = LandingGrade.Clean, IsTrick = true, Smooth = true, Points = 1500, Repeat = 0.5f } });
            showTrick.Invoke(_hud, new object[] { "Front Flip", 1500 });
            Assert.AreEqual("+1,500  AGAIN", TextOf(HudLayout.TrickPoints));
            yield return null;

            // A sketchy landing with no popup gets its word alone, a frame later
            landed.Invoke(_hud, new object[] { new LandingResult { Grade = LandingGrade.Sketchy } });
            yield return null;
            yield return null;
            Assert.AreEqual(LandingText.Sketchy, TextOf(HudLayout.TrickName));
            Assert.IsFalse(IsShown(HudLayout.TrickPoints));

            // ...and a bail says so
            landed.Invoke(_hud, new object[] { new LandingResult { Grade = LandingGrade.Crash } });
            yield return null;
            yield return null;
            Assert.AreEqual(LandingText.Bail, TextOf(HudLayout.TrickName));
            Assert.IsFalse(IsShown(HudLayout.TrickPoints));

            // ...with what went wrong under it
            landed.Invoke(_hud, new object[] { new LandingResult { Grade = LandingGrade.Crash, Bail = BailReason.UnderTurned } });
            yield return null;
            yield return null;
            Assert.AreEqual(LandingText.Bail, TextOf(HudLayout.TrickName));
            Assert.AreEqual("UNDER-TURNED", TextOf(HudLayout.TrickPoints));
            Assert.IsTrue(IsShown(HudLayout.TrickPoints));
        }

        [UnityTest]
        public IEnumerator ACallout_ShowsItsWord()
        {
            _hud.ShowCallout(LandingText.PerfectPop, 250);
            Assert.AreEqual(LandingText.PerfectPop, TextOf(HudLayout.TrickName));
            Assert.AreEqual("+250", TextOf(HudLayout.TrickPoints));
            yield return new WaitForSeconds(LandingText.CalloutSeconds + 0.3f);
            Assert.IsFalse(IsShown(HudLayout.TrickName));
        }

        private static void Slalom(SlalomMoment moment, int gate, bool clean = true)
        {
            SlalomEvents.Raise(new SlalomNews(moment, 0, gate, 10, gate, 0, gate * 0.9f, clean));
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

        private static string TextOf(string id)
        {
            Component text = Node(id).GetComponent("Text");
            Assert.IsNotNull(text, id + " has no Text");
            return text.GetType().GetProperty("text").GetValue(text) as string;
        }
    }
}
