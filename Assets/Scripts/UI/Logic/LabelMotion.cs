using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// How a points popup moves: it punches in over the thing that was hit, rises 1.2 m with an
    /// easing that slows toward the top and fades out at the end of its 1.2 s. Ages in seconds.
    /// </summary>
    public static class PopupMotion
    {
        public const float Seconds = 1.2f;
        public const float RiseMetres = 1.2f;
        public const float FadeInSeconds = 0.06f;
        public const float FadeOutSeconds = 0.4f;

        /// <summary>A second hit of the same kind this close, this soon, adds to the first popup instead of stacking another.</summary>
        public const float MergeMetres = 3f;
        public const float MergeSeconds = 0.6f;

        /// <summary>How long a popup that was just added to stays up, from that moment.</summary>
        public const float MergedSeconds = 0.9f;

        /// <summary>Nearer than this (or behind the camera) a label is not drawn: it would be huge or mirrored.</summary>
        public const float NearDepth = 0.3f;

        /// <summary>Metres above where it was hit, for a popup this old.</summary>
        public static float Rise(float age)
        {
            float t = Clamp01(age / Seconds);
            float u = 1f - t;
            return RiseMetres * (1f - u * u * u);
        }

        /// <summary>Opacity for a popup this old that comes down at lifetime.</summary>
        public static float Alpha(float age, float lifetime)
        {
            if (!(age >= 0f) || age >= lifetime) return 0f;
            float fadeIn = Clamp01(age / FadeInSeconds);
            float fadeOut = Clamp01((lifetime - age) / FadeOutSeconds);
            return Math.Min(fadeIn, fadeOut);
        }

        /// <summary>Scale for the pop: big at first, a wobble, then still.</summary>
        public static float Punch(float age)
        {
            if (!(age >= 0f)) return 1f;
            return 1f + 0.6f * MathF.Exp(-9f * age) * MathF.Cos(16f * age);
        }

        /// <summary>Further away, a little smaller, but never too small to read.</summary>
        public static float DistanceScale(float depth)
        {
            float t = Clamp01((depth - 12f) / (110f - 12f));
            return 1f + (0.62f - 1f) * t;
        }

        public static bool CanMerge(bool sameKind, float distance, float age)
        {
            return sameKind && distance <= MergeMetres && age <= MergeSeconds;
        }

        internal static float Clamp01(float value)
        {
            if (!(value > 0f)) return 0f;
            return value > 1f ? 1f : value;
        }
    }

    /// <summary>How a line is said, as the speech bubbles show it (mirrors Toys.ShoutMood).</summary>
    public enum BubbleMood
    {
        Chatter,
        Cheer,
        Angry,
        Scared
    }

    /// <summary>
    /// How a speech bubble moves: it pops in, then each mood has its own little motion (a bob
    /// for chatter, a hop for a cheer, a shake for anger, a shiver for fear), and it fades out
    /// at the end of the line's time. Offsets are in reference pixels.
    /// </summary>
    public static class BubbleMotion
    {
        public const float MinSeconds = 1.2f;
        public const float MaxSeconds = 8f;
        public const float FadeInSeconds = 0.08f;
        public const float FadeOutSeconds = 0.3f;

        /// <summary>How long a bubble stays up for a line that asks for this long.</summary>
        public static float Lifetime(float seconds)
        {
            if (!(seconds > MinSeconds)) return MinSeconds;
            return seconds > MaxSeconds ? MaxSeconds : seconds;
        }

        public static float Alpha(float age, float lifetime)
        {
            if (!(age >= 0f) || age >= lifetime) return 0f;
            float fadeIn = PopupMotion.Clamp01(age / FadeInSeconds);
            float fadeOut = PopupMotion.Clamp01((lifetime - age) / FadeOutSeconds);
            return Math.Min(fadeIn, fadeOut);
        }

        /// <summary>The pop as it appears: from about half size, a small overshoot, then 1.</summary>
        public static float Scale(float age, BubbleMood mood)
        {
            if (!(age >= 0f)) return 1f;

            // A cheer bounces in harder
            float amount = mood == BubbleMood.Cheer ? 0.6f : 0.45f;
            float damping = mood == BubbleMood.Cheer ? 10f : 12f;
            return 1f - amount * MathF.Exp(-damping * age) * MathF.Cos(18f * age);
        }

        /// <summary>The mood's motion around where the bubble sits, reference pixels.</summary>
        public static void Offset(BubbleMood mood, float age, out float x, out float y)
        {
            if (!(age >= 0f)) age = 0f;

            switch (mood)
            {
                case BubbleMood.Angry:
                {
                    // A hard shake that settles
                    float amount = 5f * MathF.Exp(-3.5f * age);
                    x = amount * MathF.Sin(age * 55f);
                    y = amount * 0.4f * MathF.Sin(age * 43f + 1f);
                    break;
                }
                case BubbleMood.Scared:
                    // A shiver that does not stop
                    x = 1.6f * MathF.Sin(age * 47f);
                    y = 0.8f * MathF.Sin(age * 61f);
                    break;
                case BubbleMood.Cheer:
                    // Hops that die down
                    x = 0f;
                    y = 7f * MathF.Abs(MathF.Sin(age * 7f)) * MathF.Exp(-1.2f * age);
                    break;
                default:
                    x = 0f;
                    y = 2f * MathF.Sin(age * 3.2f);
                    break;
            }
        }

        /// <summary>Bubbles shrink less with distance than popups: the words have to stay readable.</summary>
        public static float DistanceScale(float depth)
        {
            float t = PopupMotion.Clamp01((depth - 10f) / (90f - 10f));
            return 1f + (0.72f - 1f) * t;
        }
    }
}
