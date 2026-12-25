namespace Shredsquatch.Core
{
    /// <summary>
    /// What the browser around a web build can tell the game, through
    /// Assets/Plugins/WebGL/WebGLBridge.jslib and PadRumble.jslib. Outside a web build every answer is "no".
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

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern float PageDeviceRatio();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern float CanvasCssWidth();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern float CanvasCssHeight();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void SetDrawingRatio(float ratio);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void NoteState(string line);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int PadRumblePlay(float strong, float weak, float seconds);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void PadRumbleStop();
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
        /// How many of the screen's own pixels make one CSS px (3 on many phones), whatever the page
        /// draws at: PixelRatio says that. Pinching or zooming the page can change it. 1 outside a web build.
        /// </summary>
        public static float DeviceRatio
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                float ratio = PageDeviceRatio();
                return ratio >= 0.25f && ratio <= 8f ? ratio : 1f;
#else
                return 1f;
#endif
            }
        }

        /// <summary>
        /// The size of the game's canvas in CSS px, 0 by 0 where it is not known and outside a web
        /// build. It asks the page's layout, so not for every frame.
        /// </summary>
        public static void CanvasSize(out float width, out float height)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            width = CanvasCssWidth();
            height = CanvasCssHeight();
#else
            width = 0f;
            height = 0f;
#endif
        }

        /// <summary>
        /// What SetPixelRatio last asked for, 1 until then and outside a web build. The browser's mouse
        /// movement comes multiplied by it. It asks the page nothing, so it can be read every frame.
        /// </summary>
        public static float DrawingRatio { get; private set; } = 1f;

        /// <summary>
        /// Draw this many pixels for one CSS px from the next frame on: Screen.width and PixelRatio
        /// change with it. The page's own devicePixelRatio setting is only where the game starts.
        /// Outside a web build it does nothing.
        /// </summary>
        public static void SetPixelRatio(float ratio)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SetDrawingRatio(ratio);
            if (ratio > 0f) DrawingRatio = ratio;
#endif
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
        /// Tell the page in one line what the game is doing, for a page that keeps a crash log.
        /// Outside a web build it does nothing.
        /// </summary>
        public static void Note(string line)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            NoteState(line);
#endif
        }

        /// <summary>
        /// Rumble the pad used last for so many seconds (2 at most), in place of what it was doing. low is the
        /// heavy left motor, high the light right one, 0 to 1. Unity's web build has no motors of its own
        /// (Gamepad.SetMotorSpeeds does nothing there). False if no pad took it: this browser has no such
        /// thing, or there is no pad.
        /// </summary>
        public static bool PlayRumble(float low, float high, float seconds)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return PadRumblePlay(low, high, seconds) != 0;
#else
            return false;
#endif
        }

        /// <summary>End what PlayRumble began. Outside a web build it does nothing.</summary>
        public static void StopRumble()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PadRumbleStop();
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
