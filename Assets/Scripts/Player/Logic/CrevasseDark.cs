namespace Shredsquatch.Player
{
    /// <summary>
    /// How black the view is down a crevasse, 0 (clear) to 1 (black), by the time since the
    /// drop. On the way down the dark closes in, but it leaves some light until the bottom, so
    /// the squash's hard shake is still seen; from the bottom it goes black within AfterBottom.
    /// Pure arithmetic, so the shape of the dark can be pinned down in tests.
    /// </summary>
    public static class CrevasseDark
    {
        /// <summary>On the way down the dark closes in over this long, easing in, seconds.</summary>
        public const float CloseInTime = 0.9f;

        /// <summary>The most it closes in before the bottom: the last of the light, for the squash.</summary>
        public const float BeforeBottom = 0.75f;

        /// <summary>From the bottom (the squash) to black, seconds: the shake plays in this last light.</summary>
        public const float AfterBottom = 0.4f;

        /// <summary>
        /// The dark fallTime seconds after the drop. bottomTime is when the rider hit the bottom
        /// (seconds after the drop), or negative while they are still falling.
        /// </summary>
        public static float At(float fallTime, float bottomTime)
        {
            if (bottomTime < 0f || fallTime <= bottomTime) return Falling(fallTime);

            // From however dark it had got by the bottom, easing in to black
            float from = Falling(bottomTime);
            float t = (fallTime - bottomTime) / AfterBottom;
            if (t >= 1f) return 1f;
            return from + (1f - from) * t * t;
        }

        /// <summary>On the way down: closing in, easing in, but never past BeforeBottom.</summary>
        private static float Falling(float time)
        {
            if (!(time > 0f)) return 0f;

            float t = time / CloseInTime;
            float dark = t >= 1f ? 1f : t * t;
            return dark < BeforeBottom ? dark : BeforeBottom;
        }
    }
}
