namespace Shredsquatch.Core
{
    /// <summary>
    /// What the browser around a web build can tell the game, through
    /// Assets/Plugins/WebGL/WebGLBridge.jslib. Outside a web build every answer is "no".
    /// </summary>
    public static class WebPage
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int IsTouchFirst();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int TakePageHidden();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern float CanvasPixelRatio();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void SetFrameLimit(int framesPerSecond);
#endif

        /// <summary>
        /// The browser's main pointer is a finger (a phone or a tablet), so the game should start
        /// with its touch controls and touch prompts. A laptop with a touch screen has a mouse
        /// or trackpad as its main pointer, and switches at its first touch instead.
        /// </summary>
        public static bool TouchFirst
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return IsTouchFirst() != 0;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// How many of the game's drawing pixels (Screen.width) make one CSS px of the page: 1
        /// where the page draws at a devicePixelRatio of 1, as the play page does, and 2 or 3 on
        /// a phone whose page draws at the phone's own ratio, as Unity's default page does.
        /// Sizes meant for a fingertip are in CSS px. 1 outside a web build. It asks the page's
        /// layout, so read it when the screen's size changes rather than every frame.
        /// </summary>
        public static float PixelRatio
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                float ratio = CanvasPixelRatio();
                // Anything outside a ratio a screen could have (NaN included) counts as 1
                return ratio >= 0.25f && ratio <= 8f ? ratio : 1f;
#else
                return 1f;
#endif
            }
        }

        /// <summary>
        /// Have the page let the game draw at most this many frames a second, 0 for as many as the
        /// screen shows. A browser calls the game once for each frame of the screen and takes no
        /// notice of a frame rate asked for in the game, so on a fast screen the page passes some of
        /// them over. Outside a web build it does nothing.
        /// </summary>
        public static void LimitFrames(int framesPerSecond)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SetFrameLimit(framesPerSecond);
#endif
        }

        /// <summary>
        /// Whether the page was hidden (another tab or app, a locked phone) since the last call.
        /// A hidden page stops drawing, so the game cannot watch for it while it happens: the
        /// page remembers it, and this hands it over once.
        /// </summary>
        public static bool TakeHidden()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return TakePageHidden() != 0;
#else
            return false;
#endif
        }
    }
}
