using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The title's own records, seven lines with a name at the left and a number at the right. Somebody with a dogsled lap to
    /// show has a line for it, and the runs and how far they went in all share one to make the room. Engine-free.
    /// </summary>
    public static class RecordsText
    {
        /// <summary>Lines the panel holds.</summary>
        public const int Lines = 7;

        public const string BestLap = "Best dogsled lap";

        public static string Labels(PlayerProgress progress)
        {
            return HasLap(progress)
                ? "Best distance\nBest trick score\nBest combo\n" + BestLap + "\nRuns\nCoins saved\nAchievements"
                : "Best distance\nBest trick score\nBest combo\nRuns\nTotal distance\nCoins saved\nAchievements";
        }

        /// <summary>The numbers, with the achievements' as the last of them ("12 / 40").</summary>
        public static string Values(PlayerProgress progress, string achievements)
        {
            string runs = UiText.Whole(progress.TotalRuns), far = UiText.Tenths(progress.TotalDistance) + " km";
            return UiText.Km(progress.BestDistance) + "\n" + UiText.Number(progress.BestTrickScore) + "\nx" + UiText.Whole(progress.BestCombo) + "\n"
                + (HasLap(progress) ? DogRaceText.Time(DogRaceText.QuickestLap(progress)) + "\n" + runs + ", " + far : runs + "\n" + far)
                + "\n" + UiText.Number(progress.Purse) + "\n" + achievements;
        }

        private static bool HasLap(PlayerProgress progress) => DogRaceText.QuickestLap(progress) > 0;
    }
}
