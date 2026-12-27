namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The moment of a catch before its results: the results' headline alone, where the results have it, with
    /// nothing else over the picture.
    /// </summary>
    public static partial class MenuLayout
    {
        public const string CatchTitle = "catchTitle";

        /// <summary>Nothing to choose: any press goes on.</summary>
        public static readonly string[] CatchItems = new string[0];

        public static UiScreen BuildCatch() => BuildCatch(UiFormat.Wide, false);

        public static UiScreen BuildCatch(UiFormat format) => BuildCatch(format, false);

        public static UiScreen BuildCatch(UiFormat format, bool phone)
        {
            UiNode over = BuildGameOver(format, phone).Find(OverTitle);
            var s = new UiScreen("Catch");
            UiNode title = s.Text(CatchTitle, null, UiPlace.Stretch(), over.Text, over.FontSize, over.Color, over.Align, over.Bold);
            title.Outline = true;   // straight over the snow
            title.AnchorMinX = over.AnchorMinX;
            title.AnchorMinY = over.AnchorMinY;
            title.AnchorMaxX = over.AnchorMaxX;
            title.AnchorMaxY = over.AnchorMaxY;
            title.PivotX = over.PivotX;
            title.PivotY = over.PivotY;
            title.X = over.X;
            title.Y = over.Y;
            title.W = over.W;
            title.H = over.H;
            return s;
        }
    }
}
