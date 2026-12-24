using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// What the title says of a run that was cut off (the page closed, the browser gave up) and can be ridden
    /// on: its row, and the line under the rows while the cursor is on it or on DROP IN. Engine-free.
    /// </summary>
    public static class CutOffText
    {
        /// <summary>The line under the rows with the cursor on DROP IN: a new run takes nothing away.</summary>
        public const string DropInHint = "Your cut-off run is counted first, then a new one starts from the top.";

        /// <summary>The row: "CONTINUE 8.20 KM".</summary>
        public static string Row(KeptRun run) => Row(run != null ? (float)(run.Metres / 1000.0) : 0f);

        public static string Row(float km) => "CONTINUE " + UiText.Km(km).ToUpperInvariant();

        /// <summary>
        /// The line under the rows with the cursor on that one: what the run was, and that it counts whichever is
        /// picked. One in a mode, or on a difficulty, that the title does not list goes without its name.
        /// </summary>
        public static string RowHint(KeptRun run, PlayerProgress progress)
        {
            Difficulty difficulty = Difficulties.Resolve(run != null ? (int)run.Difficulty : 0);
            string what = run != null && GameModes.IsListed(run.Mode, progress) && Difficulties.IsListed(difficulty, progress)
                ? " (" + DifficultyText.Mode(run.Mode, difficulty) + ")" : string.Empty;
            return "Your last run" + what + " was cut off. Ride on, or start a new run: it still counts.";
        }
    }
}
