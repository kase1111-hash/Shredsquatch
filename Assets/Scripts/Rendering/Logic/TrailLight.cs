namespace Shredsquatch.Rendering
{
    /// <summary>
    /// How dark it is, for things that shine by themselves: over sunlit snow they must cover it to be
    /// seen, over snow in the dark they can add their light to it.
    /// </summary>
    public static class TrailLight
    {
        // Loose snow this bright (linear light) is daylight, and this dim is night
        private const float Day = 0.55f, Night = 0.14f;

        /// <summary>0 in daylight to 1 at night, from the light on loose snow's sunny side (SnowLight.Lit, linear).</summary>
        public static float Dark(float r, float g, float b)
        {
            float light = 0.2126f * r + 0.7152f * g + 0.0722f * b;
            float t = (Day - light) / (Day - Night);
            t = t > 0f ? (t < 1f ? t : 1f) : 0f;
            return t * t * (3f - 2f * t);
        }
    }
}
