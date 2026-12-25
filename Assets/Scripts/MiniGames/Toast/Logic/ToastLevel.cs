using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    /// <summary>What a difficulty makes of the toasting: how much is golden, how hot the fire is and how often it flares up, and how much is wanted.</summary>
    public sealed class ToastLevel
    {
        /// <summary>What the three together have to be worth, of 300.</summary>
        public int Target;

        /// <summary>From here to here a side is golden (0 raw, 1 burnt).</summary>
        public float GoldFrom, GoldTo;

        /// <summary>How much of it a side gets right in the flames (a second).</summary>
        public float Heat;

        /// <summary>The fire flares up after this long at the soonest and at the latest (s), and is this many times as hot then.</summary>
        public float FlareFrom, FlareTo, FlareHeat;

        public static readonly ToastLevel Easy = new ToastLevel { Target = 215, GoldFrom = 0.54f, GoldTo = 0.84f, Heat = 0.36f, FlareFrom = 8f, FlareTo = 12f, FlareHeat = 1.9f };
        public static readonly ToastLevel Normal = new ToastLevel { Target = 245, GoldFrom = 0.59f, GoldTo = 0.80f, Heat = 0.40f, FlareFrom = 6f, FlareTo = 10f, FlareHeat = 2.3f };
        public static readonly ToastLevel Hard = new ToastLevel { Target = 247, GoldFrom = 0.61f, GoldTo = 0.79f, Heat = 0.44f, FlareFrom = 5f, FlareTo = 8.5f, FlareHeat = 2.6f };
        public static readonly ToastLevel Extreme = new ToastLevel { Target = 240, GoldFrom = 0.62f, GoldTo = 0.78f, Heat = 0.48f, FlareFrom = 4.5f, FlareTo = 7.5f, FlareHeat = 2.8f };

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
