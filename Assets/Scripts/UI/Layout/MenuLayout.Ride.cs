namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The snow bike's two pages: RIDE, off the title, where the ride and the bike's colours are picked (the
    /// hat page's layout), and the shop's at the lodge: the bike, a line and two buttons. They come in the
    /// same four versions as the other menus.
    /// </summary>
    public static partial class MenuLayout
    {
        /// <summary>The button to the ride, in the left half of QUIT's row.</summary>
        public const string TitleRide = "titleRide";

        // RIDE
        public const string RideWhat = "rideWhat";
        public const string RideFrame = "rideFrame";
        public const string RideSkis = "rideSkis";
        public const string RideSeat = "rideSeat";
        public const string RideBack = "rideBack";
        public const string RideTitle = "rideTitle";
        public const string RideHint = "rideHint";
        public const string RideNavHint = "rideNavHint";
        public const string RidePreview = "ridePreview";
        public const string RideCaption = "rideCaption";
        public static readonly string[] RideItems = { RideWhat, RideFrame, RideSkis, RideSeat, RideBack };

        // The shop
        public const string ShopYes = "shopYes";
        public const string ShopNo = "shopNo";
        public const string ShopLine = "shopLine";
        public const string ShopTitle = "shopTitle";
        public const string ShopHint = "shopHint";
        public const string ShopNavHint = "shopNavHint";
        public const string ShopPreview = "shopPreview";
        public const string ShopCaption = "shopCaption";
        public static readonly string[] ShopItems = { ShopYes, ShopNo };

        private static readonly string[][] RideRows = { new[] { RideWhat }, new[] { RideFrame }, new[] { RideSkis }, new[] { RideSeat }, new[] { RideBack } };
        private static readonly string[][] ShopRows = { new[] { ShopLine }, new[] { ShopYes }, new[] { ShopNo } };

        private const float ShopRowsHeight = 2f * ItemPitch + ItemHeight;
        private const int ShopLineFont = 30, ShopLinePhoneFont = 40;

        #region RIDE

        /// <summary>The landscape ride page (UiFormat.Wide).</summary>
        public static UiScreen BuildRide() => BuildRide(UiFormat.Wide);

        public static UiScreen BuildRide(UiFormat format) => BuildRide(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildRide(UiFormat format, bool phone)
        {
            var s = new UiScreen("Ride");
            GearPage(s, "ride", RideTitle, "RIDE", RideHint, RideNavHint);
            s.Group("rideMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, ItemRowsHeight(RideRows)));
            ChoiceRow(s, "rideMenu", RideWhat, "RIDE");
            ColourRow(s, "rideMenu", RideFrame, "FRAME COLOUR");
            ColourRow(s, "rideMenu", RideSkis, "SKI COLOUR");
            ColourRow(s, "rideMenu", RideSeat, "SEAT COLOUR");
            PlainRow(s, "rideMenu", RideBack, "BACK");
            RiderPanel(s, "ridePreviewPanel", RidePreview, RideCaption);
            PlaceFewRows(s, "ride", RideRows, RideBack, RideHint, format, phone);
            return s;
        }

        /// <summary>
        /// The title for a build with nothing to quit to (a browser tab): the ride's button has the row to
        /// itself. QUIT stays where it was, for GameFlowUI to hide.
        /// </summary>
        public static UiScreen WithoutQuit(UiScreen title)
        {
            UiNode ride = title.Find(TitleRide);
            ride.AnchorMinX = 0f;
            ride.AnchorMaxX = 1f;
            ride.X = 0f;
            ride.W = 0f;
            return title;
        }

        #endregion

        #region The shop

        /// <summary>The landscape shop page (UiFormat.Wide).</summary>
        public static UiScreen BuildShop() => BuildShop(UiFormat.Wide);

        public static UiScreen BuildShop(UiFormat format) => BuildShop(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildShop(UiFormat format, bool phone)
        {
            var s = new UiScreen("Shop");
            GearPage(s, "shop", ShopTitle, BikeShopText.OfferTitle, ShopHint, ShopNavHint);
            s.Find(ShopNavHint).Text = "W/S or stick: choose      ENTER or (A): select      ESC or (B): ride on";
            s.Group("shopMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, ShopRowsHeight));
            s.Text(ShopLine, "shopMenu", UiPlace.Stretch(), "", ShopLineFont, UiColors.Gold, UiAlign.Center, true);
            PlainRow(s, "shopMenu", ShopYes, BikeShopText.Buy);
            PlainRow(s, "shopMenu", ShopNo, BikeShopText.NotNow);
            PlaceShopRows(s, ItemPitch, ItemHeight, ItemFont, ShopLineFont);
            RiderPanel(s, "shopPreviewPanel", ShopPreview, ShopCaption);

            if (format == UiFormat.Tall)
            {
                s.Find(ShopLine).Wrap = true;
                if (!phone)
                {
                    PlaceTallRider(s, "shop", ShopRowsHeight);
                    return s;
                }

                // Right under the rider at a fingertip's size: with two buttons there is no need to share the height out
                const float Rows = 2f * TallPhonePitch + TallPhoneRow, Top = TallPhoneTop + TallPhonePanel + 10f;
                PlaceTallPhoneRider(s, "shop");
                s.Move("shopMenu", UiPlace.TopCenter(0f, Top, TallWidth, Rows));
                PlaceShopRows(s, TallPhonePitch, TallPhoneRow, TallPhoneBackFont, ShopLinePhoneFont);
                s.Move(ShopHint, UiPlace.TopCenter(0f, Top + Rows + 10f, 820f, 72f));
            }
            else if (phone)
            {
                s.Move("shopMenu", UiPlace.Center(-(WidePhonePreview + ToolGap) * 0.5f, WidePhoneY, SettingsRowsWidth, 2f * WidePhonePitch + WidePhoneRow));
                PlaceShopRows(s, WidePhonePitch, WidePhoneRow, WidePhoneRowFont, ShopLinePhoneFont);
                PlaceWidePhoneRider(s, "shop", (SettingsRowsWidth + ToolGap) * 0.5f, WidePhoneFiveRows);
            }
            else
            {
                PlaceWideRider(s, "shop", UiPlace.Center(PreviewX, SettingsCentreY, PreviewWidth, GearRowsHeight), SettingsCentreY - GearRowsHeight * 0.5f - 30f);
            }
            return s;
        }

        // The line sits where a row would, a little smaller, as it takes a whole sentence
        private static void PlaceShopRows(UiScreen s, float pitch, float height, int font, int lineFont)
        {
            PlaceRows(s, ShopRows, pitch, height, font);
            s.Find(ShopLine).FontSize = lineFont;
        }

        #endregion
    }
}
