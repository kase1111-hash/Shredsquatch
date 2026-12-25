using System;

namespace Shredsquatch.Audio
{
    /// <summary>One bite of the Sasquatch's meal.</summary>
    public readonly struct MealBite
    {
        /// <summary>Seconds into the meal: when the teeth meet.</summary>
        public readonly float At;

        /// <summary>0-1: how hard the jaws come down (the thud in the sound, the snap of the head).</summary>
        public readonly float Force;

        /// <summary>0-1: how much of it cracks...</summary>
        public readonly float Crack;

        /// <summary>... and how much of it is ground down after.</summary>
        public readonly float Crunch;

        public MealBite(float at, float force, float crack, float crunch)
        {
            At = at;
            Force = force;
            Crack = crack;
            Crunch = crunch;
        }
    }

    /// <summary>
    /// The Sasquatch has caught the rider: a roar, then its meal, then the sting, each after the
    /// one before. The one table of the bites, read by the sound (SoundSynth) and by the body
    /// (SasquatchGait), so that the head goes down as the crack is heard.
    /// </summary>
    public static class CatchMeal
    {
        /// <summary>Seconds after the catch that it starts to eat: the last of its roar is dying away.</summary>
        public const float StartsAt = 1.35f;

        /// <summary>How long the meal is (s), its last crumbs too. Nothing repeats it.</summary>
        public const float Seconds = 2.9f;

        /// <summary>Seconds after the catch that the results' sting plays: the plate is empty.</summary>
        public const float StingAt = StartsAt + Seconds;

        // Uneven on purpose. The steps between the bites are 0.47, 0.29, 0.24, 0.55, 0.4 and 0.32 s: no
        // two alike, and never a pair with a rest either side of it, which is heard as walking or as
        // breath. The hardest crunching goes where the steps are longest and fills them
        private static readonly MealBite[] Bites =
        {
            new MealBite(0f, 1f, 1f, 0.9f),
            new MealBite(0.47f, 0.7f, 0.35f, 0.7f),
            new MealBite(0.76f, 0.8f, 0.7f, 0.5f),
            new MealBite(1f, 0.6f, 0.25f, 1f),
            new MealBite(1.55f, 0.95f, 0.95f, 0.8f),
            new MealBite(1.95f, 0.55f, 0.3f, 0.75f),
            new MealBite(2.27f, 0.8f, 0.8f, 0.6f)
        };

        // The body: the head draws back before a bite, is down as the teeth meet and tugs itself up again
        private const float Reach = 0.14f;
        private const float Tug = 0.2f;

        private const float SettleIn = 0.65f;       // down on its haunches over the last of the lunge
        private const float GetUp = 0.6f;

        public static int BiteCount => Bites.Length;

        public static MealBite Bite(int index) => Bites[index];

        /// <summary>How far into its meal its body is, 0-1, by the seconds since the meal began (below 0: before it).</summary>
        public static float Seated(float time)
        {
            float down = (time + SettleIn) / SettleIn;
            float up = 1f - (time - Seconds) / GetUp;
            return Smooth(Math.Min(down, up));
        }

        /// <summary>True once it has eaten and is on its feet again.</summary>
        public static bool IsOver(float time) => time >= Seconds + GetUp;

        /// <summary>How far the head is down on the food, 0-1: a snap at each bite as hard as the bite, slower up again.</summary>
        public static float Dip(float time)
        {
            float dip = 0f;
            for (int i = 0; i < Bites.Length; i++)
            {
                float after = time - Bites[i].At;
                if (after <= -Reach || after >= Tug) continue;

                // Down ever faster, so that it stops dead with the crack
                float down = after < 0f ? 1f + after / Reach : 1f - Smooth(after / Tug);
                if (after < 0f) down *= down;
                dip = Math.Max(dip, Bites[i].Force * down);
            }
            return dip;
        }

        /// <summary>How far the mouth is open, 0-1: wide as the head goes down, shut as the teeth meet, working a little between.</summary>
        public static float Jaw(float time)
        {
            if (time < -Reach || time > Bites[Bites.Length - 1].At + Tug) return 0f;

            for (int i = 0; i < Bites.Length; i++)
            {
                float before = Bites[i].At - time;
                if (before < 0f || before >= Reach) continue;

                // Open for the first two thirds of the way down, and shut in the last
                float way = 1f - before / Reach;
                return (0.5f + 0.5f * Bites[i].Force) * (way < 0.65f ? Smooth(way / 0.65f) : 1f - Smooth((way - 0.65f) / 0.35f));
            }
            return 0.12f + 0.12f * MathF.Sin(time * 23f);
        }

        private static float Smooth(float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * t * (3f - 2f * t);
        }
    }
}
