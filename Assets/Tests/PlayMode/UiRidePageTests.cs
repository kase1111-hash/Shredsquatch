using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// RIDE, off the title: the bike may be looked at before it is bought, and once it is, it is picked,
    /// painted and ridden from the start of the next run.
    /// </summary>
    [TestFixture]
    public class UiRidePageTests
    {
        private const string ProgressKey = "PlayerProgress";

        private GameObject _gameManagerObj, _menusObj, _riderObj, _eventSystemObj;
        private GameManager _gameManager;
        private RideKind _savedRide;
        private string _savedProgress;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // The coins and the bike are the player's own: put them back afterwards
            _savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            _savedRide = GearSettings.Ride;
            PlayerPrefs.DeleteKey(ProgressKey);
            GearSettings.Ride = RideKind.Snowboard;
            ControlScheme.SetTouch(false);

            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            _riderObj = new GameObject("Rides");
            _riderObj.AddComponent<RideSwitcher>();
            _menusObj = new GameObject("GameFlowUI");
            _menusObj.AddComponent<GameFlowUI>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObj = made != null ? made.gameObject : null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            foreach (GameObject made in new[] { _menusObj, _riderObj, _gameManagerObj, _eventSystemObj })
            {
                if (made != null) Object.Destroy(made);
            }
            yield return null;

            GearSettings.Ride = _savedRide;
            if (_savedProgress != null) PlayerPrefs.SetString(ProgressKey, _savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            PlayerPrefs.Save();
        }

        private static RideKind Ridden => RideSwitcher.Local.Ride;

        [UnityTest]
        public IEnumerator WithoutTheBike_ItMayBeLookedAt_AndTheBoardIsRidden()
        {
            _gameManager.Progress.TotalCoins = 312;
            Click(MenuLayout.TitleRide);
            Assert.IsTrue(IsUp(MenuLayout.RideWhat));
            Assert.AreEqual(BikeShopText.Board, Words(MenuLayout.RideCaption));

            Click(MenuLayout.RideWhat);
            Assert.AreEqual(BikeShopText.Caption(true, false), Words(MenuLayout.RideCaption));
            Assert.AreEqual(BikeShopText.RideHint(RideKind.SnowBike, false, 312), Words(MenuLayout.RideHint));
            Assert.AreEqual(RideKind.Snowboard, Ridden, "it is not theirs to ride");

            Click(MenuLayout.RideSkis);
            Assert.IsFalse(IsUp(MenuLayout.TintHue), "nor to paint");
            Assert.AreEqual(BikeShopText.ColoursWaitHint, Words(MenuLayout.RideHint));

            Click(MenuLayout.RideBack);
            Assert.IsTrue(IsUp(MenuLayout.TitlePlay));
            Assert.AreEqual(RideKind.Snowboard, GearSettings.Ride);
            Assert.AreEqual(BikeShopText.TitleButton(RideKind.Snowboard), Words(MenuLayout.TitleRide));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WithTheBike_ItIsPicked_Painted_AndRiddenFromTheStart()
        {
            _gameManager.Progress.SnowBikeUnlocked = true;
            bool painted = GearSettings.HasColor(GearSlot.BikeSkis);
            uint colour = GearSettings.GetColor(GearSlot.BikeSkis);

            Click(MenuLayout.TitleRide);
            Click(MenuLayout.RideWhat);
            Assert.AreEqual(BikeShopText.Bike, Words(MenuLayout.RideCaption));
            Assert.AreEqual(BikeShopText.BikeHint, Words(MenuLayout.RideHint));
            Assert.AreEqual(RideKind.SnowBike, Ridden, "at the title at once");

            Click(MenuLayout.RideSkis);
            Assert.IsTrue(IsUp(MenuLayout.TintHue));
            Assert.AreEqual(GearText.ColourTitle(GearSlot.BikeSkis), Words(MenuLayout.TintTitle));
            Click(MenuLayout.TintBack);
            Assert.IsTrue(IsUp(MenuLayout.RideSkis), "back to the page it came from");
            Click(MenuLayout.RideBack);
            Assert.AreEqual(BikeShopText.TitleButton(RideKind.SnowBike), Words(MenuLayout.TitleRide));

            _gameManager.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(RideKind.SnowBike, Ridden);

            // Picked in the middle of a run, it waits for the next
            GearSettings.Ride = RideKind.Snowboard;
            yield return null;
            Assert.AreEqual(RideKind.SnowBike, Ridden);
            _gameManager.StartRun(GameMode.Standard);
            Assert.AreEqual(RideKind.Snowboard, Ridden);

            if (painted) GearSettings.SetColor(GearSlot.BikeSkis, colour);
        }

        [UnityTest]
        public IEnumerator TheTitle_SaysWhenThereAreCoinsEnough()
        {
            _gameManager.Progress.TotalCoins = 1000;
            Click(MenuLayout.TitleRide);
            Click(MenuLayout.RideBack);
            Assert.AreEqual(BikeShopText.CanBuy, Words(MenuLayout.TitleNextUnlock));

            _gameManager.Progress.SnowBikeUnlocked = true;
            Click(MenuLayout.TitleRide);
            Click(MenuLayout.RideBack);
            Assert.AreNotEqual(BikeShopText.CanBuy, Words(MenuLayout.TitleNextUnlock));
            yield return null;
        }

        private static void Click(string id)
        {
            UiClickable clickable = Node(id).GetComponent<UiClickable>();
            Assert.IsNotNull(clickable, id + " takes clicks");
            clickable.OnPointerClick(new PointerEventData(EventSystem.current));
        }

        // A text's own words, or a button's
        private static string Words(string id)
        {
            Text text = Node(id).GetComponent<Text>();
            return (text != null ? text : Node(id).GetComponentInChildren<Text>(true)).text;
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
