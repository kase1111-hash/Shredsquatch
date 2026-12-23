using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Everything said about the snow bike: at the shop in the lodge, on the page where the ride is
    /// picked, and the lines that tell a rider there are coins enough for it. No UnityEngine.
    /// </summary>
    public static class BikeShopText
    {
        public const string Board = "SNOWBOARD";
        public const string Bike = "SNOW BIKE";

        private static string Price => UiText.Number(BikeShopRules.Price);

        /// <summary>How far down the mountain the first lodge is, with the shop in it: whoever has never got there cannot know.</summary>
        public static readonly string HowFar = UiText.Whole((float)(CourseMap.SectionStart(CourseSection.Lodge, 0) / 1000.0)) + " km";

        #region The shop

        /// <summary>On the HUD's two prompt lines, riding past with too few coins.</summary>
        public static string TooPoor(int saved)
        {
            return "A snow bike is " + Price + " coins.\nYou have " + UiText.Number(saved) + " saved up.";
        }

        public const string OfferTitle = "A SNOW BIKE!";
        public const string Buy = "BUY IT";
        public const string NotNow = "NOT NOW";

        public static string OfferLine(int saved) => Price + " coins. You have " + UiText.Number(saved) + ".";

        public const string BoughtTitle = "IT IS YOURS!";
        public const string BoughtLine = "Pick it on the title page any time.";
        public const string RideNow = "RIDE IT NOW";
        public const string KeepBoard = "KEEP THE BOARD";

        public const string SwapTitle = "SNOW BIKES";
        public const string SwapLine = "What would you like to ride?";
        public const string SwapToBike = "SWAP TO THE BIKE";
        public const string SwapToBoard = "SWAP TO THE BOARD";
        public const string RideOn = "RIDE ON";

        #endregion

        #region Picking the ride

        /// <summary>The title's button: what the next run is ridden on.</summary>
        public static string TitleButton(RideKind ride) => ride == RideKind.SnowBike ? "RIDE: BIKE" : "RIDE: BOARD";

        public static string Name(RideKind ride) => ride == RideKind.SnowBike ? Bike : Board;

        /// <summary>Under the rider: what is looked at, and that it is not theirs yet.</summary>
        public static string Caption(bool bike, bool owned) => !bike ? Board : owned ? Bike : Bike + "\nLOCKED";

        public const string BoardHint = "The snowboard: quick to turn, to spin and to flip";
        public const string BikeHint = "The snow bike: steady and hard to knock over, slower to turn and to spin";
        public const string ColoursWaitHint = "Get the snow bike first, then paint it any colour you like";

        /// <summary>The line about the ride picked. saved: the coins at home (PlayerProgress.Purse).</summary>
        public static string RideHint(RideKind ride, bool owned, int saved)
        {
            if (ride != RideKind.SnowBike) return BoardHint;
            if (owned) return BikeHint;
            if (saved >= BikeShopRules.Price) return "You have coins enough for it! The shop is in the Alpine Lodge, " + HowFar + " down the mountain.";
            return Price + " coins at the Alpine Lodge, " + HowFar + " down the mountain. You have " + UiText.Number(saved) + " saved up.";
        }

        #endregion

        /// <summary>On the title, and on the results, once there are coins enough and no bike yet.</summary>
        public static readonly string CanBuy = "You can buy a snow bike at the Alpine Lodge, " + HowFar + " down!";
        public static readonly string CanBuyResults = "You can buy a snow bike\nat the Alpine Lodge, " + HowFar + " down!";

        /// <summary>Whether to say so.</summary>
        public static bool SaysCanBuy(PlayerProgress progress)
        {
            return progress != null && !progress.SnowBikeUnlocked && progress.Purse >= BikeShopRules.Price;
        }
    }
}
