using System.Text;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The numbers on the results page: a value for each of MenuLayout.OverRows, in two columns of
    /// the same lines. The targets row is left out of both for a run that hit nothing. A count
    /// means what it means on the receipt and the credits. Engine-free.
    /// </summary>
    public static class ResultsText
    {
        /// <summary>The rows' names for this run, a line each.</summary>
        public static string Labels(RunStats run)
        {
            var labels = new StringBuilder(160);
            for (int i = 0; i < MenuLayout.OverRows.Length; i++)
            {
                if (i == MenuLayout.OverTargetsRow && run.TargetsHit <= 0) continue;
                if (labels.Length > 0) labels.Append('\n');
                labels.Append(MenuLayout.OverRows[i]);
            }
            return labels.ToString();
        }

        /// <summary>Their values, a line each.</summary>
        public static string Values(RunStats run)
        {
            var values = new StringBuilder(160);
            values.Append(UiText.Km(run.Distance)).Append('\n');
            values.Append(UiText.Number(run.TrickScore)).Append('\n');
            values.Append(UiText.Number(run.TimesFrom(ScoreSource.Trick))).Append('\n');
            values.Append(UiText.Number(run.TimesFrom(ScoreSource.Grind))).Append('\n');
            values.Append('x').Append(run.MaxCombo).Append('\n');
            if (run.TargetsHit > 0)
            {
                // Their points are already in the trick score; say what they came to
                values.Append(run.TargetsHit).Append("  (+").Append(UiText.Number(run.TargetPoints)).Append(")\n");
            }
            values.Append(UiText.Whole(run.MaxSpeed)).Append(" km/h\n");
            values.Append(run.CoinsCollected);
            if (run.CoinBonusActive)
            {
                // The coin bonus is already in the trick score it doubled; say that it applied
                values.Append(" (").Append(UiText.Times(run.CoinTrickMultiplier)).Append(" tricks)");
            }
            values.Append('\n');
            values.Append(UiText.Clock(run.RunTime)).Append('\n');
            values.Append(Bonuses(run)).Append('\n');

            // Distance x (1 + tricks / 10,000) x the bonuses: small numbers, so keep a decimal
            values.Append(UiText.Tenths(run.CalculateTotalScore()));
            return values.ToString();
        }

        /// <summary>
        /// The multipliers the total score was given: "x1.3 streak  x1.5 speed", or "none".
        /// </summary>
        private static string Bonuses(RunStats run)
        {
            string streak = run.StreakMultiplier > 1f ? UiText.Times(run.StreakMultiplier) + " streak" : string.Empty;
            string speed = run.SpeedMultiplier > 1f ? UiText.Times(run.SpeedMultiplier) + " speed" : string.Empty;
            if (streak.Length > 0 && speed.Length > 0) return streak + "  " + speed;
            return streak.Length > 0 || speed.Length > 0 ? streak + speed : "none";
        }
    }
}
