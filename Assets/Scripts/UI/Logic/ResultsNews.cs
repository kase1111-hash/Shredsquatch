namespace Shredsquatch.UI
{
    /// <summary>How the results' news shares its lines.</summary>
    public static class ResultsNews
    {
        /// <summary>The panel lists this many achievements when no other news needs a line.</summary>
        public const int AchievementLines = 4;

        /// <summary>Achievements listed beside extraLines lines of other news (a bear line, a mug line), never fewer than 2.</summary>
        public static int ShownAchievements(int extraLines)
        {
            int shown = AchievementLines - (extraLines > 0 ? extraLines : 0);
            return shown < 2 ? 2 : shown;
        }
    }
}
