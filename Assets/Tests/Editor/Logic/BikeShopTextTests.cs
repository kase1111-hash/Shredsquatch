using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What is said about the snow bike: short, plain, with the price and the coins in it, and it fits where it goes.</summary>
    [TestFixture]
    public class BikeShopTextTests
    {
        private static List<string> Everything()
        {
            var all = new List<string>
            {
                BikeShopText.TooPoor(312), BikeShopText.OfferTitle, BikeShopText.OfferLine(1240), BikeShopText.Buy, BikeShopText.NotNow,
                BikeShopText.BoughtTitle, BikeShopText.BoughtLine, BikeShopText.RideNow, BikeShopText.KeepBoard, BikeShopText.SwapTitle,
                BikeShopText.SwapLine, BikeShopText.SwapToBike, BikeShopText.SwapToBoard, BikeShopText.RideOn, BikeShopText.BoardHint,
                BikeShopText.BikeHint, BikeShopText.ColoursWaitHint, BikeShopText.CanBuy, BikeShopText.CanBuyResults
            };
            foreach (RideKind ride in (RideKind[])System.Enum.GetValues(typeof(RideKind)))
            foreach (bool owned in new[] { false, true })
            foreach (int saved in new[] { 0, 999, 1000, 250000 })
            {
                all.Add(BikeShopText.TitleButton(ride));
                all.Add(BikeShopText.RideHint(ride, owned, saved));
                all.Add(BikeShopText.Caption(ride == RideKind.SnowBike, owned));
            }
            return all;
        }

        [Test]
        public void NothingSaid_CallsTheRiderHeOrShe_OrGivesAnythingAway()
        {
            var never = new Regex(@"\b(he|him|his|she|her|hers|coffee|ghost|secret)\b|\u2014|\u2013", RegexOptions.IgnoreCase);
            foreach (string line in Everything()) Assert.IsFalse(never.IsMatch(line), line);
        }

        [Test]
        public void ShortOfCoins_TheRiderHearsThePriceAndTheCoins()
        {
            Assert.AreEqual("A snow bike is 1,000 coins.\nYou have 312 saved up.", BikeShopText.TooPoor(312));
            StringAssert.Contains("312", BikeShopText.RideHint(RideKind.SnowBike, false, 312));
            StringAssert.Contains("1,000", BikeShopText.RideHint(RideKind.SnowBike, false, 312));
            StringAssert.DoesNotContain("You have 1", BikeShopText.RideHint(RideKind.SnowBike, false, 1240), "enough is enough");
        }

        [Test]
        public void ThePrompt_FitsTheHudsBox_OnEveryScreen()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in new[] { false, true })
            {
                UiScreen hud = HudLayout.Build(format, phone);
                int size = hud.Find(HudLayout.PromptText).FontSize;
                float width = UiLayoutSolver.Solve(hud, format == UiFormat.Wide ? 1920f : 900f, format == UiFormat.Wide ? 1080f : 1950f)[HudLayout.PromptText].W;
                foreach (string line in BikeShopText.TooPoor(250000).Split('\n')) Assert.LessOrEqual(line.Length * size * 0.5f, width);
            }
        }

        [Test]
        public void TheShopsLine_FitsItsTwoLines_OnEveryScreen()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in new[] { false, true })
            {
                UiScreen shop = MenuLayout.BuildShop(format, phone);
                UiNode node = shop.Find(MenuLayout.ShopLine);
                UiRect box = UiLayoutSolver.Solve(shop, format == UiFormat.Wide ? 1920f : 900f, format == UiFormat.Wide ? 1080f : 1950f)[MenuLayout.ShopLine];
                int lines = (int)(box.H / (node.FontSize * 1.15f));
                Assert.GreaterOrEqual(lines, 1);
                foreach (string line in new[] { BikeShopText.OfferLine(250000), BikeShopText.BoughtLine, BikeShopText.SwapLine })
                {
                    Assert.LessOrEqual(line.Length * node.FontSize * 0.62f, box.W * (lines > 1 ? lines * 0.9f : 1f), format + " " + phone + ": " + line);
                }
            }
        }

        [Test]
        public void TheTitleSaysSo_OnceThereAreCoinsEnough_AndNoBikeYet()
        {
            Assert.IsFalse(BikeShopText.SaysCanBuy(null));
            Assert.IsFalse(BikeShopText.SaysCanBuy(new PlayerProgress { TotalCoins = 999 }));
            Assert.IsTrue(BikeShopText.SaysCanBuy(new PlayerProgress { TotalCoins = 1000 }));
            Assert.IsFalse(BikeShopText.SaysCanBuy(new PlayerProgress { TotalCoins = 1000, CoinsPaid = 1 }));
            Assert.IsFalse(BikeShopText.SaysCanBuy(new PlayerProgress { TotalCoins = 9000, SnowBikeUnlocked = true }));
            foreach (string line in BikeShopText.CanBuyResults.Split('\n')) Assert.LessOrEqual(line.Length, 43, "a line of the results' news");
        }

        [Test]
        public void WithNothingToQuitTo_TheRideTakesTheWholeRow()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in new[] { false, true })
            foreach (bool cutOff in new[] { false, true })
            {
                float w = format == UiFormat.Wide ? 1920f : 900f, h = format == UiFormat.Wide ? 1080f : 1950f;
                var before = UiLayoutSolver.Solve(MenuLayout.BuildTitle(format, phone, cutOff), w, h);
                var after = UiLayoutSolver.Solve(MenuLayout.WithoutQuit(MenuLayout.BuildTitle(format, phone, cutOff)), w, h);
                Assert.AreEqual(before[MenuLayout.TitleMode].X, after[MenuLayout.TitleRide].X, 0.01f);
                Assert.AreEqual(before[MenuLayout.TitleMode].W, after[MenuLayout.TitleRide].W, 0.01f);
                Assert.AreEqual(before[MenuLayout.TitleRide].Y, after[MenuLayout.TitleRide].Y, 0.01f);
                Assert.AreEqual(before[MenuLayout.TitleRide].H, after[MenuLayout.TitleRide].H, 0.01f);
            }
        }
    }
}
