using Shredsquatch.Core;

namespace Shredsquatch.UI
{
    /// <summary>
    /// What Avalanche Mode says of itself. On Easy it is boulders and the Sasquatch, on the others boulders and a wall
    /// of snow in its place (GameModes.HasWall), and every line is right for the difficulty picked.
    /// </summary>
    public static class AvalancheText
    {
        /// <summary>The chase meter's caption while the wall comes on.</summary>
        public const string MeterName = "AVALANCHE";

        /// <summary>The wall breaks loose.</summary>
        public const string SpawnTitle = "AVALANCHE!", SpawnSubtitle = "The whole slope is coming. Stay ahead!";
        public const float SpawnSeconds = 3f;

        /// <summary>The mode's line on the title.</summary>
        public static string ModeLine(Difficulty difficulty)
        {
            if (!GameModes.HasWall(GameMode.Avalanche, difficulty)) return "Boulders roll down from behind. Watch the warnings and get out of their line.";
            switch (difficulty)
            {
                case Difficulty.Hard: return "A fast wall of snow comes after you, with boulders ahead of it. Outrun it.";
                case Difficulty.Extreme: return "A wall of snow is right behind you, with boulders ahead of it. Do not fall.";
                default: return "A wall of snow comes down after you, with boulders ahead of it. Outrun it.";
            }
        }

        /// <summary>The difficulty's line on the title with this mode picked: the wall is what gets harder, not the Sasquatch.</summary>
        public static string DifficultyLine(GameMode mode, Difficulty difficulty)
        {
            if (!GameModes.HasWall(mode, difficulty)) return Difficulties.Hint(difficulty);
            switch (difficulty)
            {
                case Difficulty.Hard: return "The avalanche is faster and comes sooner. Rails are harder too.";
                case Difficulty.Extreme: return "The avalanche is right behind you. One fall can be the end.";
                default: return Difficulties.Hint(difficulty);
            }
        }
    }
}
