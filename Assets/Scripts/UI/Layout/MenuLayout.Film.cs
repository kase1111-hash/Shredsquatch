namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The page over the closing film: next to nothing. Two buttons in a corner and a line at the foot, which
    /// step back when nobody touches anything; the white card that hides a change of place, under them, so
    /// there is always a way out; and all the rest of the screen to drag the camera with. And the button on the
    /// title that shows it again, which is only ever put up for somebody who has seen it (GameFlowUI.Film).
    /// </summary>
    public static partial class MenuLayout
    {
        public const string FilmPad = "filmPad";
        public const string FilmCard = "filmCard";
        public const string FilmButtons = "filmButtons";
        public const string FilmView = "filmView";
        public const string FilmLeave = "filmLeave";
        public const string FilmFoot = "filmFoot";
        public const string FilmNavHint = "filmNavHint";

        /// <summary>Clicked or tapped, and never stepped between: the arrows turn the camera there.</summary>
        public static readonly string[] FilmItems = { FilmView, FilmLeave };

        /// <summary>The title's button for it, between RIDE and QUIT. Hidden, as the layouts have it.</summary>
        public const string TitleEncore = "titleEncore";
        public const string EncoreLabel = "ENCORE";

        // Snow, not paper: the card is a gust of it
        private const uint FilmWhite = 0xF4F8FDFF;

        // With QUIT there are three to that row, each as wide as its words need, written a little smaller
        private const float EncoreFrom = 0.415f, EncoreTo = 0.665f;
        private const float ThreeToARow = 0.88f;

        /// <summary>The landscape page (UiFormat.Wide).</summary>
        public static UiScreen BuildFilm() => BuildFilm(UiFormat.Wide);

        public static UiScreen BuildFilm(UiFormat format) => BuildFilm(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildFilm(UiFormat format, bool phone)
        {
            var s = new UiScreen("Film");
            s.Panel(FilmCard, null, UiPlace.Stretch(), FilmWhite);
            s.Panel(FilmPad, null, UiPlace.Stretch(), UiColors.Clear);

            s.Group(FilmButtons, null, UiPlace.TopStretch(0f, 0f, 170f));
            s.Button(FilmView, FilmButtons, UiPlace.TopRight(292f, 30f, 240f, 78f), "VIEW", ItemFont, UiColors.Button, UiColors.White);
            s.Button(FilmLeave, FilmButtons, UiPlace.TopRight(36f, 30f, 240f, 78f), "LEAVE", ItemFont, UiColors.Button, UiColors.White);

            // Over the frame counter's place
            s.Panel(FilmFoot, null, UiPlace.BottomStretch(0f, 42f, 56f), UiColors.Panel);
            s.Text(FilmNavHint, FilmFoot, UiPlace.Stretch(20f, 6f, 20f, 6f),
                "Drag, arrows or stick: look     Wheel, W/S or triggers: zoom     V or (Y): view     ESC or (B): leave",
                22, UiColors.White, UiAlign.Center);

            if (format == UiFormat.Tall)
            {
                s.Move(FilmFoot, UiPlace.BottomStretch(0f, 42f, 92f));
                s.Find(FilmNavHint).Wrapped();
                if (!phone) return s;

                s.Move(FilmLeave, UiPlace.TopRight(20f, 40f, 280f, 122f)).Sized(42);
                s.Move(FilmView, UiPlace.TopRight(316f, 40f, 280f, 122f)).Sized(42);
                s.Move(FilmFoot, UiPlace.BottomStretch(0f, 0f, 100f));
                s.Find(FilmNavHint).Sized(TallPhoneText);
            }
            else if (phone)
            {
                s.Move(FilmLeave, UiPlace.TopRight(30f, 24f, 270f, 122f)).Sized(40);
                s.Move(FilmView, UiPlace.TopRight(316f, 24f, 270f, 122f)).Sized(40);
                s.Move(FilmFoot, UiPlace.BottomStretch(0f, 0f, 60f));
                s.Find(FilmNavHint).Sized(WidePhoneText);
            }
            return s;
        }

        /// <summary>
        /// The title with ENCORE on it, between the ride and QUIT, or beside the ride where there is nothing to quit to.
        /// </summary>
        public static UiScreen WithEncore(UiScreen title, bool quit)
        {
            UiNode ride = title.Find(TitleRide), encore = title.Find(TitleEncore), last = title.Find(TitleQuit);
            encore.Hidden = false;

            // The gap that HalfRow left between the two halves, off QUIT, which no version has moved
            float gap = -2f * last.W;
            encore.AnchorMinY = ride.AnchorMinY;
            encore.AnchorMaxY = ride.AnchorMaxY;
            encore.PivotX = ride.PivotX;
            encore.PivotY = ride.PivotY;
            encore.Y = ride.Y;
            encore.H = ride.H;
            encore.FontSize = ride.FontSize;
            if (!quit)
            {
                Part(ride, 0f, 0.5f, gap);
                Part(encore, 0.5f, 1f, gap);
                return title;
            }

            Part(ride, 0f, EncoreFrom, gap);
            Part(encore, EncoreFrom, EncoreTo, gap);
            Part(last, EncoreTo, 1f, gap);
            foreach (UiNode one in new[] { ride, encore, last }) one.FontSize = (int)(one.FontSize * ThreeToARow);
            return title;
        }

        // From one share of the row's width to another, half a gap in from each neighbour
        private static void Part(UiNode node, float from, float to, float gap)
        {
            float left = from > 0f ? gap * 0.5f : 0f, right = to < 1f ? gap * 0.5f : 0f;
            node.AnchorMinX = from;
            node.AnchorMaxX = to;
            node.W = -(left + right);
            node.X = (left - right) * 0.5f;
        }
    }
}
