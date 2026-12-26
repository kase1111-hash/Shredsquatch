using Shredsquatch.Core;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// The achievements for a high score: this many points in one run, the score the HUD shows. A run in which
    /// nothing gives chase could be ridden for ever, so a ski rescue's points count for none of them, as they
    /// count for no best.
    /// </summary>
    public static class HighScoreAchievements
    {
        public readonly struct Step
        {
            public readonly AchievementId Id;
            public readonly int Points;
            public readonly string Name, Description;

            public Step(AchievementId id, int points, string name, string description)
            {
                Id = id;
                Points = points;
                Name = name;
                Description = description;
            }
        }

        /// <summary>Lowest first. What they say is the score and nothing else (HighScoreAchievementsTests).</summary>
        public static readonly Step[] Steps =
        {
            new Step(AchievementId.Score100K, 100000, "Six Figures", "Score 100,000 points in one run"),
            new Step(AchievementId.Score500K, 500000, "Half a Million", "Score 500,000 points in one run"),
            new Step(AchievementId.Score1M, 1000000, "Snow Millionaire", "Score 1,000,000 points in one run")
        };

        /// <summary>
        /// Whether the run's points count now. Not once its last coffee is sold: nothing may stir while that
        /// receipt is up. Whatever it was still owed comes at the start of the next run, from the best score.
        /// </summary>
        public static bool Counts(GameMode mode, CoffeeSale sale) => GameModes.CountsForBests(mode) && sale != CoffeeSale.SoldAndDone;

        /// <summary>The points of a run, or the best there has been: every step they reach is unlocked, and the others move on to them. How many were new.</summary>
        public static int OnScore(int points, IAchievementKeeper keeper)
        {
            if (keeper == null) return 0;
            int unlocked = 0;
            foreach (Step step in Steps)
            {
                if (points < step.Points) keeper.UpdateProgress(step.Id, points > 0 ? points : 0);
                else if (keeper.TryUnlock(step.Id)) unlocked++;
            }
            return unlocked;
        }
    }
}
