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
