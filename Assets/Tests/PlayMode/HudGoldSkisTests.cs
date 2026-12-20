using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The HUD's GOLD SKIS tag in the speed panel: up while the run has the gold skis (won by
    /// mugging the business mogul, PowerupManager.AwardGoldSkis), gone when a new run starts or
    /// the game goes back to the title, and up for a HUD that adopts a rider who already has them.
    /// </summary>
    [TestFixture]
    public class HudGoldSkisTests
    {
        private GameObject _gameManagerObj;
        private GameObject _playerObj;
        private GameObject _hudObj;
        private GameManager _gameManager;
        private PlayerController _player;
        private PowerupManager _powerups;
        private HUDController _hud;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;

            _playerObj = new GameObject("Player");
            _playerObj.tag = "Player";
            _playerObj.AddComponent<CharacterController>();
            _playerObj.AddComponent<PlayerInput>();
            _playerObj.AddComponent<SnowboardPhysics>();
            _playerObj.AddComponent<JumpController>();
            _playerObj.AddComponent<CrashHandler>();
            _powerups = _playerObj.AddComponent<PowerupManager>();
            _player = _playerObj.AddComponent<PlayerController>();
            yield return null;

            _gameManager.SetPlayerReference(_playerObj.transform);

            _hudObj = new GameObject("HUD");
            _hud = _hudObj.AddComponent<HUDController>();
            _hud.SetPlayer(_player);
            yield return null;

            // The tag only follows the skis during a run
            _gameManager.StartRun(GameMode.Standard);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_hudObj != null) Object.Destroy(_hudObj);
            if (_playerObj != null) Object.Destroy(_playerObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheTag_ShowsWithTheGoldSkis_AndGoesWithTheRun()
        {
            Assert.IsFalse(IsShown(HudLayout.GoldSkis), "a run starts without the skis");

            Assert.IsTrue(_powerups.AwardGoldSkis(), "the first award of the run hands the skis over");
            yield return null;
            Assert.IsTrue(IsShown(HudLayout.GoldSkis), "the tag shows with the skis");
            Assert.AreEqual(HudLayout.GoldSkisCaption, TextOf(HudLayout.GoldSkis));

            // Meeting him again pays points only: the skis, and the tag, stay as they are
            Assert.IsFalse(_powerups.AwardGoldSkis(), "the skis are won once a run");
            yield return null;
            Assert.IsTrue(IsShown(HudLayout.GoldSkis), "the tag stays up for the rest of the run");

            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            Assert.IsFalse(IsShown(HudLayout.GoldSkis), "a new run starts without the skis");
        }

        [UnityTest]
        public IEnumerator TheTag_GoesAtTheTitle()
        {
            Assert.IsTrue(_powerups.AwardGoldSkis());
            yield return null;
            Assert.IsTrue(IsShown(HudLayout.GoldSkis), "the tag shows with the skis");

            _gameManager.ReturnToMenu();
            yield return null;
            Assert.IsFalse(IsShown(HudLayout.GoldSkis), "the title takes the skis, and the tag, away");
        }

        [UnityTest]
        public IEnumerator AHudThatAdoptsARiderWithTheSkis_ShowsTheTag()
        {
            // Won while the HUD knew no rider: nothing to show
            _hud.SetPlayer(null);
            Assert.IsTrue(_powerups.AwardGoldSkis());
            yield return null;
            Assert.IsFalse(IsShown(HudLayout.GoldSkis), "no rider, no tag");

            // The HUD takes the rider on: its check each frame finds the skis it missed
            _hud.SetPlayer(_player);
            yield return null;
            Assert.IsTrue(IsShown(HudLayout.GoldSkis), "the tag shows for skis won before the HUD knew the rider");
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
        /// What a HUD text node says. Its Text lives in UnityEngine.UI, read by name as the other
        /// HUD tests do.
        /// </summary>
        private static string TextOf(string id)
        {
            Component text = Node(id).GetComponent("Text");
            Assert.IsNotNull(text, id + " has no Text");
            return text.GetType().GetProperty("text").GetValue(text) as string;
        }
    }
}
