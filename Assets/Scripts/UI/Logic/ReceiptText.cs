using System.Collections.Generic;
using System.Text;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// What the coffee bar's till prints. First the lines on every receipt, one under another: the
    /// coins, the time, the distance, the snowballs, the bears and the snowmen. Then, after a blank
    /// line and in two columns, everything else the run counted that is above zero, however much
    /// that is: a slip that outgrows the screen slides (ReceiptSlide). A label stands at the left of
    /// its line or column and its value at the right. The two kinds of sale print the same receipt:
    /// nothing here may read GameManager.LastSale. Engine-free.
    /// </summary>
    public static class ReceiptText
    {
        /// <summary>The lines on every receipt, the blank one after the coins among them.</summary>
        public const int FixedLines = 11;

        /// <summary>A count's label, a space and its value: what a column holds in every version of the page.</summary>
        public const int ColumnCharacters = 23;

        /// <summary>The shop's name, over the lines.</summary>
        public const string Head = "COFFEE BAR";

        /// <summary>Under them, once all are printed.</summary>
        public const string Foot = "THANK YOU - ENJOY YOUR COFFEE";

        /// <summary>What the value of a rate says when nothing was thrown.</summary>
        public const string NoThrows = "--";

        /// <summary>
        /// Fill labels and values (cleared first) with the FixedLines lines of the receipt for the
        /// coffee this run has just bought.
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
        }

        /// <summary>
        /// Fill labels and values (cleared first) with everything else the run counted, in reading
        /// order: the first goes to the left column, the second to the right one beside it, and so on.
        /// A run that was not on Normal has its difficulty before them all.
        /// </summary>
        public static void BuildCounts(RunStats run, List<string> labels, List<string> values, Difficulty difficulty = Difficulty.Normal)
        {
            labels.Clear();
            values.Clear();
            if (run == null) return;

            if (difficulty != Difficulty.Normal) Add(labels, values, "Difficulty", Difficulties.Name(difficulty));

            // Tricks and grinds mean what they mean on the results and the credits
            Count(labels, values, "Tricks landed", run.TimesFrom(ScoreSource.Trick));
            Count(labels, values, "Grinds", run.TimesFrom(ScoreSource.Grind));
            Count(labels, values, "Best trick", run.BestTrick);
            Count(labels, values, "Metres ground", (int)run.GrindMetres);
            if (run.MaxCombo > 0) Add(labels, values, "Best combo", "x" + UiText.Number(run.MaxCombo));
            if (run.LongestGrind >= 1f) Add(labels, values, "Longest grind", UiText.Number((int)run.LongestGrind) + " m");
            Count(labels, values, "Grabs", run.Grabs);
            Count(labels, values, "Perfect pops", run.TimesFrom(ScoreSource.PerfectPop));

            Count(labels, values, "Slalom gates", run.TimesFrom(ScoreSource.SlalomGate));
            Count(labels, values, "Slaloms finished", run.Slaloms);
            Count(labels, values, "Clean slaloms", run.CleanSlaloms);
            Count(labels, values, "Slalom bonuses", run.TimesFrom(ScoreSource.SlalomBonus));

            Count(labels, values, "Skiers rescued", run.TimesFrom(ScoreSource.Rescue));
            Count(labels, values, "Rescue score", run.RescueScore);
            if (run.Towing) Add(labels, values, "Short of the lodge", UiText.Number((int)System.Math.Ceiling(run.RescueMetresLeft)) + " m");

            Count(labels, values, "Hockey games crossed", run.TimesFrom(ScoreSource.HockeyPass));
            Count(labels, values, "Hockey goals", run.TimesFrom(ScoreSource.HockeyGoal));
            Count(labels, values, "Curling games", run.TimesFrom(ScoreSource.Curling));
            Count(labels, values, "Curling wins", run.CurlingWins);

            Count(labels, values, "Snow gauntlets", run.TimesFrom(ScoreSource.SnowGauntlet));
            Count(labels, values, "Gauntlets won", run.GauntletWins);
            Count(labels, values, "Gauntlet hits", run.TimesFrom(ScoreSource.GauntletHit));
            Count(labels, values, "Gauntlet hits taken", run.GauntletTaken);

            Count(labels, values, "Fishing trips", run.TimesFrom(ScoreSource.IceFishing));
            if (run.BiggestFish > 0) Add(labels, values, "Biggest fish", UiText.Kilos(run.BiggestFish));
            Count(labels, values, "Darts games", run.TimesFrom(ScoreSource.Darts));
            Count(labels, values, "Marshmallow roasts", run.TimesFrom(ScoreSource.Toasting));
            Count(labels, values, "Shuffleboard games", run.TimesFrom(ScoreSource.Shuffleboard));
            Count(labels, values, "Mini games won", run.MiniGameWins);

            Count(labels, values, "Second rails caught", run.TimesFrom(ScoreSource.SecondRail));
            Count(labels, values, "Sleighs passed", run.TimesFrom(ScoreSource.SleighPass));
            Count(labels, values, "Gaps cleared", run.TimesFrom(ScoreSource.JumpGap));
            Count(labels, values, "Moose dodged", run.TimesFrom(ScoreSource.MooseDodge));

            Count(labels, values, "Cars jumped", run.TimesFrom(ScoreSource.CarHop));
            Count(labels, values, "Plows jumped", run.TimesFrom(ScoreSource.PlowHop));
            Count(labels, values, "Chairs hopped", run.TimesFrom(ScoreSource.ChairHop));
            Count(labels, values, "Gondolas hopped", run.TimesFrom(ScoreSource.CabinHop));
            Count(labels, values, "Boulders hopped", run.TimesFrom(ScoreSource.BoulderHop));
            Count(labels, values, "Obstacles brushed", run.NearMisses);
            Count(labels, values, "Car close calls", run.TimesFrom(ScoreSource.TrafficCloseCall));
            Count(labels, values, "Rock/ice close calls", run.TimesFrom(ScoreSource.RockCloseCall));

            Count(labels, values, "Balloons popped", run.TimesFrom(ScoreSource.Balloon));
            Count(labels, values, "Signs hit", run.TimesFrom(ScoreSource.WarningSign) + run.TimesFrom(ScoreSource.InfoSign));
            Count(labels, values, "Trees switched off", run.TimesFrom(ScoreSource.ChristmasTree));
            Count(labels, values, "Moguls mugged", run.TimesFrom(ScoreSource.Mogul));
            Count(labels, values, "Sasquatch escapes", run.TimesFrom(ScoreSource.Escape) + run.TimesFrom(ScoreSource.GiveUp));
            Count(labels, values, "Sasquatches dazed", run.TimesFrom(ScoreSource.SasquatchStun));

            Count(labels, values, "Foxes found", run.Foxes);
            Count(labels, values, "Flocks put up", run.Flocks);
            Count(labels, values, "Elk herds scattered", run.Herds);
            Count(labels, values, "Power-ups", run.Powerups);
            Count(labels, values, "Wipeouts", run.Wipeouts);
            Count(labels, values, "Sweats worked up", run.TimesFrom(ScoreSource.Sweat));
            Count(labels, values, "Odds and ends", run.TimesFrom(ScoreSource.Other));

            Count(labels, values, "Spent on a snow bike", run.BikePrice);
            // The one just bought has its line at the top
            if (run.Coffees > 1) Count(labels, values, "Coffees so far", run.Coffees);
            if (run.MaxSpeed > 0f) Add(labels, values, "Top speed", UiText.Whole(run.MaxSpeed) + " km/h");
        }

        /// <summary>The lines that many counts take, two on each.</summary>
        public static int CountRows(int counts) => (counts + 1) / 2;

        /// <summary>The lines of a receipt with that many counts, the blank one before them included.</summary>
        public static int Lines(int counts) => counts > 0 ? FixedLines + 1 + CountRows(counts) : FixedLines;

        /// <summary>The rows of counts among the first printed lines of the receipt.</summary>
        public static int RowsPrinted(int printed, int counts)
        {
            int rows = printed - FixedLines - 1;
            int all = CountRows(counts);
            return rows < 0 ? 0 : rows < all ? rows : all;
        }

        /// <summary>
        /// Write one side of the receipt (a list from Build) as far as it is printed.
        /// </summary>
        public static void Write(StringBuilder to, List<string> lines, int printed)
        {
            to.Length = 0;
            for (int i = 0; i < lines.Count && i < printed; i++) to.Append(i > 0 ? "\n" : string.Empty).Append(lines[i]);
        }

        /// <summary>
        /// Write one column of a list from BuildCounts (0 the left, 1 the right), rows rows of it,
        /// after blank lines that put it under the lines above in a text of the same size.
        /// </summary>
        public static void WriteColumn(StringBuilder to, List<string> counts, int column, int rows)
        {
            to.Length = 0;
            if (rows <= 0) return;
            to.Append('\n', FixedLines + 1);
            for (int i = 0; i < rows; i++)
            {
                if (i > 0) to.Append('\n');
                int at = i * 2 + column;
                if (at < counts.Count) to.Append(counts[at]);
            }
        }

        /// <summary>"63% (36 of 57)", or "--" with nothing thrown.</summary>
        public static string HitRate(RunStats run)
        {
            if (run.Throws <= 0) return NoThrows;
            return UiText.Percent(run.HitRate) + " (" + UiText.Number(run.Hits) + " of " + UiText.Number(run.Throws) + ")";
        }

        private static void Count(List<string> labels, List<string> values, string label, int count)
        {
            if (count > 0) Add(labels, values, label, UiText.Number(count));
        }

        private static void Add(List<string> labels, List<string> values, string label, string value)
        {
            labels.Add(label);
            values.Add(value);
        }
    }
}
