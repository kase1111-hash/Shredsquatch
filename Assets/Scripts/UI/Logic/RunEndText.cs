using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// What the results screen calls the end of a run: caught by the Sasquatch, squashed at the
    /// bottom of a crevasse, finished over a coffee, or a run the rider ended themselves.
    /// </summary>
    public static class RunEndText
    {
        /// <summary>On the title, when a fault made the game end the run by itself.</summary>
        public const string CutShort = "Something went wrong and the run had to end. Your distance is saved.";

        public static string Title(RunEndReason reason)
        {
            return reason switch
            {
                RunEndReason.Caught => "SQUATCHED!",
                RunEndReason.Crevasse => "SQUASHED!",
                RunEndReason.Coffee => "COFFEE BREAK",
                _ => "RUN OVER"
            };
        }

        /// <summary>The line under the title, around the run's distance (already formatted, "4.20 km").</summary>
        public static string Subtitle(RunEndReason reason, string distance)
        {
            return reason switch
            {
                RunEndReason.Caught => "It caught you " + distance + " down the mountain.",
                RunEndReason.Crevasse => "Lost in the dark at the bottom of a crevasse, " + distance + " down.",
                RunEndReason.Coffee => "One hot coffee, " + distance + " down the mountain.",
                _ => "You called it at " + distance + "."
            };
        }

        /// <summary>The title's colour: a crevasse ends cold, a coffee warm.</summary>
        public static uint TitleColor(RunEndReason reason)
        {
            return reason == RunEndReason.Crevasse ? UiColors.Ice
                : reason == RunEndReason.Coffee ? UiColors.Gold : UiColors.White;
        }
    }
}
