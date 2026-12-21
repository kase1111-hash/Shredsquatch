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

        /// <summary>
        /// A screen drawn smaller than this many pixels per canvas unit, with a finger as its main
        /// pointer, is a phone. The phones are about 0.33 to 0.44; a 1024x768 tablet is 0.62.
        /// </summary>
        public const float PhoneBelowScale = 0.5f;

        /// <summary>
        /// Whether the menus should take their phone layouts: the browser's main pointer is a
        /// finger (coarsePointer) and the screen is small enough that the desktop rows would be
        /// thinner than a fingertip. Tablets and desktops keep the standard layouts, touch or not.
        /// The size is in CSS px, a page's own pixels, which is what a fingertip is measured in.
        /// </summary>
        public static bool IsPhone(float screenWidth, float screenHeight, bool coarsePointer)
        {
            return IsPhone(screenWidth, screenHeight, 1f, coarsePointer);
        }

        /// <summary>
        /// IsPhone for a screen measured in drawing pixels (Screen.width) on a page that draws
        /// pixelRatio of them to a CSS px: 1 for the play page, 2 or 3 on a phone whose page
        /// draws at the phone's own ratio, as Unity's default page does (WebPage.PixelRatio).
        /// </summary>
        public static bool IsPhone(float screenWidth, float screenHeight, float pixelRatio, bool coarsePointer)
        {
            if (!coarsePointer) return false;
            if (!(pixelRatio > 0f)) pixelRatio = 1f;
            UiLayoutSolver.CanvasSize(screenWidth / pixelRatio, screenHeight / pixelRatio, out _, out _, out float scale);
            return scale < PhoneBelowScale;
        }
    }
}
