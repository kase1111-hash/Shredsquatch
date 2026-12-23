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
    /// The shop at the lodge, with the menus up: a rider short of coins rides on; one with enough buys the
    /// bike, which is saved at once, and may ride away on it; an owner swaps rides there and back.
    /// </summary>
    [TestFixture]
    public class BikeShopTests
    {
        private const string ProgressKey = "PlayerProgress";

        private GameObject _gameManagerObj, _menusObj, _riderObj, _eventSystemObj;
        private GameManager _gameManager;
        private GameFlowUI _menus;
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
            _menus = _menusObj.AddComponent<GameFlowUI>();
            EventSystem made = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            _eventSystemObj = made != null ? made.gameObject : null;
            yield return null;
            _gameManager.StartRun(GameMode.Standard);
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

        // The shop's page takes no press for its first second, so that a mashed jump button buys nothing
        private static IEnumerator Settled()
        {
            yield return new WaitForSecondsRealtime(1.1f);
        }

        [UnityTest]
        public IEnumerator ShortOfCoins_TheRideGoesOn()
        {
            _gameManager.Progress.TotalCoins = 300;
            _gameManager.CurrentRun.CoinsCollected = 50;
            Assert.AreEqual(BikeSale.TooPoor, _gameManager.VisitBikeShop());
            yield return null;
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.IsFalse(_menus.IsMenuUp);

            // The next pause is a pause
            _gameManager.PauseGame();
            Assert.IsTrue(IsUp(MenuLayout.PauseResume));
            Assert.IsFalse(IsUp(MenuLayout.ShopYes));
        }

        [UnityTest]
        public IEnumerator WithCoinsEnough_TheBikeIsBought_SavedAtOnce_AndRiddenAway()
        {
            _gameManager.Progress.TotalCoins = 900;
            _gameManager.CurrentRun.CoinsCollected = 340;
            Assert.AreEqual(BikeSale.CanBuy, _gameManager.VisitBikeShop());
            Assert.AreEqual(GameState.Paused, _gameManager.CurrentState);
            Assert.IsTrue(IsUp(MenuLayout.ShopYes), "the shop's page");
            Assert.IsFalse(IsUp(MenuLayout.PauseResume), "in place of the pause page");
            Assert.AreEqual(BikeShopText.OfferTitle, Words(MenuLayout.ShopTitle));
            Assert.AreEqual(BikeShopText.OfferLine(1240), Words(MenuLayout.ShopLine));

            Click(MenuLayout.ShopYes);
            Assert.IsFalse(_gameManager.Progress.SnowBikeUnlocked, "too soon to be meant");
            yield return Settled();
            Click(MenuLayout.ShopYes);
            Assert.IsTrue(_gameManager.Progress.SnowBikeUnlocked);
            Assert.AreEqual(0, _gameManager.Progress.Purse);
            Assert.AreEqual(240, _gameManager.CurrentRun.CoinsHeld);
            StringAssert.Contains("\"SnowBikeUnlocked\":true", PlayerPrefs.GetString(ProgressKey), "saved there and then");
            Assert.AreEqual(BikeShopText.BoughtTitle, Words(MenuLayout.ShopTitle));
            Assert.AreEqual(BikeShopText.RideNow, Words(MenuLayout.ShopYes));
            Assert.AreEqual(RideKind.Snowboard, Ridden, "nobody is put on it unasked");

            yield return Settled();
            Click(MenuLayout.ShopYes);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(RideKind.SnowBike, Ridden);
            Assert.AreEqual(RideKind.SnowBike, GearSettings.Ride, "and on the next run too");
        }

        [UnityTest]
        public IEnumerator NotNow_BuysNothing_AndKeepingTheBoardKeepsIt()
        {
            _gameManager.Progress.TotalCoins = 2500;
            _gameManager.VisitBikeShop();
            yield return Settled();
            Click(MenuLayout.ShopNo);
            Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            Assert.IsFalse(_gameManager.Progress.SnowBikeUnlocked);
            Assert.AreEqual(2500, _gameManager.Progress.Purse);

            _gameManager.VisitBikeShop();
            yield return Settled();
            Click(MenuLayout.ShopYes);
            yield return Settled();
            Click(MenuLayout.ShopNo);
            Assert.IsTrue(_gameManager.Progress.SnowBikeUnlocked);
            Assert.AreEqual(1500, _gameManager.Progress.Purse);
            Assert.AreEqual(RideKind.Snowboard, Ridden);
        }

        [UnityTest]
        public IEnumerator AnOwner_SwapsThereAndBack()
        {
            _gameManager.Progress.SnowBikeUnlocked = true;
            foreach (RideKind next in new[] { RideKind.SnowBike, RideKind.Snowboard })
            {
                Assert.AreEqual(BikeSale.Owned, _gameManager.VisitBikeShop());
                Assert.AreEqual(next == RideKind.SnowBike ? BikeShopText.SwapToBike : BikeShopText.SwapToBoard, Words(MenuLayout.ShopYes));
                yield return Settled();
                Click(MenuLayout.ShopYes);
                Assert.AreEqual(next, Ridden);
                Assert.AreEqual(GameState.Playing, _gameManager.CurrentState);
            }
            _gameManager.VisitBikeShop();
            yield return Settled();
            Click(MenuLayout.ShopNo);
            Assert.AreEqual(RideKind.Snowboard, Ridden, "RIDE ON changes nothing");
        }

        [UnityTest]
        public IEnumerator TheShop_NeedsARider()
        {
            _gameManager.Progress.TotalCoins = 5000;
            _gameManager.PauseGame();
            Assert.AreEqual(BikeSale.None, _gameManager.VisitBikeShop());
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.PauseResume));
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
