using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    /// <summary>What a difficulty makes of the toasting: how wide the right heat is, how restless the fire is and how often it flares up, and how much is wanted.</summary>
    public sealed class ToastLevel
    {
        /// <summary>What the three together have to be worth, of 300.</summary>
        public int Target;

        /// <summary>From here to here a side is golden (0 raw, 1 burnt).</summary>
        public float GoldFrom, GoldTo;

        /// <summary>From here to here on the bar the heat is right (0 none, 1 in the flames of a quiet fire): a side held in it turns golden and stays so.</summary>
        public float GreenFrom, GreenTo;

        /// <summary>How much of it a side gets where the heat is right (a second).</summary>
        public float Heat;

        /// <summary>How much hotter and cooler the fire gets as it breathes, and how quickly it does.</summary>
        public float Breath, Pace;

        /// <summary>The fire flares up after this long at the soonest and at the latest (s), and is this many times as hot then.</summary>
        public float FlareFrom, FlareTo, FlareHeat;

        public static readonly ToastLevel Easy = new ToastLevel
        {
            Target = 210, GoldFrom = 0.54f, GoldTo = 0.84f, GreenFrom = 0.44f, GreenTo = 0.74f, Heat = 0.27f, Breath = 0.09f, Pace = 0.8f, FlareFrom = 9f, FlareTo = 13f, FlareHeat = 1.35f
        };
        public static readonly ToastLevel Normal = new ToastLevel
        {
            Target = 250, GoldFrom = 0.57f, GoldTo = 0.82f, GreenFrom = 0.50f, GreenTo = 0.68f, Heat = 0.205f, Breath = 0.17f, Pace = 1.3f, FlareFrom = 7f, FlareTo = 11f, FlareHeat = 1.5f
        };
        public static readonly ToastLevel Hard = new ToastLevel
        {
            Target = 262, GoldFrom = 0.59f, GoldTo = 0.80f, GreenFrom = 0.52f, GreenTo = 0.66f, Heat = 0.188f, Breath = 0.19f, Pace = 1.5f, FlareFrom = 6f, FlareTo = 9.5f, FlareHeat = 1.6f
        };
        public static readonly ToastLevel Extreme = new ToastLevel
        {
            Target = 260, GoldFrom = 0.60f, GoldTo = 0.79f, GreenFrom = 0.525f, GreenTo = 0.655f, Heat = 0.176f, Breath = 0.20f, Pace = 1.7f, FlareFrom = 5f, FlareTo = 8.5f, FlareHeat = 1.7f
        };

        public static ToastLevel For(Difficulty difficulty)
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
