using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// What the coffee bar's till prints: a label at the left and a value at the right on every
    /// line. The coins, the time, the distance, the snowballs, the bears and the snowmen are on every
    /// receipt; whatever else the run counted follows until the paper is full. The two kinds of
    /// sale print the same receipt: nothing here may read GameManager.LastSale. Engine-free.
    /// </summary>
    public static class ReceiptText
    {
        /// <summary>Lines the paper has room for in every version of the page.</summary>
        public const int MaxLines = 18;

        /// <summary>The shop's name, over the lines.</summary>
        public const string Head = "COFFEE BAR";

        /// <summary>Under them, once all are printed.</summary>
        public const string Foot = "THANK YOU - ENJOY YOUR COFFEE";

        /// <summary>What the value of a rate says when nothing was thrown.</summary>
        public const string NoThrows = "--";

        /// <summary>
        /// Fill labels and values (cleared first) with the receipt for the coffee this run has just
        /// bought: as many of one as of the other, MaxLines at most.
        /// </summary>
        public static void Build(RunStats run, List<string> labels, List<string> values)
        {
            labels.Clear();
            values.Clear();
            if (run == null) return;

            // Before this coffee, so the three lines add up on a second one too
            Add(labels, values, "Total coins", UiText.Number(run.CoinsHeld + CoffeeRules.Price));
            Add(labels, values, "Coffee", "-" + UiText.Number(CoffeeRules.Price));
            Add(labels, values, "Coins left", UiText.Number(run.CoinsHeld));
            Add(labels, values, string.Empty, string.Empty);
            Add(labels, values, "Time to buy a coffee", UiText.ClockMs(run.RunSeconds));
            Add(labels, values, "Distance traveled", UiText.Km(run.Distance));
            Add(labels, values, "Trick score", UiText.Number(run.TrickScore));
            Add(labels, values, "Max hang time", UiText.Seconds(run.BestAir));
            Add(labels, values, "Snowball hits", HitRate(run));
            Add(labels, values, "Bears tagged", UiText.Number(run.TimesFrom(ScoreSource.Bear)));
            Add(labels, values, "Snowmen disassembled", UiText.Number(run.TimesFrom(ScoreSource.Snowman)));

            Extra(labels, values, "Balloons popped", run.TimesFrom(ScoreSource.Balloon));
            Extra(labels, values, "Signs hit", run.TimesFrom(ScoreSource.WarningSign) + run.TimesFrom(ScoreSource.InfoSign));
            Extra(labels, values, "Trees switched off", run.TimesFrom(ScoreSource.ChristmasTree));
            Extra(labels, values, "Sasquatches shaken off", run.TimesFrom(ScoreSource.Escape) + run.TimesFrom(ScoreSource.GiveUp));
            Extra(labels, values, "Tricks landed", run.TrickCount);
            Extra(labels, values, "Metres ground", (int)run.GrindMetres);
            Extra(labels, values, "Slalom gates", run.TimesFrom(ScoreSource.SlalomGate));
            Extra(labels, values, "Foxes found", run.Foxes);
            Extra(labels, values, "Flocks put up", run.Flocks);
            Extra(labels, values, "Elk herds scattered", run.Herds);
            Extra(labels, values, "Wipeouts", run.Wipeouts);
        }

        /// <summary>"63% (36 of 57)", or "--" with nothing thrown.</summary>
        public static string HitRate(RunStats run)
        {
            if (run.Throws <= 0) return NoThrows;
            return UiText.Percent(run.HitRate) + " (" + UiText.Number(run.Hits) + " of " + UiText.Number(run.Throws) + ")";
        }

        private static void Extra(List<string> labels, List<string> values, string label, int count)
        {
            if (count > 0 && labels.Count < MaxLines) Add(labels, values, label, UiText.Number(count));
        }

        private static void Add(List<string> labels, List<string> values, string label, string value)
        {
            labels.Add(label);
            values.Add(value);
        }
    }
}
