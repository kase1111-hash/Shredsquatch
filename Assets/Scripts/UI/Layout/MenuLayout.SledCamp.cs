using Shredsquatch.Modes;

namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The card at the sled camp: a panel in the middle of the stopped slope with the question, what it means, the
    /// lap to beat and two buttons. In the same four versions as the other menus.
    /// </summary>
    public static partial class MenuLayout
    {
        public const string CampRace = "campRace";
        public const string CampRideOn = "campRideOn";
        public const string CampLine = "campLine";
        /// <summary>The lap to beat, or for somebody without one what a race is.</summary>
        public const string CampBest = "campBest";
        public const string CampNavHint = "campNavHint";
        public static readonly string[] CampItems = { CampRace, CampRideOn };

        private const string CampPanel = "campPanel", CampTitle = "campTitle", CampMenu = "campMenu";
        private static readonly string[][] CampRows = { new[] { CampRace }, new[] { CampRideOn } };

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildSledCamp(UiFormat format, bool phone)
        {
            var s = new UiScreen("SledCamp");
            s.Panel("campDim", null, UiPlace.Stretch(), UiColors.ScreenDim);
            s.Panel(CampPanel, null, UiPlace.Center(0f, 10f, 900f, 414f), UiColors.PanelStrong);
            s.Text(CampTitle, CampPanel, UiPlace.TopStretch(30f, 26f, 80f), DogRaceText.AskTitle, 64, UiColors.White, UiAlign.Center, true);
            s.Text(CampLine, CampPanel, UiPlace.TopStretch(30f, 114f, 40f), DogRaceText.AskLine, 30, UiColors.Gold, UiAlign.Center, true);
            s.Text(CampBest, CampPanel, UiPlace.TopStretch(30f, 162f, 36f), "", 24, UiColors.Ice, UiAlign.Center);
            s.Group(CampMenu, CampPanel, UiPlace.TopCenter(0f, 230f, 560f, ItemPitch + ItemHeight));
            PlainRow(s, CampMenu, CampRace, DogRaceText.AskYes);
            PlainRow(s, CampMenu, CampRideOn, DogRaceText.AskNo);
            PlaceRows(s, CampRows, ItemPitch, ItemHeight, ItemFont);
            s.Text(CampNavHint, null, UiPlace.BottomStretch(40f, 60f, 30f),
                "W/S or stick: choose      ENTER, SPACE or (A): select      ESC or (B): ride on", 20, UiColors.Dim, UiAlign.Center);

            if (format == UiFormat.Tall)
            {
                if (phone) PlaceTallPhoneCamp(s);
                else PlaceTallCamp(s);
            }
            else if (phone)
            {
                PlaceWidePhoneCamp(s);
            }
            return s;
        }

        private static void PlaceTallCamp(UiScreen s)
        {
            s.Move(CampPanel, UiPlace.Center(0f, 0f, 820f, 446f));
            s.Move(CampBest, UiPlace.TopStretch(30f, 164f, 60f)).Wrapped();
            s.Move(CampMenu, UiPlace.TopCenter(0f, 262f, 560f, ItemPitch + ItemHeight));
            s.Move(CampNavHint, UiPlace.BottomStretch(TallSide, 48f, TallFooter20)).Wrapped();
        }

        private static void PlaceWidePhoneCamp(UiScreen s)
        {
            s.Move(CampPanel, UiPlace.Center(0f, 24f, 1120f, 520f));
            s.Move(CampTitle, UiPlace.TopStretch(30f, 22f, 88f)).Sized(72);
            s.Move(CampLine, UiPlace.TopStretch(30f, 116f, 46f)).Sized(36);
            s.Move(CampBest, UiPlace.TopStretch(30f, 168f, 40f)).Sized(WidePhoneText);
            s.Move(CampMenu, UiPlace.TopCenter(0f, 238f, 640f, WidePhonePitch + WidePhoneRow));
            PlaceRows(s, CampRows, WidePhonePitch, WidePhoneRow, WidePhoneRowFont);
            s.Move(CampNavHint, UiPlace.BottomStretch(40f, 30f, 38f)).Sized(WidePhoneText);
        }

        private static void PlaceTallPhoneCamp(UiScreen s)
        {
            s.Move(CampPanel, UiPlace.Center(0f, 0f, 840f, 590f));
            s.Move(CampTitle, UiPlace.TopStretch(30f, 28f, 84f)).Sized(66);
            s.Move(CampLine, UiPlace.TopStretch(30f, 120f, 46f)).Sized(36);
            s.Move(CampBest, UiPlace.TopStretch(30f, 180f, 76f)).Sized(TallPhoneText).Wrapped();
            s.Move(CampMenu, UiPlace.TopCenter(0f, 288f, 760f, TallPhonePitch + TallPhoneRow));
            PlaceRows(s, CampRows, TallPhonePitch, TallPhoneRow, TallPhoneRowFont);
            s.Move(CampNavHint, UiPlace.BottomStretch(TallSide, 40f, 72f)).Sized(TallPhoneText).Wrapped();
        }
    }
}
