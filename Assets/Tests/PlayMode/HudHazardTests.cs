using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The HUD's hazard warnings, one to a side: a warning that matters more (a crevasse, which
    /// ends the run) keeps its side against a lesser one (a gust, a boulder) called every frame
    /// too, whichever script calls last, and gives the side up once it is no longer refreshed.
    /// </summary>
    [TestFixture]
    public class HudHazardTests
    {
        private const int CrevassePriority = 1;   // CrevasseWatcher's; gusts and boulders use the default 0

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

            // The warnings only run down, and clear, during a run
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
        public IEnumerator ACrevasseWarning_KeepsItsSide_AgainstAGustCalledAfterIt()
        {
            for (int frame = 0; frame < 10; frame++)
            {
                _hud.ShowHazard(true, false, "CREVASSE", false, CrevassePriority);
                _hud.ShowHazard(true, true, "GUST", true);

                Assert.AreEqual("CREVASSE", TextOf(HudLayout.HazardLeftLabel), $"frame {frame}: the gust took the crevasse's side");
                Assert.AreEqual(HudLayout.MarkAlert, TextOf(HudLayout.HazardLeftMark), $"frame {frame}");
                Assert.AreEqual("GUST", TextOf(HudLayout.HazardRightLabel), $"frame {frame}: the other side is the gust's");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ACrevasseWarning_TakesTheSideFromAGust()
        {
            _hud.ShowHazard(false, true, "GUST", true);
            Assert.AreEqual("GUST", TextOf(HudLayout.HazardRightLabel));

            _hud.ShowHazard(false, true, HazardText.GoRight, true, CrevassePriority);
            Assert.AreEqual(HazardText.GoRight, TextOf(HudLayout.HazardRightLabel));
            yield return null;
        }

        [UnityTest]
        public IEnumerator AWayRoundThatTurns_TakesItsOldArrowDown_ButNoAlarmBesideIt()
        {
            _hud.ShowHazard(true, false, HazardText.GoLeft, true, CrevassePriority);
            Assert.IsTrue(IsShown(HudLayout.HazardLeft));
            _hud.ShowHazard(false, true, HazardText.GoRight, true, CrevassePriority);
            Assert.IsTrue(IsShown(HudLayout.HazardRight));
            Assert.IsFalse(IsShown(HudLayout.HazardLeft), "never GO LEFT and GO RIGHT together");
            yield return null;

            _hud.ShowHazard(true, false, "CREVASSE", false, CrevassePriority);
            _hud.ShowHazard(false, true, HazardText.GoRight, true, CrevassePriority);
            Assert.IsTrue(IsShown(HudLayout.HazardLeft), "the hole's own side keeps its alarm");
            Assert.AreEqual("CREVASSE", TextOf(HudLayout.HazardLeftLabel));
        }

        [UnityTest]
        public IEnumerator ALesserDangersWay_NeverPointsBothWays_AndTurnsOnlyAfterAMoment()
        {
            _hud.ShowHazard(true, false, HazardText.GoLeft);
            _hud.ShowHazard(false, true, HazardText.GoRight);
            Assert.IsTrue(IsShown(HudLayout.HazardLeft), "it does not flicker");
            Assert.IsFalse(IsShown(HudLayout.HazardRight));

            float end = Time.time + 0.6f;
            while (Time.time < end)
            {
                _hud.ShowHazard(false, true, HazardText.GoRight);
                Assert.AreNotEqual(IsShown(HudLayout.HazardLeft), IsShown(HudLayout.HazardRight), "one of them, never both");
                yield return null;
            }
            Assert.IsTrue(IsShown(HudLayout.HazardRight), "it has turned");

            // A crevasse's way is the one that stands, whatever else says
            _hud.ShowHazard(true, false, HazardText.GoLeft, true, CrevassePriority);
            _hud.ShowHazard(false, true, HazardText.GoRight);
            Assert.IsTrue(IsShown(HudLayout.HazardLeft));
            Assert.IsFalse(IsShown(HudLayout.HazardRight));
        }

        [UnityTest]
        public IEnumerator ALapsedCrevasseWarning_GivesItsSideUp()
        {
            _hud.ShowHazard(false, true, "CREVASSE", false, CrevassePriority);
            Assert.IsTrue(IsShown(HudLayout.HazardRight));

            // No longer refreshed: it clears a moment later, and the side is free for a gust
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(IsShown(HudLayout.HazardRight), "the warning should clear once it is no longer refreshed");

            _hud.ShowHazard(false, true, "GUST", true);
            Assert.IsTrue(IsShown(HudLayout.HazardRight));
            Assert.AreEqual("GUST", TextOf(HudLayout.HazardRightLabel));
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
