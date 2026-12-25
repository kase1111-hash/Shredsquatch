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

        /// <summary>
        /// From here to here the heat is right (0 none, 1 in the flames of a quiet fire): a side held in it turns golden and stays so.
        /// The green on the bar is where that heat is found (ToastGame.GreenFrom): it moves as the fire does, and is narrower the hotter it burns.
        /// </summary>
        public float GreenFrom, GreenTo;

        /// <summary>How much of it a side gets where the heat is right (a second).</summary>
        public float Heat;

        /// <summary>...and how much quicker it goes where it is hotter, for all the heat that is too much: what a moment too near costs.</summary>
        public float Scorch;

        /// <summary>How much hotter and cooler the fire gets as it breathes, and how quickly it does.</summary>
        public float Breath, Pace;

        /// <summary>The fire flares up after this long at the soonest and at the latest (s), and is this many times as hot then.</summary>
        public float FlareFrom, FlareTo, FlareHeat;

        public static readonly ToastLevel Easy = new ToastLevel
        {
            Target = 200, GoldFrom = 0.54f, GoldTo = 0.84f, GreenFrom = 0.42f, GreenTo = 0.76f, Heat = 0.29f, Scorch = 4f, Breath = 0.07f, Pace = 0.7f, FlareFrom = 10f, FlareTo = 14f, FlareHeat = 1.3f
        };
        public static readonly ToastLevel Normal = new ToastLevel
        {
            Target = 235, GoldFrom = 0.57f, GoldTo = 0.82f, GreenFrom = 0.46f, GreenTo = 0.70f, Heat = 0.225f, Scorch = 10f, Breath = 0.11f, Pace = 0.8f, FlareFrom = 9f, FlareTo = 13f, FlareHeat = 1.4f
        };
        public static readonly ToastLevel Hard = new ToastLevel
        {
            Target = 262, GoldFrom = 0.59f, GoldTo = 0.80f, GreenFrom = 0.48f, GreenTo = 0.68f, Heat = 0.20f, Scorch = 20f, Breath = 0.14f, Pace = 0.9f, FlareFrom = 8f, FlareTo = 12f, FlareHeat = 1.5f
        };
        public static readonly ToastLevel Extreme = new ToastLevel
        {
            Target = 264, GoldFrom = 0.60f, GoldTo = 0.79f, GreenFrom = 0.50f, GreenTo = 0.66f, Heat = 0.195f, Scorch = 21f, Breath = 0.17f, Pace = 1.1f, FlareFrom = 6.5f, FlareTo = 10f, FlareHeat = 1.53f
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
