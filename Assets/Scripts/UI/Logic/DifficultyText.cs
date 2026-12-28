using Shredsquatch.Core;

namespace Shredsquatch.UI
{
    /// <summary>
    /// How the pages and the HUD name a run's difficulty. The title always says it; from there on
    /// Normal goes without saying. Engine-free.
    /// </summary>
    public static class DifficultyText
    {
        /// <summary>The title's row, to step through.</summary>
        public static string Row(Difficulty difficulty) => "<  " + Difficulties.Name(difficulty) + "  >";

        /// <summary>Over the title's board: whose runs it lists.</summary>
        public static string Board(Difficulty difficulty) => "TOP RUNS: " + Difficulties.Name(difficulty);

        /// <summary>
        /// The line under the distance on the HUD: "HARD", "STORM MODE" or "STORM HARD". Empty for a
        /// standard run on Normal, which has none.
        /// </summary>
        public static string Hud(GameMode mode, Difficulty difficulty)
        {
            bool normal = difficulty == Difficulty.Normal;
            if (mode == GameMode.Standard) return normal ? string.Empty : Difficulties.Name(difficulty);
            return mode.ToString().ToUpperInvariant() + " " + (normal ? "MODE" : Difficulties.Name(difficulty));
        }

        /// <summary>The run on the pause page: "Standard", or "Standard, Hard".</summary>
        public static string Mode(GameMode mode, Difficulty difficulty)
            => difficulty == Difficulty.Normal ? Name(mode) : Name(mode) + ", " + difficulty;

        /// <summary>A mode's name in words: "Storm", "Ski Rescue".</summary>
        public static string Name(GameMode mode) => mode == GameMode.Rescue ? RescueText.ModeName : mode == GameMode.DogSled ? "Dogsled Race" : mode.ToString();

        /// <summary>A heading with the difficulty after it: "THIS RUN", or "THIS RUN: HARD".</summary>
        public static string Heading(string words, Difficulty difficulty)
            => difficulty == Difficulty.Normal ? words : words + ": " + Difficulties.Name(difficulty);

        /// <summary>Words about a best, which is one of the run's difficulty: "Best", or "Best on Hard".</summary>
        public static string On(string words, Difficulty difficulty)
            => difficulty == Difficulty.Normal ? words : words + " on " + difficulty;
    }
}
