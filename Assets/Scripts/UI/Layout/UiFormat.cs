namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The canvas's shape, which picks the version of the HUD, the menus and the touch controls
    /// that fits it.
    /// </summary>
    public enum UiFormat
    {
        /// <summary>Landscape: the 1920x1080 layouts as designed, from 5:4 out to any width.</summary>
        Wide,

        /// <summary>Portrait or near square, such as a phone held upright: stacked layouts.</summary>
        Tall
    }

    public static class UiFormats
    {
        /// <summary>A canvas narrower than this (width over height) takes the tall layouts.</summary>
        public const float TallBelowAspect = 1.25f;

        public static UiFormat For(float canvasWidth, float canvasHeight)
        {
            return canvasWidth < canvasHeight * TallBelowAspect ? UiFormat.Tall : UiFormat.Wide;
        }

        /// <summary>The format for a screen of the given size in pixels.</summary>
        public static UiFormat ForScreen(float screenWidth, float screenHeight)
        {
            UiLayoutSolver.CanvasSize(screenWidth, screenHeight, out float width, out float height, out _);
            return For(width, height);
        }
    }
}
