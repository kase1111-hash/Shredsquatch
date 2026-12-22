using UnityEngine;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The light on the snow right now, as the colours loose snow in the air has on its sunny and on
    /// its shaded side. Linear light, not screen values, and never above 1: for unlit shaders, which
    /// have to be told what a lit one would work out.
    /// </summary>
    public struct SnowLight
    {
        public Color Lit;
        public Color Shade;

        // How much of the light that falls on it fresh snow gives back
        private const float Albedo = 0.95f;

        /// <summary>
        /// From the colours the scene is lit with (screen values, as RenderSettings and a Light take
        /// them), the sun's intensity, and how squarely it meets the slope (SkyModel.SlopeFacing). A
        /// puff of snow has sides turned every way, so even a sun that skims the slope lights some.
        /// </summary>
        public static SnowLight From(Color sky, Color equator, Color sun, float sunIntensity, float facing)
        {
            Color above = sky.linear, around = equator.linear;
            Color direct = sun.linear * Mathf.Max(0f, sunIntensity);
            float share = Mathf.Min(1f, 0.45f + 0.55f * facing);

            return new SnowLight
            {
                Lit = Limit((above * 0.7f + around * 0.3f + direct * share) * Albedo),
                Shade = Limit((above * 0.6f + around * 0.4f + direct * 0.12f) * Albedo)
            };
        }

        private static Color Limit(Color c)
        {
            return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
        }
    }
}
