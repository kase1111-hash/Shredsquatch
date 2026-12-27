namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The title with a run to ride on: CONTINUE has a row of its own over DROP IN, and the page makes room for
    /// five rows. The nodes are the title's own, so GameFlowUI can go from the one to the other where the page
    /// stands (UiFactory.Relayout); without such a run the row is there but hidden.
    /// </summary>
    public static partial class MenuLayout
    {
        public const string TitleContinue = "titleContinue";

        /// <summary>TitleItems with CONTINUE before them.</summary>
        public static readonly string[] TitleItemsCutOff =
        {
            TitleContinue, TitlePlay, TitleDifficulty, TitleMode, TitleGear, TitleSettings, TitleGuide, TitleRide, TitleQuit
        };

        private static readonly string[][] TitleRowsCutOff =
        {
            new[] { TitleContinue }, new[] { TitlePlay, TitleDifficulty }, new[] { TitleMode }, new[] { TitleGear, TitleSettings, TitleGuide }, new[] { TitleRide, TitleQuit }
        };

        private const float TitleHeightCutOff = 4f * ItemPitch + ItemHeight;

        /// <summary>The title for a screen of this shape, with the row of a run that was cut off when cutOff is true.</summary>
        public static UiScreen BuildTitle(UiFormat format, bool phone, bool cutOff)
        {
            UiScreen s = BuildTitle(format, phone);
            if (!cutOff) return s;

            s.Find(TitleContinue).Hidden = false;
            if (format == UiFormat.Tall)
            {
                if (phone) MakeRoomTallPhone(s);
                else MakeRoomTall(s);
            }
            else if (phone)
            {
                MakeRoomWidePhone(s);
            }
            else
            {
                MakeRoomWide(s);
            }
            return s;
        }

        /// <summary>
        /// The lines at the top 40 higher and the mode's line 14 lower: on the shortest canvas (935) the menu is
        /// then 5 units under the one and 13 over the footer. The mode's line runs wider, under the side panels.
        /// </summary>
        private static void MakeRoomWide(UiScreen s)
        {
            s.Move("titleLogo", UiPlace.TopStretch(40f, 56f, 160f));
            s.Move("titleTagline", UiPlace.TopCenter(0f, 222f, 1200f, 44f));
            s.Move(TitleNextUnlock, UiPlace.TopStretch(60f, 290f, 34f));
            s.Move("titleMenu", UiPlace.Center(0f, -55f, 560f, TitleHeightCutOff));
            PlaceRows(s, TitleRowsCutOff, ItemPitch, ItemHeight, ItemFont);
            s.Move(TitleModeHint, UiPlace.Center(0f, -286f, 1200f, 36f));
        }

        /// <summary>The menu grows both ways, and what is under it goes down with it.</summary>
        private static void MakeRoomTall(UiScreen s)
        {
            s.Move("titleMenu", UiPlace.Center(0f, 184f, 560f, TitleHeightCutOff));
            PlaceRows(s, TitleRowsCutOff, ItemPitch, ItemHeight, ItemFont);
            s.Move(TitleModeHint, UiPlace.Center(0f, -50f, 820f, 58f));
            s.Move("titleRecordsPanel", UiPlace.Center(-218f, -252f, 420f, 306f));
            s.Move("titleBoardPanel", UiPlace.Center(218f, -252f, 420f, 306f));
        }

        /// <summary>
        /// Five rows of a fixed 120 are more than a canvas 935 tall holds, so they share what there is between a
        /// smaller logo's lines and the mode's line: 110 units there, which is 40.2 px on the phone that has it.
        /// </summary>
        private static void MakeRoomWidePhone(UiScreen s)
        {
            s.Move("titleLogo", UiPlace.TopStretch(40f, 10f, 56f)).Sized(48);
            s.Move("titleTagline", UiPlace.TopCenter(0f, 66f, 1200f, 36f));
            s.Move(TitleNextUnlock, UiPlace.TopStretch(60f, 102f, 36f));
            s.Move("titleMenu", Band(0f, 640f, 0f, 181f, 1f, -139f));
            ShareRows(s, TitleRowsCutOff, WidePhoneRowFont, 12.5f);
            s.Move(TitleModeHint, UiPlace.BottomStretch(24f, 144f, 36f));
        }

        /// <summary>The menu reaches up to the next unlock's line, whatever the canvas's height, and its rows share that.</summary>
        private static void MakeRoomTallPhone(UiScreen s)
        {
            s.Move("titleMenu", Band(0f, 820f, 0.46f, 80f, 1f, -218f));
            ShareRows(s, TitleRowsCutOff, TallPhoneRowFont);
        }
    }
}
