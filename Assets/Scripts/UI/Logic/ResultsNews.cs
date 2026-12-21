namespace Shredsquatch.UI
{
    /// <summary>How the results' news shares its lines.</summary>
    public static class ResultsNews
    {
        /// <summary>The panel lists this many achievements when no other news needs a line.</summary>
        public const int AchievementLines = 4;

        /// <summary>At most this many lines of other news (the chase, a bear, a slalom, a mug) show.</summary>
        public const int MaxNewsLines = 2;

        /// <summary>Achievements listed beside extraLines lines of other news (a bear line, a mug line), never fewer than 2.</summary>
        public static int ShownAchievements(int extraLines)
        {
            int shown = AchievementLines - (extraLines > 0 ? extraLines : 0);
            return shown < 2 ? 2 : shown;
        }

        /// <summary>
        /// Copy the first MaxNewsLines lines that are not null from candidates (in priority order)
        /// into picked, and return how many. The rest of picked is cleared. Allocates nothing.
        /// </summary>
        public static int Pick(string[] candidates, string[] picked)
        {
            if (picked == null) return 0;
            int count = 0;
            int room = picked.Length < MaxNewsLines ? picked.Length : MaxNewsLines;
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Length && count < room; i++)
                {
                    if (string.IsNullOrEmpty(candidates[i])) continue;
                    picked[count++] = candidates[i];
                }
            }
            for (int i = count; i < picked.Length; i++) picked[i] = null;
            return count;
        }
    }
}
