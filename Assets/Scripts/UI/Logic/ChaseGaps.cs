using Shredsquatch.Core;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The course gaps (m) the HUD's chase meter goes by. On Hard the Sasquatch settles about 200 m
    /// behind, which on Normal is already red with the screen's edges tinted: there the meter starts
    /// amber, and keeps the red and the pulse for the moments that are worse than that. So it does on
    /// Extreme, where it settles about 130 m behind.
    /// </summary>
    public sealed class ChaseGaps
    {
        public static readonly ChaseGaps Normal = new ChaseGaps(1000f, 600f, 300f, 150f);
        public static readonly ChaseGaps Hard = new ChaseGaps(500f, 300f, 150f, 80f);
        public static readonly ChaseGaps Extreme = new ChaseGaps(350f, 200f, 100f, 55f);

        /// <summary>The bar is empty from here on: on Normal, the escape gap.</summary>
        public readonly float Bar;

        /// <summary>Closer than this the meter is amber.</summary>
        public readonly float Warn;

        /// <summary>Closer than this it is red, and the danger vignette starts.</summary>
        public readonly float Danger;

        /// <summary>Closer than this it pulses.</summary>
        public readonly float Pulse;

        /// <summary>Here the danger vignette is at its strongest.</summary>
        public readonly float Nearest = 40f;

        private ChaseGaps(float bar, float warn, float danger, float pulse)
        {
            Bar = bar;
            Warn = warn;
            Danger = danger;
            Pulse = pulse;
        }

        /// <summary>The gaps for a difficulty.</summary>
        public static ChaseGaps For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Hard: return Hard;
                case Difficulty.Extreme: return Extreme;
                default: return Normal;
            }
        }

        /// <summary>The bar's fill for a course gap: 1 with none, 0 at Bar or further.</summary>
        public float FillOf(float gap)
        {
            if (float.IsNaN(gap)) return 0f;
            float fill = 1f - gap / Bar;
            return fill < 0f ? 0f : fill > 1f ? 1f : fill;
        }

        /// <summary>The danger for a course gap: 0 at Danger or further, 1 at Nearest or closer.</summary>
        public float DangerOf(float gap)
        {
            if (float.IsNaN(gap)) return 0f;
            float t = (Danger - gap) / (Danger - Nearest);
            return t < 0f ? 0f : t > 1f ? 1f : t;
        }
    }
}
