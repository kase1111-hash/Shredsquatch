using System;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The avalanche has gone over the rider: what is seen when (seconds after it did). First all white; then the rider,
    /// waist-deep in the snow and waving; two of the ski patrol come down the hill, get out of their skis and dig,
    /// and go on digging for as long as anybody looks on. Engine-free.
    /// </summary>
    public static class BurialScene
    {
        /// <summary>Seconds before the results come up by themselves, time enough to see them dig.</summary>
        public const float Seconds = 16f;

        // The rush of white
        public const float WhiteIn = 0.22f, WhiteHolds = 0.75f, WhiteOut = 1.3f;

        /// <summary>Presses do nothing until the white has cleared and the rider has been seen in the snow.</summary>
        public const float SkipAfter = WhiteHolds + WhiteOut + 0.4f;

        /// <summary>The wall is gone and the mound lies there from here on: behind the white.</summary>
        public const float Laid = 0.4f;

        /// <summary>How many come, when the first is seen, how long each skis and how much later than the one before.</summary>
        public const int Patrollers = 2;
        public const float RideFrom = 5f, RideSeconds = 2.5f, RideLag = 0.4f;

        /// <summary>From standing still in their skis to standing there with a shovel in their hands.</summary>
        public const float SkisOff = 0.35f;

        /// <summary>The first shovelful, and how long one takes.</summary>
        public const float DigFrom = 8f, ShovelSeconds = 1.75f;

        /// <summary>m up the hill and aside where they come from; and where they stand to dig, from the rider: aside, and uphill.</summary>
        public const float RideLong = 34f, RideAside = 7f, StandAside = 1.62f, StandUp = 0.30f;

        /// <summary>The mound sinks to this share of its height as they dig, in so many seconds.</summary>
        public const float DugDown = 0.72f, DugSeconds = 45f;

        /// <summary>Who says what when.</summary>
        public const float FirstLineAt = 8.3f, SecondLineAt = 12.2f;
        public const string FirstLine = "Found you! Hold still!", SecondLine = "Nice wave! Nearly there.";

        /// <summary>How white the picture is, 0 to 1.</summary>
        public static float White(float t)
        {
            if (!(t >= 0f)) return 0f;
            if (t < WhiteIn) return t / WhiteIn;
            if (t < WhiteHolds) return 1f;
            float left = Math.Max(0f, 1f - (t - WhiteHolds) / WhiteOut);
            return left * left * (3f - 2f * left);
        }

        /// <summary>When patroller i (0, 1) is first seen, and when they have come to a stop.</summary>
        public static float SeenAt(int i) => RideFrom + i * RideLag;
        public static float StopsAt(int i) => SeenAt(i) + RideSeconds;

        /// <summary>How far patroller i has come down, 0 to 1: quick at first, and to a stop.</summary>
        public static float RideAt(int i, float t)
        {
            float u = Clamp01((t - SeenAt(i)) / RideSeconds);
            return 1f - (1f - u) * (1f - u);
        }

        /// <summary>Out of their skis, a shovel in their hands.</summary>
        public static bool OnFoot(int i, float t) => t >= StopsAt(i) + SkisOff;

        /// <summary>How hard patroller i brakes, 0 to 1: the lean, and the snow thrown up.</summary>
        public static float Brakes(int i, float t)
        {
            float u = (t - SeenAt(i)) / RideSeconds;
            return u >= 1f ? 0f : Clamp01((u - 0.62f) / 0.25f);
        }

        /// <summary>How many shovelfuls patroller i has done (NpcPoseInput.Dig): each begins as the other throws. Below 0: not yet.</summary>
        public static float Shovelfuls(int i, float t) => (t - DigFrom) / ShovelSeconds - 0.5f * i;

        /// <summary>How high the mound is, a share of what it was.</summary>
        public static float Mound(float t)
        {
            float dug = Clamp01((t - DigFrom) / DugSeconds);
            return 1f - (1f - DugDown) * dug;
        }

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;
    }
}
