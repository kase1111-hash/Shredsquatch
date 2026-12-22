namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// Where the FPS counter sits: one small line over everything else, clear of what it lies over.
    /// On a desktop that is the bottom middle, under the menus' footers and the HUD. A phone's
    /// screens are fuller: while riding it is at the bottom middle held sideways and under the
    /// distance held upright, and over a menu in the top left corner, beside the page's title.
    /// </summary>
    public static class FpsLayout
    {
        public const string Counter = "fpsCounter";

        /// <summary>The most characters it shows: "9999 FPS".</summary>
        public const int Longest = 8;

        /// <summary>The counter for a screen of this shape, in the phone's version, over a menu or not.</summary>
        public static UiScreen Build(UiFormat format, bool phone, bool menu)
        {
            var s = new UiScreen("Fps");
            UiNode line = s.Text(Counter, null, UiPlace.BottomCenter(0f, format == UiFormat.Tall ? 6f : 10f, 120f, 28f), "",
                22, UiColors.Ice, UiAlign.Center, true).Outlined();
            if (!phone) return s;

            if (menu || format == UiFormat.Tall)
            {
                line.MoveTo(UiPlace.TopLeft(16f, menu ? 10f : 350f, 160f, 40f)).Sized(31).Aligned(UiAlign.Left);
            }
            else
            {
                line.MoveTo(UiPlace.BottomCenter(0f, 12f, 160f, 38f)).Sized(30);
            }
            return s;
        }
    }
}
