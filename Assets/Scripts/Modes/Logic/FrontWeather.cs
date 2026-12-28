using System;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// What the air is like ahead of the avalanche's wall, by how near it is (AvalancheFront.Near, 0 to 1): the snow it
    /// throws up closes in round the rider, it snows ever harder and snowballs come past. Engine-free.
    /// </summary>
    public static class FrontWeather
    {
        /// <summary>
        /// How far one sees (m) as it begins, about as far as on a clear day so that it closes in from the first, and with
        /// the wall right behind.
        /// </summary>
        public const float SeesAtFirst = 210f, SeesAtLast = 42f;

        /// <summary>How far the sky closes over with the wall right behind.</summary>
        public const float MostOvercast = 0.97f;

        /// <summary>Snowballs a second: the first few, and with the wall right behind. A phone has this share of them.</summary>
        public const float FewestBalls = 0.7f, MostBalls = 6.5f, LightShare = 0.5f;

        /// <summary>m: the most one sees, for EnvironmentController.SetHaze.</summary>
        public static float Sees(float near) => SeesAtFirst * MathF.Pow(SeesAtLast / SeesAtFirst, Clamp01(near));

        public static float Overcast(float near) => MostOvercast * MathF.Pow(Clamp01(near), 0.45f);

        public static float Snow(float near) => MathF.Pow(Clamp01(near), 0.8f);

        /// <summary>Snowballs a second; none while it is far.</summary>
        public static float Balls(float near, bool light)
        {
            near = Clamp01(near);
            if (near <= 0f) return 0f;
            return (FewestBalls + (MostBalls - FewestBalls) * near) * (light ? LightShare : 1f);
        }

        /// <summary>Gusts of powder a second that overtake the rider on both sides, once the wall is close.</summary>
        public static float Gusts(float near, bool light)
        {
            float close = Clamp01((Clamp01(near) - GustsFrom) / (1f - GustsFrom));
            return MostGusts * close * (light ? LightShare : 1f);
        }

        private const float GustsFrom = 0.5f, MostGusts = 13f;

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;
    }
}
