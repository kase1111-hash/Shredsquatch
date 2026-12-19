using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// What the results screen calls the end of a run: caught by the Sasquatch, squashed at the
    /// bottom of a crevasse, or a run the rider ended themselves.
    /// </summary>
    public static class RunEndText
    {
        public static string Title(RunEndReason reason)
        {
            return reason switch
            {
                RunEndReason.Caught => "SQUATCHED!",
                RunEndReason.Crevasse => "SQUASHED!",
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
                _ => "You called it at " + distance + "."
            };
        }

        /// <summary>The title's colour: a crevasse ends cold.</summary>
        public static uint TitleColor(RunEndReason reason)
        {
            return reason == RunEndReason.Crevasse ? UiColors.Ice : UiColors.White;
        }
    }
}
