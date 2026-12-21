using Shredsquatch.Slalom;

namespace Shredsquatch.Progression
{
    /// <summary>The slalom's achievement: Slalom Ace, for a course ridden clean (every gate).</summary>
    public static class SlalomAchievements
    {
        /// <summary>A course was finished: a clean one unlocks Slalom Ace. True when this unlocked it.</summary>
        public static bool OnCourseFinished(in SlalomResult result, IAchievementKeeper keeper)
        {
            return result.Clean && keeper != null && keeper.TryUnlock(AchievementId.SlalomAce);
        }

        /// <summary>
        /// The same from the slalom's news (SlalomEvents): a Finished moment ridden clean unlocks
        /// Slalom Ace. True when this unlocked it.
        /// </summary>
        public static bool OnNews(in SlalomNews news, IAchievementKeeper keeper)
        {
            return news.Moment == SlalomMoment.Finished && news.Clean && keeper != null
                && keeper.TryUnlock(AchievementId.SlalomAce);
        }
    }
}
