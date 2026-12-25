using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    /// <summary>What a difficulty makes of the fishing: how quick one has to be, how much the line takes, and how much is wanted.</summary>
    public sealed class FishingLevel
    {
        /// <summary>The weight to reach (g).</summary>
        public int Target;

        /// <summary>A bite lasts this long (s).</summary>
        public float BiteSeconds;

        /// <summary>The line holds this long at more than it can take (s).</summary>
        public float SnapSeconds;

        /// <summary>...and a fish shakes off a line that has been slack for this long (s).</summary>
        public float SlackSeconds;

        /// <summary>How hard the fish pull, against Normal.</summary>
        public float Pull;

        public static readonly FishingLevel Easy = new FishingLevel { Target = 7000, BiteSeconds = 1.35f, SnapSeconds = 0.75f, SlackSeconds = 60f, Pull = 0.85f };
        public static readonly FishingLevel Normal = new FishingLevel { Target = 10000, BiteSeconds = 1.0f, SnapSeconds = 0.55f, SlackSeconds = 4f, Pull = 1f };
        public static readonly FishingLevel Hard = new FishingLevel { Target = 11500, BiteSeconds = 0.8f, SnapSeconds = 0.50f, SlackSeconds = 2.6f, Pull = 1.12f };
        public static readonly FishingLevel Extreme = new FishingLevel { Target = 12500, BiteSeconds = 0.68f, SnapSeconds = 0.44f, SlackSeconds = 2f, Pull = 1.2f };

        public static FishingLevel For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Easy;
                case Difficulty.Hard: return Hard;
                case Difficulty.Extreme: return Extreme;
                default: return Normal;
            }
        }
    }
}
