namespace Shredsquatch.Player
{
    /// <summary>
    /// When a rider has fallen through the world and must be put back. Depth alone cannot tell: a long
    /// flight off a big cliff down a steep mountain ends far below where it began. A rider still over
    /// the snow is only flying.
    /// </summary>
    public static class FallGuard
    {
        /// <summary>Metres below the last grounded spot before the question is asked at all.</summary>
        public const float Depth = 150f;

        /// <summary>Metres under the snow: a rider this far down has gone through it.</summary>
        public const float UnderSnow = 3f;

        /// <summary>
        /// True when the rider, at height y, last on the ground at lastSafeY, has fallen through. snowKnown
        /// is false where nothing can say how high the snow is; then the depth alone decides.
        /// </summary>
        public static bool FellThrough(float y, float lastSafeY, bool snowKnown, float snowY)
        {
            if (y > lastSafeY - Depth) return false;
            return !snowKnown || float.IsNaN(snowY) || y < snowY - UnderSnow;
        }
    }
}
