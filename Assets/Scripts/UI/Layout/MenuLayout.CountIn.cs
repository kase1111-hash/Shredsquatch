namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// 3, 2, 1 before a stopped ride goes on: one big number over the slope and the HUD, as after a game of
    /// curling. The same on every screen, and nothing on it takes a tap.
    /// </summary>
    public static partial class MenuLayout
    {
        public const string CountInNumber = "countInNumber";
        public static readonly string[] CountInItems = { };

        public static UiScreen BuildCountIn(UiFormat format, bool phone)
        {
            var s = new UiScreen("CountIn");
            s.Text(CountInNumber, null, UiPlace.Center(0f, 60f, 400f, 340f), "", 260, UiColors.White, UiAlign.Center, true).Outlined();
            return s;
        }
    }
}
