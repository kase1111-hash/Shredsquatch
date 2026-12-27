namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The settings' second page, DISPLAY: the view, how much the camera moves, the frame rate limit,
    /// smooth edges and the FPS counter. The settings
    /// page already has all the rows an ultrawide window or a phone can hold, so DISPLAY shares
    /// BACK's row there and opens this one, which comes in the same four versions.
    /// </summary>
    public static partial class MenuLayout
    {
        /// <summary>The settings page's button to this one, in the left half of BACK's row.</summary>
        public const string SetDisplay = "setDisplay";

        public const string DispLimit = "dispLimit";
        public const string DispEdges = "dispEdges";
        public const string DispFps = "dispFps";
        public const string DispView = "dispView";
        public const string DispMotion = "dispMotion";
        public const string DispBack = "dispBack";
        public const string DispTitle = "dispTitle";
        public const string DispHint = "dispHint";
        public const string DispNavHint = "dispNavHint";
        public static readonly string[] DisplayItems = { DispView, DispMotion, DispLimit, DispEdges, DispFps, DispBack };

        // Six rows still fit at the other pages' size rather than the settings' tight one
        private const float DisplayWidth = 760f;
        private const float DisplayHeight = 5f * ItemPitch + ItemHeight;
        private const float WidePhoneDisplayHeight = 2f * WidePhonePitch + WidePhoneRow;    // two columns of three
        private const float PhoneDisplayValueWidth = 460f;      // "<  BEHIND THE RIDER  >"
        private const float TallPhoneDisplayHeight = 5f * TallPhonePitch + TallPhoneRow;

        /// <summary>The landscape display page (UiFormat.Wide).</summary>
        public static UiScreen BuildDisplay()
        {
            return BuildDisplay(UiFormat.Wide);
        }

        public static UiScreen BuildDisplay(UiFormat format)
        {
            return BuildDisplay(format, false);
        }

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildDisplay(UiFormat format, bool phone)
        {
            UiScreen s = WideDisplay();
            if (format == UiFormat.Tall)
            {
                PlaceTallDisplay(s);
                if (phone) PlaceTallPhoneDisplay(s);
            }
            else if (phone)
            {
                PlaceWidePhoneDisplay(s);
            }
            return s;
        }

        private static UiScreen WideDisplay()
        {
            var s = new UiScreen("Display");

            s.Panel("dispDim", null, UiPlace.Stretch(), UiColors.ScreenDark);
            s.Text(DispTitle, null, UiPlace.TopCenter(0f, SettingsTitleInset, 1200f, 104f), "DISPLAY", 88, UiColors.White, UiAlign.Center, true);

            s.Group("dispMenu", null, UiPlace.Center(0f, 0f, DisplayWidth, DisplayHeight));
            DisplayRow(s, DispView, 0, "VIEW");
            DisplayRow(s, DispMotion, 1, "CAMERA MOTION");
            DisplayRow(s, DispLimit, 2, "FRAME RATE LIMIT");
            DisplayRow(s, DispEdges, 3, "SMOOTH EDGES");
            DisplayRow(s, DispFps, 4, "FPS COUNTER");
            s.Button(DispBack, "dispMenu", UiPlace.TopStretch(0f, 5f * ItemPitch, ItemHeight), "BACK", ItemFont, UiColors.Button, UiColors.White);

            // Under the rows: what the row under the cursor is about
            s.Text(DispHint, null, UiPlace.Center(0f, -DisplayHeight * 0.5f - 32f, 1100f, 32f), "", 22, UiColors.Dim, UiAlign.Center);
            s.Text(DispNavHint, null, UiPlace.BottomStretch(40f, 60f, 30f),
                "W/S or stick: choose      A/D: change      ESC or (B): back", 20, UiColors.Dim, UiAlign.Center);

            return s;
        }

        /// <summary>Upright: the title, the rows across the canvas and the hint as one block about the middle.</summary>
        private static void PlaceTallDisplay(UiScreen s)
        {
            s.Move(DispTitle, UiPlace.Center(0f, DisplayHeight * 0.5f + 117f, 820f, 84f)).Sized(72);
            s.Move("dispMenu", UiPlace.Center(0f, 0f, 852f, DisplayHeight));
            s.Move(DispHint, UiPlace.Center(0f, -DisplayHeight * 0.5f - 46f, 820f, 52f)).Wrapped();
            s.Move(DispNavHint, UiPlace.BottomStretch(TallSide, 40f, TallFooter20)).Wrapped();
        }

        /// <summary>A phone held sideways: the title at the top, the fingertip rows in two columns about the middle with
        /// the hint under them. The first column is the wider one, for the view's words.</summary>
        private static void PlaceWidePhoneDisplay(UiScreen s)
        {
            s.Move(DispTitle, UiPlace.TopCenter(0f, 12f, 1200f, 72f)).Sized(60);

            s.Move("dispMenu", UiPlace.Center(0f, 12f, 1144f, WidePhoneDisplayHeight));
            for (int i = 0; i < DisplayItems.Length; i++)
            {
                float down = i % 3 * WidePhonePitch;
                s.Move(DisplayItems[i], i < 3 ? UiPlace.TopLeft(0f, down, 620f, WidePhoneRow) : UiPlace.TopRight(0f, down, 500f, WidePhoneRow));
            }
            PhoneDisplayTexts(s, WidePhoneSettingFont, WidePhoneRowFont);

            s.Move(DispHint, UiPlace.Center(0f, 12f - WidePhoneDisplayHeight * 0.5f - 32f, 1144f, 38f)).Sized(WidePhoneText);
            s.Move(DispNavHint, UiPlace.BottomStretch(40f, 22f, 38f)).Sized(WidePhoneText);
        }

        /// <summary>A phone held upright: as upright on a desktop, with fingertip rows.</summary>
        private static void PlaceTallPhoneDisplay(UiScreen s)
        {
            s.Move(DispTitle, UiPlace.Center(0f, TallPhoneDisplayHeight * 0.5f + 90f, 820f, 84f)).Sized(72);

            s.Move("dispMenu", UiPlace.Center(0f, 0f, 852f, TallPhoneDisplayHeight));
            PhoneRows(s, DisplayItems, TallPhonePitch, TallPhoneRow, TallPhoneSettingFont);
            PhoneDisplayTexts(s, TallPhoneSettingFont, TallPhoneBackFont);

            s.Move(DispHint, UiPlace.Center(0f, -TallPhoneDisplayHeight * 0.5f - 56f, 820f, 72f)).Sized(TallPhoneText);
            s.Move(DispNavHint, UiPlace.BottomStretch(TallSide, 10f, 72f)).Sized(TallPhoneText);
        }

        private static void PhoneDisplayTexts(UiScreen s, int fontSize, int backFont)
        {
            foreach (string id in DisplayItems)
            {
                bool back = id == DispBack;
                s.Find(id).Sized(back ? backFont : fontSize);
                if (back) continue;
                bool view = id == DispView;
                s.Move(id + ValueSuffix, UiPlace.RightCenter(ValueInset, 0f, view ? PhoneDisplayValueWidth : 220f, 44f)).Sized(fontSize);
            }
        }

        /// <summary>A row with its name at the left and what is chosen at the right, as on the settings page.</summary>
        private static void DisplayRow(UiScreen s, string id, int index, string label)
        {
            UiNode row = s.Button(id, "dispMenu", UiPlace.TopStretch(0f, index * ItemPitch, ItemHeight), label, 30, UiColors.Button, UiColors.White);
            row.Align = UiAlign.Left;
            s.Text(id + ValueSuffix, id, UiPlace.RightCenter(ValueInset, 0f, ChoiceValueWidth, 40f), "", 30, UiColors.White, UiAlign.Right, true);
        }

        /// <summary>
        /// Half of a row that spans its parent, the left or the right one, with this much between the
        /// two: DISPLAY and BACK share the settings page's last row.
        /// </summary>
        private static UiPlace HalfRow(UiPlace row, bool right, float gap)
        {
            float middle = (row.AnchorMinX + row.AnchorMaxX) * 0.5f;
            if (right) row.AnchorMinX = middle;
            else row.AnchorMaxX = middle;
            row.W -= gap * 0.5f;
            row.X += right ? gap * 0.25f : -gap * 0.25f;
            return row;
        }
    }
}
