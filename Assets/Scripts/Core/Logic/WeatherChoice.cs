namespace Shredsquatch.Core
{
    /// <summary>The weather the player asks for on the display page. Saved by number: new ones go at the end.</summary>
    public enum WeatherChoice
    {
        Natural = 0,        // the mountain's own, which comes and goes on the way down (WeatherRules)
        Clear = 1,
        Snowfall = 2,
        Fog = 3,
        Snowstorm = 4
    }

    /// <summary>How thick the fog is at least, whatever the weather. Saved by number: new ones go at the end.</summary>
    public enum FogChoice
    {
        Natural = 0,        // as the weather brings it
        Light = 1,
        Thick = 2,
        Dense = 3
    }

    /// <summary>The two rows' choices: what a saved number stands for, and stepping round them. No UnityEngine.</summary>
    public static class WeatherChoices
    {
        public const int Weathers = 5, Fogs = 4;

        /// <summary>A weather as saved, the natural one for a number that is none.</summary>
        public static WeatherChoice Weather(int saved) => saved >= 0 && saved < Weathers ? (WeatherChoice)saved : WeatherChoice.Natural;

        /// <summary>A fog as saved, the natural one for a number that is none.</summary>
        public static FogChoice Fog(int saved) => saved >= 0 && saved < Fogs ? (FogChoice)saved : FogChoice.Natural;

        /// <summary>The one after it in a direction (-1 or 1), round from either end to the other.</summary>
        public static WeatherChoice Next(WeatherChoice weather, int direction)
        {
            return (WeatherChoice)(((int)Weather((int)weather) + (direction < 0 ? Weathers - 1 : 1)) % Weathers);
        }

        public static FogChoice Next(FogChoice fog, int direction)
        {
            return (FogChoice)(((int)Fog((int)fog) + (direction < 0 ? Fogs - 1 : 1)) % Fogs);
        }
    }
}
